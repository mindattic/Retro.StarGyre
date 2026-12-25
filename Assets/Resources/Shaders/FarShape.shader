// What is still too far off to make out (RSG-T216): scenery drawn as dark shapes standing in the haze, long before the
// distance veil lets its colours through. A shape gathers out of the farthest fog, darkens as it nears, and gives way to the
// real thing as the veil clears off it. Drawn over the sky and the landmarks, and behind everything that is really there.
Shader "StarGyre/FarShape"
{
    Properties
    {
        _Strength ("Darkest a shape gets", Range(0, 1)) = 0.8
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-40" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "FarShape"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Strength;
            CBUFFER_END
            float4 _FarTint;        // the haze, darkened
            float4 _FarNear;        // shapes begin, darkest, begin to go, gone (distance from the camera)
            float4 _FarDrift;       // distance flown, clock, how patchy the fog is
            UNITY_INSTANCING_BUFFER_START(Each)
                UNITY_DEFINE_INSTANCED_PROP(float, _Shown)
            UNITY_INSTANCING_BUFFER_END(Each)

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float4 at : TEXCOORD0; float shown : TEXCOORD1; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
                o.at = float4(ws, -TransformWorldToView(ws).z);
                o.shown = UNITY_ACCESS_INSTANCED_PROP(Each, _Shown);
                return o;
            }

            float Hash(float3 p) { p = frac(p * 0.3183 + 0.1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float Noise(float3 x)
            {
                float3 p = floor(x), f = frac(x);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(lerp(Hash(p), Hash(p + float3(1, 0, 0)), f.x), lerp(Hash(p + float3(0, 1, 0)), Hash(p + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(Hash(p + float3(0, 0, 1)), Hash(p + float3(1, 0, 1)), f.x), lerp(Hash(p + float3(0, 1, 1)), Hash(p + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float eye = i.at.w;
                float scene = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.positionCS)), _ZBufferParams);
                clip(scene - eye + 2);
                float a = smoothstep(_FarNear.x, _FarNear.y, eye) * (1 - smoothstep(_FarNear.z, _FarNear.w, eye));
                // Banks of fog standing between here and there; they come on with the scenery and turn over slowly.
                float3 q = float3(i.at.xy, i.at.z + _FarDrift.x) * 0.022 + float3(0, _FarDrift.y * 0.05, 0);
                float bank = Noise(q) * 0.65 + Noise(q * 2.3 + 7) * 0.35;
                a *= lerp(1, smoothstep(0.15, 0.7, bank), _FarDrift.z);
                return half4(_FarTint.rgb, a * _Strength * i.shown);
            }
            ENDHLSL
        }
    }
}
