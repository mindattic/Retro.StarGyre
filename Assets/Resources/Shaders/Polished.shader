// Metal that mirrors what stands round it (RSG-T229, T230): the balls of the bearing and the bell of the Great Horn. There is
// nothing to sample, so the room is worked out: dark above and below, a bright skyline, two rows of lamps running along the way,
// light ahead, and the worn tracks of the floor. Wear turns with the thing; what it mirrors does not, and that is what shows it turn.
Shader "StarGyre/Polished"
{
    Properties
    {
        _BaseColor ("Metal", Color) = (0.6, 0.6, 0.62, 1)
        _High ("Room above", Color) = (0.1, 0.11, 0.14, 1)
        _Low ("Room below", Color) = (0.05, 0.05, 0.06, 1)
        [HDR] _Line ("Skyline", Color) = (0.7, 0.8, 0.9, 1)
        [HDR] _Lamp ("Lamps", Color) = (1, 0.7, 0.4, 1)
        [HDR] _Ahead ("Light ahead", Color) = (0.5, 0.5, 0.5, 1)
        _LampAt ("Lamps, angle from overhead", Float) = 0.6
        _LampWide ("Lamps, width", Float) = 0.09
        _Tracks ("Tracks in the floor", Float) = 0
        _Wear ("Wear", Range(0, 1)) = 0.3
        _Scratch ("Scratches across x, along y and z, per unit", Vector) = (70, 3, 3, 0)
        _Patch ("Patches of wear, per unit", Float) = 3
        _Throat ("Darkening by the depth in uv.y", Float) = 0
        _Haze ("Share of the fog it takes", Range(0, 1)) = 1
        _Rim ("How far it whitens at its rim", Float) = 0.6
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _High, _Low, _Line, _Lamp, _Ahead, _Scratch;
            float _LampAt, _LampWide, _Tracks, _Wear, _Patch, _Throat, _Haze, _Rim;
        CBUFFER_END
        float4 _RailRide;       // distance flown, camera z, metres between samples
        ENDHLSL
        Pass
        {
            Name "Polished"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Assets/Resources/Shaders/ShipMirror.hlsl"
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 at : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; float deep : TEXCOORD3; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.at = v.positionOS.xyz;
                o.deep = v.uv.y;
                return o;
            }

            float Hash(float3 p) { p = frac(p * float3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return frac((p.x + p.y) * p.z); }
            float Noise(float3 p)
            {
                float3 i = floor(p), f = p - i;
                f = f * f * (3 - 2 * f);
                return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            float3 Room(float3 R, float dull)
            {
                float3 c = lerp(_Low.rgb, _High.rgb, smoothstep(-0.2 - dull, 0.3 + dull, R.y));
                float up = R.y + 0.05, sharp = 0.0016 + dull * dull * 0.12;
                c += _Line.rgb * exp(-up * up / sharp) * (0.04 / sqrt(sharp));
                float girth = max(length(R.xy), 0.04), along = R.z / girth;
                float off = atan2(abs(R.x), R.y) - _LampAt, wide = _LampWide * _LampWide + dull * dull * 0.25;
                float beat = along * 0.8 + _RailRide.x * 0.012, b = frac(beat), soft = 0.05 + dull * 0.3 + fwidth(along) * 0.8;
                float row = lerp(smoothstep(0, soft, b) * smoothstep(0.62 + soft, 0.62, b), 0.6, saturate(soft * 1.6 - 0.4));
                c += _Lamp.rgb * exp(-off * off / wide) * row * exp(-abs(along) * 0.45) * (_LampWide / sqrt(wide));
                c += _Ahead.rgb * pow(saturate(R.z), 5);
                float below = saturate(-R.y * 4) * saturate(1 - 0.6 * fwidth(R.x / min(R.y, -0.05) * 2.2));
                c += _Tracks * _Line.rgb * below * pow(abs(cos(R.x / min(R.y, -0.05) * 2.2)), lerp(20, 4, saturate(dull * 2)));
                return c;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS), N = normalize(i.normalWS);
                float eye = -TransformWorldToView(i.positionWS).z;
                float worn = smoothstep(0.42, 0.75, 0.6 * Noise(i.at * _Patch + 7) + 0.4 * Noise(i.at * _Patch * 2.7 + 3));
                float3 s = i.at * _Scratch.xyz;
                float fine = saturate(1.4 - 1.6 * length(fwidth(s))), hair = lerp(0.5, Noise(s + 19), fine), gouge = fine * smoothstep(0.86, 0.95, Noise(s * 0.45 + 5));
                float dull = saturate(0.03 + _Wear * (0.12 + 0.5 * worn + 0.2 * hair));
                float3 X = normalize(GetObjectToWorldMatrix()._m00_m10_m20);
                N = normalize(N + X * ((hair - 0.5) * 0.1 * _Wear + gouge * 0.12 * _Wear));
                float3 R = reflect(-V, N);
                float edge = pow(1 - saturate(dot(N, V)), 5);
                float3 metal = lerp(_BaseColor.rgb, 1, _Rim * edge);
                float3 c = metal * Room(R, dull);
                [branch] if (_ShipLook.x > 0.001) c = ShipOn(c, i.positionWS, N, eye, metal, 0.7 * (1 - dull), 2.6, 0.5 + 4 * dull);       // the ship (RSG-T322)
                // Where it is worn some of the light only scatters.
                float3 wash = lerp(_Low.rgb, _High.rgb, 0.5 + 0.5 * N.y) + 0.12 * _Lamp.rgb * saturate(0.4 + 0.6 * N.y);
                c = lerp(c, _BaseColor.rgb * wash * 1.6, dull * 0.6) * (1 - 0.5 * gouge) * (0.88 + 0.24 * hair);
                c *= lerp(1, 0.03, _Throat * smoothstep(0.1, 0.95, i.deep));
                float fog = saturate(eye * unity_FogParams.z + unity_FogParams.w);      // the game only uses linear fog
                c = lerp(unity_FogColor.rgb, c, lerp(1, fog, _Haze));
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
            float4 Vert(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half Frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
