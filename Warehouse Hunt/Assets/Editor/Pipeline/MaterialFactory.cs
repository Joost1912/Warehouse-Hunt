using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace WarehouseHunt.EditorTools
{
    /// <summary>
    /// Creates / updates the URP material library in Assets/Art/Materials from the procedural textures.
    /// Names match the material slots exported from Blender (wh_lib.MATERIALS), so FBX imports remap automatically.
    /// </summary>
    public static class MaterialFactory
    {
        enum Mode { Opaque, Cutout, Transparent }

        class Def
        {
            public string name, tex;
            public Color tint;
            public float metallic, smoothness, emission, normalScale = 1f, alpha = 1f, cutoff = 0.5f;
            public Mode mode = Mode.Opaque;
            public bool twoSided;
        }

        static Def D(string n, string tex, float r, float g, float b, float metal, float rough, float emis = 0) =>
            new Def { name = n, tex = tex, tint = new Color(r, g, b), metallic = metal, smoothness = 1f - rough, emission = emis };

        static List<Def> Defs()
        {
            var l = new List<Def>
            {
                D("M_Concrete_Floor", "T_ConcreteFloor", 1, 1, 1, 0, 0.82f),
                D("M_Concrete", "T_Concrete", 1, 1, 1, 0, 0.85f),
                D("M_Steel", "T_Steel", 1, 1, 1, 0.75f, 0.55f),
                D("M_Steel_Dark", "T_Steel", 0.45f, 0.45f, 0.48f, 0.6f, 0.6f),
                D("M_Rust", "T_Rust", 1, 1, 1, 0.3f, 0.85f),
                D("M_Paint_Blue", "T_PaintedMetal", 0.12f, 0.27f, 0.6f, 0.2f, 0.55f),
                D("M_Paint_Orange", "T_PaintedMetal", 0.9f, 0.38f, 0.07f, 0.2f, 0.55f),
                D("M_Paint_Green", "T_PaintedMetal", 0.15f, 0.4f, 0.24f, 0.2f, 0.55f),
                D("M_Paint_Green_Light", "T_PaintedMetal", 0.2f, 0.62f, 0.26f, 0.1f, 0.5f),
                D("M_Paint_Gray", "T_PaintedMetal", 0.46f, 0.48f, 0.5f, 0.2f, 0.55f),
                D("M_Paint_Yellow", "T_PaintedMetal", 0.95f, 0.72f, 0.08f, 0.15f, 0.5f),
                D("M_Paint_Red", "T_PaintedMetal", 0.62f, 0.08f, 0.06f, 0.15f, 0.5f),
                D("M_Paint_White", "T_PaintedMetal", 0.86f, 0.86f, 0.83f, 0.1f, 0.5f),
                D("M_Paint_Black", "T_PaintedMetal", 0.06f, 0.06f, 0.06f, 0.2f, 0.5f),
                D("M_Paint_Brown", "T_PaintedMetal", 0.34f, 0.21f, 0.12f, 0.2f, 0.55f),
                D("M_Hazard", "T_Hazard", 1, 1, 1, 0.1f, 0.6f),
                D("M_Shutter", "T_Shutter", 0.58f, 0.6f, 0.63f, 0.35f, 0.55f),
                D("M_Cladding", "T_Cladding", 0.6f, 0.62f, 0.64f, 0.25f, 0.68f),
                D("M_Cladding_Blue", "T_Cladding", 0.27f, 0.37f, 0.52f, 0.25f, 0.68f),
                D("M_Cladding_Red", "T_Cladding", 0.48f, 0.17f, 0.12f, 0.25f, 0.68f),
                D("M_Liner", "T_Liner", 0.8f, 0.81f, 0.82f, 0.2f, 0.6f),
                D("M_Ceiling", "T_Liner", 0.4f, 0.41f, 0.43f, 0.3f, 0.6f),
                D("M_Wood_Pallet", "T_WoodPlanks", 1, 1, 1, 0, 0.85f),
                D("M_Wood_Dark", "T_WoodDark", 1, 1, 1, 0, 0.7f),
                D("M_Wood_Crate", "T_WoodPlanks", 0.78f, 0.66f, 0.5f, 0, 0.85f),
                D("M_Cardboard_A", "T_Cardboard_A", 1, 1, 1, 0, 0.9f),
                D("M_Cardboard_B", "T_Cardboard_B", 1, 1, 1, 0, 0.9f),
                D("M_Cardboard_Elec", "T_Cardboard_Elec", 1, 1, 1, 0, 0.85f),
                D("M_ArchiveBox", "T_ArchiveBox", 1, 1, 1, 0, 0.85f),
                D("M_Plastic_Blue", "T_Plastic", 0.1f, 0.3f, 0.7f, 0, 0.45f),
                D("M_Plastic_Gray", "T_Plastic", 0.4f, 0.42f, 0.45f, 0, 0.45f),
                D("M_Plastic_Black", "T_Plastic", 0.07f, 0.07f, 0.08f, 0, 0.45f),
                D("M_Plastic_White", "T_Plastic", 0.85f, 0.85f, 0.8f, 0, 0.4f),
                D("M_Plastic_Red", "T_Plastic", 0.65f, 0.08f, 0.06f, 0, 0.45f),
                D("M_Wrap", "T_Wrap", 1, 1, 1, 0, 0.25f),
                D("M_Fabric_Cover", "T_Fabric", 0.8f, 0.78f, 0.72f, 0, 0.95f),
                D("M_Rubber", "T_Rubber", 1, 1, 1, 0, 0.85f),
                D("M_Glass_Facade", null, 0.1f, 0.13f, 0.17f, 0.7f, 0.06f),
                D("M_Glass_Lit", "T_GlassDirty", 0.75f, 0.8f, 0.85f, 0, 0.4f, 1.6f),
                D("M_Glass_Facade_Lit", null, 1.0f, 0.82f, 0.55f, 0, 0.3f, 1.4f),
                D("M_Skylight_Inner", null, 0.78f, 0.85f, 0.95f, 0, 0.5f, 2.2f),
                D("M_Lamp_On", null, 0.85f, 0.93f, 1.0f, 0, 0.3f, 9f),
                D("M_Lamp_Off", null, 0.22f, 0.22f, 0.22f, 0, 0.3f),
                D("M_Lamp_Warm", null, 1.0f, 0.72f, 0.4f, 0, 0.3f, 7f),
                D("M_Lamp_Red", null, 1.0f, 0.1f, 0.05f, 0, 0.3f, 4f),
                D("M_Sign_Exit", null, 0.1f, 0.9f, 0.35f, 0, 0.4f, 3f),
                D("M_Screen", null, 0.55f, 0.8f, 1.0f, 0, 0.2f, 1.8f),
                D("M_Asphalt", "T_Asphalt", 1, 1, 1, 0, 0.9f),
                D("M_Ground", "T_Ground", 1, 1, 1, 0, 0.95f),
                D("M_Foliage", "T_Ground", 0.45f, 0.62f, 0.3f, 0, 0.8f),
                D("M_Sign_Board", "T_PaintedMetal", 0.08f, 0.2f, 0.38f, 0.2f, 0.5f),
                D("M_Sign_Text", null, 0.95f, 0.95f, 0.92f, 0, 0.5f, 0.7f),
                D("M_Sign_Text_Glow", null, 1.0f, 0.95f, 0.85f, 0, 0.5f, 1.6f),
                D("M_Linoleum", "T_Linoleum", 1, 1, 1, 0, 0.5f),
                D("M_Leather", null, 0.07f, 0.07f, 0.08f, 0, 0.55f),
                D("M_Chrome", null, 0.8f, 0.8f, 0.82f, 1, 0.2f),
                D("M_Aluminum", "T_Steel", 0.86f, 0.87f, 0.89f, 0.9f, 0.35f),
                D("M_Paper", null, 0.85f, 0.83f, 0.76f, 0, 0.9f),
                D("M_Container_Red", "T_PaintedMetal", 0.52f, 0.13f, 0.08f, 0.3f, 0.6f),
                D("M_Container_Blue", "T_PaintedMetal", 0.09f, 0.21f, 0.44f, 0.3f, 0.6f),
                D("M_Container_Green", "T_PaintedMetal", 0.13f, 0.32f, 0.19f, 0.3f, 0.6f),
                D("M_Container_Gray", "T_PaintedMetal", 0.52f, 0.52f, 0.5f, 0.3f, 0.6f),
                D("M_Container_Orange", "T_PaintedMetal", 0.78f, 0.34f, 0.07f, 0.3f, 0.6f),
                D("M_Vehicle_Yellow", "T_PaintedMetal", 0.93f, 0.64f, 0.06f, 0.3f, 0.45f),
                D("M_Vehicle_White", "T_PaintedMetal", 0.84f, 0.85f, 0.84f, 0.3f, 0.4f),
                D("M_Vehicle_Blue", "T_PaintedMetal", 0.1f, 0.19f, 0.37f, 0.3f, 0.4f),
                D("M_Vehicle_Red", "T_PaintedMetal", 0.52f, 0.07f, 0.06f, 0.3f, 0.4f),
            };
            l.Add(new Def { name = "M_Glass", tint = new Color(0.55f, 0.65f, 0.7f), smoothness = 0.95f, mode = Mode.Transparent, alpha = 0.22f, twoSided = true });
            l.Add(new Def { name = "M_Polycarbonate", tint = new Color(0.75f, 0.8f, 0.75f), smoothness = 0.6f, mode = Mode.Transparent, alpha = 0.55f, twoSided = true });
            l.Add(new Def { name = "M_Line_White", tex = "T_PaintLine", tint = new Color(0.9f, 0.9f, 0.88f), smoothness = 0.3f, mode = Mode.Cutout, cutoff = 0.45f });
            l.Add(new Def { name = "M_Line_Yellow", tex = "T_PaintLine", tint = new Color(0.95f, 0.72f, 0.1f), smoothness = 0.3f, mode = Mode.Cutout, cutoff = 0.45f });
            l.Add(new Def { name = "M_Stain", tex = "T_Stain", tint = Color.white, smoothness = 0.35f, mode = Mode.Transparent });
            l.Add(new Def { name = "M_WireMesh", tex = "T_WireMesh", tint = new Color(0.6f, 0.6f, 0.62f), metallic = 0.8f, smoothness = 0.5f, mode = Mode.Cutout, twoSided = true, cutoff = 0.4f });
            l.Add(new Def { name = "M_ChainLink", tex = "T_ChainLink", tint = new Color(0.65f, 0.67f, 0.68f), metallic = 0.8f, smoothness = 0.5f, mode = Mode.Cutout, twoSided = true, cutoff = 0.4f });
            foreach (var d in l)
                if (d.name == "M_Aluminum" || d.name == "M_Fabric_Cover" || d.name == "M_Foliage") d.twoSided = true;
            return l;
        }

        [MenuItem("Warehouse Hunt/Pipeline/2 - Build Material Library", priority = 22)]
        public static void BuildAll()
        {
            Directory.CreateDirectory(WHPaths.Materials);
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            int count = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var d in Defs())
                {
                    string path = WHPaths.MaterialPath(d.name);
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                    bool create = mat == null;
                    if (create) mat = new Material(lit) { name = d.name };
                    else mat.shader = lit;
                    Setup(mat, d);
                    if (create) AssetDatabase.CreateAsset(mat, path);
                    else EditorUtility.SetDirty(mat);
                    count++;
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            BuildSpecial();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Warehouse Hunt] Material library: {count} materials");
        }

        static Texture2D Tex(string name) => name == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>($"{WHPaths.Textures}/{name}.png");

        static void Setup(Material m, Def d)
        {
            var albedo = Tex(d.tex == null ? null : d.tex + "_A");
            var normal = Tex(d.tex == null ? null : d.tex + "_N");
            m.SetTexture("_BaseMap", albedo);
            m.SetTexture("_MainTex", albedo);
            var c = d.tint; c.a = d.alpha;
            m.SetColor("_BaseColor", c);
            m.SetColor("_Color", c);
            m.SetFloat("_Metallic", d.metallic);
            m.SetFloat("_WorkflowMode", 1);
            m.DisableKeyword("_SPECULAR_SETUP");

            bool alphaSmooth = albedo != null && d.mode == Mode.Opaque;
            m.SetFloat("_SmoothnessTextureChannel", alphaSmooth ? 1 : 0);
            m.SetFloat("_Smoothness", alphaSmooth ? Mathf.Clamp01(0.15f + d.smoothness) : d.smoothness);
            SetKeyword(m, "_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A", alphaSmooth);

            m.SetTexture("_BumpMap", normal);
            m.SetFloat("_BumpScale", d.normalScale);
            SetKeyword(m, "_NORMALMAP", normal != null);

            if (d.emission > 0)
            {
                m.SetColor("_EmissionColor", d.tint.linear * d.emission);
                m.SetTexture("_EmissionMap", null);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                m.SetColor("_EmissionColor", Color.black);
                m.DisableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }

            m.SetFloat("_Cull", d.twoSided ? (float)CullMode.Off : (float)CullMode.Back);
            m.doubleSidedGI = d.twoSided;
            m.SetFloat("_ReceiveShadows", 1);
            m.SetFloat("_EnvironmentReflections", 1);
            m.SetFloat("_SpecularHighlights", 1);

            switch (d.mode)
            {
                case Mode.Opaque:
                    m.SetFloat("_Surface", 0);
                    m.SetFloat("_AlphaClip", 0);
                    m.SetFloat("_SrcBlend", (float)BlendMode.One);
                    m.SetFloat("_DstBlend", (float)BlendMode.Zero);
                    m.SetFloat("_ZWrite", 1);
                    m.DisableKeyword("_ALPHATEST_ON");
                    m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    m.SetOverrideTag("RenderType", "Opaque");
                    m.renderQueue = (int)RenderQueue.Geometry;
                    m.SetShaderPassEnabled("DepthOnly", true);
                    m.SetShaderPassEnabled("ShadowCaster", true);
                    break;
                case Mode.Cutout:
                    m.SetFloat("_Surface", 0);
                    m.SetFloat("_AlphaClip", 1);
                    m.SetFloat("_Cutoff", d.cutoff);
                    m.SetFloat("_SrcBlend", (float)BlendMode.One);
                    m.SetFloat("_DstBlend", (float)BlendMode.Zero);
                    m.SetFloat("_ZWrite", 1);
                    m.EnableKeyword("_ALPHATEST_ON");
                    m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    m.SetOverrideTag("RenderType", "TransparentCutout");
                    m.renderQueue = (int)RenderQueue.AlphaTest;
                    break;
                case Mode.Transparent:
                    m.SetFloat("_Surface", 1);
                    m.SetFloat("_Blend", 0);
                    m.SetFloat("_AlphaClip", 0);
                    m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                    m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                    m.SetFloat("_ZWrite", 0);
                    m.SetFloat("_BlendModePreserveSpecular", 0);
                    m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    m.DisableKeyword("_ALPHATEST_ON");
                    m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    m.SetOverrideTag("RenderType", "Transparent");
                    m.renderQueue = (int)RenderQueue.Transparent;
                    m.SetShaderPassEnabled("DepthOnly", false);
                    m.SetShaderPassEnabled("ShadowCaster", false);
                    break;
            }
            m.enableInstancing = true;
        }

        static void SetKeyword(Material m, string kw, bool on)
        {
            if (on) m.EnableKeyword(kw); else m.DisableKeyword(kw);
        }

        static void BuildSpecial()
        {
            // Light shaft (custom additive shader)
            var shaftShader = Shader.Find("WarehouseHunt/LightShaft");
            if (shaftShader != null)
            {
                Ensure("M_LightShaft_Sun", shaftShader, m =>
                {
                    m.SetColor("_Color", new Color(1.0f, 0.82f, 0.6f));
                    m.SetFloat("_Intensity", 0.10f);
                });
                Ensure("M_LightShaft_Cold", shaftShader, m =>
                {
                    m.SetColor("_Color", new Color(0.7f, 0.82f, 1.0f));
                    m.SetFloat("_Intensity", 0.05f);
                    m.SetFloat("_LengthFalloff", 2.2f);
                });
            }
            // Procedural dusk sky
            var sky = Shader.Find("Skybox/Procedural");
            if (sky != null)
            {
                Ensure("M_Skybox_Dusk", sky, m =>
                {
                    m.SetFloat("_SunDisk", 2);
                    m.SetFloat("_SunSize", 0.035f);
                    m.SetFloat("_SunSizeConvergence", 6f);
                    m.SetFloat("_AtmosphereThickness", 1.35f);
                    m.SetColor("_SkyTint", new Color(0.52f, 0.5f, 0.55f));
                    m.SetColor("_GroundColor", new Color(0.22f, 0.21f, 0.2f));
                    m.SetFloat("_Exposure", 1.05f);
                });
            }
            // Dust particles
            var particles = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (particles != null)
            {
                Ensure("M_DustMote", particles, m =>
                {
                    m.SetFloat("_Surface", 1);
                    m.SetFloat("_Blend", 2); // additive
                    m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    m.SetFloat("_DstBlend", (float)BlendMode.One);
                    m.SetFloat("_ZWrite", 0);
                    m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    m.SetOverrideTag("RenderType", "Transparent");
                    m.renderQueue = (int)RenderQueue.Transparent;
                    m.SetColor("_BaseColor", new Color(1f, 0.95f, 0.85f, 0.35f));
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Packages/com.unity.render-pipelines.universal/Textures/Default/Particle.png");
                    if (tex == null) tex = AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd");
                    m.SetTexture("_BaseMap", tex);
                });
            }
        }

        static void Ensure(string name, Shader shader, System.Action<Material> setup)
        {
            string path = WHPaths.MaterialPath(name);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool create = m == null;
            if (create) m = new Material(shader) { name = name };
            m.shader = shader;
            setup(m);
            m.enableInstancing = true;
            if (create) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
        }

        public static Material Get(string name) => AssetDatabase.LoadAssetAtPath<Material>(WHPaths.MaterialPath(name));
    }
}
