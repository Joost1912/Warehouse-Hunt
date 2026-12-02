using System.IO;
using UnityEditor;
using UnityEngine;

namespace WarehouseHunt.EditorTools
{
    /// <summary>
    /// Import rules for everything coming out of the Blender pipeline:
    ///  * FBX in Assets/Art/Models: scale 1, no cameras/lights/animation, tangents, LOD thresholds,
    ///    materials remapped by name onto the Unity material library (Assets/Art/Materials/M_*.mat)
    ///  * Textures in Assets/Art/Textures: *_N = normal map, *_A = sRGB albedo with smoothness in alpha
    /// </summary>
    public class AssetImportRules : AssetPostprocessor
    {
        public override uint GetVersion() => 4;

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(WHPaths.Models)) return;
            var mi = (ModelImporter)assetImporter;
            mi.globalScale = 1f;
            mi.useFileScale = true;
            mi.bakeAxisConversion = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importVisibility = false;
            mi.importBlendShapes = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.importAnimation = false;
            mi.isReadable = false;
            mi.meshCompression = ModelImporterMeshCompression.Off;
            mi.meshOptimizationFlags = MeshOptimizationFlags.Everything;
            mi.importNormals = ModelImporterNormals.Import;
            mi.importTangents = ModelImporterTangents.CalculateMikk;
            mi.addCollider = false;
            mi.generateSecondaryUV = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            mi.sortHierarchyByName = true;
        }

        void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith(WHPaths.Models)) return;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string name = mats[i].name;
                    int dot = name.IndexOf('.');
                    if (dot > 0) name = name.Substring(0, dot);
                    string path = WHPaths.MaterialPath(name);
                    var lib = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (lib != null) context.DependsOnSourceAsset(path);
                    if (lib != null) { mats[i] = lib; changed = true; }
                }
                if (changed) r.sharedMaterials = mats;
            }
            var lod = root.GetComponent<LODGroup>();
            if (lod != null)
            {
                var lods = lod.GetLODs();
                if (lods.Length >= 2)
                {
                    lods[0].screenRelativeTransitionHeight = 0.22f;
                    lods[1].screenRelativeTransitionHeight = 0.012f;
                    lods[0].fadeTransitionWidth = lods[1].fadeTransitionWidth = 0.1f;
                    lod.SetLODs(lods);
                    lod.fadeMode = LODFadeMode.None;
                }
            }
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(WHPaths.Textures)) return;
            var ti = (TextureImporter)assetImporter;
            string file = Path.GetFileNameWithoutExtension(assetPath);
            ti.mipmapEnabled = true;
            ti.anisoLevel = 8;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.filterMode = FilterMode.Trilinear;
            ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            if (file.EndsWith("_N"))
            {
                ti.textureType = TextureImporterType.NormalMap;
                ti.sRGBTexture = false;
            }
            else
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                bool cutout = file.StartsWith("T_WireMesh") || file.StartsWith("T_ChainLink") || file.StartsWith("T_PaintLine") || file.StartsWith("T_Stain");
                ti.alphaIsTransparency = cutout;
                if (cutout) ti.mipMapsPreserveCoverage = true;
            }
        }
    }
}
