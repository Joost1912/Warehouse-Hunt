using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace WarehouseHunt.Lighting
{
    public static class LightUtil
    {
        /// <summary>Sets the light's rendering layer mask (light layers) in a way that works across URP versions.</summary>
        public static void SetRenderingLayers(Light light, uint mask)
        {
            light.renderingLayerMask = (int)mask;
            var data = light.GetComponent<UniversalAdditionalLightData>();
            if (data == null) data = light.gameObject.AddComponent<UniversalAdditionalLightData>();
            var prop = typeof(UniversalAdditionalLightData).GetProperty("renderingLayers");
            if (prop != null && prop.CanWrite)
            {
                try { prop.SetValue(data, mask); } catch { /* obsolete in newer URP */ }
            }
        }
    }
}
