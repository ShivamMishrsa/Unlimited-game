// Flat-shaded vertex colours, one sun with shadows, sky-coloured ambient and distance haze.
// Vertex alpha is "how lit": 1 = normal, 0 = glows with its own colour.
Shader "Slidventure/LowPoly"
{
    Properties
    {
        _HazeAmount ("Haze amount", Range(0, 1)) = 1
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Glow ("Glow", Color) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_local_fragment _ _FADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint, _Glow;
                half _HazeAmount;
            CBUFFER_END
            half4 _SlideHaze;       // rgb colour
            float4 _SlideHazeRange; // x start, y 1/(end-start)
            half4 _SlideAmbientUp, _SlideAmbientDown;

            struct Attributes { float4 pos : POSITION; float3 normal : NORMAL; half4 color : COLOR; };
            struct Varyings
            {
                float4 pos : SV_POSITION;
                half4 color : COLOR;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.world = TransformObjectToWorld(v.pos.xyz);
                o.pos = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.color = half4(SRGBToLinear(v.color.rgb) * _Tint.rgb, v.color.a);   // vertex colours are written as sRGB
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                #if _FADE
                    // See-through: leaves out pixels in a fixed pattern, which is cheap on phones.
                    clip(frac(dot(floor(i.pos.xy), float2(0.5, 0.25))) - 0.3);
                #endif
                half3 n = normalize(i.normal);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half lit = saturate(dot(n, sun.direction)) * sun.shadowAttenuation;
                half3 ambient = lerp(_SlideAmbientDown.rgb, _SlideAmbientUp.rgb, n.y * 0.5h + 0.5h);
                float3 toEye = _WorldSpaceCameraPos - i.world;
                float dist = length(toEye);
                half rim = pow(1.0h - saturate(dot(n, (half3)(toEye / dist))), 4.0h) * 0.18h;
                half3 col = i.color.rgb * (ambient + sun.color * lit) + _SlideAmbientUp.rgb * rim * i.color.a;
                col = lerp(i.color.rgb * 1.15h, col, i.color.a);
                col = lerp(col, _Glow.rgb, _Glow.a);
                half haze = saturate((dist - _SlideHazeRange.x) * _SlideHazeRange.y);
                return half4(lerp(col, _SlideHaze.rgb, haze * haze * _HazeAmount), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint, _Glow;
                half _HazeAmount;
            CBUFFER_END
            float3 _LightDirection;
            float4 vert(float4 pos : POSITION, float3 normal : NORMAL) : SV_POSITION
            {
                float3 world = ApplyShadowBias(TransformObjectToWorld(pos.xyz), TransformObjectToWorldNormal(normal), _LightDirection);
                return ApplyShadowClamping(TransformWorldToHClip(world));
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
