// Banks of fog and dust beside the way (RSG-T174): soft cards that thin out where they meet something solid, close to
// the camera, and out where the distance veil takes over, so none ever shows an edge.
Shader "StarGyre/Mist"
{
    Properties { _Sheet ("Clouds", 2D) = "white" {} _Far ("Gone by (eye depth)", Float) = 134 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-40" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Mist"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_Sheet); SAMPLER(sampler_Sheet);
            CBUFFER_START(UnityPerMaterial)
                float _Far;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float eye : TEXCOORD1; half4 color : COLOR; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
                o.eye = -TransformWorldToView(ws).z;
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_Sheet, sampler_Sheet, i.uv);
                float behind = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.positionCS)), _ZBufferParams);
                half a = t.a * i.color.a;
                a *= saturate((behind - i.eye) / 7);
                a *= smoothstep(9, 30, i.eye) * (1 - smoothstep(_Far * 0.72, _Far, i.eye));
                return half4(t.rgb * i.color.rgb, a);
            }
            ENDHLSL
        }
    }
}
