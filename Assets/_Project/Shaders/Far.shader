// Mountains and the big sights on the horizon. They fill much of the picture but are far away, so they get the same light and
// haze as everything else without the small details, shadows and reflections nobody could see there.
Shader "Slidventure/Far"
{
    Properties
    {
        _HazeAmount ("Haze amount", Range(0, 1)) = 1
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Glow ("Glow", Color) = (0, 0, 0, 0)
    }
    SubShader
    {
        // After everything close, which hides a part of them.
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+40" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #define _MIST_MOVES 0
            #include "Slide.hlsl"
            struct Varyings
            {
                float4 pos : SV_POSITION;
                half4 color : COLOR;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float4 skin : TEXCOORD2;
            };
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.world = TransformObjectToWorld(v.pos.xyz);
                o.pos = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.color = half4(SRGBToLinear(v.color.rgb) * _Tint.rgb, v.color.a);
                o.skin = v.skin;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normal), base = i.color.rgb;
                float3 toEye = _WorldSpaceCameraPos - i.world, t = i.skin.xyz;
                float dist = length(toEye);
                half3 eye = (half3)(toEye / dist);
                half own = i.color.a;
                int kind = (int)(i.skin.w + 0.5);
                half4 a = Noise((abs(n.y) > 0.62h ? t.xz : float2(t.x * 0.8 + t.z, t.y)) * 0.1);
                half3 bump = half3(a.b - 0.5h, a.a - 0.5h, a.b - 0.5h);
                if (kind == ROCK || kind == STRATA)
                {
                    if (kind == STRATA)
                    {
                        half band = Noise(float2(0.31, (t.y + (a.r - 0.5h) * 2.2) * 0.031)).r;
                        base = lerp(base, band > 0.5h ? half3(0.86, 0.62, 0.4) : half3(0.4, 0.13, 0.06), saturate(abs(band - 0.5h) * 3.2h) * 0.62h * saturate(1.3h - abs(n.y)));
                    }
                    n = normalize(n + bump);
                    base *= 0.98h + (a.r - 0.5h) * 0.8h;
                }
                else if (kind == FACADE)
                {
                    // Windows, some of them lit.
                    float2 g = (abs(i.normal.x) > abs(i.normal.z) ? t.zy : t.xy) / float2(1.25, 1.6), wide = fwidth(g), d = abs(frac(g) - 0.5);
                    half2 in2 = saturate((float2(0.33, 0.35) - d) / (wide + 0.01) + 0.5);
                    half glass = in2.x * in2.y * step(abs(i.normal.y), 0.5h), blur = saturate(max(wide.x, wide.y) * 1.6 - 0.25);
                    float pick = frac(sin(dot(floor(g), float2(12.99, 78.23))) * 4375.85);
                    half on = step(0.52, pick);
                    half3 dark = lerp(half3(0.02, 0.025, 0.06), _SlideSkyMiddle.rgb, 0.35h), lamp = frac(pick * 57.3) > 0.8h ? half3(0.42, 0.85, 1) : half3(1, 0.7, 0.34);
                    base = lerp(base, lerp(lerp(dark, lamp * 0.85h, on), lerp(dark, half3(0.8, 0.55, 0.36), 0.42h), blur), lerp(glass, 0.46h, blur));
                    own = lerp(own, 1.0h - on * 0.95h, lerp(glass, 0.42h, blur));
                }
                else if (kind != PLAIN && kind != METAL) { n = normalize(n + bump * 0.4h); base *= 0.85h + 0.3h * a.r; }
                half lit = saturate(dot(n, (half3)_SlideSunDir.xyz));
                half3 col = base * (lerp(_SlideAmbientDown.rgb, _SlideAmbientUp.rgb, n.y * 0.5h + 0.5h) + _MainLightColor.rgb * lit);
                if (kind == METAL || kind == WATER) { half3 back = reflect(-eye, n); col = lerp(col, Around(back) * (kind == METAL ? base * 2.9h : half3(0.9, 0.9, 0.9)), kind == METAL ? 0.45h : 0.35h); }
                col = Film(lerp(base * 1.15h, col, own));
                return half4(Haze(lerp(col, _Glow.rgb, _Glow.a), dist, eye), 1);
            }
            ENDHLSL
        }
    }
}
