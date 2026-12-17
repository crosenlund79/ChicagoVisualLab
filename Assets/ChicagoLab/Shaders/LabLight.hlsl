#ifndef CHICAGO_LAB_LIGHT_INCLUDED
#define CHICAGO_LAB_LIGHT_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct A { float3 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
struct V { float4 p : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
V vert(A i)
{
    V o;
    o.p = float4(i.p.xy * 2 - 1, 0.5, 1);
    #if UNITY_UV_STARTS_AT_TOP
    o.p.y = -o.p.y;
    #endif
    o.c = i.c; o.uv = i.uv;
    return o;
}
#endif
