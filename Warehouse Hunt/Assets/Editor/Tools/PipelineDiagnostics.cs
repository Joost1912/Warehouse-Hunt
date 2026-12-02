using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using WarehouseHunt.Lighting;
using WarehouseHunt.World;

namespace WarehouseHunt.EditorTools
{
    /// <summary>Checks for the Blender → Unity workflow and scene statistics.</summary>
    [InitializeOnLoad]
    public static class PipelineDiagnostics
    {
        static PipelineDiagnostics()
        {
            // let the light budget follow the scene view camera in edit mode
            EditorApplication.update += () =>
            {
                var sv = SceneView.lastActiveSceneView;
                if (sv != null) LightBudgetManager.EditorCamera = sv.camera;
            };
        }

        [MenuItem("Warehouse Hunt/Diagnostics/Verify Blender Axis + Scale", priority = 80)]
        public static string VerifyAxis()
        {
            var meshes = AssetDatabase.LoadAllAssetsAtPath($"{WHPaths.Models}/Test/SM_AxisTest.fbx").OfType<Mesh>().ToList();
            var go = AssetDatabase.LoadAssetAtPath<GameObject>($"{WHPaths.Models}/Test/SM_AxisTest.fbx");
            if (meshes.Count == 0 || go == null) return "SM_AxisTest not found";
            var m = meshes[0];
            var v = m.vertices;
            Vector3 Centroid(System.Func<Vector3, bool> f)
            {
                var pts = v.Where(f).ToArray();
                return pts.Length == 0 ? Vector3.zero : pts.Aggregate(Vector3.zero, (a, b) => a + b) / pts.Length;
            }
            var redX = Centroid(p => Mathf.Abs(p.x) > 0.8f);
            var greenY = Centroid(p => Mathf.Abs(p.z) > 1.8f);
            var blueZ = Centroid(p => p.y > 2.8f);
            var sb = new StringBuilder();
            sb.AppendLine($"root rotation {go.transform.localEulerAngles} scale {go.transform.localScale}");
            sb.AppendLine($"Blender +X (1 m) -> Unity {redX}");
            sb.AppendLine($"Blender +Y (2 m) -> Unity {greenY}");
            sb.AppendLine($"Blender +Z (3 m) -> Unity {blueZ}");
            var pallet = AssetDatabase.LoadAllAssetsAtPath($"{WHPaths.Models}/Pallets/SM_Pallet_Euro.fbx").OfType<Mesh>().FirstOrDefault();
            if (pallet) sb.AppendLine($"Euro pallet bounds size {pallet.bounds.size} (expected 1.2 x 0.144 x 0.8)");
            Debug.Log("[Warehouse Hunt] Axis check\n" + sb);
            return sb.ToString();
        }

        [MenuItem("Warehouse Hunt/Diagnostics/Scene Statistics", priority = 81)]
        public static string SceneStats()
        {
            int renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include).Length;
            int lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include).Length;
            var segs = Object.FindObjectsByType<StorageSegment>();
            int slots = segs.Sum(s => s.Slots.Count);
            int cartons = segs.Sum(s => s.CartonCount);
            int gos = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Length;
            string s = $"GameObjects {gos:N0} · MeshRenderers {renderers:N0} · Lights {lights} · Storage segments {segs.Length} · instanced items {slots:N0} · cartons {cartons:N0}";
            Debug.Log("[Warehouse Hunt] " + s);
            return s;
        }

        public static string DumpStainMaterial()
        {
            var m = MaterialFactory.Get("M_Stain");
            if (m == null) return "missing";
            var tex = m.GetTexture("_BaseMap");
            string s = $"shader {m.shader.name} queue {m.renderQueue} surface {m.GetFloat("_Surface")} preserveSpec {m.GetFloat("_BlendModePreserveSpecular")} " +
                       $"tex {(tex ? tex.name : "NULL")} keywords [{string.Join(",", m.shaderKeywords)}] color {m.GetColor("_BaseColor")}";
            var e = AssetDatabase.LoadAssetAtPath<Rendering.MeshLibrary>(WHPaths.MeshLibrary).Get("SM_Floor_Stain_A");
            if (e != null && e.prefab) s += $"\nprefab mats: {string.Join(",", e.prefab.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).Select(x => x ? x.name : "null"))}";
            return s;
        }

        /// <summary>Puts the scene view camera at a given viewpoint (used for screenshots / reviews).</summary>
        public static void LookFrom(Vector3 pos, Vector3 target)
        {
            var sv = SceneView.lastActiveSceneView;
            if (sv == null) return;
            sv.orthographic = false;
            sv.LookAtDirect(target, Quaternion.LookRotation(target - pos), Vector3.Distance(pos, target));
            sv.Repaint();
        }
    }
}
