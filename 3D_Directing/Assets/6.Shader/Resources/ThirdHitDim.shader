Shader "Effects/ThirdHitDim"
{
    SubShader
    {
        Tags { "Queue"="Overlay+1" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask RGB
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float _Opacity;
            float4 vert(float4 vertex : POSITION) : SV_POSITION { return float4(vertex.xy, 0.5, 1); }
            half4 frag() : SV_Target { return half4(0, 0, 0, _Opacity); }
            ENDCG
        }
    }
}
