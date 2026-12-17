Shader "ChicagoLab/Mist"
{
    // Low drifting mist, or a room's smoke: two layers of slow noise, lit by whatever lamp it drifts past.
    Properties { _Tone ("Colour and thickness", Color) = (0.7,0.76,0.86,0.3) _Scale ("Scale", Float) = 0.16 _Indoors ("Smoke in a room", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            Cull Off ZWrite Off ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "LabCommon.hlsl"
            float _LbTime;
            CBUFFER_START(UnityPerMaterial)
                float4 _Tone;
                float _Scale, _Indoors;
            CBUFFER_END
            struct A { float3 p : POSITION; float4 c : COLOR; };
            struct V { float4 p : SV_POSITION; float4 c : COLOR; float3 w : TEXCOORD0; };
            V vert(A i) { V o; o.w = TransformObjectToWorld(i.p); o.p = TransformWorldToHClip(o.w); o.c = i.c; return o; }
            float4 frag(V i) : SV_Target
            {
                if (_Indoors < 0.5 && LbIndoors(LbGround(i.w))) discard;
                float2 q = i.w.xy * _Scale;
                float n = LbNoise(q + float2(_LbTime * 0.05, 0)) * 0.55 + LbNoise(q * 2.3 + float2(-_LbTime * 0.06, _LbTime * 0.03)) * 0.3 + LbNoise(q * 5.1 + _LbTime * 0.05) * 0.15;
                float a = smoothstep(0.34, 0.82, n) * _Tone.a * i.c.a;
                float4 light = LbLight(LbGround(i.w));
                return float4(saturate(_Tone.rgb * (0.35 + light.rgb * 0.75)), a);
            }
            ENDHLSL
        }
    }
}
