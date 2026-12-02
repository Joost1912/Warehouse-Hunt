using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using WarehouseHunt.Rendering;

namespace WarehouseHunt.EditorTools
{
    /// <summary>
    /// Turns every imported FBX in Assets/Art/Models into a ready-to-use prefab (Assets/Prefabs/&lt;Category&gt;/PF_*.prefab)
    /// with colliders, layers, static flags and rendering layers, and fills the MeshLibrary used by GPU instancing.
    /// Prefabs are prefab variants of the FBX: re-exporting from Blender updates them automatically.
    /// </summary>
    public static class PrefabFactory
    {
        enum ColliderKind { None, Box, Mesh }

        static ColliderKind ColliderFor(string category, string name)
        {
            if (name.StartsWith("SM_Floor_") || name.StartsWith("SM_Glyph_") || name.StartsWith("SM_Text_") || name.StartsWith("SM_Sign_") ||
                name.StartsWith("SM_Lamp_") || name.StartsWith("SM_Big_Letter") || name == "SM_AxisTest")
                return ColliderKind.None;
            if (name == "SM_Ramp_Concrete" || name == "SM_Stairs_Concrete" || name == "SM_Office_Wall_Door" || name == "SM_DoorFrame_Steel" ||
                name == "SM_Guard_Booth" || name == "SM_Dumpster_Skip")
                return ColliderKind.Mesh;
            switch (category)
            {
                case "Racks":
                    return name.StartsWith("SM_Shelf") ? ColliderKind.Box : ColliderKind.None;
                case "Structure":
                    return name.StartsWith("SM_Column") || name == "SM_Roof_Vent" ? ColliderKind.Box : ColliderKind.None;
                case "Doors":
                    return name.StartsWith("SM_RollUp_Curtain") || name == "SM_DoorLeaf_Steel" ? ColliderKind.Box : ColliderKind.None;
                case "Lights":
                case "Signs":
                case "Test":
                    return ColliderKind.None;
                case "Office":
                    return name == "SM_Office_Ceiling" || name == "SM_Office_Floor" || name == "SM_Paper_Stack" || name == "SM_Whiteboard" ? ColliderKind.None : ColliderKind.Box;
                default:
                    return ColliderKind.Box;
            }
        }

        static int LayerFor(string category, string name)
        {
            switch (category)
            {
                case "Structure":
                case "Doors":
                case "Signs":
                case "Lights":
                    return WHLayers.Structure;
                case "Boxes":
                    return WHLayers.SmallProps;
                case "Office":
                    return name.StartsWith("SM_Office_") ? WHLayers.Structure : (name == "SM_Paper_Stack" || name == "SM_Monitor_CRT" ? WHLayers.SmallProps : WHLayers.Props);
                case "Exterior":
                    return WHLayers.Exterior;
                default:
                    return WHLayers.Props;
            }
        }

        static uint RenderingLayerFor(string category, string name)
        {
            if (category == "Exterior" || name.StartsWith("SM_Truck") || name.StartsWith("SM_Van") || name.StartsWith("SM_Car") ||
                name.StartsWith("SM_ShipContainer") || name.StartsWith("SM_Text_") || name.StartsWith("SM_Wall_Outer") || name.StartsWith("SM_Roof_Outer") ||
                name == "SM_Wall_Coping" || name == "SM_Wall_Corner" || name == "SM_Dock_Shelter" || name == "SM_Lamp_Flood" || name == "SM_Roof_Vent")
                return WHLayers.RLExterior;
            if (name.StartsWith("SM_RollUp") || name.StartsWith("SM_Door") || name == "SM_Wall_Plinth")
                return WHLayers.RLBoth;
            return WHLayers.RLInterior;
        }

        static bool IsSmall(string category, string name) =>
            category == "Boxes" || name == "SM_Paper_Stack" || name == "SM_Monitor_CRT" || name.StartsWith("SM_Glyph_");

        [MenuItem("Warehouse Hunt/Pipeline/3 - Build Prefabs + Mesh Library", priority = 23)]
        public static void BuildAll()
        {
            var guids = AssetDatabase.FindAssets("t:Model", new[] { WHPaths.Models });
            Directory.CreateDirectory(WHPaths.Prefabs);
            Directory.CreateDirectory(WHPaths.Data);

            var lib = AssetDatabase.LoadAssetAtPath<MeshLibrary>(WHPaths.MeshLibrary);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<MeshLibrary>();
                AssetDatabase.CreateAsset(lib, WHPaths.MeshLibrary);
            }
            // remove old proxy sub assets
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(WHPaths.MeshLibrary))
                if (sub is Mesh) Object.DestroyImmediate(sub, true);
            lib.entries.Clear();

            int prefabs = 0;
            try
            {
                for (int i = 0; i < guids.Length; i++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    string name = Path.GetFileNameWithoutExtension(path);
                    string category = Path.GetFileName(Path.GetDirectoryName(path));
                    EditorUtility.DisplayProgressBar("Warehouse Hunt", "Prefab " + name, i / (float)guids.Length);
                    var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (model == null) continue;

                    var entry = BuildEntry(lib, model, path, name, category);
                    if (entry != null) lib.entries.Add(entry);

                    var prefab = BuildPrefab(model, name, category);
                    if (entry != null) entry.prefab = prefab;
                    prefabs++;
                }
            }
            finally { EditorUtility.ClearProgressBar(); }

