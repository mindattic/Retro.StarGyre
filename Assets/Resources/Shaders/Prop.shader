// The small things that dress a place (RSG-T310), drawn many at a time. It is Skin (RSG-T173) with the colour of each part painted
// into the mesh, so that a whole prop is one draw, and with a sway, a flap or a scuttle also in the mesh: where each corner swings to.
Shader "StarGyre/Prop"
{
    Properties
    {
        _Pattern ("Pattern (mid grey keeps the colour)", 2D) = "grey" {}
        [Normal] _Bumps ("Bumps", 2D) = "bump" {}
        _Tile ("Size of one tile", Float) = 3
        _Relief ("Strength of the bumps", Float) = 1
        _Gloss ("Shine", Range(0, 1)) = 0.3
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _Tile, _Relief, _Gloss;
        CBUFFER_END
        UNITY_INSTANCING_BUFFER_START(Each)
            UNITY_DEFINE_INSTANCED_PROP(float4, _PropTint)      // colour, how bright its lamps are
            UNITY_DEFINE_INSTANCED_PROP(float4, _PropWay)       // how far round its swing it is, how wide it swings, a place on the pattern
        UNITY_INSTANCING_BUFFER_END(Each)

        float3 Moved(float3 p, float4 swing)
        {
            float4 way = UNITY_ACCESS_INSTANCED_PROP(Each, _PropWay);
            return p + swing.xyz * (sin(way.x + swing.w) * way.y);
        }
        ENDHLSL
        Pass
        {
            Name "Prop"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Pattern); SAMPLER(sampler_Pattern);
            TEXTURE2D(_Bumps); SAMPLER(sampler_Bumps);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 colour : COLOR; float4 swing : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;          // place on the pattern
                float3 normal : TEXCOORD1;      // in the model's space
                float3 positionWS : TEXCOORD2;
                float3 normalWS : TEXCOORD3;
                float4 colour : TEXCOORD4;      // and its own light
                float3 turnX : TEXCOORD5;       // the model's axes in the world, for the bumps
                float3 turnY : TEXCOORD6;
                float3 turnZ : TEXCOORD7;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                float4 tint = UNITY_ACCESS_INSTANCED_PROP(Each, _PropTint);
                float4 way = UNITY_ACCESS_INSTANCED_PROP(Each, _PropWay);
                float4x4 m = GetObjectToWorldMatrix();
                float size = max(length(float3(m[0][0], m[1][0], m[2][0])), 0.0001);        // props are never stretched
                o.positionWS = TransformObjectToWorld(Moved(v.positionOS.xyz, v.swing));
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.turnX = float3(m[0][0], m[1][0], m[2][0]) / size;
                o.turnY = float3(m[0][1], m[1][1], m[2][1]) / size;
                o.turnZ = float3(m[0][2], m[1][2], m[2][2]) / size;
                o.normal = v.normalOS;
                o.normalWS = o.turnX * v.normalOS.x + o.turnY * v.normalOS.y + o.turnZ * v.normalOS.z;
                o.at = v.positionOS.xyz * size / _Tile + way.z * float3(1, 0.37, 0.71);
                o.colour = float4(v.colour.rgb * tint.rgb, v.colour.a * tint.a);
                return o;
            }

            float3 Bump(float2 uv) { float3 n = SAMPLE_TEXTURE2D(_Bumps, sampler_Bumps, uv).xyz * 2 - 1; return float3(n.xy * _Relief, n.z); }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float3 w = pow(abs(n), 6);
                w /= w.x + w.y + w.z;
                float2 ux = i.at.zy, uy = i.at.xz, uz = i.at.xy;
                half4 p = SAMPLE_TEXTURE2D(_Pattern, sampler_Pattern, ux) * w.x
                        + SAMPLE_TEXTURE2D(_Pattern, sampler_Pattern, uy) * w.y
                        + SAMPLE_TEXTURE2D(_Pattern, sampler_Pattern, uz) * w.z;
                float3 bx = Bump(ux), by = Bump(uy), bz = Bump(uz);
                float3 lean = float3(0, bx.y, bx.x) * w.x + float3(by.x, 0, by.y) * w.y + float3(bz.xy, 0) * w.z;
                float3 N = normalize(normalize(i.normalWS) + i.turnX * lean.x + i.turnY * lean.y + i.turnZ * lean.z);

                half3 colour = i.colour.rgb * (p.rgb * 2);
                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                Light key = GetMainLight();
                half3 light = SampleSH(N) + key.color * saturate(dot(N, key.direction));
                float3 H = normalize(key.direction + V);
                half shine = pow(saturate(dot(N, H)), exp2(3 + _Gloss * 7)) * _Gloss;
                half3 spec = key.color * shine * 0.8 * p.r * 2;
                light += half3(0.12, 0.17, 0.45) * saturate(dot(N, float3(0.433, 0.5, 0.75)));     // Juice's cool fill light
                half3 c = colour * light + spec * lerp(half3(1, 1, 1), i.colour.rgb, 0.5);
                c += colour * 0.08 + i.colour.rgb * (i.colour.a * 3);      // lamps bloom

                float eye = -TransformWorldToView(i.positionWS).z;
                float fog = saturate(eye * unity_FogParams.z + unity_FogParams.w);      // the game only uses linear fog
                c = lerp(unity_FogColor.rgb, c, fog);
                return half4(c, 1);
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
            #pragma multi_compile_instancing
            struct A { float4 p : POSITION; float4 swing : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vert(A v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                return TransformWorldToHClip(TransformObjectToWorld(Moved(v.p.xyz, v.swing)));
            }
            half Frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
    FallBack Off
}
