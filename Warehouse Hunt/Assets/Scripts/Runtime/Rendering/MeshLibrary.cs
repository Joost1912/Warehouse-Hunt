using System;
using System.Collections.Generic;
using UnityEngine;

namespace WarehouseHunt.Rendering
{
    /// <summary>
    /// Maps model ids (e.g. "SM_Box_M") to their meshes (LOD0, LOD1, box proxy) and materials.
    /// Built automatically by Warehouse Hunt > Pipeline > Build Prefabs. Used by GPU instanced storage rendering.
    /// </summary>
    [CreateAssetMenu(menuName = "Warehouse Hunt/Mesh Library", fileName = "MeshLibrary")]
    public class MeshLibrary : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public string id;
            public Mesh lod0;
            public Mesh lod1;
            public Mesh proxy;
            public Material[] materials;
            public Material proxyMaterial;
            public Bounds bounds;
            public GameObject prefab;
        }

        public List<Entry> entries = new List<Entry>();

        [NonSerialized] Dictionary<string, Entry> _map;

        public Entry Get(string id)
        {
            if (_map == null || _map.Count != entries.Count)
            {
                _map = new Dictionary<string, Entry>(StringComparer.Ordinal);
                foreach (var e in entries)
                    if (e != null && !string.IsNullOrEmpty(e.id)) _map[e.id] = e;
            }
            _map.TryGetValue(id, out var r);
            return r;
        }

        public void Invalidate() => _map = null;
    }
}
