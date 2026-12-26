// Darkness in corners and joints (RSG-T323), from the depth picture alone: what stands round a point takes light from it. Drawn small,
// with the depth beside it, then laid over the solid scene at full size, soft, and never across an edge. Lighting.cs draws both passes.
Shader "StarGyre/Occlusion"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        float4 _OccView;        // half the view's width and height at a metre away; the small picture's pixels per metre at a metre; furthest it is seen
        float4 _OccHow;         // strength, reach in metres, looks, 0
        float4 _OccFog;         // the haze: what is left at a distance d is d * x + y
        float4 _OccSize;        // the small picture: 1 / width, 1 / height, width, height

        struct In { uint id : SV_VertexID; };
        struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
        V Vert(In v)
        {
            V o;
            o.positionCS = GetFullScreenTriangleVertexPosition(v.id);
            o.uv = GetFullScreenTriangleTexCoord(v.id);
            return o;
        }
        float Away(float2 uv) { return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams); }
        float3 Seen(float2 uv, float d) { return float3((uv * 2 - 1) * _OccView.xy * d, d); }
        ENDHLSL
        Pass
        {
            Name "Look Round"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Frag(V i) : SV_Target
            {
                float d = Away(i.uv);
                [branch] if (d > _OccView.w) return float4(1, d, 0, 1);
                float2 t = _OccSize.xy;
                float3 at = Seen(i.uv, d);
                // The way the surface faces, by whichever neighbour each side is on the same surface.
                float dl = Away(i.uv - float2(t.x, 0)), dr = Away(i.uv + float2(t.x, 0)), db = Away(i.uv - float2(0, t.y)), da = Away(i.uv + float2(0, t.y));
                float3 across = abs(dl - d) < abs(dr - d) ? at - Seen(i.uv - float2(t.x, 0), dl) : Seen(i.uv + float2(t.x, 0), dr) - at;
                float3 up = abs(db - d) < abs(da - d) ? at - Seen(i.uv - float2(0, t.y), db) : Seen(i.uv + float2(0, t.y), da) - at;
                float3 n = cross(across, up);
                n *= rsqrt(max(dot(n, n), 1e-12));
                if (dot(n, at) > 0) n = -n;

                // Sixteen turns of one spiral, laid out four by four, which is what the second pass averages.
                uint2 px = uint2(i.positionCS.xy) & 3;
                float turn = ((px.x * 5 + px.y * 9) & 15) / 16.0, slide = ((px.x * 11 + px.y * 7) & 15) / 16.0;
                float wide = min(_OccHow.y * _OccView.z / d, _OccSize.w * 0.16);        // the reach, in pixels
                int looks = (int)_OccHow.z;
                float shut = 0;
                [loop] for (int k = 0; k < looks; k++)
                {
                    float r = (k + slide * 0.9 + 0.1) / looks, a = (k * 0.618034 + turn) * 6.2831853;
                    float2 uv = i.uv + float2(cos(a), sin(a)) * max(1.2, r * r * wide) * t;       // most of them close by, where joints are
                    if (any(uv != saturate(uv))) continue;
                    float3 v = Seen(uv, Away(uv)) - at;
                    float l = length(v);
                    shut += saturate(dot(v, n) / max(l, 1e-4) - 0.12 - 0.004 * d / max(l, 0.05)) * saturate(1 - l / _OccHow.y);
                }
                float open = 1 - saturate(shut / looks * 2.4) * _OccHow.x;
                open = lerp(1, open, saturate(d * _OccFog.x + _OccFog.y));          // haze has no corners
                return float4(open, d, 0, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Lay Over"
            Blend Zero SrcColor
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            TEXTURE2D(_OccPicture);
            float4 Frag(V i) : SV_Target
            {
                float d = Away(i.uv);
                [branch] if (d > _OccView.w) return 1;
                float sum = 0, all = 1e-4;
                // Four soft looks cover the four by four.
                [unroll] for (int k = 0; k < 4; k++)
                {
                    float2 uv = i.uv + (float2(k & 1, k >> 1) * 2 - 1) * _OccSize.xy;
                    float2 p = SAMPLE_TEXTURE2D_LOD(_OccPicture, sampler_LinearClamp, uv, 0).xy;
                    float w = max(0, 1 - abs(p.y - d) / (0.25 + 0.03 * d));
                    sum += p.x * w;
                    all += w;
                }
                float open = all > 0.01 ? sum / all : 1;
                return float4(open, open, open, 1);
            }
            ENDHLSL
        }
    }
}
