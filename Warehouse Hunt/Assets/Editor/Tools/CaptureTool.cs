using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using WarehouseHunt.Lighting;
using WarehouseHunt.World;

namespace WarehouseHunt.EditorTools
{
    /// <summary>Renders review screenshots of the generated level from predefined viewpoints (Temp/Captures).</summary>
    public static class CaptureTool
    {
        public static string Capture(string name, Vector3 pos, Vector3 target, int w = 1280, int h = 720, float fov = 70f)
        {
            var budget = Object.FindAnyObjectByType<LightBudgetManager>();
            if (budget) budget.ForceUpdate(pos);

            var go = new GameObject("CaptureCam") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(target - pos));
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 2500f;
            var dists = new float[32];
            dists[WHLayers.SmallProps] = 90f;
            cam.layerCullDistances = dists;
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            cam.targetTexture = rt;
            // synchronous render request (Camera.Render is deferred in URP 17 and unsafe with a temporary camera)
            var req = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
            if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(cam, req))
            {
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, req);
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, req);
            }
            else cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            string dir = Path.GetFullPath("Temp/Captures");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, name + ".png");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            cam.targetTexture = null;
            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(go);
            return path;
        }

        [MenuItem("Warehouse Hunt/Diagnostics/Capture Review Shots", priority = 82)]
        public static string CaptureAll()
        {
            var s = WarehouseGenerator.LoadOrCreateSettings();
            var h = new HallLayout(s);
            var root = Object.FindAnyObjectByType<WarehouseRoot>();
            var sb = new System.Text.StringBuilder();
            float eye = h.F + 1.65f;
            var spawn = root && root.playerSpawn ? root.playerSpawn.position : new Vector3(h.xMin - 40, 0, h.zMain);
            float zd = h.WestDoorCenterZ;
            var a0 = h.areas[0];
            float aisleZ = (h.southRows[2] + h.southRows[3]) * 0.5f;
            sb.AppendLine(Capture("01_spawn", spawn + Vector3.up * 1.65f, new Vector3(h.xMin, h.F + 8, zd)));
            sb.AppendLine(Capture("02_entrance_main_aisle", new Vector3(h.xMin + 3, eye, zd), new Vector3(h.xMax, eye + 1.5f, zd)));
            sb.AppendLine(Capture("03_long_aisle", new Vector3(a0.x0 - 3, eye, aisleZ), new Vector3(h.xMax, eye + 2, aisleZ)));
            if (h.areas.Count > 2)
            {
                var a2 = h.areas[2];
                float z2 = (h.northRows[1] + h.northRows[2]) * 0.5f;
                sb.AppendLine(Capture("04_highbay", new Vector3(a2.x0 + 6, eye, z2), new Vector3(a2.x0 + 30, h.F + 18, z2 + 0.3f)));
            }
            sb.AppendLine(Capture("05_shipping", new Vector3(-30, h.F + 6, h.zMin + 34), new Vector3(30, h.F, h.zMin + 4)));
            sb.AppendLine(Capture("06_aerial", new Vector3(h.xMin - 240, 150, h.zMin - 260), new Vector3(0, 0, 0), 1280, 720, 55f));
            sb.AppendLine(Capture("07_rooms", new Vector3(h.roomsX1 + 7, eye + 1, h.roomsZ0 + 4), new Vector3(h.xMin, h.F + 1.5f, h.roomsZ0 + 18)));
            if (h.areas.Count > 3)
            {
                var a3 = h.areas[3];
                float z3 = (h.southRows[4] + h.southRows[5]) * 0.5f;
                sb.AppendLine(Capture("08_antiques", new Vector3(a3.x0 + 2, eye, z3), new Vector3(a3.x1, eye - 0.5f, z3)));
            }
            sb.AppendLine(Capture("09_cross_aisle_up", new Vector3(a0.x1 + 3, eye, h.zMid0 + 2), new Vector3(a0.x1 + 3, h.F + h.H, h.zMid0 + 60)));
            sb.AppendLine(Capture("10_truck_yard", new Vector3(h.xMin + 60, 3, h.zMin - 45), new Vector3(h.xMin + 110, 6, h.zMin)));
            Debug.Log(sb.ToString());
            return sb.ToString();
        }
    }
}
