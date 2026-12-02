using System;
using System.Collections.Generic;
using UnityEngine;
using WarehouseHunt.Rendering;

namespace WarehouseHunt.World
{
    public enum ContentProfile { General, Electronics, HighBay, Antiques, Archive, Locked, Empty }

    public enum SlotKind : byte { Carton, ArchiveBox, Bin, PalletLoad, Crate, Container, Barrel, Furniture, EmptyPallet }

    /// <summary>One physical storage location (a single carton, crate, pallet load …). Basis for the later search system.</summary>
    [Serializable]
    public struct StorageSlot
    {
        public int index;
        public SlotKind kind;
        public string modelId;
        public short bay;
        public byte level;
        public byte side;
        public Vector3 localCenter;
        public Vector3 size;
        public float yaw;
        internal int chunk;
        internal InstanceGroup group;
        internal int matrixIndex;
    }

    /// <summary>
    /// A row segment of pallet racking (single or back-to-back) including all of its contents.
    /// Nothing but this component lives on the GameObject: racks and thousands of items are generated
    /// procedurally from a few parameters + seed and rendered with GPU instancing (no per-item GameObjects).
    /// The segment runs along local +X starting at the pivot, rack depth along local Z, floor at local Y = 0.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class StorageSegment : MonoBehaviour, IInstancedDrawer
    {
        public const float BayWidth = 2.7f;
        public const float FrameDepth = 1.1f;
        public const float Flue = 0.4f;
        public const float SectionHeight = 2.5f;
        const int BaysPerChunk = 6;

        [Header("Library")] public MeshLibrary library;

        [Header("Geometrie")]
        [Min(1)] public int bays = 20;
        [Min(1)] public int levels = 5;
        [Min(0.6f)] public float levelHeight = 1.8f;
        public bool backToBack = true;
        public bool wireDecks = false;
        public bool endGuards = true;

        [Header("Inhalt")]
        public ContentProfile profile = ContentProfile.General;
        [Range(0, 1)] public float fill = 0.8f;
        [Tooltip("Maximale Anzahl einzelner Kartons in diesem Segment")] public int maxCartons = 2000;
        public int seed = 1;

        [Header("Farben / Material-Overrides")]
        public Material uprightMaterial;
        public Material beamMaterial;
        public Material[] cartonMaterials;

        [Header("Info")]
        public string areaCode = "A";
        public int rowNumber = 1;

        [NonSerialized] readonly List<InstanceChunk> _chunks = new List<InstanceChunk>();
        [NonSerialized] readonly List<StorageSlot> _slots = new List<StorageSlot>();
        [NonSerialized] Bounds _worldBounds;
        [NonSerialized] bool _built;

        public IReadOnlyList<StorageSlot> Slots { get { EnsureBuilt(); return _slots; } }
        public Bounds WorldBounds => _worldBounds;
        public float Length => bays * BayWidth;
        public float Depth => backToBack ? FrameDepth * 2 + Flue : FrameDepth;
        public float TopHeight => levels * levelHeight + 0.6f;
        public int CartonCount { get; private set; }

        public static readonly List<StorageSegment> Active = new List<StorageSegment>();

        void OnEnable()
        {
            Active.Add(this);
            Rebuild();
            InstancedWorldRenderer.Register(this);
        }

        void OnDisable()
        {
            Active.Remove(this);
            InstancedWorldRenderer.Unregister(this);
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            if (!isActiveAndEnabled) return;
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this == null) return;
                Rebuild();
                SyncCollider();
            };
        }
