using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WarehouseHunt.UI
{
    /// <summary>Runtime access to the global post-processing volume (brightness setting etc.).</summary>
    public static class WorldAtmosphere
    {
        static float _baseExposure = float.NaN;

        public static void SetExposureOffset(float offset)
        {
            var vol = Object.FindAnyObjectByType<Volume>();
            if (vol == null || vol.sharedProfile == null) return;
            if (!vol.profile.TryGet<ColorAdjustments>(out var ca)) return;
            if (float.IsNaN(_baseExposure)) _baseExposure = ca.postExposure.value;
            ca.postExposure.Override(_baseExposure + offset);
        }
    }
}
