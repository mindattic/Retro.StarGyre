// The sea, and oil and melt with it (RSG-T303). A grid that stays before the camera while the waves of Ocean.compute slide through it
// with the ground, bent along the rail. Foam where waves fold, currents and ripples from Fluid.compute round the ship, the sky's own
// colours in the surface and light through the crests. The look of foam and of light in the crests follows FFT-Ocean by Ivan
// Pensionerov (gasgiant), MIT: see LICENSE-FFT-Ocean.txt.
Shader "StarGyre/Water"
{
    Properties
    {
        _Deep ("Its colour, looking down into it", Color) = (0.02, 0.06, 0.08, 1)
        _Thin ("Light through a crest", Color) = (0.1, 0.3, 0.3, 1)
        _Foam ("Foam", Color) = (0.7, 0.8, 0.82, 1)
        _Hot ("Melt", Color) = (1, 0.35, 0.05, 1)
        _Shape ("Level, how it curves, half its width, 1 up or -1 overhead", Vector) = (-15, 0, 150, 1)
        _Reach ("From, to, how high a crest may stand, its middle", Vector) = (-1000, 1000, 4, 0)
        _Sea ("Size of the waves, foam from, foam how much, usual crest", Vector) = (1, 0.8, 1, 1)
        _Kind ("Melt, oil, seen from under, stirred by the ship", Vector) = (0, 0, 0, 0)
        _Phase ("Where the three patterns stand, distance flown", Vector) = (0, 0, 0, 0)
        _Lane ("1: a lane that starts at the ship", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Deep, _Thin, _Foam, _Hot;
            float4 _Shape, _Reach, _Sea, _Kind, _Phase;
            float _Lane;
        CBUFFER_END

        TEXTURE2D(_WaterMove0); SAMPLER(sampler_WaterMove0);
        TEXTURE2D(_WaterMove1); SAMPLER(sampler_WaterMove1);
        TEXTURE2D(_WaterMove2); SAMPLER(sampler_WaterMove2);
        TEXTURE2D(_WaterRipple); SAMPLER(sampler_WaterRipple);
        float4 _WaterSizes;     // how wide each of the three patterns is, and how many points across
        float4 _WaterWindow;    // the stirred window: its near left corner as it lies now, and one over its size
        float4 _WaterCells;     // one over its cells, the size of a cell

        // Railscape's path.
        float4 _RailBend[111];
        float4 _RailRide;       // distance flown, camera z, metres between samples
        float2 BendAt(float z)
        {
            float d = clamp((z - _RailRide.y) / max(_RailRide.z, 0.01), 0, 108.99);
            int i = (int)d;
            return lerp(_RailBend[i].xy, _RailBend[i + 1].xy, d - i);
        }
        float2 LaneAt(float z)
        {
            float2 b = BendAt(z);
            return _Lane > 0.5 ? (b - BendAt(0)) * smoothstep(0, 14, z) : b;
        }

        // How much of the stirred window shows here: nothing at its edges.
        float Stirred(float2 at, out float2 uv)
        {
            uv = (at - _WaterWindow.xy) * _WaterWindow.zw;
            float2 e = saturate(min(uv, 1 - uv) * float2(8, 5));
            return e.x * e.y * _Kind.w;
        }

        struct Drop { float3 ws; float2 at; float high; };

        // across: -1 to 1 over the sheet; gap: how far this row stands from the next.
        Drop Lay(float across, float gap, float z0)
        {
            Drop o;
            float z = clamp(z0, _Reach.x, _Reach.y), wide = min(_Shape.z, 34 + 1.25 * max(0, z - _RailRide.y));
            float2 at = float2(_Reach.w + across * wide, z);
            float apart = max(gap, wide * 0.0125);
            // As fine as the grid can carry, and no finer: a wave smaller than its cells would flicker as it slid through.
            float2 lod = log2(max(apart * _WaterSizes.w / _WaterSizes.xy, 1)) + 0.5;
            float3 d = SAMPLE_TEXTURE2D_LOD(_WaterMove0, sampler_WaterMove0, at / _WaterSizes.x + float2(0, _Phase.x), lod.x).xyz
                     + SAMPLE_TEXTURE2D_LOD(_WaterMove1, sampler_WaterMove1, at / _WaterSizes.y + float2(0, _Phase.y), lod.y).xyz;
            d *= _Sea.x;
            float2 uv;
            float near = Stirred(at, uv);
            d.y += near * SAMPLE_TEXTURE2D_LOD(_WaterRipple, sampler_WaterRipple, uv, 0).x;
            d.y = d.y > 0 ? _Reach.z * (1 - exp(-d.y / _Reach.z)) : d.y;      // it can never stand higher than that
            o.high = d.y;
            o.at = at;
            // The sheet's sides stay where they are.
            d.x *= smoothstep(1, 0.9, abs(across));
            o.ws = float3(at.x + d.x, _Shape.x + _Shape.y * at.x * at.x + _Shape.w * d.y, z + d.z);
            o.ws.xy += LaneAt(o.ws.z);
            return o;
        }
        ENDHLSL
        Pass
        {
            Name "Water"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/Resources/Shaders/ShipMirror.hlsl"
            TEXTURE2D(_WaterLean0); SAMPLER(sampler_WaterLean0);
            TEXTURE2D(_WaterLean1); SAMPLER(sampler_WaterLean1);
            TEXTURE2D(_WaterLean2); SAMPLER(sampler_WaterLean2);
            TEXTURE2D(_WaterFlow); SAMPLER(sampler_WaterFlow);
            float4 _WaterZenith;    // the top of the sky

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 at : TEXCOORD0; float3 positionWS : TEXCOORD1; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                Drop d = Lay(v.positionOS.x, v.positionOS.y, v.positionOS.z);
                o.positionWS = d.ws;
                o.positionCS = TransformWorldToHClip(d.ws);
                o.at = float3(d.at, d.high);
                return o;
            }

            float Hash(float2 p) { float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973)); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
            float2 Hash2(float2 p) { float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973)); q += dot(q, q.yzx + 33.33); return frac((q.xx + q.yz) * q.zy); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = p - i;
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }

            // Plates of crust: how far from the crack between the two nearest, and one number for the plate.
            float2 Plates(float2 p)
            {
                float2 cell = floor(p), f = p - cell;
                float a = 9, b = 9, who = 0;
                for (int y = -1; y <= 1; y++)
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 g = float2(x, y), h = Hash2(cell + g);
                        float2 d = g + 0.5 + 0.38 * sin(_Time.y * 0.12 + 6.2831 * h) - f;
                        float far = dot(d, d);
                        if (far < a) { b = a; a = far; who = h.x; }
                        else if (far < b) b = far;
                    }
                return float2(sqrt(b) - sqrt(a), who);
            }

            // What the sky holds that way: the bright band low down, then the dark.
            float3 Sky(float3 r)
            {
                float up = saturate(r.y);
                float3 low = unity_FogColor.rgb * 1.2 + 0.01;
                float3 c = lerp(low, _WaterZenith.rgb, smoothstep(0, 0.62, up));
                return c + low * 0.45 * exp(-up * 14) * saturate(r.z);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 at = i.at.xy, uv;
                float eye = -TransformWorldToView(i.positionWS).z;
                float4 lean = SAMPLE_TEXTURE2D(_WaterLean0, sampler_WaterLean0, at / _WaterSizes.x + float2(0, _Phase.x));
                lean += SAMPLE_TEXTURE2D(_WaterLean1, sampler_WaterLean1, at / _WaterSizes.y + float2(0, _Phase.y));
                lean += SAMPLE_TEXTURE2D(_WaterLean2, sampler_WaterLean2, at / _WaterSizes.z + float2(0, _Phase.z)) * saturate(1.3 - eye / 90);
                lean *= _Sea.x;
                float2 slope = lean.xy / max(1 + lean.zw, 0.35);

                float near = Stirred(at, uv);
                float2 flow = 0;
                float stirred = 0;
                [branch] if (near > 0.002)
                {
                    float2 e = _WaterCells.xy;
                    float2 lap = float2(
                        SAMPLE_TEXTURE2D_LOD(_WaterRipple, sampler_WaterRipple, uv + float2(e.x, 0), 0).x - SAMPLE_TEXTURE2D_LOD(_WaterRipple, sampler_WaterRipple, uv - float2(e.x, 0), 0).x,
                        SAMPLE_TEXTURE2D_LOD(_WaterRipple, sampler_WaterRipple, uv + float2(0, e.y), 0).x - SAMPLE_TEXTURE2D_LOD(_WaterRipple, sampler_WaterRipple, uv - float2(0, e.y), 0).x);
                    slope += near * lap / (2 * _WaterCells.z);
                    float4 f = SAMPLE_TEXTURE2D_LOD(_WaterFlow, sampler_WaterFlow, uv, 0);
                    flow = f.xy * near;
                    stirred = f.z * near;
                }

                // Everything is worked out for a sheet that lies below, and one overhead is turned over for it.
                float up = _Shape.w;
                float3 N = normalize(float3(-slope.x, 1, -slope.y));
                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                V.y *= up;
                V.y = max(V.y, 0.02);
                Light key = GetMainLight();
                float3 L = normalize(float3(key.direction.x, abs(key.direction.y), key.direction.z));
                float lit = saturate(dot(N, L));
                float3 day = key.color.rgb * lit + SampleSH(float3(N.x, N.y * up, N.z));
                float crest = saturate(0.5 + 0.5 * i.at.z / max(_Sea.w, 0.05));
                // What lies ahead is the bright part of every sky: its light comes at you over the water and through the backs of the waves.
                const float3 Ahead = float3(0.13, 0.33, 0.935);
                float2 ground = at + float2(0, _Phase.w);

                float fold = 0;
                [branch] if (_Sea.z > 0.001 || _Kind.x > 0.5)
                    fold = SAMPLE_TEXTURE2D(_WaterMove0, sampler_WaterMove0, at / _WaterSizes.x + float2(0, _Phase.x)).w
                         + SAMPLE_TEXTURE2D(_WaterMove1, sampler_WaterMove1, at / _WaterSizes.y + float2(0, _Phase.y)).w
                         + SAMPLE_TEXTURE2D(_WaterMove2, sampler_WaterMove2, at / _WaterSizes.z + float2(0, _Phase.z)).w - 2;

                float3 c;
                [branch] if (_Kind.x > 0.5)
                {
                    // Melt: dark plates of skin with the heat in the cracks between them, torn wider where it stretches and where it is struck.
                    float2 p = ground * 0.16 + 0.5 * (float2(Noise(ground * 0.23), Noise(ground * 0.23 + 40)) - 0.5) + slope * 0.6 - flow * 0.04;
                    float2 big = Plates(p), small = Plates(p * 2.7 + 11);
                    float soft = fwidth(p.x) + fwidth(p.y), wide = 0.03 + 0.07 * Noise(ground * 0.07 + 7) + 0.15 * saturate(fold - 1) + 0.25 * stirred;
                    float fade = 1 / (1 + 5 * soft);
                    float crack = smoothstep(wide + soft, wide * 0.25, big.x) * fade + 0.3 * smoothstep(wide * 0.8 + soft * 2.7, 0, small.x) * fade;
                    float pool = smoothstep(0.66, 0.92, Noise(ground * 0.055 + 3) + 0.3 * (big.y - 0.5));       // here the skin has gone
                    float heat = saturate(crack * 0.66 + pool * (0.3 + 0.35 * Noise(ground * 0.6 + 5)) + 0.5 * stirred * (0.4 + 0.6 * Noise(ground * 1.3)) + 0.1 * Noise(ground * 1.7));
                    float3 skin = _Deep.rgb * (0.4 + 0.8 * big.y) * (day + 0.15) * (0.7 + 0.6 * Noise(ground * 2.3));
                    float3 fire = _Hot.rgb * heat * (0.3 + 0.8 * heat) + float3(0.25, 0.28, 0.12) * _Hot.rgb * heat * heat * heat;
                    c = skin * (1 - heat) + fire;
                }
                else [branch] if (_Kind.z > 0.5)
                {
                    // The surface from underneath: straight up you see out through it, aslant only the deep mirrored; waves gather the light.
                    float ndv = saturate(dot(N, V)), window = smoothstep(0.2, 0.72, ndv + 0.12 * (crest - 0.5));
                    float gather = saturate(-(lean.z + lean.w) * 1.6), net = gather * gather;
                    c = lerp(_Deep.rgb, _Thin.rgb, 0.22 + 0.78 * window) * (0.75 + 0.5 * crest) + _Thin.rgb * net * (0.35 + 0.9 * window) + _Foam.rgb * 0.5 * stirred;
                }
                else
                {
                    // A back slope that a flat grid lets you see edge on is turned to face you, or it would mirror the dark top of the sky.
                    N = normalize(N + V * max(0, 0.06 - dot(N, V)));
                    float ndv = saturate(dot(N, V)), back = 1 - ndv, back2 = back * back;
                    // Far waves too fine to draw still lean every way, so the far sea is less of a mirror than a flat one.
                    float rough = saturate(eye / 150), mirror = 0.02 + 0.98 * back2 * back2 * back / (1 + 1.6 * rough * _Sea.x);
                    float3 R = reflect(-V, N);
                    R.y = abs(R.y);
                    float through = saturate(dot(-V, normalize(Ahead + N * 0.45)));
                    through *= through * through;
                    float3 body = _Deep.rgb * (0.55 + 0.75 * day) + _Thin.rgb * crest * crest * (0.16 + 0.9 * through + 0.18 * lit);
                    c = lerp(body, Sky(R), mirror);
                    float3 H = normalize(Ahead + V);
                    float shine = pow(saturate(dot(N, H)), lerp(110, 36, rough));
                    c += (unity_FogColor.rgb * 1.1 + 0.03) * shine * lerp(0.5, 0.32, rough);
                    float3 H2 = normalize(L + V);
                    c += key.color.rgb * pow(saturate(dot(N, H2)), 180) * 0.35;

                    // Oil lies in films of colour, broken by the swell.
                    [branch] if (_Kind.y > 0.01)
                    {
                        float film = Noise(ground * 0.05 + slope * 0.5) + 0.5 * Noise(ground * 0.17 + flow * 0.1 + 20) + 0.25 * crest;
                        float3 band = 0.5 + 0.5 * cos(6.2831 * (film * 2.6 + ndv + float3(0, 0.33, 0.67)));
                        c += band * (unity_FogColor.rgb * 0.8 + 0.02) * _Kind.y * smoothstep(0.7, 1.1, film) * (0.12 + 0.38 * back2);
                    }

                    // The ship in it (RSG-T322): strongest in oil, and where the water is seen aslant; the swell breaks it up.
                    [branch] if (_ShipLook.x > 0.001)
                    {
                        float4 ship = ShipUnder(i.positionWS, slope * float2(1, up), up, eye, 0.6 + 1.2 * rough);
                        ship *= lerp(0.5, 0.85, _Kind.y) + 0.4 * mirror;
                        c = c * (1 - saturate(ship.a)) + ship.rgb * lerp(1, saturate(_Thin.rgb * 1.5 + 0.35), 0.5);
                    }

                    // Foam, thick at first and then in lace. It rides with the water.
                    float cover = saturate((_Sea.y - fold) * 1.5) * _Sea.z;
                    cover = saturate(cover + stirred);
                    [branch] if (cover > 0.01)
                    {
                        float2 g = ground - flow * 0.12;
                        float fine = saturate(eye / 70);
                        float lace = 0.5 * Noise(g * 0.9) + 0.3 * lerp(Noise(g * 2.9 + 5), 0.5, fine) + 0.2 * lerp(Noise(g * 8.1 + 9), 0.5, saturate(eye / 38));
                        float thick = min(cover, 0.8), foam = smoothstep(1 - thick, 1.35 - thick, lace + 0.22);
                        // Holes open in it, and it is shaded by its own froth: never a flat white patch.
                        foam *= 1 - 0.75 * smoothstep(0.5, 0.78, Noise(g * 1.7 + 13)) * (1 - fine);
                        float3 white = _Foam.rgb * (0.3 + 0.6 * day) * (0.45 + 0.95 * lace);
                        c = lerp(c, white, foam * (0.55 + 0.45 * cover));
                    }
                }
                float fog = saturate(eye * unity_FogParams.z + unity_FogParams.w);      // the game only uses linear fog
                return half4(lerp(unity_FogColor.rgb, max(c, 0), fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(float4 p : POSITION) : SV_POSITION { return TransformWorldToHClip(Lay(p.x, p.y, p.z).ws); }
            half Frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
