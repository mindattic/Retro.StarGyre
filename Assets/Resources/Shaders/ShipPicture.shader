// The ship once more, small and plainly lit, for whatever mirrors it (RSG-T322). Drawn by World/ShipMirror.cs with its own view.
Shader "StarGyre/ShipPicture"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        float4x4 _PictureView;
        float4 _PictureColour, _PictureOwn;
        ENDHLSL
        Pass
        {
            Name "Hull"
            Cull Off
            ZWrite On
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = mul(_PictureView, float4(TransformObjectToWorld(v.positionOS.xyz), 1));
                o.normalWS = mul((float3x3)GetObjectToWorldMatrix(), v.normalOS);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                // Juice's two lights: the key from behind the camera, the cool fill from ahead.
                float3 N = normalize(i.normalWS);
                float3 light = 0.35 + 1.1 * saturate(dot(N, float3(-0.28, 0.574, -0.77))) + float3(0.12, 0.17, 0.45) * saturate(dot(N, float3(0.433, 0.5, 0.75)));
                return half4(_PictureColour.rgb * light + _PictureOwn.rgb, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Light"
            Cull Off
            ZWrite Off
            ZTest LEqual
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct Varyings { float4 positionCS : SV_POSITION; float2 at : TEXCOORD0; };
            Varyings Vert(float4 p : POSITION)
            {
                Varyings o;
                o.positionCS = mul(_PictureView, float4(TransformObjectToWorld(p.xyz), 1));
                o.at = p.xy;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float f = saturate(1 - dot(i.at, i.at));
                f *= f * f;
                return half4(_PictureOwn.rgb * f, 0.35 * f);
            }
            ENDHLSL
        }
    }
}
