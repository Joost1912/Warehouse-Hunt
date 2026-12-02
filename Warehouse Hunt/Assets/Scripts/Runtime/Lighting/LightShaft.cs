using UnityEngine;

namespace WarehouseHunt.Lighting
{
    /// <summary>
    /// Fake volumetric light beam (e.g. sunlight through a window or skylight). Builds a tapered
    /// box mesh along local +Z: <see cref="startSize"/> at the origin, <see cref="endSize"/> at <see cref="length"/>.
    /// Rendered with the additive "WarehouseHunt/LightShaft" shader.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class LightShaft : MonoBehaviour
    {
        public Vector2 startSize = new Vector2(3, 2);
        public Vector2 endSize = new Vector2(4, 3);
        public float length = 30f;

        Mesh _mesh;

        void OnEnable() => Build();

#if UNITY_EDITOR
        void OnValidate() => UnityEditor.EditorApplication.delayCall += () => { if (this) Build(); };
#endif

        public void Build()
        {
            if (_mesh == null) _mesh = new Mesh { name = "LightShaft", hideFlags = HideFlags.DontSave };
            _mesh.Clear();
            var v = new Vector3[16];
            var uv = new Vector2[16];
            var n = new Vector3[16];
            Vector2 a = startSize * 0.5f, b = endSize * 0.5f;
            Vector3[] s = { new Vector3(-a.x, -a.y, 0), new Vector3(a.x, -a.y, 0), new Vector3(a.x, a.y, 0), new Vector3(-a.x, a.y, 0) };
            Vector3[] e = { new Vector3(-b.x, -b.y, length), new Vector3(b.x, -b.y, length), new Vector3(b.x, b.y, length), new Vector3(-b.x, b.y, length) };
            var tris = new int[24];
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                int o = i * 4;
                v[o] = s[i]; v[o + 1] = s[j]; v[o + 2] = e[j]; v[o + 3] = e[i];
                uv[o] = new Vector2(0, 0); uv[o + 1] = new Vector2(1, 0); uv[o + 2] = new Vector2(1, 1); uv[o + 3] = new Vector2(0, 1);
                var nn = Vector3.Cross(v[o + 1] - v[o], v[o + 3] - v[o]).normalized;
                n[o] = n[o + 1] = n[o + 2] = n[o + 3] = -nn;
                int t = i * 6;
                tris[t] = o; tris[t + 1] = o + 1; tris[t + 2] = o + 2;
                tris[t + 3] = o; tris[t + 4] = o + 2; tris[t + 5] = o + 3;
            }
            _mesh.vertices = v;
            _mesh.uv = uv;
            _mesh.normals = n;
            _mesh.triangles = tris;
            _mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = _mesh;
            var r = GetComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        void OnDestroy()
        {
            if (_mesh == null) return;
            if (Application.isPlaying) Destroy(_mesh); else DestroyImmediate(_mesh);
        }
    }
}
