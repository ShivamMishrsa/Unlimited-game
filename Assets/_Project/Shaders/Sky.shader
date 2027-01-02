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
            half4 _SlideShow;       // x lights of the north, y rainbow
            float4 _SlideAhead;     // where the big sight of this world stands
            half4 _SlideAmbientDown, _SlideAura;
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
                half3 c = lerp(_SlideHaze.rgb, _SlideSkyMiddle.rgb, smoothstep(-0.03, 0.15, d.y));
                c = lerp(c, _SlideSkyTop.rgb, smoothstep(0.1, 0.5, d.y));
                float s = saturate(dot(d, _SlideSunDir.xyz));
                // Light that hangs in the air ahead: the same as in the haze, so the land melts into the sky.
                half aura = saturate(dot(d, _SlideAhead.xyz));
                aura *= aura; aura *= aura; aura *= aura;
                c += _SlideAura.rgb * aura;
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
                if (_SlideShow.x > 0.01 && d.y > 0.02)
                {
                    // Curtains of light: thin bent lines with rays that reach up from them.
                    float2 at = d.xz / (d.y + 0.3);
                    half bend = SAMPLE_TEXTURE2D(_SlideNoise, sampler_SlideNoise, at * 0.09 + _Time.y * 0.004).r - 0.5h;
                    half rays = SAMPLE_TEXTURE2D(_SlideNoise, sampler_SlideNoise, float2(at.x * 0.9 + bend, _Time.y * 0.02)).g;
                    half high = d.y + bend * 0.34h;
                    half fold = frac(high * 4.4h), sheet = smoothstep(0.0h, 0.1h, fold) * (1.0h - fold) * (1.0h - fold);
                    half3 shine = lerp(half3(0.1, 1.0, 0.5), half3(0.55, 0.25, 1.0), saturate(fold * 1.7h));
                    c += shine * (sheet * (0.35h + rays) * _SlideShow.x * 0.75h * smoothstep(0.02h, 0.14h, d.y));
                }
                if (_SlideShow.y > 0.01)
                {
                    float3 middle = normalize(_SlideAhead.xyz + float3(0, -0.34, 0));
                    half bow = (acos(clamp(dot(d, middle), -1, 1)) - 0.40h) / 0.06h;
                    if (bow > 0 && bow < 1)
                    {
                        half3 colors = saturate(half3(1.5h - abs(bow - 0.9h) * 3.6h, 1.5h - abs(bow - 0.55h) * 4.2h, 1.4h - abs(bow - 0.2h) * 4.0h));
                        c += colors * colors * (_SlideShow.y * 0.42h * smoothstep(0.0h, 0.18h, bow) * smoothstep(1.0h, 0.82h, bow));
                    }
                }
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
