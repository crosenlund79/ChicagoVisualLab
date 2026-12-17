Shader "ChicagoLab/World"
{
    // Ground, walls and roofs: real geometry under a straight-down perspective camera.
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        [Enum(Street,0,Roof,1,Unlit,2)] _Lit ("Lit by", Float) = 0
        [Enum(Always,0,Lamps,1)] _Glow ("Shines", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Destination blend", Float) = 10
        [Enum(Off,0,On,1)] _Write ("Depth write", Float) = 0
        _Path ("Path mask", 2D) = "black" {}
        _Second ("Path", 2D) = "white" {}
        _Blend ("Grass and path", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha [_Dst], One OneMinusSrcAlpha
            Cull Off ZWrite [_Write] ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "LabCommon.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_Path); SAMPLER(sampler_Path);
            TEXTURE2D(_Second); SAMPLER(sampler_Second);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float _Lit, _Glow, _Dst, _Write, _Blend;
            CBUFFER_END
            struct A { float3 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float2 m : TEXCOORD1; };
            struct V { float4 p : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; float2 m : TEXCOORD2; };
            V vert(A i)
            {
                V o;
                o.w = TransformObjectToWorld(i.p);
                o.p = TransformWorldToHClip(o.w);
                o.uv = i.uv; o.m = i.m; o.c = i.c;
                if (_Glow > 0.5) o.c.a *= _LbEye.w;
                return o;
            }
            float4 frag(V i) : SV_Target
            {
                float4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                if (_Blend > 0.5)
                {
                    // a lawn: large slow changes of tone, and gravel paths with ragged, trodden edges
                    float2 q = i.w.xy;
                    float slow = LbNoise(q * 0.23) * 0.6 + LbNoise(q * 0.71 + 7) * 0.4, fine = LbNoise(q * 5.5) * 0.6 + LbNoise(q * 13.0) * 0.4;
                    c.rgb *= 0.82 + 0.42 * slow;
                    c.rgb = lerp(c.rgb, c.rgb * float3(1.28, 1.12, 0.72), smoothstep(0.55, 0.85, LbNoise(q * 0.42 + 31)) * 0.55);
                    float path = SAMPLE_TEXTURE2D(_Path, sampler_Path, i.m).r + (fine - 0.5) * 0.30;
                    float3 g = SAMPLE_TEXTURE2D(_Second, sampler_Second, i.uv * 2).rgb * (0.86 + 0.24 * slow);
                    c.rgb = lerp(c.rgb, c.rgb * float3(0.86, 0.72, 0.58), smoothstep(0.24, 0.5, path));
                    c.rgb = lerp(c.rgb, g, smoothstep(0.47, 0.56, path));
                }
                c *= i.c;
                if (_Lit > 1.5) return c;
                float4 light = LbLight(LbGround(i.w));
                if (_LbRain.x > 0.01 && _Lit < 0.5 && i.w.z > -0.04 && !LbIndoors(i.w.xy))
                {
                    // wet ground: darker, and the lamps lie on it in broken sheets
                    float pool = smoothstep(0.46, 0.78, LbNoise(i.w.xy * 0.55 + 3) * 0.7 + LbNoise(i.w.xy * 2.1) * 0.3);
                    c.rgb *= 0.80 - 0.14 * pool;
                    c.rgb += light.rgb * light.a * (0.035 + 0.10 * pool) * (0.75 + 0.5 * LbNoise(i.w.xy * float2(9, 3) + _LbRain.w));
                }
                c.rgb = _Lit < 0.5 ? LbGrade(c.rgb * light.rgb, light.a, 0) : LbGrade(c.rgb * _LbRoof.rgb, 0, 0);
                return c;
            }
            ENDHLSL
        }
    }
}
