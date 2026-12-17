Shader "Hidden/ChicagoLab/Light"
{
    // Adds one soft light to the light field, with the game's falloff. Positions are 0..1 across the view.
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend One One
            Cull Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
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
            float4 frag(V i) : SV_Target
            {
                float d = length(i.uv);
                float a = d < 0.25 ? lerp(1.0, 0.62, d * 4.0) : d < 0.6 ? lerp(0.62, 0.16, (d - 0.25) / 0.35) : 0.16 * saturate((1.0 - d) / 0.4);
                return i.c * a;
            }
            ENDHLSL
        }
    }
}
