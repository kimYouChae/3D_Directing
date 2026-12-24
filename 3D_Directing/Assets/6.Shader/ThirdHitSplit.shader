Shader "Effects/ThirdHitSplit"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            float _MikuSplitAmount;
            float _MikuSplitProgress;
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float aspect = _ScreenParams.x / _ScreenParams.y;
                float2 p = (uv - 0.5) * float2(aspect, 1);
                #if UNITY_UV_STARTS_AT_TOP
                p.y = -p.y;
                #endif
                float2 tangent = normalize(float2(0.268, 1.0)); // 15 degrees from vertical
                float2 normal = float2(-tangent.y, tangent.x);
                float d = dot(p, normal);
                float gap = 0.004 * _MikuSplitAmount;
                if (abs(d) < gap)
                {
                    float reach = lerp(.025, .53, 1 - pow(1 - saturate(_MikuSplitProgress), 3));
                    float taper = saturate((reach - abs(dot(p, tangent))) * 70);
                    float width = max(1.2 / _ScreenParams.y, gap * .35);
                    float core = (1 - smoothstep(0, width, abs(d))) * taper;
                    float rim = (1 - smoothstep(0, width * .65, abs(d - gap * .7))) * taper;
                    float3 color = float3(.035, .025, .03) + core + rim * float3(.9, .65, .32);
                    return half4(color, 1);
                }
                float2 shift = sign(d) * (normal * gap - tangent * 0.037 * _MikuSplitAmount);
                #if UNITY_UV_STARTS_AT_TOP
                shift.y = -shift.y;
                #endif
                float2 source = uv - shift / float2(aspect, 1);
                if (any(source < 0) || any(source > 1)) return half4(0.035, 0.025, 0.03, 1);
                return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, source);
            }
            ENDHLSL
        }
    }
}
