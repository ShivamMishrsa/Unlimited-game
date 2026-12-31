// Light itself: marks on the ground, beams and lightning. It is added to what is behind it. Vertex alpha is how strong.
Shader "Slidventure/Glow"
{
    Properties { _Power ("Power", Float) = 1 _Color ("Color", Color) = (1, 1, 1, 1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+5" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off Cull Back
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Power;
                half4 _Color;
            CBUFFER_END
            struct Varyings { float4 pos : SV_POSITION; half3 color : COLOR; };
            Varyings vert(float4 pos : POSITION, half4 color : COLOR)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(pos.xyz);
                o.color = color.rgb * color.rgb * color.a * _Power * _Color.rgb;
                return o;
            }
            half4 frag(Varyings i) : SV_Target { return half4(i.color, 1); }
            ENDHLSL
        }
    }
}
