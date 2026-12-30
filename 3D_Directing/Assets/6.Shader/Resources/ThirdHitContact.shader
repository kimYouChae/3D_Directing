Shader "Effects/ThirdHitContact"
{
    SubShader
    {
        Tags { "Queue"="Overlay+3" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest Always Blend One One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "ImpactStar.cginc"
            float4 _Phase;
            half4 frag(v2f_img i) : SV_Target
            {
                float2 p = i.uv-.5;
                float halfLength = lerp(.30,.48,_Phase.z);
                float taper = saturate(1-abs(p.x)/halfLength);
                float width = lerp(.010,.002,_Phase.y)*taper;
                float d = abs(p.y)/max(.0003,width);
                float3 cutLight = (float3(.95,.28,1)*exp2(-d*d*.45)+2.6*exp2(-d*d*5))*taper*(1-.9*_Phase.z)*(1-_Phase.w);
                float flash = pow(1-_Phase.y,3);
                float2 q = float2(.91*p.x+.41*p.y,-.41*p.x+.91*p.y)/max(.08,flash);
                float2 starUV = q/.196;
                float star = ImpactStarMask(starUV,16,.27,0);
                float warm = smoothstep(-.75,.75,starUV.x+starUV.y);
                float3 mid = lerp(float3(.98,.26,.65),float3(1,.63,.20),warm);
                float3 rim = lerp(float3(.49,.10,1),float3(1,.28,.035),warm);
                float3 light = cutLight + flash*(2.4*star*ImpactStarColor(length(starUV),mid,rim)
                    + ImpactNeonCore(length(starUV),mid)
                    + float3(.8,.22,1)*exp2(-65*length(q)));
                for(int j=0;j<9;j++){
                    float a=j*2.39996+.4;
                    float2 dir=float2(cos(a),sin(a));
                    float2 r=p-dir*(.012+_Phase.x*(.12+.12*frac(j*.618)));
                    float2 spark=float2(dot(r,dir)*130,dot(r,float2(-dir.y,dir.x))*650);
                    light+=lerp(float3(1,.30,.10),float3(.48,.38,1),frac(j*.43))*2*exp2(-dot(spark,spark))*flash;
                }
                return half4(light,0);
            }
            ENDCG
        }
    }
}
