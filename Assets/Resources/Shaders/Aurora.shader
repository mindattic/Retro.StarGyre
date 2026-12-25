// The northern lights over the ice planet (RSG-T237): long curtains that fold and drift far off, hung with fine upright
// rays, sharp along the foot and fading away upward. Light only, so it is added to the sky; it draws after the distance
// veil (2900) and before the dark shapes of far scenery (2960), which stand in front of it.
Shader "StarGyre/Aurora"
{
    Properties
    {
        [HDR] _Foot ("Colour at the foot", Color) = (0.2, 1, 0.6, 1)
        [HDR] _Crown ("Colour at the top", Color) = (0.5, 0.3, 1, 1)
        _Seed ("Which curtain", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-55" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Aurora"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Foot, _Crown;
                float _Seed;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float t = _Time.y, u = v.uv.x * 6.2832 + _Seed * 2.4;
                float3 p = v.positionOS.xyz;
                p.x += sin(u * 2.0 + t * 0.21) * 12 + sin(u * 5.0 - t * 0.33) * 3.5;
                p.z += cos(u * 2.0 + t * 0.21) * 11 + cos(u * 5.0 - t * 0.33) * 3;
                p.y += sin(u * 1.3 + t * 0.17) * 9 + sin(u * 3.1 - t * 0.26) * 4;
                o.positionCS = TransformObjectToHClip(p);
                o.uv = v.uv;
                return o;
            }

            float Hash(float n) { return frac(sin(n * 127.1) * 43758.5453); }
            float Noise(float x) { float i = floor(x), f = x - i; f = f * f * (3 - 2 * f); return lerp(Hash(i), Hash(i + 1), f); }

            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Time.y, u = i.uv.x + _Seed * 7.3, h = i.uv.y;
                float rays = 0.45 * Noise(u * 34 + t * 0.35) + 0.35 * Noise(u * 95 - t * 0.6) + 0.2 * Noise(u * 230 + t * 0.9);
                float swell = 0.35 + 0.65 * Noise(u * 5 - t * 0.12);
                // Some rays stand taller than others.
                float reach = lerp(0.45, 1, Noise(u * 21 + t * 0.2));
                float up = saturate(1 - h / reach);
                float body = smoothstep(0, 0.07, h) * up * up;
                float ends = smoothstep(0, 0.16, i.uv.x) * smoothstep(0, 0.16, 1 - i.uv.x);
                half3 c = lerp(_Foot.rgb, _Crown.rgb, smoothstep(0.08, 0.7, h));
                return half4(c * (body * ends * swell * (0.35 + rays)), 1);
            }
            ENDHLSL
        }
    }
}
