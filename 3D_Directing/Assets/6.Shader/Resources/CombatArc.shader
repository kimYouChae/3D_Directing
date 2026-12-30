Shader "Effects/CombatArc"
{
    Properties
    {
        [HideInInspector] _ArcZTest ("Depth test", Float) = 8
        _ThirdArcTexture ("Third swing", 2D) = "black" {}
        _Inner ("Inner pink", Color) = (1, .760784, .92549, 1)
        _Body ("Body", Color) = (1, .309804, .721569, 1)
        _Edge ("Outer glow", Color) = (.541176, .360784, 1, 1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        ZTest [_ArcZTest]
        Blend SrcAlpha One
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct Output { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
            float _Reveal, _Fade, _Intensity; float4 _Inner, _Body, _Edge;
            float _ScreenDiagonal, _ThirdNeon, _Width, _CoreHDR, _BodyHDR, _Filaments, _Spacing;
            float4 _Core, _OriginalEdge;
            float4 _Contact;
            float4 _BladeEdges[66];
            sampler2D _ThirdArcTexture;
            Output vert(Input i)
            {
                Output o;
                o.vertex = UnityObjectToClipPos(i.vertex);
                if (_ThirdNeon > .5)
                {
                    int k = (int)round(saturate(i.uv.x)*32)*2;
                    float3 world = lerp(_BladeEdges[k].xyz, _BladeEdges[k+1].xyz, i.uv.y);
                    o.vertex = mul(UNITY_MATRIX_VP, float4(world,1));
                }
                else if (_ScreenDiagonal > .5)
                {
                    float4 center = mul(UNITY_MATRIX_VP, float4(_Contact.xyz, 1));
                    float aspect = _ScreenParams.x / _ScreenParams.y;
                    bool horizontal = _ScreenDiagonal > 1.5;
                    float slope = horizontal ? 0 : .77;
                    float along = (i.uv.x - .5) * (horizontal ? .89 : 1.42);
                    float width = (i.uv.y - .5) * (horizontal ? .068 : .13) * _Width * sin(i.uv.x * 3.14159);
                    float2 offset = float2(along + width*slope/aspect, -along*slope*aspect + width);
                    offset.y *= _ProjectionParams.x;
                    o.vertex = center;
                    o.vertex.xy += offset * center.w;
                }
                o.uv = i.uv;
                return o;
            }
            half4 frag(Output i) : SV_Target
            {
                if (_ThirdNeon > .5)
                {
                    float v = i.uv.y;
                    float3 strands = tex2D(_ThirdArcTexture, i.uv).rgb;
                    float inner = 1-smoothstep(.40,.76,v);
                    float3 rim = lerp(float3(.22,.06,.92), float3(1,.18,.09), i.uv.x);
                    rim = lerp(rim, strands, .48);
                    float3 band = lerp(rim * _BodyHDR, float3(1,.95,1) * _CoreHDR, inner);
                    float feather = smoothstep(0,.12,v)*(1-smoothstep(.92,1,v));
                    return half4((band + .18*strands)*_Intensity, feather*_Fade);
                }
                float across = saturate(i.uv.y);
                float along = saturate(i.uv.x);
                float diagonal = step(.5, _ScreenDiagonal);
                float axis = lerp(.44, .50, diagonal);
                float d = across-axis;
                // A narrow hot filament inside a broad, low-energy penumbra.
                float core = exp2(-d*d*2500);
                float inner = exp2(-d*d*110);
                float halo = exp2(-d*d*19);
                float feather = smoothstep(0,.11,across)*(1-smoothstep(.80,1,across));
                float contact = exp2(-30*(along-.5)*(along-.5));
                float tail = exp2(-3.8*max(0,_Reveal-along));
                float energy = lerp(.22 + .90*tail, .16+.92*contact, diagonal);
                float tips = smoothstep(0,.12,along)*(1-smoothstep(.9,1,along));
                float3 radiance = _CoreHDR * _Core.rgb * core*float3(3.4,3.4,3.4)
                    + _BodyHDR * inner*(_Inner.rgb*.38+_Body.rgb*.87)
                    + _BodyHDR * halo*lerp(_Body.rgb,_Edge.rgb,smoothstep(.04,.30,abs(d)))*lerp(.95,.64,diagonal);
                float drawn = diagonal > .5 ? 1 : 1-smoothstep(_Reveal,_Reveal+.015,along);
                for (int j=1; j<=3; j++)
                {
                    if (j > _Filaments) break;
                    float offset = (j==2 ? -1 : j==3 ? 2 : 1) * _Spacing;
                    float center = (_ThirdNeon>.5 ? .57 : axis) + offset;
                    radiance += _Core.rgb * _CoreHDR * exp2(-4200*(across-center)*(across-center)) * .9;
                }
                return half4(radiance*_Intensity, feather*tips*energy*_Fade*drawn);
            }
            ENDCG
        }
    }
}
