// Light itself: marks on the ground, beams, lightning and shells of energy. It is added to what is behind it. Vertex alpha is how strong.
Shader "Slidventure/Glow"
{
    Properties
    {
        _Power ("Power", Float) = 1
        _Color ("Color", Color) = (1, 1, 1, 1)
        _Rim ("Only the edge of round things", Range(0, 1)) = 0
        _Solid ("Covers what is behind it, for bright worlds", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+5" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off Cull Back
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Power;
                half4 _Color;
                half _Rim, _Solid;
            CBUFFER_END
            struct Varyings { float4 pos : SV_POSITION; half4 color : COLOR; half3 normal : TEXCOORD0; half3 eye : TEXCOORD1; };
            Varyings vert(float4 pos : POSITION, float3 normal : NORMAL, half4 color : COLOR)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(pos.xyz);
                o.pos = TransformWorldToHClip(world);
                o.normal = TransformObjectToWorldNormal(normal);
                o.eye = _WorldSpaceCameraPos - world;
                o.color = half4(color.rgb * color.rgb * _Color.rgb, color.a * _Power);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half away = 1.0h - saturate(dot(normalize(i.normal), normalize(i.eye)));
                half strong = i.color.a * lerp(1.0h, 0.1h + away * away * 1.1h, _Rim);
                return half4(i.color.rgb * strong, saturate(strong) * _Solid);
            }
            ENDHLSL
        }
    }
}
