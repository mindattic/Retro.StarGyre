// An enemy shot (RSG-T266): a white-hot heart in a ragged, burning shell with a soft glow, and a tail along its flight. Both cards
// turn to the camera by themselves. uv is the place on the card; uv2.x is 0 for the head and 1 for the tail.
Shader "StarGyre/EnemyBolt"
{
    Properties
    {
        [HDR] _BaseColor ("Colour", Color) = (1, 0.25, 0.55, 1)
        _Head ("Half the head's card", Float) = 0.95
        _Tail ("Length and half width of the tail", Vector) = (2.6, 0.3, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+5" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "EnemyBolt"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor, _Tail;
                float _Head;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float2 part : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 part : TEXCOORD1; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 at = TransformObjectToWorld(float3(0, 0, 0));
                float size = length(TransformObjectToWorldDir(float3(1, 0, 0), false));
                float3 along = TransformObjectToWorldDir(float3(0, 0, 1)), side = cross(along, normalize(_WorldSpaceCameraPos - at));
                float seen = length(side);          // a shot coming straight at you shows no tail
                float3 p = v.part.x < 0.5
                    ? at + (UNITY_MATRIX_V[0].xyz * v.uv.x + UNITY_MATRIX_V[1].xyz * v.uv.y) * (_Head * size)
                    : at - along * (v.uv.y * _Tail.x * size) + side / max(seen, 0.001) * (v.uv.x * _Tail.y * size);
                o.positionCS = TransformWorldToHClip(p);
                o.uv = v.uv;
                o.part = float3(v.part.x, saturate(seen * 3), dot(at.xy, float2(0.37, 0.61)));
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                if (i.part.x > 0.5)
                {
                    float across = saturate(1 - abs(i.uv.x)), back = saturate(1 - i.uv.y);
                    float burn = 0.55 + 0.45 * Noise(float2(i.uv.x * 2, i.uv.y * 5 + t * 14) + i.part.z);
                    return half4(_BaseColor.rgb * (across * across * back * back * burn * 0.8 * i.part.y), 0);
                }
                float d = length(i.uv);
                float rag = Noise(i.uv * 5 + float2(t * 5, -t * 6.3) + i.part.z) - 0.5;
                float core = smoothstep(0.36, 0.14, d + rag * 0.08), shell = smoothstep(0.58, 0.34, d + rag * 0.26);
                float glow = pow(saturate(1 - d), 2.4);
                float3 c = _BaseColor.rgb * (shell * (1 - 0.5 * core) + glow * 0.45) + float3(1, 0.93, 0.97) * (core * 2.4);
                return half4(c, shell * 0.9);
            }
            ENDHLSL
        }
    }
}
