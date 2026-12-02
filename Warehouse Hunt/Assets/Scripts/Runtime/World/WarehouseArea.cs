using System.Collections.Generic;
using UnityEngine;

namespace WarehouseHunt.World
{
    public enum AreaType { MainStorage, Electronics, HighBay, Antiques, Archive, Locked, Shipping, Offices, Maintenance, Exterior }

    /// <summary>
    /// A named zone of the warehouse (Lagerbereich). Defines a box volume, used for orientation (HUD),
    /// and later for quests / item placement ("the watch is somewhere in the Antiquitätenlager").
    /// </summary>
    [ExecuteAlways]
    public class WarehouseArea : MonoBehaviour
    {
        public string code = "A";
        public string displayName = "Hauptlager";
        [TextArea] public string description;
        public AreaType type = AreaType.MainStorage;
        public bool locked;
        public Vector3 size = new Vector3(50, 20, 50);
        public Color gizmoColor = new Color(0.2f, 0.7f, 1f, 0.25f);

        public static readonly List<WarehouseArea> All = new List<WarehouseArea>();

        public Bounds WorldBounds => new Bounds(transform.position + Vector3.up * size.y * 0.5f, size);

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public bool Contains(Vector3 p)
        {
            var b = WorldBounds;
            return b.Contains(p);
        }

        public static WarehouseArea Find(Vector3 p)
        {
            WarehouseArea best = null;
            float bestVol = float.MaxValue;
            foreach (var a in All)
            {
                if (!a.Contains(p)) continue;
                float v = a.size.x * a.size.y * a.size.z;
                if (v < bestVol) { best = a; bestVol = v; }
            }
            return best;
        }

        public IEnumerable<StorageSegment> Segments => GetComponentsInChildren<StorageSegment>();

        void OnDrawGizmos()
        {
            Gizmos.color = gizmoColor;
            Gizmos.DrawWireCube(transform.position + Vector3.up * size.y * 0.5f, size);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = gizmoColor;
            Gizmos.DrawCube(transform.position + Vector3.up * size.y * 0.5f, size);
        }
    }
}
