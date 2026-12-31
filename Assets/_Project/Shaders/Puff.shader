// Dust, spray, smoke and cloud: big soft pieces with ragged edges that fade in front of the camera.
Shader "Slidventure/Puff"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Slide.hlsl"
            struct Varyings { float4 pos : SV_POSITION; half4 color : COLOR; float3 uv : TEXCOORD0; half2 far : TEXCOORD1; };
            Varyings vert(float4 pos : POSITION, half4 color : COLOR, float3 uv : TEXCOORD0)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(pos.xyz);
                float dist = distance(world, _WorldSpaceCameraPos);
                o.pos = TransformWorldToHClip(world);
                o.color = half4(SRGBToLinear(color.rgb), color.a * saturate((dist - 1.6) * 0.3));
                half haze = saturate((dist - _SlideHazeRange.x) * _SlideHazeRange.y);
                o.far = half2(haze * haze, 0);
                o.uv = uv;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float2 at = i.uv.xy * 2 - 1;
                half lump = Noise(i.uv.xy * 0.42 + i.uv.z * float2(7.3, 3.1)).r;
                half shape = saturate(1.0h - length(at));
                half cover = smoothstep(0.0h, 0.62h, shape * (0.45h + 1.25h * lump));
                // Light from above, darker folds inside.
                half3 col = i.color.rgb * (0.66h + 0.34h * (half)i.uv.y + 0.3h * (lump - 0.4h)) * lerp(1.0h, _SlideAmbientUp.rgb * 1.25h, 0.45h);
                return half4(lerp(col, _SlideHaze.rgb, i.far.x), i.color.a * cover);
            }
            ENDHLSL
        }
    }
}
