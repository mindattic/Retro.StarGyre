// What hangs in the air of a stage (RSG-T291), all of it in one mesh: specks, thin streamers of mist, shafts of light and the
// pools they fall in. Each quad says in its second coordinates what it is. Colour is added and alpha hides, so ash and light
// go through together. Everything fades at its own edge, against what is solid, close to the camera and into the far haze.
Shader "StarGyre/Air"
{
    Properties { _Fade ("Clear up to, gone by (distance from the camera)", Vector) = (78, 136, 0, 0) }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-20" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Air"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_RoilNoise); SAMPLER(sampler_RoilNoise);
            CBUFFER_START(UnityPerMaterial)
                float4 _Fade;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 what : TEXCOORD1; float4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;                      // place on the quad (-1 to 1), distance
                nointerpolation float4 what : TEXCOORD1;    // 0 speck 1 streamer 2 shaft 3 pool; which one; softness; near fade
                float4 color : COLOR;
            };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
                o.at = float3(v.uv, -TransformWorldToView(ws).z);
                o.what = v.what;
                o.color = v.color;
                return o;
            }
            float4 Noise(float2 uv) { return SAMPLE_TEXTURE2D_LOD(_RoilNoise, sampler_RoilNoise, uv, 0); }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.at.xy;
                float kind = i.what.x, seed = i.what.y, t = _Time.y, eye = i.at.z, a;
                if (kind < 0.5)
                {
                    a = saturate(1 - dot(p, p));
                    a *= a;
                }
                else if (kind < 1.5)
                {
                    float2 n = p * float2(0.3, 0.09) + frac(seed * float2(0.381966, 0.618034));
                    float2 w = Noise(n * 0.8 + t * float2(0.012, 0.008)).ba - 0.5;
                    float4 m = Noise(n + w * 0.28 - t * float2(0.02, 0.007));
                    float2 e = saturate(1 - p * p);
                    a = e.x * e.x * e.y * e.y * smoothstep(0.38, 0.85, m.g * 0.75 + m.r * 0.3);
                }
                else if (kind < 2.5)
                {
                    // Narrow where it comes in and wider as it falls, made of finer rays that slide across one another.
                    float down = 0.5 - p.y * 0.5, u = p.x / lerp(0.5, 1, down);
                    float e = saturate(1 - u * u);
                    float rays = Noise(float2(u * 0.19 + seed * 0.37 + t * 0.006, down * 0.05 + t * 0.004)).g * 0.65
                               + Noise(float2(u * 0.55 + seed * 0.71 - t * 0.009, down * 0.04 - t * 0.003)).b * 0.35;
                    float motes = Noise(float2(u * 0.4 + seed, down * 1.3 + t * 0.012)).g;
                    a = e * e * smoothstep(0.12, 0.78, rays) * (0.72 + 0.56 * motes) * smoothstep(0, 0.16, down) * pow(saturate(1 - down), 1.2) * 1.5;
                }
                else
                {
                    a = saturate(1 - dot(p, p));
                    a *= a * (0.8 + 0.4 * Noise(p * 0.12 + seed * 0.37 + t * 0.008).g);
                }
                float behind = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.positionCS)), _ZBufferParams);
                a *= saturate((behind - eye) / max(i.what.z, 0.01));
                a *= smoothstep(i.what.w * 0.35, i.what.w, eye) * (1 - smoothstep(_Fade.x, _Fade.y, eye));
                return half4(max(i.color.rgb * a, 0), saturate(i.color.a * a));
            }
            ENDHLSL
        }
    }
}
