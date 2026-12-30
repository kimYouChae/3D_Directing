Shader "Effects/CombatHitCross"
{
    Properties
    {
        [PerRendererData] _MainTex ("Cross", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        ZTest LEqual
        Blend One One
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment frag
            #include "UnitySprites.cginc"
            #include "ImpactStar.cginc"
            float _SecondHit;
            float _CoreHDR, _Rays, _Variation, _GlowSize, _Sparks;
            float4 _GlowColor;
            half4 frag(v2f i) : SV_Target
            {
                float2 p = i.texcoord * 2 - 1;
                float r = length(p);
                float count = max(4,2*round(_Rays*.5)) * (1+_SecondHit);
                float age = sqrt(saturate(1-i.color.a));
                float mask = ImpactStarMask(p,count,.24,_Variation,age);
                float3 mid = lerp(float3(1,.66,.17),float3(.33,.85,1),_SecondHit);
                float3 rim = lerp(float3(1,.19,.025),float3(.19,.23,1),_SecondHit);
                float3 starLight = mask * ImpactStarColor(r,mid,rim) + ImpactNeonCore(r,mid)
                    + mid*ImpactFlecks(p*lerp(1,.55,age),age);
                float halo = _GlowSize>0 ? exp2(-8*r*r/max(.0001,_GlowSize*_GlowSize)) : 0;
                float sparks = 0;
                for (int j=0; j<(int)_Sparks; j++)
                {
                    float angle = j*2.39996+.6;
                    float2 pos = float2(cos(angle),sin(angle))*(.42+.45*frac(j*.618+.3));
                    sparks += 1-smoothstep(.007,.034,length(p-pos));
                }
                return half4((starLight*_CoreHDR + _GlowColor.rgb*(halo+sparks))*i.color.a,0);
            }
            ENDCG
        }
    }
}
