// A warning laid on the ring (RSG-T266): lit hazard stripes that run, seen through. It says where, without looking like a thing.
Shader "StarGyre/Marking"
{
    Properties
    {
        [HDR] _BaseColor ("Colour", Color) = (1, 0.18, 0.2, 1)
        _Stripes ("Stripes a metre", Float) = 1.1
        _Speed ("How fast they run", Float) = 1.6
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Marking"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Stripes, _Speed;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 at : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.at = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.at);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float run = (i.at.x + i.at.y + i.at.z) * _Stripes - _Time.y * _Speed, k = abs(frac(run) - 0.5) * 2, soft = max(fwidth(run) * 2, 0.04);
                float on = smoothstep(0.5 - soft, 0.5 + soft, k);
                return half4(_BaseColor.rgb * (0.12 + 0.88 * on), 0.18 + 0.42 * on);
            }
            ENDHLSL
        }
    }
}
