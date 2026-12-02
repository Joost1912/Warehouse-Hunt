using UnityEngine;

namespace WarehouseHunt.World
{
    /// <summary>
    /// Flat ground patch (asphalt, concrete apron, grass …) generated at load time from a size,
    /// so large surfaces don't need to be stored as mesh data in the scene. World-space UVs.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class ProceduralSurface : MonoBehaviour
    {
        public Vector2 size = new Vector2(20, 20);
        [Tooltip("Texture repeats per metre")] public float uvScale = 0.125f;
        public float thickness = 0.05f;
        [Min(1)] public int subdivisions = 1;
        public bool addCollider = true;

        Mesh _mesh;

        void OnEnable() => Build();

#if UNITY_EDITOR
        void OnValidate()
        {
            UnityEditor.EditorApplication.delayCall += () => { if (this) Build(); };
        }
#endif

        public void Build()
        {
            if (_mesh == null)
            {
                _mesh = new Mesh { name = "ProceduralSurface", hideFlags = HideFlags.DontSave };
            }
            _mesh.Clear();
            int n = Mathf.Max(1, subdivisions);
            var verts = new Vector3[(n + 1) * (n + 1) + 8];
            var uvs = new Vector2[verts.Length];
            var normals = new Vector3[verts.Length];
            var tris = new System.Collections.Generic.List<int>();
            Vector3 origin = transform.position;
            for (int j = 0; j <= n; j++)
                for (int i = 0; i <= n; i++)
                {
                    int k = j * (n + 1) + i;
                    var p = new Vector3((i / (float)n - 0.5f) * size.x, 0, (j / (float)n - 0.5f) * size.y);
                    verts[k] = p;
                    var w = transform.TransformPoint(p);
                    uvs[k] = new Vector2(w.x, w.z) * uvScale;
                    normals[k] = Vector3.up;
                }
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    int a = j * (n + 1) + i, b = a + 1, c = a + n + 1, d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            // skirt (vertical edge) so raised patches don't show gaps
            int s = (n + 1) * (n + 1);
            Vector2 h = size * 0.5f;
            Vector3[] corners = { new Vector3(-h.x, 0, -h.y), new Vector3(h.x, 0, -h.y), new Vector3(h.x, 0, h.y), new Vector3(-h.x, 0, h.y) };
            for (int i = 0; i < 4; i++)
            {
                verts[s + i] = corners[i];
                verts[s + 4 + i] = corners[i] - Vector3.up * thickness;
                uvs[s + i] = new Vector2(i * 0.5f, 0.05f);
                uvs[s + 4 + i] = new Vector2(i * 0.5f, 0);
                normals[s + i] = normals[s + 4 + i] = (corners[i]).normalized;
            }
            for (int i = 0; i < 4; i++)
            {
                int a = s + i, b = s + (i + 1) % 4, c = s + 4 + i, d = s + 4 + (i + 1) % 4;
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(b); tris.Add(d); tris.Add(c);
            }
            _mesh.indexFormat = verts.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            _mesh.vertices = verts;
            _mesh.uv = uvs;
            _mesh.normals = normals;
            _mesh.SetTriangles(tris, 0);
            _mesh.RecalculateTangents();
            _mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = _mesh;
            if (addCollider)
            {
                var col = GetComponent<BoxCollider>();
                if (col == null && Application.isPlaying) col = gameObject.AddComponent<BoxCollider>();
                if (col != null)
                {
                    col.center = new Vector3(0, -thickness * 0.5f, 0);
                    col.size = new Vector3(size.x, Mathf.Max(0.05f, thickness), size.y);
                }
            }
        }

        void OnDestroy()
        {
            if (_mesh != null)
            {
                if (Application.isPlaying) Destroy(_mesh); else DestroyImmediate(_mesh);
            }
        }
    }
}
