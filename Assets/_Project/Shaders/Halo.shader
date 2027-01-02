// Soft round light, added to what is behind it: the shine of coins and powers, flames, beams and lamps far away.
// TEXCOORD0: xy the place in the quad (-1 to 1), z how much it flickers, w when.
Shader "Slidventure/Halo"
{
    Properties { _Power ("Power", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+4" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Power;
            CBUFFER_END
            struct Varyings { float4 pos : SV_POSITION; half3 color : COLOR; half2 at : TEXCOORD0; };
            Varyings vert(float4 pos : POSITION, half4 color : COLOR, float4 at : TEXCOORD0)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(pos.xyz);
                half flicker = 1 + at.z * (0.6 * sin(_Time.y * 5.1 + at.w) + 0.4 * sin(_Time.y * 8.3 + at.w * 2.7));
                o.color = color.rgb * color.rgb * (color.a * _Power * flicker);
                o.at = at.xy;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half k = saturate(1.0h - dot(i.at, i.at));
                return half4(i.color * (k * k * (0.35h + 0.65h * k * k)), 0);
            }
            ENDHLSL
        }
    }
}
