Shader "Directing/ClearCutSilhouette" {
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
  Pass {
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct V { float4 p:POSITION; float3 n:NORMAL; };
   struct F { float4 p:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; };
   F vert(V v){F f;f.world=TransformObjectToWorld(v.p.xyz);f.p=TransformWorldToHClip(f.world);f.normal=TransformObjectToWorldNormal(v.n);return f;}
   half4 frag(F f):SV_Target {float facing=abs(dot(normalize(f.normal),GetWorldSpaceNormalizeViewDir(f.world)));return half4(lerp(float3(.025,.018,.04),float3(1,1,1),1-smoothstep(.15,.32,facing)),1);}
   ENDHLSL
  }
 }
}
