Shader "Room/Chair sightline"
{
 Properties {
    _BaseColor("Base", Color) = (1,1,1,1)
    _1st_ShadeColor("Shade", Color) = (.8,.8,.9,1)
    _BaseColor_Step("Step", Float) = .58
    _BaseShade_Feather("Feather", Float) = .1
 }
 SubShader {
    Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
    Pass {
        Tags { "LightMode"="UniversalForwardOnly" }
        HLSLPROGRAM
        #pragma vertex Vert
        #pragma fragment Frag
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
        half4 _BaseColor, _1st_ShadeColor;
        float _BaseColor_Step, _BaseShade_Feather;
        CBUFFER_END
        float4 _ChairHead, _ChairChest;
        float _ChairFade;
        struct Input { float3 vertex : POSITION; float3 normal : NORMAL; };
        struct Output { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; };
        Output Vert(Input v) {
            Output o;
            o.world = TransformObjectToWorld(v.vertex);
            o.normal = TransformObjectToWorldNormal(v.normal);
            o.pos = TransformWorldToHClip(o.world);
            return o;
        }
        half4 Frag(Output i) : SV_Target {
            float3 ray = normalize(i.world - _WorldSpaceCameraPos);
            float3 chest = _ChairChest.xyz - _WorldSpaceCameraPos;
            float3 head = _ChairHead.xyz - _WorldSpaceCameraPos;
            float3 a = chest - ray * dot(chest,ray);
            float3 b = head - ray * dot(head,ray) - a;
            float t = saturate(-dot(a,b)/max(dot(b,b),.00001));
            float radius = length(head-chest)*.93;
            float hole = 1-smoothstep(radius*.55,radius,length(a+b*t));
            float depth = dot(lerp(chest,head,t),ray);
            hole *= step(distance(i.world,_WorldSpaceCameraPos),depth);
            float noise = frac(52.9829189 * frac(dot(floor(i.pos.xy),float2(.06711056,.00583715))));
            clip(noise + .00001 - hole * _ChairFade);
            Light light = GetMainLight();
            half ndl = dot(normalize(i.normal),light.direction)*.5+.5;
            half lit = smoothstep(_BaseColor_Step-_BaseShade_Feather,_BaseColor_Step+_BaseShade_Feather,ndl);
            return half4(lerp(_1st_ShadeColor.rgb,_BaseColor.rgb,lit)*light.color,1);
        }
        ENDHLSL
    }
    UsePass "Toon/Toon/ShadowCaster"
 }
}
