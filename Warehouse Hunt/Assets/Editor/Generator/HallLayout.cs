using System.Collections.Generic;
using UnityEngine;
using WarehouseHunt.World;

namespace WarehouseHunt.EditorTools
{
    /// <summary>
    /// Pure layout maths for the main hall (no GameObjects). Coordinates: X = hall length, Z = width,
    /// Y = up, hall centred on the origin, hall floor at Y = floorHeight (exterior ground at 0).
    ///
    ///  zMax ┌──────────────────────────────────────────────────────────┐  north service aisle
    ///       │ Side │ X │ ▤▤▤▤▤▤ A ▤▤▤▤ │ ▤▤▤▤ B ▤▤▤▤ │ ▤▤▤ C … │   E    │  north rack block
    ///       │rooms │ - │ ════════════ mid aisle ════════════════│   a    │
    ///       │      │ a │ ▤▤▤▤▤▤ A ▤▤▤▤ │ ▤▤▤▤ B ▤▤▤▤ │ ▤▤▤ C … │   s    │  south rack block
    ///  door ▶══════╧═══╧═══════════ MAIN AISLE ═══════════════════════════  (big roll-up door west)
    ///       │ shipping zone: conveyors, staging lanes, packing                  │
    ///  zMin └─▯──▯──▯──▯── dock doors ──▯──▯──▯──▯──▯──▯──▯──▯──▯──▯──▯───┘
    /// </summary>
    public class HallLayout
    {
        public float F, L, W, H;
        public float xMin, xMax, zMin, zMax;
        public int nWallX, nWallZ, nWallRows;
        public float wallWX, wallWZ, wallRowH;
        public int westDoorSlot, personnelSlot;
        public float zMain;
        public const float MainHalf = 4f;
        public float shipZ0, shipZ1;
        public float storageZ0, storageZ1;
        public float roomsX1;
        public float storageX0, storageX1;
        public const float CrossAisle = 6f;
        public const float MidAisle = 6f;
        public const float RowDepth = 2 * StorageSegment.FrameDepth + StorageSegment.Flue;
        public float aisle, pitch;
        public readonly List<float> southRows = new List<float>();
        public readonly List<float> northRows = new List<float>();
        public float zMid0, zMid1;
        public int baysPerArea;
        public readonly List<(float x0, float x1)> areas = new List<(float, float)>();
        public readonly List<float> colX = new List<float>();
        public readonly List<float> colZ = new List<float>();
        public float roomsZ0, roomsZ1;
        public int roomCount;
        public const float RoomDepth = 12.5f, RoomWidth = 10f;

        public IEnumerable<float> AllRows { get { foreach (var z in southRows) yield return z; foreach (var z in northRows) yield return z; } }

        public HallLayout(WarehouseSettings s)
        {
            F = s.floorHeight; L = s.hallLength; W = s.hallWidth; H = s.hallHeight;
            xMin = -L / 2; xMax = L / 2; zMin = -W / 2; zMax = W / 2;
            nWallX = Mathf.Max(4, Mathf.RoundToInt(L / 6f)); wallWX = L / nWallX;
            nWallZ = Mathf.Max(4, Mathf.RoundToInt(W / 6f)); wallWZ = W / nWallZ;
            nWallRows = Mathf.Max(1, Mathf.CeilToInt(H / 8f)); wallRowH = H / nWallRows;

            // main aisle aligned with the west big door (12 m door module spans two wall slots)
            float shipDepth = Mathf.Clamp(W * 0.18f, 24f, 40f);
            westDoorSlot = Mathf.Clamp(Mathf.RoundToInt((shipDepth + MainHalf) / wallWZ) - 1, 1, nWallZ - 3);
            zMain = zMin + (westDoorSlot + 1) * wallWZ;
            personnelSlot = Mathf.Clamp(westDoorSlot - 3, 1, westDoorSlot - 2);
            shipZ0 = zMin; shipZ1 = zMain - MainHalf;
            storageZ0 = zMain + MainHalf;
            storageZ1 = zMax - 10f;

            roomCount = s.sideRooms;
            roomsX1 = roomCount > 0 ? xMin + RoomDepth : xMin;
            storageX0 = roomsX1 + 8f;
            storageX1 = xMax - 8f;

            aisle = s.aisleWidth;
            pitch = RowDepth + aisle;
            int rows = Mathf.Max(2, s.rackRows);
            while (rows > 2)
            {
                int south = (rows + 1) / 2, north = rows - south;
                float need = 1.8f + (south - 1) * pitch + 1.8f + MidAisle + 1.8f + Mathf.Max(0, north - 1) * pitch + 1.8f;
                if (need <= storageZ1 - storageZ0) break;
                rows--;
            }
            int sRows = (rows + 1) / 2, nRows = rows - sRows;
            for (int k = 0; k < sRows; k++) southRows.Add(storageZ0 + 1.8f + k * pitch);
            zMid0 = southRows[southRows.Count - 1] + 1.8f;
            zMid1 = zMid0 + MidAisle;
            for (int k = 0; k < nRows; k++) northRows.Add(zMid1 + 1.8f + k * pitch);

            int n = Mathf.Max(1, s.storageAreas);
            float blockW = (storageX1 - storageX0 - (n - 1) * CrossAisle) / n;
            int maxBays = Mathf.Max(1, Mathf.FloorToInt(blockW / StorageSegment.BayWidth));
            baysPerArea = s.baysPerRow > 0 ? Mathf.Min(s.baysPerRow, maxBays) : maxBays;
            float len = baysPerArea * StorageSegment.BayWidth;
            for (int i = 0; i < n; i++)
            {
                float bx = storageX0 + i * (blockW + CrossAisle) + (blockW - len) * 0.5f;
                areas.Add((bx, bx + len));
            }

            // columns: 24 m grid along X, along Z in rack flues every 4th row + one line in the shipping zone
            for (float x = xMin + 24f; x < xMax - 6f; x += 24f) colX.Add(x);
            if (shipZ1 - shipZ0 > 20f) colZ.Add(zMin + (shipZ1 - shipZ0) * 0.5f);
            for (int k = 1; k < southRows.Count; k += 4) colZ.Add(southRows[k]);
            for (int k = 1; k < northRows.Count; k += 4) colZ.Add(northRows[k]);
            colZ.Sort();

            roomsZ0 = storageZ0 + 4f;
            int fit = Mathf.Max(0, Mathf.FloorToInt((zMax - 8f - roomsZ0) / RoomWidth));
            roomCount = Mathf.Min(roomCount, fit);
            roomsZ1 = roomsZ0 + roomCount * RoomWidth;
        }

        public float WestDoorCenterZ => zMin + (westDoorSlot + 1) * wallWZ;
        public float PersonnelDoorZ => zMin + (personnelSlot + 0.5f) * wallWZ;
        public Bounds Interior => new Bounds(new Vector3(0, F + H * 0.5f, 0), new Vector3(L, H, W));

        public bool InRooms(float x, float z) => roomCount > 0 && x < roomsX1 + 1f && z > roomsZ0 - 1f && z < roomsZ1 + 1f;

        public int AreaIndexAt(float x)
        {
            for (int i = 0; i < areas.Count; i++)
                if (x >= areas[i].x0 - CrossAisle * 0.5f && x <= areas[i].x1 + CrossAisle * 0.5f) return i;
            return -1;
        }

        public bool InStorage(float z) => z > storageZ0 && z < storageZ1;
    }
}