#endif

        void EnsureBuilt()
        {
            if (!_built) Rebuild();
        }

        public string SlotLabel(in StorageSlot s) => $"{areaCode}-{rowNumber:00}{(s.side == 0 ? "L" : "R")}-{s.bay + 1:00}-{s.level}-{s.index % 100:00}";

        public Vector3 SlotWorldPosition(in StorageSlot s) => transform.TransformPoint(s.localCenter);

        /// <summary>Hide an item (e.g. once it was taken out of the rack by a later gameplay system).</summary>
        public void HideSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _slots.Count) return;
            var s = _slots[slotIndex];
            if (s.group == null) return;
            s.group.matrices[s.matrixIndex] = Matrix4x4.Translate(new Vector3(0, -10000, 0)) * Matrix4x4.Scale(Vector3.zero);
            s.group.Bake();
        }

        public void SyncCollider()
        {
            var col = GetComponent<BoxCollider>();
            if (col == null) col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(Length * 0.5f, TopHeight * 0.5f, 0);
            col.size = new Vector3(Length + 0.3f, TopHeight, Depth + 0.15f);
        }

        // -----------------------------------------------------------------------------------
        // Generation
        // -----------------------------------------------------------------------------------
        struct Plan
        {
            public int bay, level, side, pos;   // pos: 0..2 pallet position, -1 = whole bay (deck)
            public Vector3 center;              // local, on the load surface
            public float availH;
            public int choice;                  // content choice id
            public int cartonEstimate;
        }

        const int C_Empty = 0, C_Wrapped = 1, C_LoadBoxes = 2, C_LooseCartons = 3, C_Crate = 4, C_Sacks = 5, C_Drums = 6,
            C_EmptyPallet = 7, C_CrateSmall = 8, C_Covered = 9, C_SteelBox = 10, C_MeshBox = 11, C_DeckCartons = 12,
            C_DeckElec = 13, C_DeckBins = 14, C_DeckArchive = 15;

        Dictionary<Material, Material[]> _variantCache = new Dictionary<Material, Material[]>();

        public void Rebuild()
        {
            _chunks.Clear();
            _slots.Clear();
            _variantCache.Clear();
            CartonCount = 0;
            _built = true;
            if (library == null) return;
            library.Invalidate();

            int nChunks = Mathf.Max(1, Mathf.CeilToInt(bays / (float)BaysPerChunk));
            for (int i = 0; i < nChunks; i++) _chunks.Add(new InstanceChunk());
            var M = transform.localToWorldMatrix;

            BuildRack(M);
            BuildContents(M);

            foreach (var c in _chunks) c.Bake();
            bool first = true;
            foreach (var c in _chunks)
            {
                if (c.groups.Count == 0) continue;
                if (first) { _worldBounds = c.bounds; first = false; }
                else _worldBounds.Encapsulate(c.bounds);
            }
        }

        InstanceChunk ChunkForBay(int bay) => _chunks[Mathf.Clamp(bay / BaysPerChunk, 0, _chunks.Count - 1)];

        float[] SideZ => backToBack ? new[] { -(Flue + FrameDepth) * 0.5f, (Flue + FrameDepth) * 0.5f } : new[] { 0f };

        Material[] Override(MeshLibrary.Entry e, Material replacement)
        {
            if (replacement == null || e.materials == null || e.materials.Length == 0) return e.materials;
            var m = (Material[])e.materials.Clone();
            m[0] = replacement;
            return m;
        }

        void Add(Matrix4x4 world, int bay, string id, Material[] mats, bool small, Vector3 localPos, Quaternion localRot, Vector3 scale)
        {
            var e = library.Get(id);
            if (e == null || e.lod0 == null) return;
            var chunk = ChunkForBay(bay);
            var g = chunk.GetGroup(e, mats ?? e.materials, small);
            chunk.Add(g, world * Matrix4x4.TRS(localPos, localRot, scale));
        }

        int AddItem(Matrix4x4 world, int bay, int level, int side, string id, Material[] mats, bool small, Vector3 localPos, float yaw, SlotKind kind)
        {
            var e = library.Get(id);
            if (e == null || e.lod0 == null) return -1;
            var rot = Quaternion.Euler(0, yaw, 0);
            var chunk = ChunkForBay(bay);
            var g = chunk.GetGroup(e, mats ?? e.materials, small);
            int mi = g.matrices.Count;
            chunk.Add(g, world * Matrix4x4.TRS(localPos, rot, Vector3.one));
            var size = e.bounds.size;
            var slot = new StorageSlot
            {
                index = _slots.Count, kind = kind, modelId = id, bay = (short)bay, level = (byte)level, side = (byte)side,
                localCenter = localPos + rot * e.bounds.center, size = size, yaw = yaw,
                chunk = _chunks.IndexOf(chunk), group = g, matrixIndex = mi
            };
            _slots.Add(slot);
            return slot.index;
        }

        void BuildRack(Matrix4x4 W)
        {
            float top = TopHeight;
            int sections = Mathf.CeilToInt(top / SectionHeight);
            var upMats = Override(library.Get("SM_Rack_UprightSection") ?? new MeshLibrary.Entry(), uprightMaterial);
            var spacerMats = Override(library.Get("SM_Rack_RowSpacer") ?? new MeshLibrary.Entry(), uprightMaterial);
            string levelId = wireDecks ? "SM_Rack_DeckLevel" : "SM_Rack_BeamPair";
            var beamMats = Override(library.Get(levelId) ?? new MeshLibrary.Entry(), beamMaterial);
            var sideZ = SideZ;

            for (int i = 0; i <= bays; i++)
            {
                float x = i * BayWidth;
                int bay = Mathf.Min(i, bays - 1);
                foreach (var z in sideZ)
                {
                    Add(W, bay, "SM_Rack_UprightBase", null, false, new Vector3(x, 0, z), Quaternion.identity, Vector3.one);
                    for (int s = 0; s < sections; s++)
                        Add(W, bay, "SM_Rack_UprightSection", upMats, false, new Vector3(x, s * SectionHeight, z), Quaternion.identity, Vector3.one);
                }
                if (backToBack)
                    for (float y = 1.2f; y < top - 0.3f; y += SectionHeight)
                        Add(W, bay, "SM_Rack_RowSpacer", spacerMats, true, new Vector3(x, y, 0), Quaternion.identity, Vector3.one);
            }
            for (int b = 0; b < bays; b++)
            {
                float x = (b + 0.5f) * BayWidth;
                foreach (var z in sideZ)
                    for (int k = 1; k <= levels; k++)
                        Add(W, b, levelId, beamMats, false, new Vector3(x, k * levelHeight, z), Quaternion.identity, Vector3.one);
            }
            if (endGuards)
            {
                var s = new Vector3(1, 1, (Depth + 0.1f) / 2.4f);
                Add(W, 0, "SM_Rack_EndGuard", null, false, new Vector3(-0.3f, 0, 0), Quaternion.identity, s);
                Add(W, bays - 1, "SM_Rack_EndGuard", null, false, new Vector3(Length + 0.3f, 0, 0), Quaternion.identity, s);
            }
        }

        bool IsDeckProfile => profile == ContentProfile.Electronics || profile == ContentProfile.Archive;

        int Choose(System.Random r, int level)
        {
            float v = (float)r.NextDouble();
            if (v > fill) return C_Empty;
            v = (float)r.NextDouble();
            switch (profile)
            {
                case ContentProfile.General:
                    return v < 0.22f ? C_Wrapped : v < 0.36f ? C_LoadBoxes : v < 0.74f ? C_LooseCartons : v < 0.82f ? C_Crate :
                        v < 0.87f ? C_Sacks : v < 0.91f ? C_Drums : v < 0.96f ? C_EmptyPallet : C_CrateSmall;
                case ContentProfile.HighBay:
                    return v < 0.45f ? C_Wrapped : v < 0.65f ? C_LoadBoxes : v < 0.74f ? C_Sacks : v < 0.8f ? C_Drums :
                        v < 0.92f ? C_LooseCartons : C_SteelBox;
                case ContentProfile.Antiques:
                    return v < 0.3f ? C_Crate : v < 0.48f ? C_CrateSmall : v < 0.66f ? C_Covered : v < 0.86f ? C_LooseCartons : C_EmptyPallet;
                case ContentProfile.Locked:
                    return v < 0.3f ? C_SteelBox : v < 0.5f ? C_MeshBox : v < 0.75f ? C_Crate : v < 0.9f ? C_Wrapped : C_CrateSmall;
                case ContentProfile.Electronics:
                    return v < 0.5f ? C_DeckElec : v < 0.72f ? C_DeckBins : C_DeckCartons;
                case ContentProfile.Archive:
                    return C_DeckArchive;
                default:
                    return C_Empty;
            }
        }

        static readonly string[] LooseTypes = { "SM_Box_M", "SM_Box_S", "SM_Box_L", "SM_Box_Cube", "SM_Box_Flat", "SM_Box_Long" };

        void BuildContents(Matrix4x4 W)
        {
            if (profile == ContentProfile.Empty) return;
            var r = new System.Random(seed * 7919 + 17);
            var sideZ = SideZ;
            var plans = new List<Plan>();
            for (int b = 0; b < bays; b++)
            {
                float bx = (b + 0.5f) * BayWidth;
                for (int side = 0; side < sideZ.Length; side++)
                    for (int k = 0; k <= levels; k++)
                    {
                        float y = k * levelHeight + (k > 0 ? 0.003f : 0f);
                        float avail = k < levels ? levelHeight - 0.14f - 0.1f : 1.4f;
                        if (k == 0) avail = levelHeight - 0.25f;
                        if (IsDeckProfile && k > 0)
                        {
                            var p = new Plan { bay = b, level = k, side = side, pos = -1, center = new Vector3(bx, y, sideZ[side]), availH = avail, choice = Choose(r, k) };
                            plans.Add(p);
                        }
                        else
                        {
                            for (int pos = 0; pos < 3; pos++)
                            {
                                float dx = (pos - 1) * 0.88f;
                                var p = new Plan { bay = b, level = k, side = side, pos = pos, center = new Vector3(bx + dx, y, sideZ[side]), availH = avail, choice = Choose(r, k) };
                                if (IsDeckProfile && k == 0)
                                    p.choice = r.NextDouble() < 0.5 ? C_Wrapped : r.NextDouble() < 0.5 ? C_LoadBoxes : C_Empty;
                                if ((p.choice == C_Covered) && avail < 1.1f) p.choice = C_Crate;
                                plans.Add(p);
                            }
                        }
                    }
            }

            // carton budget: thin out loose carton positions if the budget would be exceeded
            int estimate = 0;
            var looseIdx = new List<int>();
            for (int i = 0; i < plans.Count; i++)
            {
                var p = plans[i];
                int est = EstimateCartons(p);
                if (est > 0) { looseIdx.Add(i); p.cartonEstimate = est; plans[i] = p; estimate += est; }
            }
            if (estimate > maxCartons)
            {
                for (int i = looseIdx.Count - 1; i > 0; i--)
                {
                    int j = r.Next(i + 1);
                    (looseIdx[i], looseIdx[j]) = (looseIdx[j], looseIdx[i]);
                }
                int running = 0;
                foreach (var i in looseIdx)
                {
                    var p = plans[i];
                    if (running + p.cartonEstimate <= maxCartons) { running += p.cartonEstimate; continue; }
                    p.choice = p.pos < 0 ? C_Empty : (r.NextDouble() < 0.6 ? C_Wrapped : C_LoadBoxes);
                    plans[i] = p;
                }
            }

            foreach (var p in plans) Realize(W, r, p);
        }

        int EstimateCartons(Plan p)
        {
            switch (p.choice)
            {
                case C_LooseCartons: return 12;
                case C_DeckCartons: return 14;
                case C_DeckElec: return 26;
                case C_DeckArchive: return 40;
                default: return 0;
            }
        }

        Material[] CartonMats(MeshLibrary.Entry e, System.Random r)
        {
            if (cartonMaterials == null || cartonMaterials.Length == 0 || e.materials == null || e.materials.Length == 0) return e.materials;
            var m = cartonMaterials[r.Next(cartonMaterials.Length)];
            if (m == null) return e.materials;
            if (!_variantCache.TryGetValue(m, out var arr) || arr.Length != e.materials.Length || arr == null)
            {
                arr = (Material[])e.materials.Clone();
                arr[0] = m;
                _variantCache[m] = arr;
            }
            return arr;
        }

        void Realize(Matrix4x4 W, System.Random r, Plan p)
        {
            const float palletYaw = 90f; // pallet 1.2 m along rack depth
            float jitter() => (float)(r.NextDouble() - 0.5);
            Vector3 c = p.center;
            switch (p.choice)
            {
                case C_Empty: return;
                case C_Wrapped:
                    AddItem(W, p.bay, p.level, p.side, "SM_PalletLoad_Wrapped", null, false, c + new Vector3(jitter() * 0.04f, 0, jitter() * 0.04f), palletYaw + jitter() * 2, SlotKind.PalletLoad);
                    return;
                case C_LoadBoxes:
                    AddItem(W, p.bay, p.level, p.side, "SM_PalletLoad_Boxes", null, false, c, palletYaw + (r.NextDouble() < 0.5 ? 0 : 180), SlotKind.PalletLoad);
                    return;
                case C_Sacks:
                    AddItem(W, p.bay, p.level, p.side, "SM_PalletLoad_Sacks", null, false, c, palletYaw, SlotKind.PalletLoad);
                    return;
                case C_Drums:
                    AddItem(W, p.bay, p.level, p.side, "SM_PalletLoad_Drums", null, false, c, palletYaw, SlotKind.Barrel);
                    return;
                case C_EmptyPallet:
                    AddItem(W, p.bay, p.level, p.side, "SM_Pallet_Euro", null, false, c, palletYaw + jitter() * 6, SlotKind.EmptyPallet);
                    return;
                case C_Crate:
                    AddItem(W, p.bay, p.level, p.side, "SM_Crate_Wood", null, false, c, 90 + jitter() * 4, SlotKind.Crate);
                    return;
                case C_CrateSmall:
                    AddItem(W, p.bay, p.level, p.side, "SM_Pallet_Euro", null, false, c, palletYaw, SlotKind.EmptyPallet);
                    AddItem(W, p.bay, p.level, p.side, "SM_Crate_Small", null, false, c + new Vector3(0, 0.144f, 0), 90 + jitter() * 8, SlotKind.Crate);
                    return;
                case C_SteelBox:
                    AddItem(W, p.bay, p.level, p.side, "SM_Container_Steel", null, false, c, palletYaw, SlotKind.Container);
                    return;
                case C_MeshBox:
                    AddItem(W, p.bay, p.level, p.side, "SM_Container_Mesh", null, false, c, palletYaw, SlotKind.Container);
                    return;
                case C_Covered:
                    AddItem(W, p.bay, p.level, p.side, r.NextDouble() < 0.5 || p.availH < 2f ? "SM_Furniture_Covered_Chair" : "SM_Furniture_Covered_Tall",
                        null, false, c, r.Next(4) * 90 + jitter() * 10, SlotKind.Furniture);
                    return;
                case C_LooseCartons:
                    AddItem(W, p.bay, p.level, p.side, "SM_Pallet_Euro", null, false, c, palletYaw, SlotKind.EmptyPallet);
                    Pack(W, r, p, c + new Vector3(0, 0.144f, 0), 0.8f, 1.2f, p.availH - 0.15f, LooseTypes[r.Next(LooseTypes.Length)], SlotKind.Carton, 0.85f);
                    return;
                case C_DeckCartons:
                    Pack(W, r, p, c, 2.55f, 1.05f, p.availH, LooseTypes[r.Next(3)], SlotKind.Carton, 0.8f);
                    return;
                case C_DeckElec:
                    Pack(W, r, p, c, 2.55f, 1.05f, p.availH, r.NextDouble() < 0.75 ? "SM_Box_Elec" : "SM_Box_S", SlotKind.Carton, 0.85f);
                    return;
                case C_DeckBins:
                    Pack(W, r, p, c, 2.55f, 1.05f, Mathf.Min(p.availH, 0.66f), "SM_Bin_Plastic", SlotKind.Bin, 0.9f);
                    return;
                case C_DeckArchive:
                    Pack(W, r, p, c, 2.55f, 1.05f, p.availH, "SM_Box_Archive", SlotKind.ArchiveBox, 0.9f);
                    return;
            }
        }

        /// <summary>Grid-pack items of one model into a footprint (fx along X, fz along Z) up to height availH.</summary>
        void Pack(Matrix4x4 W, System.Random r, Plan p, Vector3 baseCenter, float fx, float fz, float availH, string id, SlotKind kind, float density)
        {
            var e = library.Get(id);
            if (e == null) return;
            var size = e.bounds.size;
            const float gap = 0.015f;
            // try both orientations
            int ca = Mathf.FloorToInt(fx / (size.x + gap)), ra = Mathf.FloorToInt(fz / (size.z + gap));
            int cb = Mathf.FloorToInt(fx / (size.z + gap)), rb = Mathf.FloorToInt(fz / (size.x + gap));
            bool rot = cb * rb > ca * ra;
            int cols = rot ? cb : ca, rows = rot ? rb : ra;
            float w = rot ? size.z : size.x, d = rot ? size.x : size.z;
            int layers = Mathf.FloorToInt(availH / (size.y + 0.002f));
            if (cols < 1 || rows < 1 || layers < 1) return;
            layers = Mathf.Max(1, layers - (r.NextDouble() < 0.35 ? 1 : 0));
            float x0 = baseCenter.x - (cols - 1) * (w + gap) * 0.5f;
            float z0 = baseCenter.z - (rows - 1) * (d + gap) * 0.5f;
            bool small = kind == SlotKind.Carton || kind == SlotKind.ArchiveBox || kind == SlotKind.Bin;
            for (int ly = 0; ly < layers; ly++)
            {
                float lyDensity = ly == layers - 1 ? density * 0.7f : density;
                for (int cx = 0; cx < cols; cx++)
                    for (int cz = 0; cz < rows; cz++)
                    {
                        if (r.NextDouble() > lyDensity) continue;
                        if (ly > 0 && r.NextDouble() < 0.05) continue;
                        var pos = new Vector3(x0 + cx * (w + gap) + (float)(r.NextDouble() - 0.5) * 0.02f,
                            baseCenter.y + ly * (size.y + 0.002f),
                            z0 + cz * (d + gap) + (float)(r.NextDouble() - 0.5) * 0.02f);
                        float yaw = (rot ? 90f : 0f) + (r.NextDouble() < 0.5 ? 180f : 0f) + (float)(r.NextDouble() - 0.5) * 5f;
                        var mats = kind == SlotKind.Carton ? CartonMats(e, r) : null;
                        AddItem(W, p.bay, p.level, p.side, id, mats, small, pos, yaw, kind);
                        if (kind == SlotKind.Carton || kind == SlotKind.ArchiveBox) CartonCount++;
                    }
            }
        }

        // -----------------------------------------------------------------------------------
        public void Draw(Camera cam, Plane[] frustum, Vector3 camPos)
        {
            if (transform.hasChanged)
            {
                transform.hasChanged = false;
                Rebuild();
            }
            for (int i = 0; i < _chunks.Count; i++)
                _chunks[i].Draw(cam, frustum, camPos, WHLayers.Props, WHLayers.RLInterior);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1, 0.6f, 0.1f, 0.6f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(new Vector3(Length * 0.5f, TopHeight * 0.5f, 0), new Vector3(Length, TopHeight, Depth));
        }
    }
}
