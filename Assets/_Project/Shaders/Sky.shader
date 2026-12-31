Shader "Slidventure/Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            half4 _SlideDisc, _SlideHaze, _SlideSkyTop, _SlideSkyMiddle;
            float4 _SlideSunDir;
            half _SlideStars, _SlideClouds;
            half4 _SlideAmbientDown;
            TEXTURE2D(_SlideNoise); SAMPLER(sampler_SlideNoise);
            struct Varyings { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            Varyings vert(float4 pos : POSITION)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(pos.xyz);
                o.dir = pos.xyz;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                half3 c = lerp(_SlideHaze.rgb, _SlideSkyMiddle.rgb, smoothstep(-0.02, 0.22, d.y));
                c = lerp(c, _SlideSkyTop.rgb, smoothstep(0.15, 0.75, d.y));
                float s = saturate(dot(d, _SlideSunDir.xyz));
                c += _SlideDisc.rgb * (smoothstep(0.9975, 0.9985, s) + 0.35 * pow(s, 24));
                if (_SlideStars > 0.01)
                {
                    // One star in some of the cells of a grid around the sky.
                    float3 g = d * 46, cell = floor(g), at = frac(g) - 0.5;
                    float pick = frac(sin(dot(cell, float3(12.99, 78.23, 37.72))) * 43758.5);
                    c += _SlideStars * step(0.93, pick) * smoothstep(0.16, 0.04, length(at)) * smoothstep(0.08, 0.35, d.y) * (0.5 + 0.5 * frac(pick * 91));
                }
                if (_SlideClouds > 0.01 && d.y > 0.02)
                {
                    // A flat layer of clouds far up, drifting slowly.
                    float2 at = d.xz / (d.y + 0.12) * 0.11 + _Time.y * 0.0012;
                    half big = SAMPLE_TEXTURE2D(_SlideNoise, sampler_SlideNoise, at).r, small = SAMPLE_TEXTURE2D(_SlideNoise, sampler_SlideNoise, at * 3.7 + 0.3).r;
                    half thick = big * 0.72 + small * 0.28, cover = smoothstep(0.78 - _SlideClouds * 0.5, 1.02 - _SlideClouds * 0.42, thick + 0.12);
                    half3 white = lerp(_SlideHaze.rgb, 1, 0.45) + _SlideDisc.rgb * 0.12 * pow(s, 6);
                    half3 cloud = lerp(white, lerp(_SlideAmbientDown.rgb, _SlideSkyMiddle.rgb, 0.5), smoothstep(0.55, 1.05, thick) * 0.55);
                    c = lerp(c, cloud, cover * 0.85 * smoothstep(0.03, 0.22, d.y));
                }
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
