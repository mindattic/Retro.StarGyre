// Broken glass (RSG-T253): one sees through a sheet where it is faced square on and not where it is seen edge-on, and what it mirrors is
// worked out, as there is nothing to sample: dark above and below, a bright skyline, a hard sun, and the other sheets lying about.
// Old cracks run through it. It thins away with distance by itself, because it is drawn after the veil.
Shader "StarGyre/Glass"
{
    Properties
    {
        _Tint ("Glass", Color) = (0.1, 0.2, 0.2, 1)
        _High ("Mirrored above", Color) = (0.05, 0.09, 0.12, 1)
        [HDR] _Line ("Skyline", Color) = (0.5, 0.9, 0.9, 1)
        [HDR] _Sun ("Sun", Color) = (3, 3.4, 3.2, 1)
        _SunAt ("Toward the sun", Vector) = (0.1, 0.35, 1, 0)
        _Body ("How much it hides, square on", Range(0, 1)) = 0.14
        _Cracks ("Cracks", Range(0, 1)) = 0.6
        _Size ("Size of a cell between cracks", Float) = 2.4
        _Far ("1: a landmark, which no distance hides", Float) = 0
        _Show ("How much of it shows", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-20" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Glass"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/Resources/Shaders/ShipMirror.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint, _High, _Line, _Sun, _SunAt;
                float _Body, _Cracks, _Size, _Far, _Show;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 at : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; float3 faced : TEXCOORD3; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.at = v.positionOS.xyz;
                o.faced = v.normalOS;
                return o;
            }

            float2 Hash(float2 p) { float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973)); q += dot(q, q.yzx + 33.33); return frac((q.xx + q.yz) * q.zy); }

            // Distance to the nearest line between cells, and which cell this is.
            float3 Cell(float2 p)
            {
                float2 n = floor(p), f = p - n, near = 0, id = 0;
                float best = 8;
                [unroll] for (int j = -1; j <= 1; j++) [unroll] for (int i = -1; i <= 1; i++)
                {
                    float2 g = float2(i, j), r = g + Hash(n + g) - f;
                    float d = dot(r, r);
                    if (d < best) { best = d; near = r; id = n + g; }
                }
                float edge = 8;
                [unroll] for (int k = -1; k <= 1; k++) [unroll] for (int m = -1; m <= 1; m++)
                {
                    float2 g = float2(m, k), r = g + Hash(n + g) - f, d = r - near;
                    if (dot(d, d) > 1e-4) edge = min(edge, dot(0.5 * (near + r), normalize(d)));
                }
                return float3(edge, Hash(id + 17));
            }

            float3 Room(float3 R)
            {
                float3 c = lerp(_High.rgb * 0.3, _High.rgb, smoothstep(-0.5, 0.7, R.y));
                float up = R.y - 0.12 * R.x;
                c += _Line.rgb * (0.75 * exp(-up * up * 90) + 0.16 * exp(-up * up * 7));
                // Other sheets, bright and dark, turned every way.
                float3 s = floor(R * 5 + 0.8 * R.yzx);
                c += _Line.rgb * 0.5 * step(0.86, frac(sin(dot(s, float3(12.99, 78.23, 37.72))) * 43758.5));
                float sun = saturate(dot(R, normalize(_SunAt.xyz)));
                return c + _Sun.rgb * (pow(sun, 420) + 0.1 * pow(sun, 24));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS), N = normalize(i.normalWS), a = abs(i.faced);
                if (dot(N, V) < 0) N = -N;
                float2 p = (a.x > a.y && a.x > a.z ? i.at.zy : a.y > a.z ? i.at.xz : i.at.xy) / _Size;
                float eye = -TransformWorldToView(i.positionWS).z, wide = max(fwidth(p.x) + fwidth(p.y), 1e-4);
                float3 cell = Cell(p);
                // Each piece between the cracks sits a hair out of true, and the whole sheet is a little wavy.
                float hold = _Cracks * saturate(1.4 - wide * 3);
                N = normalize(N + hold * 0.12 * float3(cell.yz - 0.5, 0) + 0.035 * float3(sin(p.y * 2.3 + p.x), cos(p.x * 1.9 - p.y), 0));
                float ndv = saturate(dot(N, V)), fresnel = 0.07 + 0.93 * pow(1 - ndv, 4);
                float crack = hold * smoothstep(0.016 + wide, 0.004, cell.x);
                float3 room = Room(reflect(-V, N));
                float thick = _Body + 0.5 * pow(1 - ndv, 2);       // the slanter one looks, the more glass there is to look through
                float3 c = _Tint.rgb * thick + room * fresnel + _Line.rgb * crack * (0.12 + 0.5 * fresnel);
                float hide = saturate(thick + fresnel * 0.6 + crack * 0.35);
                // The ship, bent by each piece in its own way (RSG-T322).
                [branch] if (_ShipLook.x > 0.001)
                {
                    float4 ship = ShipThrough(i.positionWS, N, 3.2, 0, eye, 0.4) * (0.45 + 0.4 * fresnel);
                    float3 tint = _Tint.rgb / max(max(_Tint.r, _Tint.g), max(_Tint.b, 0.02));
                    c = c * (1 - saturate(ship.a)) + ship.rgb * lerp(1, tint, 0.55);
                    hide = max(hide, saturate(ship.a));
                }
                float fog = saturate(eye * unity_FogParams.z + unity_FogParams.w);
                float show = _Show * lerp(smoothstep(118, 76, eye) * lerp(0.35, 1, fog), 1, _Far);
                return half4(c * show, hide * show);
            }
            ENDHLSL
        }
    }
}
