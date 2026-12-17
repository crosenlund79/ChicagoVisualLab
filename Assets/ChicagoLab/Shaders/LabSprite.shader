Shader "ChicagoLab/Sprite"
{
    // People, cars and props. Painted pictures are filtered as usual. Pixel art keeps square, even pixels at any zoom
    // (each texel is flat, only the last screen pixel between two texels is blended) and takes the light a whole art
    // pixel at a time, in a few steps.
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Lit ("Lit", Float) = 1
        _Pixel ("Pixel art", Float) = 0
        _Keep ("Colour kept in the dark", Float) = 0
        _Lean ("Drawn as if this high (world)", Float) = 0
        _Texel ("World size of an art pixel", Float) = 0.0347
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Destination blend", Float) = 10
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha [_Dst], One OneMinusSrcAlpha
            Cull Off ZWrite Off ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include "LabCommon.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;
            CBUFFER_START(UnityPerMaterial)
                float _Lit, _Pixel, _Keep, _Lean, _Texel, _Dst;
            CBUFFER_END
            struct A { float3 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; };
            V vert(A i)
            {
                V o;
                o.w = TransformObjectToWorld(UnityFlipSprite(i.p, unity_SpriteProps.xy));
                o.p = TransformWorldToHClip(o.w);
                if (_Lean > 0)
                {
                    // somebody close under a wall stands before it, not behind it
                    float4 up = TransformWorldToHClip(o.w + float3(0, 0, -_Lean));
                    o.p.z = up.z / up.w * o.p.w;
                }
                o.uv = i.uv;
                o.c = i.c * unity_SpriteColor;
                return o;
            }
            float4 frag(V i) : SV_Target
            {
                float2 uv = i.uv, at = LbGround(i.w);
                if (_Pixel > 0.5)
                {
                    float2 t = uv * _MainTex_TexelSize.zw, seam = floor(t + 0.5), wide = max(fwidth(t), 1e-4);
                    uv = (seam + clamp((t - seam) / wide, -0.5, 0.5)) * _MainTex_TexelSize.xy;
                    if (_LbNoir.w > 0.5) at += (floor(t) + 0.5 - t) * _Texel;
                }
                float4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv) * i.c;
                if (_Lit < 0.5) return c;
                float4 light = LbLight(at);
                if (_Pixel > 0.5 && _LbNoir.w > 0.5)
                {
                    float lum = max(1e-3, dot(light.rgb, float3(0.3, 0.59, 0.11)));
                    light.rgb *= (floor(lum * 9.0 + 0.5) / 9.0) / lum;
                }
                c.rgb = LbGrade(c.rgb * light.rgb, light.a, _Keep);
                return c;
            }
            ENDHLSL
        }
    }
}
