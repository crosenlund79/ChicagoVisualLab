Shader "ChicagoLab/Rain"
{
    // ChicagoUnity's rain (its ChicagoNoir.shader), on a pane over the view: three depths of drops, splashes on the ground, a
    // thin grey veil. The game mixes it with the finished picture; here it is blended over it, brighter where lamps are.
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            Cull Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "LabCommon.hlsl"
            float4 _LbScreen;       // logical size, splash cell, splash time
            float4 _LbNear, _LbFar; // anchors: near xy, middle zw; far xy, splash zw
            struct A { float3 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A i) { V o; o.p = TransformObjectToHClip(i.p); o.uv = i.uv; return o; }

            float Hash(float2 k, uint salt)
            {
                uint2 q = uint2(k - 1024.0 * floor(k / 1024.0)) + uint2(salt * 7919u, salt * 104729u);
                uint h = (q.x * 1597334677u) ^ (q.y * 3812015801u);
                h ^= h >> 16; h *= 2146121005u; h ^= h >> 15; h *= 2221713035u; h ^= h >> 16;
                return float(h) * (1.0 / 4294967296.0);
            }

            float Drops(float2 p, float2 anchor, float depth, uint layer, float density)
            {
                const float2 cell = float2(12, 110);
                float2 q = p / depth + anchor;
                float col = floor(q.x / cell.x);
                q.y += Hash(float2(col, 3), layer + 1) * cell.y;
                float2 id = float2(col, floor(q.y / cell.y));
                float2 f = q / cell - id;
                if (Hash(id, layer + 11) > density) return 0;
                float x0 = 0.2 + 0.6 * Hash(id, layer + 21);
                float len = (0.46 + 0.24 * _LbRain.y) * (0.75 + 0.5 * Hash(id, layer + 31));
                float t = (f.y - (1.0 - len) * Hash(id, layer + 41)) / len;
                if (t < 0 || t > 1) return 0;
                float w = 0.55 + 0.6 * depth;
                float streak = 1.0 - smoothstep(w, w + 0.9, abs(f.x - x0) * cell.x * depth);
                return streak * (0.3 + 0.7 * t) * smoothstep(0.0, 0.12, t) * smoothstep(1.0, 0.93, t) * (0.55 + 0.45 * Hash(id, layer + 51));
            }

            float4 frag(V i) : SV_Target
            {
                float r = _LbRain.x, heavy = _LbRain.y;
                float2 world = _LbView.xy + i.uv / _LbView.zw;
                if (r < 0.001 || LbIndoors(world)) return 0;
                float2 px = float2(i.uv.x, 1.0 - i.uv.y) * _LbScreen.xy;
                float2 p = float2(px.x - (px.y - 0.5 * _LbScreen.y) * _LbRain.z, px.y);
                float d = r * (0.5 + 0.22 * heavy);
                float a = Drops(p, _LbNear.xy, 1.0, 0, d * 0.8) * 0.9 + Drops(p, _LbNear.zw, 0.72, 1, d) * 0.66 + Drops(p, _LbFar.xy, 0.5, 2, min(d * 1.1, 0.95)) * 0.45;
                float2 s = (px - 0.5 * _LbScreen.xy) / _LbScreen.z + _LbFar.zw;
                float2 sid = floor(s);
                if (Hash(sid, 61) < r * (0.5 + 0.3 * heavy))
                {
                    float ph = frac(_LbScreen.w + Hash(sid, 71));
                    float2 sc = frac(s) - (0.25 + float2(Hash(sid, 81), Hash(sid, 91)) * 0.5);
                    a += smoothstep(0.035, 0.0, abs(length(sc) - ph * 0.22)) * (1.0 - ph) * 0.3;
                }
                // what lies under the drop is taken to be a middling grey in that light
                float3 under = saturate(LbLight(world).rgb * 0.34);
                float lum = dot(under, float3(0.3, 0.59, 0.11));
                float3 col = lerp(float3(0.62, 0.68, 0.8), min(under * 1.6 + 0.3, 1.0), 0.55);
                return float4(col, clamp(a * r * (0.62 - 0.12 * heavy + 1.3 * lum), 0.0, 0.58) + (0.04 + 0.025 * heavy) * r);
            }
            ENDHLSL
        }
    }
}
