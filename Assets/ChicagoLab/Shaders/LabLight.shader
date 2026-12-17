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
            #include "LabLight.hlsl"
            float4 frag(V i) : SV_Target
            {
                float d = length(i.uv);
                float a = d < 0.25 ? lerp(1.0, 0.62, d * 4.0) : d < 0.6 ? lerp(0.62, 0.16, (d - 0.25) / 0.35) : 0.16 * saturate((1.0 - d) / 0.4);
                return i.c * a;
            }
            ENDHLSL
        }
        Pass
        {
            // an opened room: the street's light stays out of it
            Blend One Zero
            Cull Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "LabLight.hlsl"
            float4 frag(V i) : SV_Target { return i.c; }
            ENDHLSL
        }
    }
}
