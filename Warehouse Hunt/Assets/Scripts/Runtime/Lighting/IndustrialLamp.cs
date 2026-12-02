using System.Collections.Generic;
using UnityEngine;

namespace WarehouseHunt.Lighting
{
    public enum LampState { On, Flicker, Broken, Dim }

    /// <summary>
    /// A lamp fixture with an optional real-time light. The <see cref="LightBudgetManager"/> decides
    /// which lights are actually enabled (nearest N to the camera); this component handles flicker,
    /// broken lamps and swaps the emissive material accordingly.
    /// </summary>
    [ExecuteAlways]
    public class IndustrialLamp : MonoBehaviour
    {
        public Light lightSource;
        public Renderer emissiveRenderer;
        public Material onMaterial;
        public Material offMaterial;
        public LampState state = LampState.On;
        [Tooltip("Basis-Intensität (wird vom Budget-Manager ein-/ausgeblendet)")] public float baseIntensity = 300f;
        [Tooltip("Lampen mit höherer Priorität bekommen eher ein Echtzeit-Licht")] public float priority = 1f;
        public bool castShadowsWhenClose = true;

        public static readonly List<IndustrialLamp> All = new List<IndustrialLamp>();

        [System.NonSerialized] public float budgetWeight;   // 0..1 set by manager (fade)
        float _flickerTimer;
        float _flickerValue = 1f;
        bool _emissiveOn = true;
        int _emissiveSlot = -1;

        void OnEnable()
        {
            All.Add(this);
            if (lightSource != null && baseIntensity <= 0) baseIntensity = lightSource.intensity;
            ApplyEmissive(state != LampState.Broken);
        }

        void OnDisable() => All.Remove(this);

        public float CurrentFactor => state == LampState.Broken ? 0f : state == LampState.Dim ? 0.35f : _flickerValue;

        void Update()
        {
            if (state == LampState.Flicker)
            {
                _flickerTimer -= Time.deltaTime;
                if (_flickerTimer <= 0)
                {
                    bool off = Random.value < 0.45f;
                    _flickerValue = off ? Random.Range(0f, 0.15f) : Random.Range(0.7f, 1.1f);
                    _flickerTimer = off ? Random.Range(0.03f, 0.18f) : Random.Range(0.05f, 2.5f);
                    ApplyEmissive(!off);
                }
            }
            if (lightSource != null && lightSource.enabled)
                lightSource.intensity = baseIntensity * CurrentFactor * budgetWeight;
        }

        void ApplyEmissive(bool on)
        {
            if (emissiveRenderer == null || onMaterial == null || offMaterial == null) return;
            if (on == _emissiveOn && _emissiveSlot >= 0) return;
            var mats = emissiveRenderer.sharedMaterials;
            if (_emissiveSlot < 0)
            {
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] == onMaterial || mats[i] == offMaterial) { _emissiveSlot = i; break; }
                if (_emissiveSlot < 0) return;
            }
            mats[_emissiveSlot] = on ? onMaterial : offMaterial;
            emissiveRenderer.sharedMaterials = mats;
            _emissiveOn = on;
        }
    }
}
