// Soft transparent shapes: round flakes and puffs, or long soft strips for sled tracks.
Shader "Slidventure/Snowflake"
{
    Properties { _Strip ("Strip instead of round", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Strip;
            CBUFFER_END
            struct Varyings { float4 pos : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            Varyings vert(float4 pos : POSITION, half4 color : COLOR, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(pos.xyz);
                o.color = color;
                o.uv = uv * 2 - 1;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half r = lerp(length(i.uv), abs(i.uv.y), _Strip);
                return half4(i.color.rgb, i.color.a * smoothstep(1.0h, 0.55h, r));
            }
            ENDHLSL
        }
    }
}
