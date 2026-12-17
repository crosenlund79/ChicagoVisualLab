#ifndef CHICAGO_LAB_INCLUDED
#define CHICAGO_LAB_INCLUDED
// The game's light: colour * (the hour's tint + every lamp), in gamma space, then the selective-colour noir grade.
// ChicagoUnity grades the finished picture; here each surface grades itself with the same formula.

TEXTURE2D(_LbLight); SAMPLER(sampler_LbLight);   // rgb: light, a: how much of it comes from lamps
float4 _LbView;     // world rect on the ground: x, y (bottom left), 1/width, 1/height
float4 _LbEye;      // camera centre (world), eye height, lamp factor
float4 _LbRoof;     // light on roofs
float4 _LbNoir;     // colour left in the dark, strength, how much bright things keep, pixel light (0 or 1)
float4 _LbRooms[16]; // the opened houses (world, min and max): no rain or fog falls there
float _LbRoomCount;
float4 _LbRain;     // strength, downpour, slant

bool LbIndoors(float2 p)
{
    for (int i = 0; i < (int)_LbRoomCount; i++)
        if (p.x > _LbRooms[i].x && p.y > _LbRooms[i].y && p.x < _LbRooms[i].z && p.y < _LbRooms[i].w) return true;
    return false;
}

// Where a raised point is seen against the ground.
float2 LbGround(float3 w)
{
    return _LbEye.xy + (w.xy - _LbEye.xy) * (_LbEye.z / max(_LbEye.z + w.z, 0.2 * _LbEye.z));
}

float4 LbLight(float2 ground)
{
    return SAMPLE_TEXTURE2D_LOD(_LbLight, sampler_LbLight, (ground - _LbView.xy) * _LbView.zw, 0);
}

float3 LbGrade(float3 c, float lamps, float keep)
{
    c = saturate(c);
    float lum = dot(c, float3(0.299, 0.587, 0.114)), lit = saturate(lamps * 1.6);
    float sat = lerp(_LbNoir.x, 1.0, lit * lit * (3.0 - 2.0 * lit));
    sat = max(max(sat, keep), smoothstep(0.42, 0.78, max(c.r, max(c.g, c.b))) * _LbNoir.z);
    float3 grey = lum * lerp(float3(0.93, 0.98, 1.08), 1.0, sat);
    return lerp(c, lerp(grey, c, sat), _LbNoir.y);
}

float LbHash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
float LbNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    return lerp(lerp(LbHash(i), LbHash(i + float2(1, 0)), f.x), lerp(LbHash(i + float2(0, 1)), LbHash(i + 1), f.x), f.y);
}
#endif
