using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using WarehouseHunt.Lighting;
using WarehouseHunt.Rendering;

namespace WarehouseHunt.EditorTools
{
    /// <summary>Shared state + placement helpers for the generators.</summary>
    public class GenContext
    {
        public readonly WarehouseSettings s;
        public readonly MeshLibrary lib;
        public readonly System.Random rnd;
        public int placed;
        public readonly List<string> missing = new List<string>();

        public GenContext(WarehouseSettings settings, MeshLibrary library)
        {
            s = settings;
            lib = library;
            rnd = new System.Random(settings.seed);
        }

        public float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        public int RI(int a, int bExclusive) => rnd.Next(a, bExclusive);
        public bool Chance(float p) => rnd.NextDouble() < p;
        public T Pick<T>(IList<T> list) => list[rnd.Next(list.Count)];

        public static Transform Group(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        public GameObject Prefab(string model)
        {
            var e = lib.Get(model);
            if (e == null || e.prefab == null)
            {
                if (!missing.Contains(model)) missing.Add(model);
                return null;
            }
            return e.prefab;
        }

        /// <summary>Instantiate a model prefab (linked, still editable). rl = rendering layer override.</summary>
        public GameObject Place(string model, Transform parent, Vector3 pos, Quaternion rot, Vector3? scale = null, uint? rl = null, string name = null)
        {
            var pf = Prefab(model);
            if (pf == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            go.transform.SetPositionAndRotation(pos, rot);
            if (scale.HasValue) go.transform.localScale = scale.Value;
            if (name != null) go.name = name;
            if (rl.HasValue) SetRenderingLayer(go, rl.Value);
            placed++;
            return go;
        }

        public GameObject Place(string model, Transform parent, Vector3 pos, float yaw, Vector3? scale = null, uint? rl = null, string name = null) =>
            Place(model, parent, pos, Quaternion.Euler(0, yaw, 0), scale, rl, name);

        public static void SetRenderingLayer(GameObject go, uint rl)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.renderingLayerMask = rl;
        }

        public static void SetMaterial(GameObject go, string from, Material to)
        {
            if (go == null || to == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool ch = false;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null && mats[i].name == from) { mats[i] = to; ch = true; }
                if (ch) r.sharedMaterials = mats;
            }
        }

        public static BoxCollider Collider(Transform parent, string name, Vector3 center, Vector3 size, int layer = WHLayers.Structure)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var c = go.AddComponent<BoxCollider>();
            c.size = size;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.OccludeeStatic);
            return c;
        }

        public static Light AddLight(Transform parent, string name, LightType type, Vector3 pos, Quaternion rot, Color color, float intensity,
            float range, float spotAngle, uint renderingLayers, bool shadows = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rot);
            var l = go.AddComponent<Light>();
            l.type = type;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            if (type == LightType.Spot)
            {
                l.spotAngle = spotAngle;
                l.innerSpotAngle = spotAngle * 0.45f;
            }
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            l.lightmapBakeType = LightmapBakeType.Realtime;
            l.renderMode = LightRenderMode.Auto;
            l.shadowBias = 0.05f;
            l.shadowNormalBias = 0.4f;
            LightUtil.SetRenderingLayers(l, renderingLayers);
            return l;
        }

        public IndustrialLamp Lamp(Transform parent, string model, Vector3 mountPos, Quaternion rot, Color color, float intensity, float range,
            float spotAngle, LightType type, Vector3 lightOffset, bool withLight, LampState state, uint renderingLayers, string onMat = "M_Lamp_On")
        {
            var go = Place(model, parent, mountPos, rot);
            if (go == null) return null;
            var lamp = go.AddComponent<IndustrialLamp>();
            lamp.emissiveRenderer = go.GetComponentInChildren<MeshRenderer>();
            lamp.onMaterial = MaterialFactory.Get(onMat);
            lamp.offMaterial = MaterialFactory.Get("M_Lamp_Off");
            lamp.state = state;
            if (withLight)
            {
                var l = AddLight(go.transform, "Light", type, mountPos + rot * lightOffset,
                    type == LightType.Spot ? Quaternion.LookRotation(Vector3.down, Vector3.forward) : Quaternion.identity,
                    color, intensity, range, spotAngle, renderingLayers);
                l.enabled = false;
                lamp.lightSource = l;
                lamp.baseIntensity = intensity;
            }
            if (state == LampState.Broken && lamp.emissiveRenderer)
                SetMaterial(go, onMat, lamp.offMaterial);
            return lamp;
        }
    }
}
