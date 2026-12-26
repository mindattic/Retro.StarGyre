// The ship in water, polished floors, ice and glass (RSG-T322). World/ShipMirror.cs takes one small picture of the ship as the camera
// sees it, and everything that shows the ship looks it up here. Needs Core.hlsl before it.
#ifndef STARGYRE_SHIP_MIRROR
#define STARGYRE_SHIP_MIRROR

TEXTURE2D(_ShipPicture); SAMPLER(sampler_ShipPicture);
float4 _ShipAt;         // the ship's place, which is the picture's middle, and one over the picture's width there
float4 _ShipLook;       // how much of it shows (0: there is no picture), and how many of its points a pixel covers one unit away

// xy: a place level with the ship. spread: how much larger than life. The colour is already multiplied by how much is covered (w).
float4 ShipPicture(float2 xy, float spread, float lod)
{
    float2 uv = (xy - _ShipAt.xy) * _ShipAt.w / spread + 0.5, e = min(uv, 1 - uv);
    return min(SAMPLE_TEXTURE2D_LOD(_ShipPicture, sampler_ShipPicture, uv, lod), 2.5) * saturate(min(e.x, e.y) * 8);
}

// Where the line of sight to a point passes the ship.
float2 ShipLevel(float3 ws)
{
    float3 eye = _WorldSpaceCameraPos.xyz, to = ws - eye;
    return eye.xy + to.xy * (_ShipAt.z - eye.z) / max(to.z, 0.5);
}

float ShipBlur(float eye, float blur) { return max(blur, log2(max(eye * _ShipLook.y, 1))); }

// In a level surface; up is 1 for one below the ship and -1 for one above. A true mirror image would lie below the picture's edge, as
// far under the water as the ship is over it, so this one hangs closer: just under the ship when it is low, further off as it climbs.
float4 ShipUnder(float3 ws, float2 slope, float up, float eye, float blur)
{
    float over = (_ShipAt.y - ws.y) * up, much = _ShipLook.x * saturate(1 - (over - 5) / 16) * step(0, over);
    float2 q = ShipLevel(ws);
    float gap = 1 + 0.8 * max(0, _ShipAt.y * up + 8);
    q = float2(q.x + slope.x * 1.4, _ShipAt.y - ((q.y - _ShipAt.y) * up + gap) * up + slope.y * 2.6);
    return ShipPicture(q, 1.15, ShipBlur(eye, blur)) * much;
}

// Through a facet: its lean pushes the picture aside, each colour by a little more than the last. again: a cut stone throws the ship
// from face to face inside, so that it is met with again beside where it should be, fainter the further off.
float4 ShipThrough(float3 ws, float3 N, float bend, float again, float eye, float blur)
{
    float2 q = ShipLevel(ws) + N.xy * bend - _ShipAt.xy, split = N.xy * 0.16;
    float much = _ShipLook.x * saturate(1 - (ws.z - 8) / 60) * lerp(1, saturate(1.1 - length(q) / 6.5) * 0.7, again), lod = ShipBlur(eye, blur);
    q -= 5.5 * round(q / 5.5) * again;
    q += _ShipAt.xy;
    float4 g = ShipPicture(q, 1.7, lod);
    g.r = ShipPicture(q - split, 1.7, lod).r;
    g.b = ShipPicture(q + split, 1.7, lod).b;
    return g * much;
}

// Either, by which way the surface faces, laid over its colour.
float3 ShipOn(float3 c, float3 ws, float3 N, float eye, float3 tint, float much, float bend, float blur)
{
    float level = smoothstep(0.9, 0.98, abs(N.y));
    float4 s = 0;
    [branch] if (level < 0.99) s += ShipThrough(ws, N, bend, 1, eye, blur) * (1 - level);
    [branch] if (level > 0.01) s += ShipUnder(ws, N.xz, N.y < 0 ? -1 : 1, eye, blur) * level;
    s *= much;
    tint = lerp(1, tint / max(max(tint.r, tint.g), max(tint.b, 0.02)), 0.55);
    return c * (1 - saturate(s.a)) + s.rgb * tint;
}
#endif
