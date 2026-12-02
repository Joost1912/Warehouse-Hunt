using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WarehouseHunt.Lighting
{
    /// <summary>
    /// Keeps the number of real-time lights bounded in a huge level: only the N lamps nearest to the
    /// active camera get an enabled Light (with smooth fade-in/out); only the closest few cast shadows.
    /// Every lamp still shows its emissive bulb, so distant halls still look lit.
    /// </summary>
    [ExecuteAlways]
    public class LightBudgetManager : MonoBehaviour
    {
        [Range(4, 160)] public int maxActiveLights = 48;
        public float maxDistance = 110f;
        [Range(0, 8)] public int maxShadowLights = 4;
        public float shadowDistance = 30f;
        public float updateInterval = 0.2f;
        public float fadeSpeed = 3f;
        public Transform overrideTarget;

        readonly List<IndustrialLamp> _sorted = new List<IndustrialLamp>();
        readonly HashSet<IndustrialLamp> _wanted = new HashSet<IndustrialLamp>();
        float _timer;
        Vector3 _camPos;

        public static Camera EditorCamera;   // set by editor tooling for scene view previews

        Vector3 TargetPosition()
        {
            if (overrideTarget) return overrideTarget.position;
            if (Application.isPlaying && Camera.main) return Camera.main.transform.position;
            if (EditorCamera) return EditorCamera.transform.position;
            return Camera.main ? Camera.main.transform.position : transform.position;
        }

        void Update()
        {
            _timer -= Application.isPlaying ? Time.unscaledDeltaTime : 0.05f;
            if (_timer <= 0)
            {
                _timer = updateInterval;
                Select();
            }
            float dt = Application.isPlaying ? Time.unscaledDeltaTime : 1f;
            foreach (var l in IndustrialLamp.All)
            {
                if (l.lightSource == null) continue;
                bool want = _wanted.Contains(l);
                float target = want ? 1f : 0f;
                l.budgetWeight = Mathf.MoveTowards(l.budgetWeight, target, fadeSpeed * dt);
                bool en = l.budgetWeight > 0.001f && l.state != LampState.Broken;
                if (l.lightSource.enabled != en) l.lightSource.enabled = en;
                if (en) l.lightSource.intensity = l.baseIntensity * l.CurrentFactor * l.budgetWeight;
            }
        }

        /// <summary>Immediately select lights around a position and apply them at full weight (editor captures, teleports).</summary>
        public void ForceUpdate(Vector3 position)
        {
            var old = overrideTarget;
            var tmp = new GameObject("tmp_target").transform;
            tmp.position = position;
            overrideTarget = tmp;
            Select();
            foreach (var l in IndustrialLamp.All)
            {
                if (l.lightSource == null) continue;
                l.budgetWeight = _wanted.Contains(l) ? 1f : 0f;
                bool en = l.budgetWeight > 0 && l.state != LampState.Broken;
                l.lightSource.enabled = en;
                if (en) l.lightSource.intensity = l.baseIntensity * l.CurrentFactor;
            }
            overrideTarget = old;
            DestroyImmediate(tmp.gameObject);
        }

        void Select()
        {
            _camPos = TargetPosition();
            _sorted.Clear();
            float maxD2 = maxDistance * maxDistance;
            foreach (var l in IndustrialLamp.All)
            {
                if (l.lightSource == null || l.state == LampState.Broken) continue;
                float d2 = (l.transform.position - _camPos).sqrMagnitude / (l.priority * l.priority);
                if (d2 > maxD2 * Mathf.Max(1f, l.lightSource.range * l.lightSource.range / 900f)) continue;
                _sorted.Add(l);
            }
            _sorted.Sort((a, b) =>
                ((a.transform.position - _camPos).sqrMagnitude / (a.priority * a.priority))
                .CompareTo((b.transform.position - _camPos).sqrMagnitude / (b.priority * b.priority)));
            _wanted.Clear();
            int n = Mathf.Min(maxActiveLights, _sorted.Count);
            int shadows = 0;
            for (int i = 0; i < n; i++)
            {
                var l = _sorted[i];
                _wanted.Add(l);
                bool close = (l.transform.position - _camPos).sqrMagnitude < shadowDistance * shadowDistance;
                bool cast = l.castShadowsWhenClose && close && shadows < maxShadowLights && l.lightSource.type == LightType.Spot;
                if (cast) shadows++;
                var mode = cast ? LightShadows.Soft : LightShadows.None;
                if (l.lightSource.shadows != mode) l.lightSource.shadows = mode;
            }
        }

        public int ActiveCount
        {
            get
            {
                int c = 0;
                foreach (var l in IndustrialLamp.All) if (l.lightSource && l.lightSource.enabled) c++;
                return c;
            }
        }
    }
}
