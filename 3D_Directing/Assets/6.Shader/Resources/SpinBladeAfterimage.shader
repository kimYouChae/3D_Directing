Shader "Effects/SpinBladeAfterimage"
{
 Properties { _Strands ("Blade strands", 2D) = "white" {} }
 SubShader
 {
  Tags { "Queue"="Overlay+2" "RenderType"="Transparent" }
  Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha One
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _Strands;
   float _BladeCore;
   struct v2f { float4 pos:SV_POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
   v2f vert(float4 vertex:POSITION, float4 color:COLOR, float2 uv:TEXCOORD0){
       v2f o; o.pos=UnityObjectToClipPos(vertex); o.color=color; o.uv=uv; return o;
   }
   half4 frag(v2f i):SV_Target { float3 strands = tex2D(_Strands,i.uv).rgb;
       return half4(lerp(strands*2.8, i.color.rgb*1.8, _BladeCore), i.color.a); }
   ENDCG
  }
 }
}
