using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WarehouseHunt.EditorTools
{
    /// <summary>One-click project configuration: layers, rendering layers, URP quality for a huge level, GPU Resident Drawer.</summary>
    public static class ProjectConfigurator
    {
        [MenuItem("Warehouse Hunt/Pipeline/0 - Configure Project (Layers, URP, GPU Resident Drawer)", priority = 20)]
        public static void Configure()
        {
            ConfigureLayers();
            ConfigureUrp();
            ConfigureGraphics();
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.gpuSkinning = true;
            AssetDatabase.SaveAssets();
            Debug.Log("[Warehouse Hunt] Project configured (layers, URP, GPU Resident Drawer, rendering layers).");
        }

        static void ConfigureLayers()
        {
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tm.FindProperty("layers");
            void Set(int i, string n) { var p = layers.GetArrayElementAtIndex(i); if (string.IsNullOrEmpty(p.stringValue) || p.stringValue != n) p.stringValue = n; }
            Set(WHLayers.Structure, "Structure");
            Set(WHLayers.Props, "Props");
            Set(WHLayers.SmallProps, "SmallProps");
            Set(WHLayers.Player, "Player");
            Set(WHLayers.Interactable, "Interactable");
            Set(WHLayers.Exterior, "Exterior");
            var rl = tm.FindProperty("m_RenderingLayers");
            if (rl != null && rl.arraySize > 1)
            {
                rl.GetArrayElementAtIndex(0).stringValue = "Default";
                rl.GetArrayElementAtIndex(1).stringValue = "Interior";
            }
            tm.ApplyModifiedPropertiesWithoutUndo();
        }

        static void ConfigureUrp()
        {
            foreach (var path in new[] { "Assets/Settings/PC_RPAsset.asset" })
            {
                var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                if (asset == null) continue;
                var so = new SerializedObject(asset);
                void F(string n, float v) { var p = so.FindProperty(n); if (p != null) p.floatValue = v; }
                void I(string n, int v) { var p = so.FindProperty(n); if (p != null) p.intValue = v; }
                void B(string n, bool v) { var p = so.FindProperty(n); if (p != null) p.boolValue = v; }
                F("m_ShadowDistance", 90f);
                I("m_ShadowCascadeCount", 3);
                I("m_MainLightShadowmapResolution", 2048);
                I("m_AdditionalLightsPerObjectLimit", 8);
                B("m_AdditionalLightShadowsSupported", true);
                I("m_AdditionalLightsShadowmapResolution", 2048);
                B("m_SupportsLightLayers", true);
                B("m_SupportsHDR", true);
                B("m_SoftShadowsSupported", true);
                B("m_UseSRPBatcher", true);
                I("m_GPUResidentDrawerMode", 1);
                B("m_GPUResidentDrawerEnableOcclusionCullingInCameras", true);
                B("m_ReflectionProbeBlending", true);
                B("m_ReflectionProbeBoxProjection", true);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
            }
        }

        static void ConfigureGraphics()
        {
            // GPU Resident Drawer needs BatchRendererGroup shader variants (Keep All)
            var gs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (gs.Length > 0)
            {
                var so = new SerializedObject(gs[0]);
                var p = so.FindProperty("m_BrgStripping");
                if (p != null) p.intValue = 2;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (ps.Length > 0)
            {
                var so = new SerializedObject(ps[0]);
                // static batching off: GPU Resident Drawer instances static meshes instead
                var sb = so.FindProperty("m_BuildTargetBatching");
                if (sb != null)
                    for (int i = 0; i < sb.arraySize; i++)
                    {
                        var e = sb.GetArrayElementAtIndex(i);
                        var st = e.FindPropertyRelative("m_StaticBatching");
                        if (st != null) st.boolValue = false;
                    }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
