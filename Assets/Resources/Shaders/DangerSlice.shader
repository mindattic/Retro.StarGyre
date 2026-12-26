// What would kill you, right now (RSG-T302). Drawn once over the finished scene, before the ship: every solid surface level with the
// ship, a ship's length either way, and within reach of the ring it flies on, is lit red hot, with a bright line where it enters.
// It works from the depth picture, so it marks exactly what is drawn there, whatever it is.
Shader "StarGyre/DangerSlice"
{
    Properties
    {
        _Hot ("Level with the ship", Color) = (1.9, 0.22, 0.1, 1)
        _Warm ("A length away", Color) = (1.5, 0.62, 0.12, 1)
        _Span ("Ship from, to; a length; strength", Vector) = (-1.2, 2.4, 3, 1)
        _Ring ("Ring radius; reach out, in; how much the middle counts", Vector) = (8, 2.2, 2.4, 0.4)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "DangerSlice"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Hot, _Warm, _Span, _Ring;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = float4(v.positionOS.xy, UNITY_NEAR_CLIP_VALUE, 1);     // the mesh is the screen itself
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.positionCS);
                float raw = SampleSceneDepth(uv);
                float3 at = ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP);
                float grain = max(fwidth(at.z), 0.0001);
                float off = max(max(_Span.x - at.z, at.z - _Span.y), 0) / _Span.z;      // 0 level with the hull, 1 a length away
                float r = length(at.xy) - _Ring.x;
                float reach = r > 0 ? 1 - smoothstep(_Ring.y, _Ring.y + 1.2, r) : lerp(1, _Ring.w, smoothstep(_Ring.z, _Ring.z + 1.2, -r));
                float level = 1 - smoothstep(0, 1, saturate(off));
                float edge = grain < 0.6 ? 1 - saturate(abs(at.z - _Span.y - _Span.z) / (grain * 2)) : 0;
                float bars = 0.82 + 0.18 * sin((at.x + at.y) * 3.2 + at.z * 3.2 - _Time.y * 9);
                float a = (off < 1 ? lerp(0.3, 0.8, level) * bars : 0);
                float3 c = lerp(_Warm.rgb, _Hot.rgb, level);
                c = lerp(c, float3(2.4, 1.7, 1.1), edge);
                a = max(a, edge * 0.9) * reach * _Span.w;
                return half4(c, a);
            }
            ENDHLSL
        }
    }
}
