// The face of a star seen from close over it (RSG-T229): bright grains with dark lanes between them, each swelling and sinking
// in its own time, wider brighter patches drifting under them, spots with combed edges, and a blaze toward the horizon where the
// surface is seen edge-on. The grains are worked out here, fixed to the ground, so the mesh can stay coarse. The same shader
// draws the limb at the end of the world; there uv is where on the ground each point stands for. It also draws a whole star seen
// from far off: a disc whose uv is each point's way from the middle, in metres over the star's own surface.
Shader "StarGyre/StarSurface"
{
    Properties
    {
        _Lane ("Lanes", Color) = (0.35, 0.07, 0.02, 1)
        _Grain ("Grains", Color) = (0.95, 0.5, 0.14, 1)
        _Hot ("Hearts of the grains", Color) = (1, 0.86, 0.5, 1)
        [HDR] _Blaze ("Edge-on", Color) = (2.4, 1.9, 1.2, 1)
        _Size ("Size of a grain", Float) = 1.25
        _Bend ("How the ground falls away to the sides", Float) = 0.0045
        _Period ("The spots come round again", Float) = 110
        _SpotA ("Spot: x, z, radius", Vector) = (0, 0, 0, 0)
        _SpotB ("Spot: x, z, radius", Vector) = (0, 0, 0, 0)
        _SpotC ("Spot: x, z, radius", Vector) = (0, 0, 0, 0)
        _Edge ("1: the limb, placed by its uv", Float) = 0
        _Haze ("Share of the fog it takes", Range(0, 1)) = 0.35
        _Ride ("1: a strip that slides along the rail", Float) = 0
        _Ball ("A star seen whole: its radius, or 0", Float) = 0
        _Shown ("0: lost in the haze", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-50" "RenderType" = "Opaque" }
        Pass
        {
            Name "StarSurface"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Lane, _Grain, _Hot, _Blaze, _SpotA, _SpotB, _SpotC;
                float _Size, _Bend, _Period, _Edge, _Haze, _Ride, _Ball, _Shown;
            CBUFFER_END
            // Railscape's path, undone so that the grains stay put on the ground.
            float4 _RailBend[111];
            float4 _RailRide;       // distance flown, camera z, metres between samples
            float2 BendAt(float z)
            {
                float d = clamp((z - _RailRide.y) / max(_RailRide.z, 0.01), 0, 108.99);
                int i = (int)d;
                return lerp(_RailBend[i].xy, _RailBend[i + 1].xy, d - i);
            }

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 at : TEXCOORD0; float3 positionWS : TEXCOORD1; float rim : TEXCOORD2; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                float2 p = v.positionOS.xz;
                p.x -= BendAt(p.y).x * _Ride;
                p = lerp(p, float2(v.positionOS.x, 128 + v.uv.x), _Edge);
                p.y += _RailRide.x;
                if (_Ball > 0) p = v.uv;
                o.at = p;
                o.rim = v.uv.y * _Edge;
                return o;
            }

            float2 Hash2(float2 p) { float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973)); q += dot(q, q.yzx + 33.33); return frac((q.xx + q.yz) * q.zy); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = p - i;
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash2(i).x, Hash2(i + float2(1, 0)).x, f.x), lerp(Hash2(i + float2(0, 1)).x, Hash2(i + 1).x, f.x), f.y);
            }

            // Cells that wander: x how far inside its cell a point is (0 on a lane), y the cell's own number.
            float2 Cells(float2 p, float t)
            {
                float2 home = floor(p);
                float near = 9, next = 9, id = 0;
                for (int y = -1; y <= 1; y++)
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 c = home + float2(x, y), h = Hash2(c);
                        float d = length(c + 0.5 + 0.38 * sin(t * (0.6 + 0.5 * h.y) + 6.2832 * h) - p);
                        if (d < near) { next = near; near = d; id = h.x; }
                        else next = min(next, d);
                    }
                return float2(next - near, id);
            }

            // x how dark, y how far along the combed edge
            float2 Spot(float2 p, float3 s)
            {
                float2 d = float2(p.x - s.x, (frac((p.y - s.y) / _Period + 0.5) - 0.5) * _Period / 0.8);
                float r = length(d) / max(s.z, 0.01), a = atan2(d.y, d.x);
                float comb = Noise(float2(a * 11 + 40, r * 1.5)) * 0.7 + Noise(float2(a * 27 + 90, r * 3)) * 0.3;
                r += (comb - 0.5) * 0.16;
                float core = smoothstep(0.56, 0.44, r), skirt = smoothstep(1.06, 0.9, r);
                return float2(max(core, skirt * (0.4 + 0.4 * comb)), skirt) * step(0.02, s.z);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Time.y, eye = -TransformWorldToView(i.positionWS).z;
                float2 p = i.at;
                // The ground curls the grains out of round, in large and in small.
                float2 q = p / _Size, curl = float2(Noise(q * 0.7), Noise(q * 0.7 + 31)) - 0.5, ripple = float2(Noise(q * 3.1 + 7), Noise(q * 3.1 + 53)) - 0.5;
                float2 bent = q + 0.9 * curl + 0.3 * ripple;
                float wide = max(length(ddx(p)), length(ddy(p)));       // metres to a pixel
                float2 fine = Cells(bent, t * 0.55), small = Cells(bent * 2.7 + 11, t * 0.9), big = Cells(p / (_Size * 6) + 17 + 0.5 * curl, t * 0.13);
                // Soft: a lane is only where two grains sink against each other, and small ones ride on the large.
                float body = 1 - exp(-fine.x * (1 + 7 * fine.x)), chip = 1 - exp(-small.x * (1.5 + 14 * small.x));
                float beat = 0.5 + 0.5 * sin(t * 0.8 + fine.y * 40);
                float grain = 0.12 + body * (0.36 + 0.56 * fine.y * (0.7 + 0.3 * beat)) + 0.2 * (chip - 0.6) * body + 0.1 * (Noise(q * 6 + t * 0.2) - 0.5);
                float far = smoothstep(0.22, 0.75, wide / _Size);
                grain = lerp(grain, 0.56, far);
                // Wider cells and slow drifts, which are all that is left of it far off.
                float field = 0.75 * smoothstep(0, 0.4, big.x) + 0.25 * big.y, drift = Noise(p * float2(0.035, 0.03) + t * 0.03);
                float heat = grain * (0.74 + 0.3 * field) + 0.28 * (drift - 0.5) + 0.08 * (field - 0.6) * far;

                float2 s = max(Spot(p, _SpotA.xyz), max(Spot(p, _SpotB.xyz), Spot(p, _SpotC.xyz)));
                heat = heat * (1 - 0.94 * s.x) + 0.1 * s.y * (1 - s.x);
                heat = max(heat, 0);

                float3 c = lerp(_Lane.rgb, _Grain.rgb, smoothstep(0.06, 0.56, heat));
                c = lerp(c, _Hot.rgb, smoothstep(0.46, 0.9, heat));
                c *= 1 - 0.75 * s.x * smoothstep(0.7, 1, s.x);
                // Brighter as it turns away: with distance, to the sides, and most along the very edge.
                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS), N = normalize(float3(2 * _Bend * p.x, 1, 0));
                float turned = lerp(saturate(1 - dot(V, N)), 0.81, _Edge);
                float rim = max(smoothstep(0.72, 1, turned) * 0.5 + 0.22 * smoothstep(60, 150, eye), i.rim);
                if (_Ball > 0) rim = 0.8 * smoothstep(0.5, 1, 1 - cos(min(length(i.at) / _Ball, 1.5708)));
                c = lerp(c, _Blaze.rgb * (0.86 + 0.28 * heat), saturate(rim) * (1 - 0.7 * s.x));
                float fog = saturate(eye * unity_FogParams.z + unity_FogParams.w);      // the game only uses linear fog
                c = lerp(unity_FogColor.rgb, c, lerp(1, fog, _Haze));
                return half4(lerp(unity_FogColor.rgb, c, _Shown), 1);
            }
            ENDHLSL
        }
    }
}
