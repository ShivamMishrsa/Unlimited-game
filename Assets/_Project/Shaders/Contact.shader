// The soft dark place under everything that stands on the ground. It only makes the ground darker.
Shader "Slidventure/Contact"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-20" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend DstColor Zero
            ZWrite Off Cull Off
            Offset -2, -2
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Slide.hlsl"
            struct Varyings { float4 pos : SV_POSITION; half4 color : COLOR; half2 uv : TEXCOORD0; };
            Varyings vert(float4 pos : POSITION, half4 color : COLOR, float2 uv : TEXCOORD0)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(pos.xyz);
                o.pos = TransformWorldToHClip(world);
                o.color = color;
                o.color.a *= saturate(1.6 - distance(world, _WorldSpaceCameraPos) * 0.016);
                o.uv = uv;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half r = saturate(1.0h - dot(i.uv, i.uv));
                half dark = r * r * i.color.a;
                // Shade takes a little of the colour of the sky.
                return half4(lerp(half3(1, 1, 1), _SlideAmbientDown.rgb * 0.35h, dark), 1);
            }
            ENDHLSL
        }
    }
}
