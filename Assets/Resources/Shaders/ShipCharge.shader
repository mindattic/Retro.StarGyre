// The barrel roll's charge, shown on the ship's own hull (RSG-T304): light runs round the ship like the hand of a clock as the roll
// recharges, and when it is ready a blue glow licks along the edges of the hull. Drawn over the same meshes as the ship.
Shader "StarGyre/ShipCharge"
{
    Properties
    {
        _Fill ("Charged, 0 to 1", Float) = 0
        _Lit ("Alight, 0 to 1", Float) = 0
        _Flash ("Just lit, 0 to 1", Float) = 0
        _Denied ("Asked for too soon, 0 to 1", Float) = 0
        _Middle ("The ship's middle", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "ShipCharge"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Fill, _Lit, _Flash, _Denied;
                float4 _Middle;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 at : TEXCOORD0; float3 normal : TEXCOORD1; float4 middle : TEXCOORD2; float4 here : TEXCOORD3; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.at = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.at);
                o.here = ComputeScreenPos(o.positionCS);
                o.middle = ComputeScreenPos(TransformWorldToHClip(_Middle.xyz));
                o.normal = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }
            float Hash(float3 p) { p = frac(p * 0.3183 + 0.1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float Noise(float3 x)
            {
                float3 i = floor(x), f = frac(x);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 d = i.here.xy / i.here.w - i.middle.xy / i.middle.w;
                d.x *= _ScreenParams.x / _ScreenParams.y;
                float turn = frac(atan2(d.x, d.y) / 6.2831853 + 1);       // 0 at the top, round with the clock
                float rim = pow(saturate(1 - abs(dot(normalize(i.normal), normalize(_WorldSpaceCameraPos - i.at)))), 2.2);
                float behind = _Fill - turn;
                float on = step(0, behind) * (1 - _Lit) * step(0.001, _Fill);
                float hand = on * exp(-behind * 26);
                float3 c = float3(0.05, 0.17, 0.32) * on * (0.4 + 0.9 * rim) + float3(0.75, 1.5, 2.1) * hand;
                float lick = Noise(i.at * 3.1 + float3(0, 0, _Time.y * 4.2)) * 0.65 + Noise(i.at * 7.3 + float3(0, _Time.y * 2.1, _Time.y * 6.5)) * 0.35;
                float breathe = 0.86 + 0.14 * sin(_Time.y * 3.1);
                c += float3(0.06, 0.3, 1.05) * _Lit * breathe * (rim * (0.35 + 1.3 * lick) + 0.1 * smoothstep(0.5, 0.85, lick));
                c += float3(0.4, 1.0, 2.1) * _Flash * (0.22 + rim);
                c = lerp(c, float3(2.2, 0.12, 0.08) * (0.3 + rim), _Denied);
                return half4(c, 0);
            }
            ENDHLSL
        }
    }
}
