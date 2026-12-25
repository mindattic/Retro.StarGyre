// A surface wrapped round any model (RSG-T173): the pattern is laid on from three sides in the model's own space, so
// flat-shaded meshes need no texture coordinates and keep their hard facets. Colours have URP/Lit's names, so whatever
// tints or fades a lit material does the same here.
Shader "StarGyre/Skin"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        [HDR] _EmissionColor ("Own light", Color) = (0, 0, 0, 1)
        [HDR] _LightColor ("Lit parts of the pattern", Color) = (0, 0, 0, 1)
        _Pattern ("Pattern (mid grey keeps the colour; alpha lights up)", 2D) = "grey" {}
        [Normal] _Bumps ("Bumps", 2D) = "bump" {}
        _Tile ("Size of one tile", Float) = 8
        _Relief ("Strength of the bumps", Float) = 1
        _Gloss ("Shine", Range(0, 1)) = 0.3
        _ByScale ("1: tile in world units, 0: in the model's own", Float) = 1
        _Upright ("1: tops and undersides stay plain (buildings)", Float) = 0
        _Ride ("1: a strip that slides along the rail", Float) = 0
        _Bent ("1: built straight, bent along the rail here", Float) = 0
        _Dim ("Fade in from the dark", Float) = 1
        _Calm ("Steps of blur a fine pattern gains far off", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _EmissionColor, _LightColor;
            float _Tile, _Relief, _Gloss, _ByScale, _Upright, _Ride, _Bent, _Dim, _Calm;
        CBUFFER_END

        // Railscape's path. Strips whose points are moved along it every frame have it undone for the pattern, which then
        // stays put on the ground; ground built straight is bent by it instead, and costs nothing to move.
        float4 _RailBend[111];
        float4 _RailRide;       // distance flown, camera z, metres between samples
        float2 BendAt(float z)
        {
            float d = clamp((z - _RailRide.y) / max(_RailRide.z, 0.01), 0, 108.99);
            int i = (int)d;
            return lerp(_RailBend[i].xy, _RailBend[i + 1].xy, d - i);
        }
        ENDHLSL
        Pass
        {
            Name "Skin"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Pattern); SAMPLER(sampler_Pattern);
            TEXTURE2D(_Bumps); SAMPLER(sampler_Bumps);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;          // place on the pattern
                float3 normal : TEXCOORD1;      // in the pattern's space
                float3 positionWS : TEXCOORD2;
                float3 normalWS : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float3 Scale()
            {
                float4x4 m = GetObjectToWorldMatrix();
                return float3(length(m._m00_m10_m20), length(m._m01_m11_m21), length(m._m02_m12_m22));
            }

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                if (_Bent > 0.5) o.positionWS.xy += BendAt(o.positionWS.z);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                float3 s = lerp(float3(1, 1, 1), Scale(), _ByScale);
                float3 p = v.positionOS.xyz * s;
                if (_Ride > 0.5)
                {
                    p.xy -= BendAt(p.z);
                    p.z += _RailRide.x;
                }
                else if (_Bent < 0.5) p += frac(s.xyz * 7.31 + s.yzx * 3.7) * _Tile * _ByScale;     // no two sizes alike
                o.at = p / _Tile;
                o.normal = v.normalOS / max(s, 0.0001);
                return o;
            }

            float3 Bump(float2 uv, float soft) { float3 n = SAMPLE_TEXTURE2D_BIAS(_Bumps, sampler_Bumps, uv, soft).xyz * 2 - 1; return float3(n.xy * _Relief, n.z); }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float3 w = pow(abs(n), 6);
                w /= w.x + w.y + w.z;
                float eye = -TransformWorldToView(i.positionWS).z, soft = _Calm * saturate((eye - 28) / 70);
                float2 ux = i.at.zy, uy = i.at.xz, uz = i.at.xy;
                float side = 1 - w.y * _Upright;
                half4 p = SAMPLE_TEXTURE2D_BIAS(_Pattern, sampler_Pattern, ux, soft) * w.x
                        + SAMPLE_TEXTURE2D_BIAS(_Pattern, sampler_Pattern, uy, soft) * w.y
                        + SAMPLE_TEXTURE2D_BIAS(_Pattern, sampler_Pattern, uz, soft) * w.z;
                p = lerp(half4(0.42, 0.42, 0.42, 0), p, side);
                // Each side's bumps lean its own axes; the result is brought to the world by the model's turn.
                float3 bx = Bump(ux, soft), by = Bump(uy, soft), bz = Bump(uz, soft);
                float3 lean = float3(0, bx.y, bx.x) * w.x + float3(by.x, 0, by.y) * w.y + float3(bz.xy, 0) * w.z;
                float3 leanWS = mul((float3x3)GetObjectToWorldMatrix(), lean);
                float len = length(leanWS);
                leanWS = len > 1e-5 ? leanWS / len * length(lean) : 0;
                float3 N = normalize(normalize(i.normalWS) + leanWS * side);

                half3 colour = _BaseColor.rgb * (p.rgb * 2);
                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                Light key = GetMainLight();
                half3 light = SampleSH(N) + key.color * saturate(dot(N, key.direction));
                float3 H = normalize(key.direction + V);
                half shine = pow(saturate(dot(N, H)), exp2(3 + _Gloss * 7)) * _Gloss;
                half3 spec = key.color * shine * 0.8 * p.r * 2;
                // Juice's cool fill light from behind and below; it is the only other light there is.
                light += half3(0.12, 0.17, 0.45) * saturate(dot(N, float3(0.433, 0.5, 0.75)));
                half3 c = colour * light + spec * lerp(half3(1, 1, 1), _BaseColor.rgb, 0.5) * _Dim;
                c += _EmissionColor.rgb * (p.rgb * 2) + _LightColor.rgb * p.a * _Dim;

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
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vert(A v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 ws = TransformObjectToWorld(v.p.xyz);
                if (_Bent > 0.5) ws.xy += BendAt(ws.z);
                return TransformWorldToHClip(ws);
            }
            half Frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
