// Leaves, needles and grass: flat cards with a drawn shape, soft light that shines through, and a little wind.
// Vertex alpha is 1 for bare leaves and lower for more snow. TEXCOORD0 is the picture position and how far it sways.
Shader "Slidventure/Leaf"
{
    Properties
    {
        _HazeAmount ("Haze amount", Range(0, 1)) = 1
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Glow ("Glow", Color) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        HLSLINCLUDE
        #include "Slide.hlsl"
        float3 Swayed(Attributes v)
        {
            float3 world = TransformObjectToWorld(v.pos.xyz);
            world.xz += v.skin.z * float2(sin(_Time.y * 1.7 + world.x * 0.6 + world.z * 0.4), sin(_Time.y * 1.3 + world.z * 0.5)) * 0.09;
            // In a storm everything leans the same way and shakes.
            world += _SlideWind.xyz * v.skin.z * (0.42 + 0.16 * sin(_Time.y * 7 + world.x * 1.3 + world.z));
            return world;
        }
        half Shape(half4 leaf, float2 uv)
        {
            // Far away the holes would eat the leaves; this keeps the tree full.
            float2 size = fwidth(uv) * 512;
            return leaf.a * (1 + max(0, log2(max(size.x, size.y))) * 0.28);
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            AlphaToMask On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _SLIDE_SIMPLE

            struct Varyings
            {
                float4 pos : SV_POSITION;
                half4 color : COLOR;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                AIR_PASS(3, 4)
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.world = Swayed(v);
                o.pos = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.color = half4(SRGBToLinear(v.color.rgb) * _Tint.rgb, v.color.a);
                o.uv = v.skin.xy;
                AIR_CORNER(o, o.world)
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 leaf = SAMPLE_TEXTURE2D(_SlideLeaves, sampler_SlideLeaves, i.uv);
                half shape = Shape(leaf, i.uv);
                half cover = saturate((shape - 0.45h) / max(fwidth(shape), 0.0001) + 0.5h);
                clip(cover - 0.1h);
                half3 n = normalize(i.normal);
                float3 toEye = _WorldSpaceCameraPos - i.world;
                float dist = length(toEye);
                half3 eye = (half3)(toEye / dist);
                half snow = (1.0h - i.color.a) * smoothstep(0.35h, 0.65h, leaf.g);
                half3 base = lerp(i.color.rgb * (0.35h + 0.95h * leaf.r), half3(0.9, 0.95, 1), snow);
                Light sun = SlideSun(i.world);
                half shade = lerp(0.35h, 1.0h, sun.shadowAttenuation);
                half lit = saturate(dot(n, sun.direction) * 0.65h + 0.35h) * shade;
                // The sun behind a tree lights up its edge.
                half through = pow(saturate(dot(-eye, sun.direction)), 3.0h) * 0.5h * shade;
                half3 ambient = lerp(_SlideAmbientDown.rgb, _SlideAmbientUp.rgb, n.y * 0.5h + 0.5h);
                half3 col = base * (ambient + sun.color * (lit + through));
                return half4(HAZE(Film(col), dist, eye, i), cover);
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.pos = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(Swayed(v), TransformObjectToWorldNormal(v.normal), _LightDirection)));
                o.uv = v.skin.xy;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                clip(Shape(SAMPLE_TEXTURE2D(_SlideLeaves, sampler_SlideLeaves, i.uv), i.uv) - 0.45h);
                return 0;
            }
            ENDHLSL
        }
    }
}
