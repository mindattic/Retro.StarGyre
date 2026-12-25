// A black hole (the ends of the game, stages 98 and 100). Light round one goes on curved paths, so its disc of falling gas is seen bent
// up over the top of the shadow and under it, and the stars behind are drawn out into arcs. Every path in the field of a hole lies in one
// plane, so all of them are worked out once (Singularity.cs) into a small picture: across it how wide of the hole the light passes, up it
// how far round it has gone; red is 1 over its distance there, green how far round it goes in all. Lengths are in masses of the hole.
Shader "StarGyre/Singularity"
{
    Properties
    {
        [NoScaleOffset] _Paths ("The paths of light", 2D) = "black" {}
        _Extent ("Half the card, in masses", Float) = 26
        _Axis ("The disc's axle; z is toward the eye", Vector) = (0.2, 0.9, 0.3, 0)
        _In ("Inner edge of the disc", Float) = 5.6
        _Out ("Outer edge", Float) = 19
        [HDR] _Hot ("Nearest", Color) = (1, 0.9, 0.7, 1)
        [HDR] _Warm ("Half way", Color) = (1, 0.5, 0.15, 1)
        [HDR] _Cold ("Outermost", Color) = (0.2, 0.03, 0.01, 1)
        [HDR] _Ring ("The last light round the shadow", Color) = (1, 0.8, 0.5, 1)
        [HDR] _Stars ("Stars behind", Color) = (0.7, 0.8, 1, 1)
        _Beam ("How much brighter the side that comes toward us", Range(0, 1)) = 0.6
        _Thick ("How much the disc hides", Range(0, 1)) = 0.9
        _Turn ("How fast it turns", Float) = 1
        _Now ("Time", Float) = 0
        _Show ("How much of it shows", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-50" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Singularity"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_Paths); SAMPLER(sampler_Paths);
            CBUFFER_START(UnityPerMaterial)
                float4 _Axis, _Hot, _Warm, _Cold, _Ring, _Stars;
                float _Extent, _In, _Out, _Beam, _Thick, _Turn, _Now, _Show;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 at : TEXCOORD0; };

            static const float Grazing = 5.19615, Turn = 6.2831853;     // light that passes nearer than this goes in
            static const float Clear = 96, Lost = 120;                  // what stands before the hole hides it up to here, and not at all from there

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.at = v.positionOS.xy;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                // It is tested as if it stood where the veil is thickening, so that scenery comes out of it by degrees and not at once.
                float4 near = mul(UNITY_MATRIX_P, float4(0, 0, -Clear, 1));
                o.positionCS.z = near.z / near.w * o.positionCS.w;
                return o;
            }

            float Hash(float2 p) { float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973)); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
            float3 Hash3(float3 p) { p = frac(p * float3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return frac((p.xxy + p.yxx) * p.zyx); }

            // Smooth noise that joins up round the disc, where y goes once round in `round` cells.
            float Noise(float2 p, float round)
            {
                float2 n = floor(p), f = p - n;
                f = f * f * (3 - 2 * f);
                float a = n.y - round * floor(n.y / round), b = a + 1 >= round ? 0 : a + 1;
                return lerp(lerp(Hash(float2(n.x, a)), Hash(float2(n.x + 1, a)), f.x), lerp(Hash(float2(n.x, b)), Hash(float2(n.x + 1, b)), f.x), f.y);
            }

            // The gas at r, a part round (0 to 1): drawn out into streaks, finer ones on coarse ones.
            float Gas(float deep, float round, float fine)
            {
                float a = Noise(float2(deep * 5, round * 7 + deep * 2), 7), b = Noise(float2(deep * 17 + 31, round * 11), 11), c = Noise(float2(deep * 46 + 77, round * 19), 19);
                return a * 0.5 + lerp(0.5, b, saturate(fine * 2.5)) * 0.32 + lerp(0.5, c, saturate(fine)) * 0.18;
            }

            float Path(float across, float round) { return SAMPLE_TEXTURE2D_LOD(_Paths, sampler_Paths, float2(across, round / Turn), 0).r; }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 q = i.at * _Extent;
                float b = max(length(q), 1e-3), past = b - Grazing;
                float across = 0.5 + 0.5 * sign(past) * pow(abs(past) / 40, 0.4), pixel = fwidth(b);
                float2 e = q / b;
                float3 n = normalize(_Axis.xyz), one = normalize(float3(n.z, 0, -n.x)), two = cross(n, one);
                // Where round its path the light goes through the plane of the disc: here, and again half a turn on, behind the hole.
                float first = atan2(n.z, -dot(n.xy, e));
                float3 sum = 0;
                float hidden = 0;
                [unroll] for (int k = 0; k < 2; k++)
                {
                    float at = first + 3.14159265 * k, r = 1 / max(Path(across, at), 0.004);
                    float3 p = float3(e * sin(at), cos(at));
                    float round = atan2(dot(p, two), dot(p, one)) / Turn, deep = log2(r);
                    float fine = 1 - saturate(fwidth(deep) * 46 - 0.35);
                    // What is nearer goes round faster, so the streaks wind up; two lots of them, each let go as it winds too tight.
                    float rate = _Turn * rsqrt(r * r * r), t = _Now / 16;
                    float2 age = frac(float2(t, t + 0.5));
                    float gas = lerp(Gas(deep, round - rate * age.x * 16 + 0.37, fine), Gas(deep + 9, round - rate * age.y * 16, fine), abs(1 - 2 * age.x));
                    gas = smoothstep(0.34, 0.74, gas);
                    float body = smoothstep(_In, _In * 1.22, r) * (1 - smoothstep(_Out * 0.45, _Out, r));
                    // The side that comes toward us is brighter and hotter, the other redder and dimmer.
                    float pace = min(rsqrt(max(r - 2, 1)), 0.6), shift = sqrt(1 - pace * pace) / (1 - pace * cross(n, p).z) * sqrt(saturate(1 - 2 / r));
                    float beam = lerp(0.8, shift * shift * shift, _Beam), heat = pow(saturate(_In / max(r, _In)), 0.8) * lerp(1, shift * 1.15, _Beam);
                    float3 c = lerp(_Cold.rgb, _Warm.rgb, smoothstep(0.16, 0.62, heat));
                    c = lerp(c, _Hot.rgb, smoothstep(0.55, 1.05, heat));
                    float hides = body * _Thick * lerp(0.55, 1, gas);
                    sum += (1 - hidden) * body * c * beam * lerp(0.07, 1.2, gas);
                    hidden += (1 - hidden) * hides;
                }
                float inside = smoothstep(pixel, -pixel, past);
                // The sky behind, looked at along the way the light came from.
                float whole = SAMPLE_TEXTURE2D_LOD(_Paths, sampler_Paths, float2(across, 0.5), 0).g;
                float3 d = float3(e * sin(whole), cos(whole)) * 34, cell = floor(d), h = Hash3(cell);
                float star = step(0.955, h.x) * smoothstep(0.1 + 0.08 * h.y, 0.02, length(d - cell - 0.3 - 0.4 * h)) * (0.3 + h.z);
                float drawn = smoothstep(26, 9, b);
                sum += (1 - hidden) * (1 - inside) * _Stars.rgb * drawn * (star + 0.018 * exp(-max(past, 0) * 0.35));
                // Light that went once round and more, too fine a line to be found by looking for it.
                float line0 = past / (0.07 + pixel);
                sum += _Ring.rgb * (exp(-line0 * line0) * 0.9 + 0.1 * exp(-max(past, 0) * 1.6) * (1 - inside)) * (1 - 0.8 * hidden);
                hidden = max(hidden, inside);
                float depth = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.positionCS)), _ZBufferParams);
                float show = _Show * smoothstep(Clear, Lost, depth) * smoothstep(1, 0.8, b / _Extent);
                return half4(sum * show, hidden * show);
            }
            ENDHLSL
        }
    }
}
