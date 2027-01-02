// Beams of light in the air: soft at the sides and at both ends, with slow dust in them.
// TEXCOORD0: x across (-1 to 1), y along (0 at the ground), z a different number for every beam.
Shader "Slidventure/Shaft"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-20" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            half4 _SlideBeam;
            TEXTURE2D(_SlideNoise); SAMPLER(sampler_SlideNoise);
            struct Varyings { float4 pos : SV_POSITION; half4 color : COLOR; float3 at : TEXCOORD0; };
            Varyings vert(float4 pos : POSITION, half4 color : COLOR, float3 at : TEXCOORD0)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(pos.xyz);
                o.pos = TransformWorldToHClip(world);
                // Gone before it touches the eye.
                half near = smoothstep(6.0, 16.0, distance(world, _WorldSpaceCameraPos));
                half breath = 0.8 + 0.2 * sin(_Time.y * 0.6 + at.z * 9.0);
                o.color = half4(_SlideBeam.rgb * lerp(1, color.rgb, _SlideBeam.a), color.a * near * breath);
                o.at = at;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half side = saturate(1.0h - i.at.x * i.at.x), y = i.at.y;
                half dust = SAMPLE_TEXTURE2D(_SlideNoise, sampler_SlideNoise, float2(i.at.x * 0.1 + i.at.z, y * 0.35 - _Time.y * 0.012)).r;
                half k = side * side * smoothstep(0.0h, 0.22h, y) * (1.0h - y) * (0.5h + dust);
                return half4(i.color.rgb * (k * i.color.a * 1.25h), 0);
            }
            ENDHLSL
        }
    }
}
