// The barrel roll's charge as a battery in the ship's wings (RSG-T304): three cells to a wing, filled from the hull outward, dark
// while they are empty and a steady blue when all are full. Drawn over the hull's own mesh, in the ship's own measures.
Shader "StarGyre/ShipCharge"
{
    Properties
    {
        _Fill ("Charged, 0 to 1", Float) = 0
        _Lit ("Ready, 0 to 1", Float) = 0
        _Flash ("Just filled, 0 to 1", Float) = 0
        _Denied ("Asked for too soon, 0 to 1", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "ShipCharge"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Fill, _Lit, _Flash, _Denied;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float3 at : TEXCOORD0; };
            Varyings Vert(float4 p : POSITION)
            {
                Varyings o;
                o.at = p.xyz;
                o.positionCS = TransformObjectToHClip(p.xyz);
                return o;
            }
            // The wing as ShipModel builds it: from 0.5 out to 1.3, its edges at x.
            static const float Root = 0.5, Tip = 1.3, Cells = 3;
            half4 Frag(Varyings i) : SV_Target
            {
                float x = abs(i.at.x), out01 = (x - Root) / (Tip - Root);
                clip(min(out01, 1 - out01));
                float lead = x < 1.02 ? lerp(0.26, 0.5, saturate((x - 0.5) / 0.52)) : lerp(0.5, 0.78, (x - 1.02) / 0.32);
                float trail = x < 0.62 ? lerp(-0.6, -0.52, (x - 0.5) / 0.12) : x < 1.02 ? lerp(-0.52, -0.06, (x - 0.62) / 0.4) : lerp(-0.06, 0.34, (x - 1.02) / 0.32);
                float cell = out01 * Cells, n = floor(cell), f = frac(cell);
                float2 edge = float2(min(f, 1 - f) * (Tip - Root) / Cells, min(lead - i.at.y, i.at.y - trail)) - 0.035;       // a frame of bare hull round each
                float soft = max(fwidth(x), fwidth(i.at.y));
                float inside = saturate(min(edge.x, edge.y) / max(soft, 1e-4) + 0.5);
                float full = saturate(_Fill * Cells - n);        // this cell's own charge
                float charged = step(0.999, full);
                float level = step(f, full);                     // the one that is filling fills outward
                float3 c = lerp(float3(0.004, 0.012, 0.03), float3(0.05, 0.5, 0.85), level * lerp(0.55, 1, charged));
                c = lerp(c, float3(0.1, 0.62, 2.3), _Lit);
                c += float3(1.1, 1.9, 2.6) * _Flash;
                c = lerp(c, float3(2.4, 0.12, 0.08), _Denied);
                return half4(c, 0.94) * inside;
            }
            ENDHLSL
        }
    }
}
