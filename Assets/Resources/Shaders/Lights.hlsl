// How a place lights what stands in it (RSG-T323), set by Lighting.cs for every shader at once. No keywords: a strength of 0 is a branch
// not taken, so no variant has to survive the build.
#ifndef STARGYRE_LIGHTS
#define STARGYRE_LIGHTS

float4 _Shade;                                      // shadows; how far from the rail a wall still throws one; lamps lit; glints
float4 _AroundSky, _AroundMid, _AroundGround;       // light from above, level and below; w is 1 once they are set
float4 _FillFrom, _FillLight;                       // the soft light opposite the key
float4 _LampAt[8], _LampLight[8];                   // fire, guns and blasts: where and 1 / reach squared; colour

half3 Around(float3 n)
{
    half3 c = lerp(_AroundMid.rgb, n.y > 0 ? _AroundSky.rgb : _AroundGround.rgb, abs(n.y));
    return c + (1 - _AroundMid.a) * 0.36;
}

// 1 in the light, 0 behind something.
half InSun(float3 at, float2 pixel)
{
    half s = SampleMainLightRealtimeShadow(TransformWorldToShadowCoord(at, false), at, false, pixel);
    return lerp(s, 1, GetMainLightShadowFade(at));
}

// Light from things: soft, round, and nothing at all past its reach. glint is their shine on the surface.
half3 Lamps(float3 at, float3 n, float3 v, half gloss, inout half3 glint)
{
    half3 sum = 0;
    float3 mirror = reflect(-v, n);
    int count = (int)_Shade.z;
    [loop] for (int k = 0; k < count; k++)
    {
        float3 to = _LampAt[k].xyz - at;
        float dd = dot(to, to), near = saturate(1 - dd * _LampAt[k].w);
        [branch] if (near > 0)
        {
            to *= rsqrt(max(dd, 1e-4));
            half3 c = _LampLight[k].rgb * (near * near);
            sum += c * saturate(dot(n, to) * 0.75 + 0.25);
            glint += c * pow(saturate(dot(mirror, to)), exp2(3 + gloss * 5)) * gloss;
        }
    }
    return sum;
}

// What a smooth surface shows of the place round it, most of it at a shallow angle: this is what tells plate, ice and hide from sand.
half3 Sheen(float3 n, float3 v, half gloss)
{
    float edge = pow(saturate(1 - dot(n, v)), 4);
    return Around(reflect(-v, n)) * (gloss * (0.1 + 0.9 * edge)) + _AroundSky.rgb * (edge * 0.3 * saturate(n.y * 0.6 + 0.4));
}
#endif
