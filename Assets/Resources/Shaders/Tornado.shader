// A tornado as a body of air and dust, not a surface (RSG-T326): each pixel looks through the funnel and adds up what is turning in
// it. Narrow at the foot, opening into the cloud, swaying as it walks, with thrown sand round its foot. World/Tornado.cs has the
// same shape in C#, so that what kills is what is drawn.
Shader "StarGyre/Tornado"
{
    Properties
    {
        _Sand ("Dust in the light", Color) = (0.62, 0.45, 0.28, 1)
        _Deep ("Dust in the shade", Color) = (0.12, 0.08, 0.06, 1)
        _Clock ("Its own time", Float) = 0
        _Shown ("How much of it has gathered", Range(0, 1)) = 1
        _Danger ("Level with the ship", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-45" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Tornado"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Front
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Sand, _Deep;
                float _Clock, _Shown, _Danger;
            CBUFFER_END
            static const float Foot = -21, Top = 22;

            struct Varyings { float4 positionCS : SV_POSITION; float3 at : TEXCOORD0; float3 ws : TEXCOORD1; };
            Varyings Vert(float4 p : POSITION)
            {
                Varyings o;
                o.ws = TransformObjectToWorld(p.xyz);
                o.at = o.ws - TransformObjectToWorld(float3(0, 0, 0));       // the mesh is scaled; the storm is measured in metres
                o.at = float3(dot(o.at, normalize(TransformObjectToWorldDir(float3(1, 0, 0)))), dot(o.at, normalize(TransformObjectToWorldDir(float3(0, 1, 0)))), dot(o.at, normalize(TransformObjectToWorldDir(float3(0, 0, 1)))));
                o.positionCS = TransformWorldToHClip(o.ws);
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

            float Wide(float y) { float k = saturate((y - 10) / 12); return lerp(0.75, 2.1, saturate((y + 14) / 26)) + 5 * k * k; }
            float2 Sway(float y) { return float2(sin(y * 0.17 + _Clock * 1.1), cos(y * 0.13 + _Clock * 0.8)) * 0.55 * saturate((22 - y) / 12); }
            float Skirt(float y) { return 7 * saturate((-8.5 - y) / 5); }

            // How much dust is here. q is measured from the storm's own middle at that height.
            float Dust(float2 q, float y, out float lit)
            {
                float r = length(q), w = Wide(y), e = r / w;
                // It turns faster toward the middle, and is wound up with height: the dust draws out into long rising streaks.
                float a = _Clock * 6.5 / (0.6 + 0.4 * e) / max(0.8, sqrt(w)) - y * 0.55, s, c;
                sincos(a, s, c);
                float2 t = float2(q.x * c - q.y * s, q.x * s + q.y * c);
                float big = Noise(float3(t * 0.8, y * 0.3 - _Clock * 1.6)), small = Noise(float3(t * 2.1, y * 0.75 - _Clock * 3.2)), fine = Noise(float3(t * 4.6, y * 1.7 - _Clock * 5));
                float n = big * 0.5 + small * 0.32 + fine * 0.18, torn = smoothstep(0.3, 0.66, n);
                // A thick turning wall, ragged where it is torn; and round it a veil of what it is losing.
                float body = smoothstep(1.3, 0.55, e - (n - 0.42) * 1.7) * (0.12 + 1.5 * torn);
                float veil = smoothstep(2.7, 0.9, e) * smoothstep(0.47, 0.78, big * 0.45 + small * 0.55) * 0.3;
                // Round the foot: what it tears off the ground, flung out low and wide.
                float k = Skirt(y), low = Noise(float3(t * 0.55, y * 0.4 - _Clock * 0.9));
                float thrown = k > 0 ? smoothstep(1, 0.25, r / k) * smoothstep(0.34, 0.7, low * 0.6 + small * 0.4) : 0;
                lit = saturate(0.42 + 0.6 * dot(q / max(r, 0.01), normalize(float2(0.75, -0.65))) * saturate(e) + (n - 0.5) * 1.9);
                return ((body * 1.25 + veil) / max(0.8, w * 0.75) + thrown * 0.34) * smoothstep(8.8, 7, r);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 x = normalize(TransformObjectToWorldDir(float3(1, 0, 0))), u = normalize(TransformObjectToWorldDir(float3(0, 1, 0))), f = normalize(TransformObjectToWorldDir(float3(0, 0, 1)));
                float3 eye = GetCameraPositionWS() - TransformObjectToWorld(float3(0, 0, 0));
                float3 o = float3(dot(eye, x), dot(eye, u), dot(eye, f)), d = i.at - o;
                float whole = length(d);
                d /= whole;
                // Where the look passes nearest the middle, and as far to each side of that as there is any dust.
                float flat2 = max(dot(d.xz, d.xz), 1e-4), near = -dot(o.xz, d.xz) / flat2, y = clamp(o.y + d.y * near, Foot, Top);
                near = -dot(o.xz - Sway(y), d.xz) / flat2;
                float w = min(8.8, max(Wide(y) * 2.4, Skirt(y)) + 0.3), off = length(o.xz + d.xz * near - Sway(y));
                clip(w - off);
                float half_ = sqrt((w * w - off * off) / flat2);
                float scene = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.positionCS)), _ZBufferParams);
                float depth = dot(i.ws - GetCameraPositionWS(), -UNITY_MATRIX_V[2].xyz) / whole;        // metres of depth to a metre along the look
                float from = max(0, near - half_), to = min(near + half_, scene / max(depth, 1e-3));
                clip(to - from);
                // Close together through the middle, where the dust is thick, and wide apart in the thin air round it: even steps show as
                // rings on the funnel, like the grain in wood.
                const int Steps = 48;
                float clear = 1, was = near - half_;
                float3 sum = 0;
                [loop] for (int k = 0; k < Steps; k++)
                {
                    float s = (k + 1) * 2.0 / Steps - 1, next = near + half_ * s * pow(abs(s), 0.7), a = max(was, from), b = min(next, to), step_ = b - a;
                    was = next;
                    float3 p = o + d * (a + b) * 0.5;
                    if (step_ <= 0 || p.y < Foot || p.y > Top) continue;
                    float lit, much = Dust(p.xz - Sway(p.y), p.y, lit);
                    much *= saturate((Top - p.y) / 7);
                    float took = 1 - exp(-much * step_ * 1.25);
                    sum += lerp(_Deep.rgb, _Sand.rgb, lit) * took * clear;
                    clear *= 1 - took;
                    if (clear < 0.02) break;
                }
                float alpha = 1 - clear;
                // Level with the ship its edge glows, as every deadly thing's does (RSG-T302).
                sum += float3(1.9, 0.14, 0.08) * _Danger * alpha * clear * 2.2 * step(-10, y) * smoothstep(2, 1, off / Wide(y));
                float fog = saturate(near * depth * unity_FogParams.z + unity_FogParams.w);
                sum = lerp(unity_FogColor.rgb * alpha, sum, fog);
                return half4(sum, alpha) * _Shown;
            }
            ENDHLSL
        }
    }
}
