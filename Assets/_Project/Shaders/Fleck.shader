// Small things in the air, drawn without a picture. _Kind: 0 clump of snow or dust, 1 drop of water, 2 spark, 3 snow crystal, 4 leaf, 5 flame, 6 splinter, 7 ring.
// TEXCOORD0: xy the place in the quad, z a different number for every piece.
Shader "Slidventure/Fleck"
{
    Properties { _Kind ("Kind", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Kind;
            CBUFFER_END
            half4 _SlideAmbientUp;
            TEXTURE2D(_SlideNoise); SAMPLER(sampler_SlideNoise);
            struct Varyings { float4 pos : SV_POSITION; half4 color : COLOR; float3 uv : TEXCOORD0; };
            Varyings vert(float4 pos : POSITION, half4 color : COLOR, float3 uv : TEXCOORD0)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(pos.xyz);
                o.pos = TransformWorldToHClip(world);
                // Nothing small may fill the screen right in front of the eye.
                o.color = half4(color.rgb, color.a * saturate((distance(world, _WorldSpaceCameraPos) - 1.2) * 0.45));
                o.uv = uv;
                return o;
            }
            half4 Noise(float2 at) { return SAMPLE_TEXTURE2D(_SlideNoise, sampler_SlideNoise, at); }
            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.uv.xy * 2 - 1;
                half r = length(p), a, rnd = i.uv.z;
                half3 c = i.color.rgb, day = lerp(1.0h, _SlideAmbientUp.rgb * 1.3h, 0.4h);
                int kind = (int)(_Kind + 0.5);
                if (kind == 0)
                {
                    half lump = Noise(i.uv.xy * 0.24 + rnd * float2(7.3, 3.1)).r, body = 1.0h - r + (lump - 0.5h) * 1.1h;
                    a = smoothstep(0.1h, 0.42h, body);
                    c *= day * (0.72h + 0.4h * (half)i.uv.y + 0.5h * (lump - 0.5h));
                }
                else if (kind == 1)
                {
                    half rim = smoothstep(0.35h, 0.95h, r), spot = smoothstep(0.34h, 0.12h, length(p - float2(-0.3, 0.36)));
                    a = smoothstep(1.0h, 0.86h, r) * saturate(0.35h + 0.6h * rim + spot);
                    c = c * (0.72h + 0.35h * rim) + spot * 0.6h;
                }
                else if (kind == 2)
                {
                    half k = saturate(1.0h - r), arm = max(saturate(1.0h - abs(p.x) * 11.0h) * saturate(1.0h - abs(p.y)), saturate(1.0h - abs(p.y) * 11.0h) * saturate(1.0h - abs(p.x)));
                    half core = smoothstep(0.62h, 0.86h, k);
                    a = saturate(k * k * 0.75h + core + arm * 0.85h);
                    c = lerp(c, 1.0h, saturate(core + arm * 0.35h) * 0.8h);
                }
                else if (kind == 3)
                {
                    // Six arms with side branches; from far away only a soft dot.
                    float turn = fmod(atan2(p.y, p.x) + 6.2832, 1.0472) - 0.5236;
                    float2 q = r * float2(cos(turn), abs(sin(turn)));
                    half line1 = smoothstep(0.075h, 0.03h, q.y), line2 = smoothstep(0.06h, 0.02h, abs(q.y - (q.x - 0.4) * 0.9) * 0.75h) * step(q.y, 0.3h) * step(0.0h, q.y);
                    half star = max(line1, max(line2, smoothstep(0.24h, 0.16h, r))) * smoothstep(1.0h, 0.92h, r);
                    half close = saturate(2.4h - fwidth(i.uv.x) * 42.0h) * step(0.45h, rnd);
                    a = lerp(smoothstep(0.85h, 0.25h, r), star, close);
                }
                else if (kind == 4)
                {
                    half wide = 0.46h * (1.0h - p.y * p.y) * (1.0h - 0.25h * p.y), side = abs(p.x);
                    a = smoothstep(wide, wide - 0.1h, side) * step(abs(p.y), 0.98h);
                    c *= day * (p.x > 0 ? 1.0h : 0.74h) * (1.0h - 0.35h * smoothstep(0.07h, 0.02h, side)) * (0.85h + 0.3h * rnd);
                }
                else if (kind == 5)
                {
                    half n = Noise(float2(p.x * 0.16 + rnd * 5.0, p.y * 0.13 - _Time.y * 0.55)).r, body = 1.0h - r + (n - 0.5h) * 1.0h;
                    a = smoothstep(0.08h, 0.5h, body);
                    c = lerp(c * 0.9h, half3(1, 0.97, 0.78), smoothstep(0.45h, 0.95h, body) * 0.8h);
                }
                else if (kind == 6)
                {
                    // A broken piece with straight sides and two faces.
                    half d = 0;
                    for (int k = 0; k < 5; k++) { float t = k * 1.2566 + rnd * 9.0 + sin(rnd * 40.0 + k * 3.0) * 0.35; d = max(d, dot(p, float2(cos(t), sin(t))) * (1.25h + 0.5h * frac(rnd * 17.0 + k * 0.37))); }
                    a = smoothstep(0.86h, 0.78h, d);
                    c *= day * (dot(p, float2(sin(rnd * 20.0), cos(rnd * 20.0))) > 0.08 ? 1.12h : 0.62h);
                }
                else
                {
                    a = smoothstep(0.62h, 0.84h, r) * smoothstep(1.0h, 0.9h, r);
                    c = lerp(c, 1.0h, 0.35h);
                }
                return half4(c, a * i.color.a);
            }
            ENDHLSL
        }
    }
}
