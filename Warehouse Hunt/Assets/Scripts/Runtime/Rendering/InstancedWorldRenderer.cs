using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WarehouseHunt.Rendering
{
    /// <summary>Something that submits GPU instanced draws per camera.</summary>
    public interface IInstancedDrawer
    {
        Bounds WorldBounds { get; }
        void Draw(Camera cam, Plane[] frustum, Vector3 camPos);
    }

    /// <summary>
    /// Central GPU-instancing dispatcher. Hooks into URP's beginCameraRendering so that every camera
    /// (game, scene view, reflection probes excluded) gets frustum culled, distance-LODed instanced draws.
    /// Works in edit mode and play mode.
    /// </summary>
    public static class InstancedWorldRenderer
    {
        static readonly List<IInstancedDrawer> Drawers = new List<IInstancedDrawer>();
        static readonly Plane[] Planes = new Plane[6];
        static bool _hooked;

        // Global LOD distances (metres). Tweakable at runtime (e.g. graphics settings).
        public static float Lod0Distance = 22f;
        public static float Lod1Distance = 55f;
        public static float SmallProxyDistance = 150f;
        public static float LargeProxyDistance = 520f;
        public static float ShadowDistance = 40f;
        public static float LodBias = 1f;

        public static int DrawCallsLastFrame;
        public static int InstancesLastFrame;

        public static IReadOnlyList<IInstancedDrawer> All => Drawers;

        public static void Register(IInstancedDrawer d)
        {
            if (!Drawers.Contains(d)) Drawers.Add(d);
            Hook();
        }

        public static void Unregister(IInstancedDrawer d) => Drawers.Remove(d);

        static void Hook()
        {
            if (_hooked) return;
            _hooked = true;
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
        }

        static void OnBeginCamera(ScriptableRenderContext ctx, Camera cam)
        {
            if (cam.cameraType == CameraType.Preview || cam.cameraType == CameraType.Reflection) return;
            if (cam.cameraType == CameraType.Game || cam.cameraType == CameraType.SceneView)
            {
                DrawCallsLastFrame = 0;
                InstancesLastFrame = 0;
            }
            GeometryUtility.CalculateFrustumPlanes(cam, Planes);
            var pos = cam.transform.position;
            for (int i = 0; i < Drawers.Count; i++)
            {
                var d = Drawers[i];
                if (d == null) continue;
                if (!GeometryUtility.TestPlanesAABB(Planes, d.WorldBounds)) continue;
                d.Draw(cam, Planes, pos);
            }
        }
    }

    /// <summary>A batch of instances of one model inside one spatial chunk.</summary>
    public class InstanceGroup
    {
        public MeshLibrary.Entry entry;
        public Material[] materials;     // per sub mesh (overrides applied)
        public bool small;               // small items are culled earlier
        public readonly List<Matrix4x4> matrices = new List<Matrix4x4>();
        public Matrix4x4[][] batches;    // <= 1023 per batch

        public void Bake()
        {
            int n = matrices.Count;
            int b = (n + 1022) / 1023;
            batches = new Matrix4x4[b][];
            for (int i = 0; i < b; i++)
            {
                int c = Mathf.Min(1023, n - i * 1023);
                batches[i] = new Matrix4x4[c];
                matrices.CopyTo(i * 1023, batches[i], 0, c);
            }
        }
    }

    /// <summary>Spatial chunk with its own bounds for culling and LOD selection.</summary>
    public class InstanceChunk
    {
        public Bounds bounds;
        public readonly List<InstanceGroup> groups = new List<InstanceGroup>();
        readonly Dictionary<long, InstanceGroup> _lookup = new Dictionary<long, InstanceGroup>();
        bool _hasBounds;

        public InstanceGroup GetGroup(MeshLibrary.Entry e, Material[] mats, bool small)
        {
            long key = ((long)e.GetHashCode() << 32) ^ (mats != null && mats.Length > 0 && mats[0] ? mats[0].GetHashCode() : 0);
            if (!_lookup.TryGetValue(key, out var g))
            {
                g = new InstanceGroup { entry = e, materials = mats ?? e.materials, small = small };
                _lookup[key] = g;
                groups.Add(g);
            }
            return g;
        }

        public void Add(InstanceGroup g, Matrix4x4 m)
        {
            g.matrices.Add(m);
            var c = m.MultiplyPoint3x4(g.entry.bounds.center);
            var e = g.entry.bounds.extents * Mathf.Max(m.lossyScale.x, Mathf.Max(m.lossyScale.y, m.lossyScale.z));
            var b = new Bounds(c, e * 2f);
            if (!_hasBounds) { bounds = b; _hasBounds = true; }
            else bounds.Encapsulate(b);
        }

        public void Bake()
        {
            foreach (var g in groups) g.Bake();
        }

        public void Draw(Camera cam, Plane[] frustum, Vector3 camPos, int layer, uint renderingLayers)
        {
            if (!GeometryUtility.TestPlanesAABB(frustum, bounds)) return;
            float dist = Mathf.Sqrt(bounds.SqrDistance(camPos)) / Mathf.Max(0.1f, InstancedWorldRenderer.LodBias);
            bool shadows = dist < InstancedWorldRenderer.ShadowDistance;
            foreach (var g in groups)
            {
                var e = g.entry;
                Mesh mesh;
                Material[] mats = g.materials;
                bool proxy = false;
                if (dist < InstancedWorldRenderer.Lod0Distance) mesh = e.lod0;
                else if (dist < InstancedWorldRenderer.Lod1Distance) mesh = e.lod1 ? e.lod1 : e.lod0;
                else if (dist < (g.small ? InstancedWorldRenderer.SmallProxyDistance : InstancedWorldRenderer.LargeProxyDistance))
                {
                    mesh = e.proxy ? e.proxy : (e.lod1 ? e.lod1 : e.lod0);
                    proxy = e.proxy != null;
                }
                else continue;
                if (mesh == null) continue;

                int subCount = proxy ? 1 : Mathf.Min(mesh.subMeshCount, mats.Length);
                for (int s = 0; s < subCount; s++)
                {
                    var mat = proxy ? (e.proxyMaterial ? e.proxyMaterial : mats[0]) : mats[s];
                    if (mat == null) continue;
                    var rp = new RenderParams(mat)
                    {
                        camera = cam,
                        worldBounds = bounds,
                        layer = layer,
                        renderingLayerMask = renderingLayers,
                        shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off,
                        receiveShadows = true,
                        lightProbeUsage = LightProbeUsage.Off,
                        reflectionProbeUsage = ReflectionProbeUsage.BlendProbes,
                    };
                    foreach (var batch in g.batches)
                    {
                        Graphics.RenderMeshInstanced(rp, mesh, s, batch, batch.Length);
                        InstancedWorldRenderer.DrawCallsLastFrame++;
                        InstancedWorldRenderer.InstancesLastFrame += batch.Length;
                    }
                }
            }
        }
    }
}
