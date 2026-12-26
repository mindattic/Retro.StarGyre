// Cloud, gas and smoke on soft cards that turn over (RSG-T289). The painted cloud gives a card its shape; slow currents fold
// it, heads of billow rise through it with a lit side and a dark one, and its colour wanders between the stage's own hues.
// The blend and colour names are URP's particle ones, so whatever tinted, faded or blended the old cards does the same here.
// A mesh with no second set of coordinates (a curtain, a disc) is drawn plainly, just as it was.
Shader "StarGyre/Roil"
{
    Properties
    {
        _BaseMap ("Clouds, four to a sheet", 2D) = "white" {}
        [HDR] _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        _CameraFadeParams ("Gone by, 1 / (clear up to - gone by)", Vector) = (136, -0.01724, 0, 0)
        _Near ("Gone at, whole from (distance from the camera)", Vector) = (1.2, 6, 0, 0)
        _Soft ("Thins out this near a solid thing; 0 goes by its size", Float) = 0
        _Speed ("How fast it turns over", Float) = 1
        _Mix ("How far its colour wanders", Range(0, 1)) = 0.2
        _Pulse ("Slow light within", Range(0, 1)) = 0
        _Fogged ("1: takes the stage's fog", Float) = 1
        _SrcBlend ("Src", Float) = 5
        _DstBlend ("Dst", Float) = 10
        _SrcBlendAlpha ("Src alpha", Float) = 1
        _DstBlendAlpha ("Dst alpha", Float) = 10
        _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-30" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Roil"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend], [_SrcBlendAlpha] [_DstBlendAlpha]
            ZWrite Off
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_RoilNoise); SAMPLER(sampler_RoilNoise);      // heads of billow, a smooth field, two for the currents
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST, _BaseColor, _CameraFadeParams, _Near;
                float _Soft, _Speed, _Mix, _Pulse, _Fogged, _SrcBlend, _DstBlend, _SrcBlendAlpha, _DstBlendAlpha, _Cull;
            CBUFFER_END
            // Set for the whole stage by Atmosphere.
            float4 _RoilHueB, _RoilHueC;
            float _RoilStorm, _RoilQuality;

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 card : TEXCOORD1; half4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 card : TEXCOORD1;                    // place on the card (-1 to 1), which card, 1 for a card
                nointerpolation float4 lie : TEXCOORD2;     // longer than it is wide by, and the way to the light on it
                float2 eye : TEXCOORD3;                     // distance, softness
                float4 color : COLOR;
            };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
                o.uv = v.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                o.card = v.card;
                o.color = v.color * _BaseColor;
                float4x4 m = GetObjectToWorldMatrix();
                float2 size = max(float2(length(m._m00_m10_m20), length(m._m01_m11_m21)), 0.001);
                o.lie.xy = clamp(size / min(size.x, size.y), 1, 4);
                float2 sun = float2(-0.47, 0.88);
                o.lie.zw = float2(dot(sun, m._m00_m10) / size.x, dot(sun, m._m01_m11) / size.y);
                o.eye = float2(-TransformWorldToView(ws).z, _Soft > 0 ? _Soft : clamp(max(size.x, size.y) * 0.12, 0.05, 5));
                return o;
            }

            float Chance(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
            float Luma(float3 c) { return dot(c, float3(0.2126, 0.7152, 0.0722)); }
            // Another hue at the same brightness; nothing until the stage has said which.
            float3 Toward(float3 c, float3 hue, float k) { float l = Luma(hue); return l > 0.001 ? lerp(c, hue * (Luma(c) / l), k) : c; }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 c = i.color.rgb;
                float2 grain = i.card.xy * i.lie.xy * 0.3 * 256;
                float lod = max(0, 0.5 * log2(max(dot(ddx(grain), ddx(grain)), dot(ddy(grain), ddy(grain))) + 0.0001)) + 1.2;       // a step softer than sharp: it is vapour
                float a = i.color.a * saturate((i.eye.x - _CameraFadeParams.x) * _CameraFadeParams.y);
                if (i.card.w < 0.5)
                {
                    float4 plain = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, i.uv, 0);
                    c *= plain.rgb;
                    a *= plain.a;
                }
                else
                {
                    float2 p = i.card.xy;
                    float seed = i.card.z, t = _Time.y * _Speed;
                    float2 n = p * i.lie.xy * 0.3 + frac(seed * float2(0.381966, 0.618034));
                    // The currents: a broad one, and a lesser one carried by it.
                    float2 w = SAMPLE_TEXTURE2D_LOD(_RoilNoise, sampler_RoilNoise, n * 0.42 + t * float2(0.009, -0.014), 0).ba - 0.5;
                    if (_RoilQuality > 1.5)
                        w += (SAMPLE_TEXTURE2D_LOD(_RoilNoise, sampler_RoilNoise, n * 1.1 + w * 0.25 + 0.37 - t * float2(0.019, 0.013), 0).ba - 0.5) * 0.35;
                    // The shape, folded; it stays inside its own quarter of the sheet, whose edge is clear.
                    float inner = 1 - smoothstep(0.45, 1, length(p) * 0.85);
                    float2 s = clamp(p + w * 0.5 * (0.35 + 0.65 * inner) / i.lie.xy, -0.97, 0.97);
                    float2 cell = floor(saturate(i.uv) * 1.9999);
                    float shape = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, (cell + 0.5 + s * 0.5) * 0.5, 2.5).a;
                    // Heads of billow, always rising.
                    float2 at = n + w * 0.2 - float2(0, 0.022 * t), sun = i.lie.zw;
                    float head = SAMPLE_TEXTURE2D_LOD(_RoilNoise, sampler_RoilNoise, at, lod).r;
                    float lit = 0.5 + 0.16 * dot(p, sun);
                    if (_RoilQuality > 0.5) lit += (head - SAMPLE_TEXTURE2D_LOD(_RoilNoise, sampler_RoilNoise, at + sun * 0.035, lod).r) * 1.6;
                    else lit += (head - 0.5) * 0.5;
                    lit = saturate(lit);
                    shape *= 0.35 + 1.5 * smoothstep(0.12, 0.75, head * 0.75 + shape * 0.45);
                    shape *= 1 - smoothstep(0.8, 1, max(abs(p.x), abs(p.y)));
                    // Its hue wanders across it and with time.
                    if (_Mix > 0.001)
                    {
                        float h = SAMPLE_TEXTURE2D_LOD(_RoilNoise, sampler_RoilNoise, n * 0.4 + t * float2(0.006, 0.004) + float2(0, 0.5), 0).g;
                        c = Toward(c, _RoilHueB.rgb, _Mix * smoothstep(0.45, 0.8, h + 0.12 * sin(t * 0.13 + seed)));
                        c = Toward(c, _RoilHueC.rgb, _Mix * smoothstep(0.45, 0.8, 1 - h + 0.12 * sin(t * 0.09 + seed * 2)));
                    }
                    float grey = Luma(c);
                    c *= (0.42 + 0.95 * lit) * (0.72 + 0.4 * head);
                    c *= 1 + _Pulse * exp(-dot(p, p) * 3) * (0.5 + 0.5 * sin(t * 0.7 + seed * 5));
                    // Lightning somewhere inside: two strokes, seldom, and only in weather.
                    if (_RoilStorm > 0.001)
                    {
                        float beat = _Time.y / 6.5 + seed * 0.37, turn = floor(beat), late = (beat - turn) * 6.5;
                        float2 by = float2(turn, seed);
                        float on = step(Chance(by), _RoilStorm * 0.55);
                        float2 heart = float2(Chance(by + 3.1), Chance(by + 7.7)) * 0.9 - 0.45;
                        float stroke = exp(-late * 6) + 0.7 * step(0.4, late) * exp(-max(late - 0.4, 0) * 5);
                        c += (0.25 + grey) * float3(0.75, 0.88, 1.1) * (on * stroke * exp(-dot(p - heart, p - heart) * 5) * (0.4 + head));
                    }
                    a *= saturate(shape);
                    float behind = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.positionCS)), _ZBufferParams);
                    a *= saturate((behind - i.eye.x) / i.eye.y) * smoothstep(_Near.x, _Near.y, i.eye.x);
                }
                if (_Fogged > 0.5) c = lerp(unity_FogColor.rgb, c, saturate(i.eye.x * unity_FogParams.z + unity_FogParams.w));       // linear fog, as in Skin
                return half4(c, saturate(a));
            }
            ENDHLSL
        }
    }
}
