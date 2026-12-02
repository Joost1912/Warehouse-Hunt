using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using WarehouseHunt.Interaction;
using WarehouseHunt.Lighting;
using WarehouseHunt.Player;
using WarehouseHunt.UI;
using static WarehouseHunt.EditorTools.GenContext;

namespace WarehouseHunt.EditorTools
{
    /// <summary>Sun, sky, fog, post processing, reflection probe, player, UI and runtime systems.</summary>
    public static class AtmosphereBuilder
    {
        public static void BuildEnvironment(GenContext ctx, HallLayout h, Transform root)
        {
            // Sun – lights only the exterior rendering layer (the hall interior is lit by its own lamps)
            var sun = AddLight(root, "Sonne", LightType.Directional, Vector3.zero, WarehouseBuilder.SunRotation,
                new Color(1f, 0.76f, 0.56f), 1.7f, 0, 0, WHLayers.RLExterior, true);
            sun.shadowStrength = 0.92f;
            RenderSettings.sun = sun;

            var sky = MaterialFactory.Get("M_Skybox_Dusk");
            if (sky) RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.3f, 0.32f, 0.38f);
            RenderSettings.ambientEquatorColor = new Color(0.19f, 0.18f, 0.18f);
            RenderSettings.ambientGroundColor = new Color(0.08f, 0.075f, 0.07f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0026f;
            RenderSettings.fogColor = new Color(0.21f, 0.21f, 0.23f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 0.45f;

            // Interior reflection probe (dim, box projected) so metal inside doesn't reflect the bright sky
            var probeGo = new GameObject("Reflection_Halle");
            probeGo.transform.SetParent(root, false);
            var interior = h.Interior;
            probeGo.transform.position = new Vector3(0, h.F + 6f, h.zMain + 20f);
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            probe.resolution = 128;
            probe.boxProjection = true;
            probe.size = interior.size;
            probe.center = interior.center - probeGo.transform.position;
            probe.importance = 10;
            probe.intensity = 0.55f;
            probe.farClipPlane = 600;
            probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
            probe.backgroundColor = new Color(0.03f, 0.03f, 0.035f);
            probe.cullingMask = (1 << WHLayers.Structure) | 1;

            // Post processing
            var volGo = new GameObject("PostProcessing");
            volGo.transform.SetParent(root, false);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10;
            vol.sharedProfile = CreateProfile();
        }

        static VolumeProfile CreateProfile()
        {
            var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(WHPaths.PostProfile);
            if (existing != null) AssetDatabase.DeleteAsset(WHPaths.PostProfile);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, WHPaths.PostProfile);

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.0f);
            bloom.intensity.Override(0.65f);
            bloom.scatter.Override(0.72f);
            bloom.tint.Override(new Color(1f, 0.93f, 0.85f));
            var ca = profile.Add<ColorAdjustments>(true);
            ca.postExposure.Override(0.8f);
            ca.contrast.Override(14f);
            ca.saturation.Override(-14f);
            ca.colorFilter.Override(new Color(0.97f, 0.98f, 1f));
            var wb = profile.Add<WhiteBalance>(true);
            wb.temperature.Override(-6f);
            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.3f);
            vig.smoothness.Override(0.45f);
            var grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin2);
            grain.intensity.Override(0.18f);
            var smh = profile.Add<ShadowsMidtonesHighlights>(true);
            smh.shadows.Override(new Vector4(0.96f, 1f, 1.06f, 0f));
            var ca2 = profile.Add<ChromaticAberration>(true);
            ca2.intensity.Override(0.06f);

            foreach (var c in profile.components)
            {
                c.name = c.GetType().Name;
                AssetDatabase.AddObjectToAsset(c, profile);
            }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        // ----------------------------------------------------------------------------------------
        public static GameObject BuildPlayer(Vector3 pos, Quaternion rot)
        {
            var player = new GameObject("PLAYER") { layer = WHLayers.Player, tag = "Player" };
            player.transform.SetPositionAndRotation(pos, rot);
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0, 0.9f, 0);
            cc.stepOffset = 0.45f;
            cc.slopeLimit = 50f;
            cc.skinWidth = 0.04f;
            cc.minMoveDistance = 0f;

            var camGo = new GameObject("PlayerCamera") { tag = "MainCamera" };
            camGo.transform.SetParent(player.transform, false);
            camGo.transform.localPosition = new Vector3(0, 1.65f, 0);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 2500f;
            cam.fieldOfView = 75f;
            var dists = new float[32];
            dists[WHLayers.SmallProps] = 90f;
            cam.layerCullDistances = dists;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            data.renderShadows = true;
            camGo.AddComponent<AudioListener>();

            var fl = AddLight(camGo.transform, "Taschenlampe", LightType.Spot, camGo.transform.position + camGo.transform.rotation * new Vector3(0.18f, -0.15f, 0.1f),
                camGo.transform.rotation, new Color(1f, 0.95f, 0.85f), 45f, 32f, 52f, WHLayers.RLBoth, true);
            fl.innerSpotAngle = 18f;
            fl.enabled = false;

            var fpc = player.AddComponent<FirstPersonController>();
            fpc.playerCamera = cam;
            fpc.flashlight = fl;
            fpc.interactMask = (1 << WHLayers.Interactable) | (1 << WHLayers.Structure) | (1 << WHLayers.Exterior) | 1;

            // floating dust around the player
            var dustGo = new GameObject("Staubpartikel");
            dustGo.transform.SetParent(camGo.transform, false);
            var ps = dustGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 10f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 12f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.006f, 0.022f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 1200;
            main.prewarm = true;
            var em = ps.emission;
            em.rateOverTime = 110f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(14f, 7f, 14f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.08f;
            noise.frequency = 0.25f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.3f), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) });
            col.color = grad;
            var r = dustGo.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = MaterialFactory.Get("M_DustMote");
            r.renderingLayerMask = WHLayers.RLBoth;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return player;
        }

        public static GameObject BuildSystems(WarehouseSettings s)
        {
            var go = new GameObject("GAME_SYSTEMS");
            go.AddComponent<GameBootstrap>();
            var budget = go.AddComponent<LightBudgetManager>();
            budget.maxActiveLights = s.maxRealtimeLights;
            go.AddComponent<StorageProximityColliders>();
            var ui = new GameObject("UI");
            ui.transform.SetParent(go.transform, false);
            ui.AddComponent<GameHUD>();
            ui.AddComponent<PauseMenu>();
            return go;
        }
    }
}