            lib.Invalidate();
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Warehouse Hunt] {prefabs} prefabs, {lib.entries.Count} mesh library entries");
        }

        static MeshLibrary.Entry BuildEntry(MeshLibrary lib, GameObject model, string path, string name, string category)
        {
            var meshes = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToList();
            Mesh lod0 = meshes.FirstOrDefault(m => m.name == name + "_LOD0") ?? meshes.FirstOrDefault(m => m.name == name) ?? meshes.FirstOrDefault();
            Mesh lod1 = meshes.FirstOrDefault(m => m.name == name + "_LOD1");
            if (lod0 == null) return null;
            Renderer r = null;
            foreach (var rr in model.GetComponentsInChildren<Renderer>(true))
            {
                var mf = rr.GetComponent<MeshFilter>();
                if (mf && mf.sharedMesh == lod0) { r = rr; break; }
            }
            var mats = r ? r.sharedMaterials : new Material[0];
            var e = new MeshLibrary.Entry
            {
                id = name, lod0 = lod0, lod1 = lod1, materials = mats, bounds = lod0.bounds,
                proxyMaterial = mats.Length > 0 ? mats[0] : null
            };
            var b = lod0.bounds;
            if (b.size.x > 0.05f && b.size.y > 0.05f && b.size.z > 0.05f && lod0.triangles.Length / 3 > 24)
            {
                var proxy = BoxMesh(b);
                proxy.name = name + "_Proxy";
                AssetDatabase.AddObjectToAsset(proxy, lib);
                e.proxy = proxy;
                // pick the material covering the most surface as proxy material
                if (mats.Length > 1)
                {
                    int best = 0; long bestCount = -1;
                    for (int s = 0; s < lod0.subMeshCount && s < mats.Length; s++)
                    {
                        long c = lod0.GetIndexCount(s);
                        if (c > bestCount) { bestCount = c; best = s; }
                    }
                    e.proxyMaterial = mats[best];
                }
            }
            return e;
        }

        static GameObject BuildPrefab(GameObject model, string name, string category)
        {
            string dir = $"{WHPaths.Prefabs}/{category}";
            Directory.CreateDirectory(dir);
            string ppath = $"{dir}/PF_{name.Substring(3)}.prefab";
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            inst.name = "PF_" + name.Substring(3);
            try
            {
                int layer = LayerFor(category, name);
                uint rl = RenderingLayerFor(category, name);
                bool small = IsSmall(category, name);
                foreach (var t in inst.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
                foreach (var r in inst.GetComponentsInChildren<MeshRenderer>(true))
                {
                    r.renderingLayerMask = rl;
                    r.lightProbeUsage = LightProbeUsage.Off;
                    r.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
                    r.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
                    bool flat = name.StartsWith("SM_Floor_") || name.StartsWith("SM_Office_Floor") || name.StartsWith("SM_Glyph") || name.StartsWith("SM_Text_");
                    r.shadowCastingMode = flat ? ShadowCastingMode.Off :
                        (name.StartsWith("SM_Wall_") || name.StartsWith("SM_Roof_") ? ShadowCastingMode.TwoSided : ShadowCastingMode.On);
                    if (small) r.allowOcclusionWhenDynamic = true;
                }
                var flags = StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic;
                if (category == "Structure" && (name.StartsWith("SM_Wall") || name.StartsWith("SM_Floor_Slab")))
                    flags |= StaticEditorFlags.OccluderStatic;
                foreach (var t in inst.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags);

                var kind = ColliderFor(category, name);
                if (kind != ColliderKind.None)
                {
                    var lod0Mf = inst.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(m => !m.name.EndsWith("_LOD1"));
                    if (lod0Mf != null && lod0Mf.sharedMesh != null)
                    {
                        if (kind == ColliderKind.Box)
                        {
                            var bc = lod0Mf.gameObject.GetComponent<BoxCollider>(); if (bc == null) bc = lod0Mf.gameObject.AddComponent<BoxCollider>();
                            var b = lod0Mf.sharedMesh.bounds;
                            bc.center = b.center;
                            bc.size = Vector3.Max(b.size, new Vector3(0.02f, 0.02f, 0.02f));
                        }
                        else
                        {
                            var mc = lod0Mf.gameObject.GetComponent<MeshCollider>(); if (mc == null) mc = lod0Mf.gameObject.AddComponent<MeshCollider>();
                            mc.sharedMesh = lod0Mf.sharedMesh;
                        }
                    }
                }
                return PrefabUtility.SaveAsPrefabAsset(inst, ppath);
            }
            finally { Object.DestroyImmediate(inst); }
        }

        public static Mesh BoxMesh(Bounds b)
        {
            var m = new Mesh();
            var c = b.center; var e = b.extents;
            Vector3[] n = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            var verts = new List<Vector3>(); var norms = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            foreach (var nn in n)
            {
                Vector3 u = Mathf.Abs(nn.y) > 0.5f ? Vector3.right : Vector3.up;
                Vector3 v = Vector3.Cross(nn, u);
                int o = verts.Count;
                for (int k = 0; k < 4; k++)
                {
                    float su = (k == 0 || k == 3) ? -1 : 1, sv = (k < 2) ? -1 : 1;
                    var p = nn + u * su + v * sv;
                    verts.Add(c + Vector3.Scale(p, e));
                    norms.Add(nn);
                    uvs.Add(new Vector2(su * 0.5f + 0.5f, sv * 0.5f + 0.5f));
                }
                tris.AddRange(new[] { o, o + 2, o + 1, o, o + 3, o + 2 });
            }
            m.SetVertices(verts); m.SetNormals(norms); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            // make sure winding is outward
            var t = m.triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                var a = verts[t[i]]; var bb = verts[t[i + 1]]; var cc = verts[t[i + 2]];
                var fn = Vector3.Cross(bb - a, cc - a);
                if (Vector3.Dot(fn, norms[t[i]]) < 0) { (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]); }
            }
            m.triangles = t;
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }
    }
}
