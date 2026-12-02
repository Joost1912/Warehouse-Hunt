// Fake volumetric light beam for URP. Additive, soft edges, fades along its length, near the camera and in fog.
Shader "WarehouseHunt/LightShaft"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1, 0.85, 0.65, 1)
        _Intensity ("Intensity", Range(0, 2)) = 0.12
        _EdgeSoftness ("Edge Softness", Range(0.1, 4)) = 1.6
        _LengthFalloff ("Length Falloff", Range(0.1, 4)) = 1.3
        _NearFade ("Near Fade Distance", Float) = 6
        _DustScale ("Dust Scale", Float) = 0.6
        _DustSpeed ("Dust Speed", Float) = 0.05
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "LightShaft"
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Intensity;
                half _EdgeSoftness;
                half _LengthFalloff;
                float _NearFade;
                float _DustScale;
                float _DustSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float fogFactor : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert (Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            float hash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float noise3(float3 x)
            {
                float3 i = floor(x);
                float3 f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(hash(i + float3(0,0,0)), hash(i + float3(1,0,0)), f.x),
                                 lerp(hash(i + float3(0,1,0)), hash(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(hash(i + float3(0,0,1)), hash(i + float3(1,0,1)), f.x),
                                 lerp(hash(i + float3(0,1,1)), hash(i + float3(1,1,1)), f.x), f.y), f.z);
            }

            half4 frag (Varyings i) : SV_Target
            {
                float3 V = normalize(GetWorldSpaceViewDir(i.positionWS));
                float3 N = normalize(i.normalWS);
                float facing = saturate(abs(dot(N, V)));
                float edge = pow(facing, _EdgeSoftness);
                float across = 1.0 - pow(abs(i.uv.x * 2.0 - 1.0), 3.0);
                float along = pow(saturate(1.0 - i.uv.y), _LengthFalloff) * smoothstep(0.0, 0.06, i.uv.y);
                float camDist = distance(_WorldSpaceCameraPos, i.positionWS);
                float nearFade = saturate((camDist - 1.0) / max(0.01, _NearFade));
                float dust = 0.75 + 0.5 * noise3(i.positionWS * _DustScale + float3(0, _Time.y * _DustSpeed * 10.0, _Time.y * _DustSpeed * 4.0));
                float a = edge * across * along * nearFade * dust * _Intensity;
                half3 col = _Color.rgb * a;
                col = MixFogColor(col, half3(0, 0, 0), i.fogFactor);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
