// Water that a stage shapes for itself: a surge in a street, a wave round the lane, a sea overhead (RSG-T303). The shape comes in as a
// woven mesh with smoothed normals; the small waves, the sky in it, the light through its crests and the lace of the foam are worked out
// here, in all three directions at once, since such water stands up and hangs as often as it lies.
Shader "StarGyre/WaterSkin"
{
    Properties
    {
        _Deep ("Its colour, looking into it", Color) = (0.03, 0.12, 0.16, 1)
        _Thin ("Light through a crest", Color) = (0.1, 0.4, 0.45, 1)
        _Foam ("Foam", Color) = (0.55, 0.75, 0.8, 1)
        _Run ("How much faster than the ground", Float) = 5
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Deep, _Thin, _Foam;
            float _Run;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "WaterSkin"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float4 _RailRide;       // distance flown, camera z, metres between samples

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 kind : TEXCOORD2; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.kind = v.uv;        // how much of it is foam; how high in the wave
                return o;
            }

            float Hash(float3 p) { p = frac(p * 0.1031); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z); }
            // Noise, and which way it slopes.
            float4 Noise(float3 p)
            {
                float3 i = floor(p), f = p - i, u = f * f * f * (f * (f * 6 - 15) + 10), d = 30 * f * f * (f * (f - 2) + 1);
                float a = Hash(i), b = Hash(i + float3(1, 0, 0)), c = Hash(i + float3(0, 1, 0)), e = Hash(i + float3(1, 1, 0)),
                    g = Hash(i + float3(0, 0, 1)), h = Hash(i + float3(1, 0, 1)), j = Hash(i + float3(0, 1, 1)), k = Hash(i + 1);
                float k1 = b - a, k2 = c - a, k3 = g - a, k4 = a - b - c + e, k5 = a - c - g + j, k6 = a - b - g + h, k7 = -a + b + c - e + g - h - j + k;
                return float4(d * float3(k1 + k4 * u.y + k6 * u.z + k7 * u.y * u.z, k2 + k5 * u.z + k4 * u.x + k7 * u.z * u.x, k3 + k6 * u.x + k5 * u.y + k7 * u.x * u.y),
                    a + k1 * u.x + k2 * u.y + k3 * u.z + k4 * u.x * u.y + k5 * u.y * u.z + k6 * u.z * u.x + k7 * u.x * u.y * u.z);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float eye = -TransformWorldToView(i.positionWS).z, t = _Time.y;
                float grain = length(fwidth(i.positionWS));       // no wave finer than the screen can show: it would flicker
                // The distance flown wraps where the noise can't show it.
                float3 p = i.positionWS + float3(0, 0, _RailRide.x + t * _Run);
                float4 big = Noise(p * 0.42 + float3(0, t * 0.35, 0)), mid = Noise(p * 1.15 + float3(t * 0.5, 9, 0)), fine = Noise(p * 3.1 + float3(4, t * 0.9, 0));
                float m1 = saturate(1.4 - grain * 1.15), m2 = saturate(1.4 - grain * 3.1);
                float3 bump = big.xyz * 0.34 + mid.xyz * 0.24 * m1 + fine.xyz * 0.13 * m2;

                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS), N0 = normalize(i.normalWS);
                if (dot(N0, V) < 0) N0 = -N0;
                float3 N = normalize(N0 - (bump - N0 * dot(bump, N0)));
                N = normalize(N + V * max(0, 0.06 - dot(N, V)));
                Light key = GetMainLight();
                float lit = saturate(dot(N, key.direction) * 0.8 + 0.2);
                float3 day = key.color.rgb * lit + SampleSH(N);
                float back = 1 - saturate(dot(N, V)), mirror = 0.03 + 0.97 * back * back * back * back * back;
                float3 R = reflect(-V, N), low = unity_FogColor.rgb * 1.2 + 0.01;
                float3 sky = lerp(low, low * 0.35, smoothstep(0, 0.7, abs(R.y))) + low * 0.45 * saturate(R.z);
                float crest = saturate(i.kind.y * 0.75 + 0.5 * (big.w - 0.5) + 0.15);
                float through = saturate(dot(-V, normalize(float3(0.13, 0.33, 0.935) + N * 0.45)));
                through *= through * through;
                float3 c = _Deep.rgb * (0.55 + 0.75 * day) + _Thin.rgb * crest * (0.25 + 0.9 * through + 0.3 * lit);
                c = lerp(c, sky, mirror);
                c += low * 0.6 * pow(saturate(dot(N, normalize(float3(0.13, 0.33, 0.935) + V))), 60);
                c += key.color.rgb * pow(saturate(dot(N, normalize(key.direction + V))), 120) * 0.3;

                // Foam: thick where the wave is torn, in lace round it.
                // Froth lies in threads that the water pulls about, not in spots: ridges of the noise, bent by the bigger waves.
                float3 q = p + big.xyz * 0.55 + mid.xyz * 0.12;
                float vein = 1 - abs(2 * Noise(q * 0.8 + 7).w - 1), thread = 1 - abs(2 * Noise(q * 2.1 + 21).w - 1);
                float lace = 0.32 * big.w + 0.4 * lerp(0.62, vein * vein, m1) + 0.28 * lerp(0.62, thread * thread, m2), cover = min(0.8, i.kind.x);
                float foam = smoothstep(0.95 - cover, 1.4 - cover, lace + 0.2) * smoothstep(0, 0.12, cover);
                c = lerp(c, _Foam.rgb * (0.3 + 0.65 * day) * (0.45 + 0.95 * lace), foam * (0.6 + 0.35 * cover));
                float fog = saturate(eye * unity_FogParams.z + unity_FogParams.w);      // the game only uses linear fog
                return half4(lerp(unity_FogColor.rgb, max(c, 0), fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half Frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
