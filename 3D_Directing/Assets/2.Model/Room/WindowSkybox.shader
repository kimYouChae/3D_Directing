Shader "Room/Window Skybox"
{
    Properties { _Night ("Night", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _Night;
            struct Varyings { float4 position : SV_POSITION; float3 world : TEXCOORD0; };
            Varyings Vert(float3 pos : POSITION)
            {
                Varyings o;
                o.world = TransformObjectToWorld(pos);
                o.position = TransformWorldToHClip(o.world);
                return o;
            }
            float Hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
            float Noise(float2 p)
            {
                float2 cell=floor(p), f=frac(p); f=f*f*(3-2*f);
                return lerp(lerp(Hash(cell),Hash(cell+float2(1,0)),f.x),
                            lerp(Hash(cell+float2(0,1)),Hash(cell+1),f.x),f.y);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 ray=normalize(i.world-_WorldSpaceCameraPos);
                float2 sky=float2(atan2(ray.x,-ray.z),asin(clamp(ray.y,-1,1)));
                float h=saturate((sky.y+.18)*1.6);
                float3 day=lerp(float3(.91,.71,.61),float3(.24,.59,.90),h);
                float3 night=lerp(float3(.18,.13,.32),float3(.014,.025,.10),h);
                float fog=Noise(sky*float2(4,14))+ .32*Noise(sky*float2(11,30));
                float clouds=smoothstep(.65,.84,fog)*smoothstep(-.2,.1,sky.y);
                day=lerp(day,float3(.99,.90,.83),clouds*.75);
                night=lerp(night,float3(.20,.21,.39),clouds*.45);
                float2 tile=sky*53;
                float2 id=floor(tile);
                float2 star=frac(tile)-(.18+.64*float2(Hash(id),Hash(id+89)));
                night+=step(.74,Hash(id+12))*smoothstep(.069,.006,length(star))*smoothstep(-.06,.10,sky.y)*.86;
                float2 moon=sky-float2(.10,.20);
                float crescent=(1-smoothstep(.039,.041,length(moon)))*
                    smoothstep(.033,.035,length(moon-float2(.017,.009)));
                night=lerp(night,float3(1,.86,.66),crescent);
                float3 col=lerp(day,night,_Night);
                float ridge=-.14+.035*sin(sky.x*8)+.022*sin(sky.x*17);
                col=lerp(col,lerp(float3(.46,.54,.70),float3(.082,.084,.19),_Night),1-smoothstep(ridge-.001,ridge+.001,sky.y));
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}
