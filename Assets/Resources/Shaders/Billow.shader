// Walls, beds and pillars of dust in the nebulas (RSG-T289): solid to look at, but never still. The mesh brings a tone from
// dark to light in uv.x, as DreamPlace paints it; heads of billow boil up over that with a lit side and a dark one, the whole
// face swells and sinks a little, and its outline softens into the haze. Not lit, and so nothing the ship can strike.
Shader "StarGyre/Billow"
{
    Properties
    {
        _BaseMap ("Tones, dark to light", 2D) = "white" {}
        _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        _Strength ("How strongly it boils", Range(0, 1.5)) = 1
        _Swell ("How far it swells", Float) = 0.45
        _Head ("Size of the heads", Float) = 21
        _Mix ("How far its colour wanders", Range(0, 1)) = 0.35
        _Ride ("1: a strip that slides along the rail", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float _Strength, _Swell, _Head, _Mix, _Ride;
        CBUFFER_END
        TEXTURE2D(_RoilNoise); SAMPLER(sampler_RoilNoise);

        // Railscape's path, undone for strips that are moved along it, as in Skin.
        float4 _RailBend[111];
        float4 _RailRide;
        float2 BendAt(float z)
        {
            float d = clamp((z - _RailRide.y) / max(_RailRide.z, 0.01), 0, 108.99);
            int i = (int)d;
            return lerp(_RailBend[i].xy, _RailBend[i + 1].xy, d - i);
        }

        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
        // The place in the dust, and the point swollen out along its normal.
        void Swollen(Attributes v, out float3 at, out float3 ws)
        {
            at = v.positionOS.xyz;
            if (_Ride > 0.5) { at.xy -= BendAt(at.z); at.z += _RailRide.x; }
            float2 q = float2(at.x + at.y * 0.7, at.z + at.y * 0.4) * 0.021;
            float n = SAMPLE_TEXTURE2D_LOD(_RoilNoise, sampler_RoilNoise, q + _Time.y * float2(0.011, -0.016), 1).g - 0.5;
            ws = TransformObjectToWorld(v.positionOS.xyz + v.normalOS * (n * 2 * _Swell));
        }
        ENDHLSL
        Pass
        {
            Name "Billow"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            float4 _RoilHueB, _RoilHueC;
            float _RoilStorm, _RoilQuality;
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 at : TEXCOORD1; float3 n : TEXCOORD2; float3 ws : TEXCOORD3; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                Swollen(v, o.at, o.ws);
                o.positionCS = TransformWorldToHClip(o.ws);
                o.uv = v.uv;
                o.n = v.normalOS;
                return o;
            }

            float Heads(float3 p, float3 w)
            {
                return SAMPLE_TEXTURE2D(_RoilNoise, sampler_RoilNoise, p.zy).r * w.x + SAMPLE_TEXTURE2D(_RoilNoise, sampler_RoilNoise, p.xz).r * w.y
                     + SAMPLE_TEXTURE2D(_RoilNoise, sampler_RoilNoise, p.xy).r * w.z;
            }
            float Luma(float3 c) { return dot(c, float3(0.2126, 0.7152, 0.0722)); }
            float3 Toward(float3 c, float3 hue, float k) { float l = Luma(hue); return l > 0.001 ? lerp(c, hue * (Luma(c) / l), k) : c; }

            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                float3 n = normalize(i.n + 0.00001), w = abs(n);
                w = w * w * w;
                w /= w.x + w.y + w.z + 0.0001;
                float2 broad = float2(i.at.x + i.at.y * 0.7, i.at.z + i.at.y * 0.4) * 0.017;
                float3 flow = SAMPLE_TEXTURE2D_LOD(_RoilNoise, sampler_RoilNoise, broad + t * float2(0.012, 0.007), 0).bga;
                float3 p = (i.at + (flow - 0.5) * 9) / max(_Head, 1) + float3(0.004, -0.021, 0.006) * t;
                float head = Heads(p, w), lit = head - 0.5;
                if (_RoilQuality > 0.5) lit = (head - Heads(p + float3(-0.42, 0.78, -0.46) * 0.045, w)) * 1.7;
                float tone = i.uv.x + _Strength * (0.3 * lit + 0.26 * (head - 0.5));
                float3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, float2(clamp(tone, 0.01, 0.99), i.uv.y)).rgb * _BaseColor.rgb;
                float hue = flow.y;
                c = Toward(c, _RoilHueB.rgb, _Mix * smoothstep(0.5, 0.85, hue + 0.12 * sin(t * 0.11)));
                c = Toward(c, _RoilHueC.rgb, _Mix * smoothstep(0.5, 0.85, 1 - hue + 0.12 * sin(t * 0.08 + 2)));
                if (_RoilStorm > 0.001)
                {
                    // Sheet lightning behind the heads, one stretch of the wall at a time.
                    float beat = t / 5.5 + floor(i.at.z / 60) * 0.37, late = frac(beat) * 5.5, on = step(frac(sin(floor(beat) * 78.233) * 43758.5453), _RoilStorm * 0.5);
                    float along = frac(i.at.z / 60) - 0.5;
                    c += (0.1 + c) * float3(0.8, 0.95, 1.2) * (on * exp(-late * 5) * exp(-along * along * 26) * head);
                }
                float eye = -TransformWorldToView(i.ws).z;
                float3 view = GetWorldSpaceNormalizeViewDir(i.ws);
                float rim = 1 - saturate(abs(dot(TransformObjectToWorldNormal(n), view)));
                c = lerp(c, unity_FogColor.rgb * 1.15, rim * rim * rim * 0.3);
                c = lerp(unity_FogColor.rgb, c, saturate(eye * unity_FogParams.z + unity_FogParams.w));
                return half4(max(c, 0), 1);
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
            float4 Vert(Attributes v) : SV_POSITION { float3 at, ws; Swollen(v, at, ws); return TransformWorldToHClip(ws); }
            half Frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
