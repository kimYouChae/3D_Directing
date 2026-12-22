Shader "Opening/Monitor Light Burst"
{
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+50" "RenderType"="Transparent" }
  Pass
  {
   Blend One One
   Cull Off ZWrite Off ZTest LEqual
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   float4 _RayColor, _Shape, _Light;
   struct Input { float3 root:POSITION; float2 uv:TEXCOORD0; float4 seed:COLOR; };
   struct Output { float4 position:SV_POSITION; float2 uv:TEXCOORD0; float seed:TEXCOORD1; };
   Output vert(Input v)
   {
    Output o;
    float3 root = TransformObjectToWorld(v.root);
    float3 radial = TransformObjectToWorldDir(float3(v.root.xy,0));
    float3 eye = GetWorldSpaceNormalizeViewDir(root);
    float3 screenDir = radial - eye * dot(radial,eye);
    if(dot(screenDir,screenDir)<.0001) screenDir = UNITY_MATRIX_I_V[0].xyz;
    screenDir = normalize(screenDir);
    float3 side = normalize(cross(eye,screenDir));
    float scale = length(TransformObjectToWorldDir(float3(1,0,0),false));
    float seed = v.seed.r;
    float lengthAtTip = _Shape.x * _Shape.w * lerp(.74,1.22,seed);
    float width = (_Shape.y * lerp(.13,1,_Shape.w) + lengthAtTip * _Shape.z * v.uv.y) * lerp(.74,1.14,frac(seed*7));
    float bend = sin(_Light.w + seed*24) * _Light.z * v.uv.y * width * .22;
    o.position = TransformWorldToHClip(root + scale*(screenDir*lengthAtTip*v.uv.y + side*(v.uv.x*width+bend)));
    o.uv=v.uv; o.seed=seed; return o;
   }
   half4 frag(Output i):SV_Target
   {
    float edge = 1-smoothstep(1-max(.02,_Light.y),1,abs(i.uv.x));
    float tip = 1-smoothstep(.48,1,i.uv.y);
    float noise = 1+_Light.z*.16*sin(i.uv.y*12+i.seed*36+_Light.w);
    float core = pow(saturate(1-abs(i.uv.x)),4);
    return half4(lerp(_RayColor.rgb, _RayColor.rgb+float3(.12,.14,.18),core) *
      (edge*tip*noise*_Light.x*lerp(.68,1.12,i.seed)*(.6+.4*core)),0);
   }
   ENDHLSL
  }
 }
}
