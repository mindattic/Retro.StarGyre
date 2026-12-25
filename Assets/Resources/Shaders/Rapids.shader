// White water in a channel (RSG-T253): dark and quick, with foam drawn out into long torn streaks along the way it runs, thickest
// against the banks and down the backs of the waves. The streaks are worked out here and slide faster than the ground does.
Shader "StarGyre/Rapids"
{
    Properties
    {
        _Deep ("Water", Color) = (0.02, 0.04, 0.06, 1)
        _Sky ("What it mirrors", Color) = (0.2, 0.3, 0.4, 1)
        _Foam ("Foam", Color) = (0.6, 0.75, 0.85, 1)
        _Run ("How much faster than the ground", Float) = 11
        _Bank ("Half the channel's width", Float) = 20
        _Level ("Its level", Float) = -16.4
        _Ride ("1: a strip that slides along the rail", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Deep, _Sky, _Foam;
            float _Run, _Bank, _Level, _Ride;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "Rapids"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            // Railscape's path, undone so that the streaks keep to the channel.
            float4 _RailBend[111];
            float4 _RailRide;       // distance flown, camera z, metres between samples
            float2 BendAt(float z)
            {
                float d = clamp((z - _RailRide.y) / max(_RailRide.z, 0.01), 0, 108.99);
                int i = (int)d;
                return lerp(_RailBend[i].xy, _RailBend[i + 1].xy, d - i);
            }

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 at : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                float2 bend = BendAt(v.positionOS.z) * _Ride;
                o.at = float3(v.positionOS.x - bend.x, v.positionOS.z + _RailRide.x + _Time.y * _Run, v.positionOS.y - bend.y - _Level);
                return o;
            }

            float Hash(float2 p) { float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973)); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = p - i;
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.at.xy;
                float eye = -TransformWorldToView(i.positionWS).z, wide = length(float2(ddx(p.x), ddy(p.x)));
                // The threads of the current wander, and all the streaks with them.
                float x = p.x + 3.4 * (Noise(p * float2(0.11, 0.045)) - 0.5) + 1.1 * (Noise(p * float2(0.42, 0.13) + 9) - 0.5);
                float broad = Noise(float2(x * 0.9, p.y * 0.04)), thin = Noise(float2(x * 2.6 + 17, p.y * 0.1)), fine = lerp(Noise(float2(x * 7.5 + 5, p.y * 0.33)), 0.5, saturate(wide * 5));
                float bubble = lerp(Noise(p * float2(8, 3) + 60), 0.5, saturate(wide * 5));
                float streak = 0.46 * broad + 0.33 * thin + 0.21 * fine;
                float torn = Noise(p * float2(0.13, 0.03) + 40), bank = smoothstep(_Bank - 5, _Bank, abs(p.x));
                float least = lerp(0.7, 0.5, torn) - 0.2 * bank - 0.05 * saturate(i.at.z);
                float foam = smoothstep(least, least + 0.17, streak) * (0.5 + 0.5 * bubble);

                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS), N = normalize(normalize(i.normalWS) + float3(0.9 * (thin - 0.5) + 0.5 * (fine - 0.5), 0, 0.25 * (broad - 0.5)));
                float mirror = 0.05 + 0.95 * pow(1 - saturate(dot(V, N)), 4);
                float3 c = _Deep.rgb * (0.65 + 0.7 * broad) + _Sky.rgb * mirror * 0.55;
                c = lerp(c, _Foam.rgb * (0.55 + 0.45 * saturate(N.y) + 0.12 * i.at.z), foam);
                float fog = saturate(eye * unity_FogParams.z + unity_FogParams.w);      // the game only uses linear fog
                return half4(lerp(unity_FogColor.rgb, c, fog), 1);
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
            float4 Vert(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half Frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
