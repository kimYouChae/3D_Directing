Shader "Effects/Red Eye Flash"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+50" "RenderType"="Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ColorMask RGB
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Rays, _Lights, _Tail;
            CBUFFER_END
            struct Attributes { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.position = TransformObjectToHClip(input.position.xyz);
                o.uv = input.uv * 2.0 - 1.0;
                return o;
            }
            float Lance(float2 p, float length, float width)
            {
                if (min(length, width) <= 0.00001) return 0;
                float along = saturate(1.0 - abs(p.x) / length);
                float edge = width * along * along;
                float aa = max(fwidth(p.y), 0.0001);
                return along * saturate((edge - abs(p.y)) / aa + .5) * saturate(edge / aa);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.uv;
                float h = Lance(p, _Rays.x, _Rays.y);
                float v = Lance(p.yx, _Rays.z, _Rays.w);
                float tail = Lance(p, _Tail.x, _Tail.y) * _Tail.z;
                float radius = length(p);
                float core = pow(saturate(1-radius/max(_Lights.x,.00001)), 2) * _Lights.y;
                float halo = pow(saturate(1-radius/max(_Lights.z,.00001)), 3) * _Lights.w;
                float3 red = float3(1,.003,.008);
                float3 rgb = red * (2.8 * max(h,v) + halo + 1.7 * tail) + core * float3(1,.88,.86);
                // Attenuate the backdrop under the blades so red survives pale fur.
                float coverage = saturate((max(h,v) + tail) * 2.5 + halo * .35);
                return half4(rgb * _Tail.w, coverage * saturate(_Tail.w));
            }
            ENDHLSL
        }
    }
}
