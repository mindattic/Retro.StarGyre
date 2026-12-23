// The distance veil (RSG-T144): the painted sky drawn once more over the finished scene, as strong as what is behind
// it is far. Everything past _VeilEnd is sky, so what arrives out there can't be seen arriving; it comes out of the
// haze as it nears. Landmarks draw after it (queue 2950) and so stay visible.
Shader "StarGyre/Veil"
{
    Properties
    {
        _VeilStart ("Clear up to (eye depth)", Float) = 80
        _VeilEnd ("Hidden from (eye depth)", Float) = 138
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-100" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Veil"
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
                float _VeilStart, _VeilEnd;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float depth = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.positionCS)), _ZBufferParams);
                return half4(i.color.rgb, smoothstep(_VeilStart, _VeilEnd, depth));
            }
            ENDHLSL
        }
    }
}
