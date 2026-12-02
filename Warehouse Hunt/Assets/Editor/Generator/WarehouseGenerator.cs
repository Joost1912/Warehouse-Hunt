using System;
using System.Diagnostics;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using WarehouseHunt.Rendering;
using WarehouseHunt.World;
using Debug = UnityEngine.Debug;

namespace WarehouseHunt.EditorTools
{
    /// <summary>Entry points of the Warehouse Generator (used by the window and the menu).</summary>
    public static class WarehouseGenerator
    {
        static readonly string[] Roots = { "WAREHOUSE", "EXTERIOR", "ENVIRONMENT", "PLAYER", "GAME_SYSTEMS" };

        public static WarehouseSettings LoadOrCreateSettings()
        {
            var s = AssetDatabase.LoadAssetAtPath<WarehouseSettings>(WHPaths.Settings);
            if (s == null)
            {
                System.IO.Directory.CreateDirectory(WHPaths.Data);
                s = ScriptableObject.CreateInstance<WarehouseSettings>();
                AssetDatabase.CreateAsset(s, WHPaths.Settings);
                AssetDatabase.SaveAssets();
            }
            return s;
        }

        public static void Clear()
        {
            var scene = SceneManager.GetActiveScene();
            foreach (var go in scene.GetRootGameObjects())
                if (Roots.Contains(go.name)) UnityEngine.Object.DestroyImmediate(go);
        }

        /// <summary>Generate the whole level into the active scene.</summary>
        public static void Generate(WarehouseSettings s)
        {
            var lib = AssetDatabase.LoadAssetAtPath<MeshLibrary>(WHPaths.MeshLibrary);
            if (lib == null || lib.entries.Count == 0)
            {
                EditorUtility.DisplayDialog("Warehouse Generator", "Keine Mesh Library gefunden. Bitte zuerst 'Warehouse Hunt > Pipeline > Run Full Pipeline' ausführen.", "OK");
                return;
            }
            var sw = Stopwatch.StartNew();
            Clear();
            // remove template objects
            foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects())
                if (go.name == "Main Camera" || go.name == "Directional Light" || go.name == "Global Volume") UnityEngine.Object.DestroyImmediate(go);

            var ctx = new GenContext(s, lib);
            var h = new HallLayout(s);
            try
            {
                EditorUtility.DisplayProgressBar("Warehouse Generator", "Halle …", 0.1f);
                var root = new GameObject("WAREHOUSE");
                var wr = root.AddComponent<WarehouseRoot>();
                wr.settings = s;
                wr.hallInterior = h.Interior;
                WarehouseBuilder.Build(ctx, h, root.transform, wr);

                Vector3 spawn = new Vector3(h.xMin + 4f, h.F + 0.1f, h.zMain);
                Quaternion spawnRot = Quaternion.Euler(0, 90, 0);
                if (s.buildExterior)
                {
                    EditorUtility.DisplayProgressBar("Warehouse Generator", "Außengelände …", 0.6f);
                    var ext = new GameObject("EXTERIOR");
                    var site = ExteriorBuilder.Build(ctx, h, ext.transform);
                    spawn = site.spawn;
                    spawnRot = site.spawnRot;
                }

                EditorUtility.DisplayProgressBar("Warehouse Generator", "Atmosphäre …", 0.85f);
                var env = new GameObject("ENVIRONMENT");
                AtmosphereBuilder.BuildEnvironment(ctx, h, env.transform);

                var spawnT = new GameObject("PlayerSpawn").transform;
                spawnT.SetParent(root.transform, false);
                spawnT.SetPositionAndRotation(spawn, spawnRot);
                wr.playerSpawn = spawnT;
                var entrance = new GameObject("Haupteingang").transform;
                entrance.SetParent(root.transform, false);
                entrance.position = new Vector3(h.xMin, h.F, h.WestDoorCenterZ);
                wr.mainEntrance = entrance;

                AtmosphereBuilder.BuildPlayer(spawn, spawnRot);
                AtmosphereBuilder.BuildSystems(s);
                wr.generatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");

                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
                Debug.Log($"[Warehouse Generator] Fertig in {sw.Elapsed.TotalSeconds:0.0}s · Halle {s.hallLength}×{s.hallWidth}×{s.hallHeight} m · " +
                          $"{ctx.placed} Objekte · {wr.generatedSegments} Regalsegmente · {wr.generatedCartons:N0} Kartons · {IndustrialLampCount()} Leuchten" +
                          (ctx.missing.Count > 0 ? $"\nFehlende Modelle: {string.Join(", ", ctx.missing)}" : ""));
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        static int IndustrialLampCount() => Lighting.IndustrialLamp.All.Count;

        public static void GenerateIntoMainScene(WarehouseSettings s)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Generate(s);
            System.IO.Directory.CreateDirectory(WHPaths.Scenes);
            EditorSceneManager.SaveScene(scene, WHPaths.MainScene);
            var list = EditorBuildSettings.scenes.Where(x => x.path != WHPaths.MainScene).ToList();
            list.Insert(0, new EditorBuildSettingsScene(WHPaths.MainScene, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        // ----------------------------------------------------------------------------------------
        [MenuItem("Warehouse Hunt/Warehouse Generator", priority = 0)]
        static void OpenWindow() => WarehouseGeneratorWindow.Open();

        [MenuItem("Warehouse Hunt/Generate Warehouse (current scene)", priority = 1)]
        public static void MenuGenerate() => Generate(LoadOrCreateSettings());

        [MenuItem("Warehouse Hunt/Generate Warehouse into Warehouse_Main scene", priority = 2)]
        public static void MenuGenerateMain() => GenerateIntoMainScene(LoadOrCreateSettings());

        [MenuItem("Warehouse Hunt/Pipeline/Run Full Pipeline (Blender → Prefabs → Scene)", priority = 10)]
        public static void FullPipeline()
        {
            ProjectConfigurator.Configure();
            if (!BlenderBridge.Run("")) return;
            AfterBlender();
        }

        /// <summary>Everything after the Blender export: materials, model reimport, prefabs, scene.</summary>
        [MenuItem("Warehouse Hunt/Pipeline/Rebuild Unity Side (Materials → Prefabs → Scene)", priority = 11)]
        public static void AfterBlender()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            MaterialFactory.BuildAll();
            // reimport models so the material remap picks up the (new) library materials
            foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { WHPaths.Models }))
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(g), ImportAssetOptions.ForceUpdate);
            PrefabFactory.BuildAll();
            GenerateIntoMainScene(LoadOrCreateSettings());
        }

        [MenuItem("Warehouse Hunt/Bake Occlusion Culling (optional)", priority = 60)]
        static void BakeOcclusion()
        {
            StaticOcclusionCulling.smallestOccluder = 4f;
            StaticOcclusionCulling.smallestHole = 0.5f;
            StaticOcclusionCulling.backfaceThreshold = 100;
            StaticOcclusionCulling.GenerateInBackground();
            Debug.Log("[Warehouse Hunt] Occlusion culling bake started (background). GPU occlusion culling of the GPU Resident Drawer works without baking.");
        }
    }
}
