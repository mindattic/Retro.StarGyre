// Threads of fire held up by a field (RSG-T229): soft across, streaming along, thinning and knotting as they go. Light only.
// uv.x runs across a thread and uv.y along it; the vertex colour is the thread's own number (r) and how strong it is there (a).
Shader "StarGyre/Plasma"
{
    Properties
    {
        [HDR] _BaseColor ("Colour", Color) = (1, 0.5, 0.15, 1)
        [HDR] _Core ("Along the middle, as strong as the colour", Color) = (1, 0.85, 0.5, 1)
        _Speed ("How fast it streams", Float) = 0.12
        _Knots ("Knots from end to end", Float) = 9
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-40" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Plasma"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor, _Core;
                float _Speed, _Knots;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            float Hash(float n) { return frac(sin(n * 127.1) * 43758.5453); }
            float Noise(float x) { float i = floor(x), f = x - i; f = f * f * (3 - 2 * f); return lerp(Hash(i), Hash(i + 1), f); }

            half4 Frag(Varyings i) : SV_Target
            {
                float own = floor(i.color.r * 32 + 0.5), v = i.uv.y, t = _Time.y * _Speed * (0.7 + 0.6 * Hash(own + 3));
                float run = abs(v - 0.5);       // it falls to both feet from the top
                float knots = 0.6 * Noise((run - t) * _Knots + own * 17) + 0.4 * Noise((run - t * 1.6) * _Knots * 3.1 + own * 29);
                float across = saturate(1 - abs(i.uv.x * 2 - 1)), soft = across * across * (3 - 2 * across);
                float thread = pow(across, 5) * smoothstep(0.35, 0.8, knots);
                float3 c = _BaseColor.rgb * soft * (0.18 + 0.82 * knots * knots) + _Core.rgb * (thread * max(_BaseColor.r, max(_BaseColor.g, _BaseColor.b)));
                return half4(c * i.color.a, 1);
            }
            ENDHLSL
        }
    }
}
