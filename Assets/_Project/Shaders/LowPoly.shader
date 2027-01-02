// Everything solid: vertex colours with real-looking surfaces, one sun with shadows, sky-coloured ambient and distance haze.
// Vertex alpha is "how lit": 1 = normal, 0 = glows with its own colour. TEXCOORD0 is the place in the material, and its kind.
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
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _SLIDE_SIMPLE
            #pragma multi_compile_local_fragment _ _FADE
            #define _MIST_MOVES !_SLIDE_SIMPLE
            #include "Slide.hlsl"

            struct Varyings
            {
                float4 pos : SV_POSITION;
                half4 color : COLOR;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float4 skin : TEXCOORD2;
                AIR_PASS(3, 4)
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.world = SlideWorld(v);
                o.pos = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.color = half4(SRGBToLinear(v.color.rgb) * _Tint.rgb, v.color.a);   // vertex colours are written as sRGB
                o.skin = v.skin;
                AIR_CORNER(o, o.world)
                return o;
            }

            // The pictures in _SlideMaterials.
            #define M_ROCK 0
            #define M_SNOW 1
            #define M_SAND 2
            #define M_GRASS 3
            #define M_WOOD 4
            #define M_ICE 5
            #define M_GRAVEL 6
            #define M_WOOL 7

            // A line grid with soft edges that fades out before it can flicker.
            half Lines(float2 at, float2 wide, float2 gap)
            {
                float2 d = abs(frac(at) - 0.5) * 2;
                float2 edge = saturate((d - (1 - gap)) / (wide * 2 + 0.02));
                return max(edge.x, edge.y) * saturate(1.4 - max(wide.x, wide.y) * 2.2);
            }

            half4 frag(Varyings i) : SV_Target
            {
                #if _FADE
                    // See-through: leaves out pixels in a fixed pattern, which is cheap on phones.
                    clip(frac(dot(floor(i.pos.xy), float2(0.5, 0.25))) - 0.3);
                #endif
                half3 n = normalize(i.normal);
                float3 toEye = _WorldSpaceCameraPos - i.world;
                float dist = length(toEye);
                half3 eye = (half3)(toEye / dist);
                half3 base = i.color.rgb;
                half gloss = 0.0h, shine = 40.0h, mirror = 0.0h, own = i.color.a, least = 0.06h;

                int kind = (int)(i.skin.w + 0.5);
                float3 t = i.skin.xyz;
                half near = saturate(1.25h - dist * 0.011h);
                // Slow phones read fewer pictures and get no small bumps.
                #if _SLIDE_SIMPLE
                    #define SECOND(uv) half4(a.g, a.r, 0.5h, 0.5h)
                    #define MATERIAL(uv, which) half4(0.5h, 0.5h, SAMPLE_TEXTURE2D_ARRAY(_SlideMaterials, sampler_SlideMaterials, uv, which).b, 0.8h)
                    near *= 0.5h;
                #else
                    #define SECOND(uv) Noise(uv)
                    #define MATERIAL(uv, which) SAMPLE_TEXTURE2D_ARRAY(_SlideMaterials, sampler_SlideMaterials, uv, which)
                #endif
                half deepShade = 1.0h, rough = 0.0h;     // rough: 0 is a surface without a material picture
                if (kind == RIVER)
                {
                    float3 wave = RiverWave(t);
                    // Which way "across" and "along" the river are on the screen gives the slope of the wave in the world.
                    float3 n0 = n, px = ddx(i.world), py = ddy(i.world), qx = cross(n0, px), qy = cross(py, n0);
                    float2 ux = ddx(t.xz), uy = ddy(t.xz);
                    float area = dot(px, qy);
                    float3 steep = (qy * dot(ux, wave.yz) + qx * dot(uy, wave.yz)) / (abs(area) < 1e-9 ? 1e-9 : area);
                    half calm = saturate(1.35h - dist * 0.012h);
                    n = normalize(n0 - clamp(steep, -1.2, 1.2) * 1.5 * calm);
                    half high = wave.x / max(0.001, _SlideWave.x), flow = saturate(t.y * 1.2h);

                    half4 a = Noise(t.xz * float2(0.1, 0.075) - float2(0, _SlideWave.y * 0.11)), b = SECOND(t.zx * float2(0.2, 0.275) + float2(-_SlideWave.y * 0.16, _SlideWave.y * 0.02));
                    half2 bump = (a.ba + b.ba - 1.0h) * (0.12h + 0.3h * near);
                    n = normalize(n + half3(bump.x, 0, bump.y));
                    // Dark and deep in the hollows; light shines through the crests.
                    base *= lerp(0.72h + 0.4h * a.r, 0.5h + 0.55h * a.r + 0.38h * saturate(high + 0.55h), flow);
                    base = lerp(base, base * half3(0.75, 1.25, 1.12) + half3(0.01, 0.05, 0.05), saturate(high * 1.3h) * flow);
                    // Foam: on the crests, in streaks, and where the water meets the banks.
                    half foam = smoothstep(0.62h, 0.84h, a.r * 0.5h + b.g * 0.5h + high * 0.22h) * 0.7h;
                    half bank = smoothstep(4.5h, 5.5h, abs(t.x) + (b.g - 0.5h) * 1.5h + sin(t.z * 0.94248 - _SlideWave.y * 3.1) * 0.22);
                    foam = max(foam, bank * (0.4h + 0.5h * b.r));
                    // The wake behind the ride: two lines of foam that move apart, and churned water between them.
                    float3 back = _SlideRider.xyz - i.world;
                    float behind = dot(back, _SlideRiderWay.xyz), off = dot(-back, cross(float3(0, 1, 0), _SlideRiderWay.xyz)) + behind * _SlideRiderWay.w;
                    half trail = _SlideRider.w * saturate(1.0h - behind / 15.0h) * smoothstep(-0.75h, 0.1h, behind);
                    half arm = abs(abs(off) - 0.62h - max(0, behind) * 0.15h), wide = 0.13h + max(0, behind) * 0.035h;
                    half line2 = smoothstep(wide, wide * 0.25h, arm + (b.g - 0.5h) * 0.25h);
                    half churn = smoothstep(0.75h, 0.2h, abs(off)) * saturate(1.0h - behind / 6.0h) * smoothstep(0.35h, 0.65h, b.g);
                    foam = max(foam, trail * max(line2, churn * 0.8h));
                    base = lerp(base, half3(0.86, 0.95, 1), foam * saturate(0.35h + near));
                    gloss = 1.5h * (1.0h - foam * 0.8h); shine = 150.0h; mirror = 0.95h * (1.0h - foam * 0.85h); least = 0.17h;
                    deepShade = 0.55h;
                }
                else if (kind == WATER)
                {
                    // Two sets of ripples that run downhill at different speeds.
                    half4 a = Noise(t.xz * float2(0.1, 0.075) - float2(0, _Time.y * 0.11)), b = SECOND(t.zx * float2(0.2, 0.275) + float2(-_Time.y * 0.16, _Time.y * 0.02));
                    half2 bump = (a.ba + b.ba - 1.0h) * (0.18h + 0.36h * near);
                    n = normalize(n + half3(bump.x, 0, bump.y));
                    base *= 0.62h + 0.62h * a.r;
                    base = lerp(base, half3(0.86, 0.95, 1), smoothstep(0.66h, 0.84h, a.r * 0.55h + b.g * 0.5h) * 0.5h * near);
                    gloss = 1.1h; shine = 110.0h; mirror = 0.92h; least = 0.15h;
                }
                else if (kind == STREET)
                {
                    // A city far below: dark roofs, and lanes with cars that are only lights.
                    float lane = floor(t.x / 1.9), way = lane < 0 ? -1 : 1, pick = frac(sin(lane * 12.99) * 437.58);
                    float2 car = float2(frac(t.x / 1.9) - 0.5, frac(t.z * 0.075 + way * _Time.y * (0.35 + 0.2 * pick) + pick) - 0.5);
                    half road = step(abs(t.x), 5.7), glow = saturate(1.0 - length(car * float2(3.2, 5.5)));
                    base *= 0.7h + 0.6h * Noise(t.xz * 0.05).g;
                    half3 lamp = way < 0 ? half3(1, 0.82, 0.5) : half3(1, 0.12, 0.1);
                    base = lerp(base, lamp, glow * road);
                    // Rows of street lamps at the sides of the road.
                    half lampGlow = saturate(1.0 - length(float2((abs(t.x) - 6.6) * 0.9, (frac(t.z * 0.1) - 0.5) * 7)));
                    base = lerp(base, half3(1, 0.62, 0.25), lampGlow * lampGlow);
                    own = 1.0h - max(glow * road, lampGlow);
                }
                else if (kind == FACADE || kind == BRICK || kind == ROOF)
                {
                    // Which way the wall faces, in its own space.
                    float3 f = abs(cross(ddx(t), ddy(t)));
                    float2 at = f.x > f.z ? t.zy : t.xy;
                    if (kind == ROOF) at = float2(t.x, t.z * 1.15 + t.y * 0.6);
                    if (f.y > max(f.x, f.z) && kind != ROOF) base *= 0.8h + 0.4h * Noise(t.xz * 0.21).g;
                    else if (kind == FACADE)
                    {
                        float2 g = at / float2(1.25, 1.6), cell = floor(g), wide = fwidth(g), d = abs(frac(g) - 0.5);
                        float2 in2 = saturate((float2(0.33, 0.35) - d) / (wide + 0.01) + 0.5);
                        half glass = in2.x * in2.y;
                        float pick = frac(sin(dot(cell, float2(12.99, 78.23))) * 4375.85), pick2 = frac(pick * 57.3);
                        half on = step(0.52, pick);
                        half3 lamp = pick2 > 0.86 ? half3(0.42, 0.85, 1) : pick2 > 0.76 ? half3(1, 0.5, 0.8) : half3(1, 0.7, 0.34);
                        // Brighter near the ceiling of each room.
                        half room = 0.45h + 0.75h * saturate(frac(g.y)) * (0.6h + 0.4h * pick2);
                        half blur = saturate(max(wide.x, wide.y) * 1.6 - 0.25);
                        base *= 0.75h + 0.4h * Noise(at * 0.09).r;
                        half3 dark = lerp(half3(0.02, 0.025, 0.06), _SlideSkyMiddle.rgb, 0.35h);
                        half3 pane = lerp(dark, lamp * room, on);
                        base = lerp(base, lerp(pane, lerp(dark, half3(0.8, 0.55, 0.36), 0.42h), blur), lerp(glass, 0.46h, blur));
                        own = lerp(own, 1.0h - on * 0.95h, lerp(glass, 0.42h, blur));
                        gloss = glass * 0.5h; mirror = glass * (1 - on) * 0.4h;
                    }
                    else
                    {
                        // Rows that are shifted by half a stone.
                        float2 size = kind == ROOF ? float2(0.34, 0.42) : float2(0.625, 0.27), g = at / size;
                        g.x += 0.5 * (((int)floor(g.y)) & 1);
                        half gap = Lines(g, fwidth(g), kind == ROOF ? float2(0.1, 0.2) : float2(0.09, 0.17));
                        float pick = frac(sin(dot(floor(g), float2(12.99, 78.23))) * 4375.85);
                        half far = saturate(max(fwidth(g).x, fwidth(g).y) * 1.5);
                        base *= lerp(0.82h + 0.3h * pick, 0.97h, far) * (0.8h + 0.4h * Noise(at * 0.13).r);
                        base *= 1.0h - gap * (kind == ROOF ? 0.45h : 0.24h);
                        half4 a = half4(0.5h, 0.5h, 0.5h, 0.5h), p = MATERIAL(at * 0.45 + pick * 0.6, M_GRAVEL);
                        half2 bump = (p.rg - 0.5h) * near * (1.0h - far);
                        n = normalize(n + half3(bump.x, bump.y, bump.x) * 0.8h);
                        base *= 0.8h + 0.4h * p.b;
                        rough = 0.35h + 0.5h * p.a;
                        if (kind == ROOF) base *= lerp(0.78h + 0.36h * (half)frac(g.y), 0.96h, far);
                    }
                }
                else if (kind == WOOD)
                {
                    // Long grain with darker rings.
                    half4 a = Noise(float2((t.x + t.z) * 0.9, t.y * 0.09)), p = MATERIAL(float2(t.x + t.z, t.y * 0.7) * 0.9, M_WOOD);
                    half2 bump = (p.rg - 0.5h) * 1.3h * near;
                    base *= (0.66h + 0.5h * a.r) * (0.5h + 0.95h * p.b);
                    n = normalize(n + half3(bump.x + (a.b - 0.5h) * 0.3h, bump.y, bump.x));
                    rough = p.a;
                }
                else if (kind == LAVA)
                {
                    // A dark crust that breaks open over the glow.
                    half4 a = Noise(float2(t.x * 0.23, t.z * 0.3 + t.y * 0.34 - _Time.y * 0.05)), b = SECOND(float2(t.x * 0.7, t.z * 0.8 + t.y * 0.9 - _Time.y * 0.09));
                    half crack = 1.0h - saturate(abs(a.r + (b.g - 0.5h) * 0.2h - 0.5h) * 4.6h);
                    crack = max(crack * crack, smoothstep(0.62h, 0.85h, a.r) * 0.8h);
                    half4 p = MATERIAL(float2(t.x, t.z + t.y) * 0.4, M_GRAVEL);
                    n = normalize(n + half3(a.b + p.r - 1.0h, 0, a.a + p.g - 1.0h));
                    rough = 0.35h + 0.4h * p.a;
                    base = lerp(half3(0.05, 0.028, 0.03) * (0.3h + b.g + 0.8h * p.b), lerp(half3(0.9, 0.1, 0.01), half3(1, 0.62, 0.14), crack), crack);
                    own = 1.0h - crack;
                }
                else if (kind == CLOTH || kind == FUR)
                {
                    // Small folds or hairs, and a soft light edge like real wool.
                    float2 at = float2(t.x + t.z, t.y);
                    half4 a = Noise(kind == FUR ? at * float2(2.6, 0.8) : at * 1.3), b = half4(0.5h, 0.5h, 0.5h, 0.5h);
                    if (kind == FUR) b = SECOND(at * float2(5.2, 1.5));
                    else { half4 p = MATERIAL(at * 1.7, M_WOOL); b = half4(p.a, p.b, p.rg); }
                    half2 bump = (a.ba - 0.5h) * 0.5h + (b.ba - 0.5h) * 0.8h;
                    n = normalize(n + half3(bump.x, bump.y, -bump.x) * (kind == FUR ? 0.9h : 0.55h));
                    base *= kind == FUR ? 0.6h + 0.8h * b.g : 0.82h + 0.36h * b.g;
                    half rim = 1.0h - saturate(dot(n, eye));
                    base *= 1.0h + rim * rim * 0.55h;
                }
                else if (kind == METAL)
                {
                    // Coins and gems: hardly any colour of their own light, mostly what is around them.
                    gloss = 1.3h; shine = 36.0h; mirror = 1.0h; least = 0.3h;
                }
                else if (kind == PLAIN)
                {
                    // Paint and plastic under a thin clear coat.
                    gloss = 0.22h; shine = 48.0h; mirror = 0.38h; least = 0.04h;
                }
                else if (kind != WING)
                {
                    half up = smoothstep(0.45h, 0.8h, abs(n.y));
                    // Everything repeats after 5 or 10 metres, so the pieces of the slope fit together.
                    float2 side = float2(t.x * 0.8 + t.z, t.y);
                    half4 a = lerp(Noise(side * 0.1), Noise(t.xz * 0.1), up);
                    bool flat = up > 0.5h;
                    int which = kind == SNOW ? M_SNOW : kind == ICE ? M_ICE : kind == EARTH ? (base.g > base.r * 1.05h ? M_GRASS : M_SAND) : flat ? M_GRAVEL : M_ROCK;
                    half4 b = MATERIAL((flat ? t.xz : side) * 0.4, which);
                    // Where the surface turns from wall to ground, both pictures are weak, so no line shows.
                    half turn = saturate(abs(up * 2.0h - 1.0h) * 1.6h + 0.15h);
                    b = lerp(half4(0.5h, 0.5h, 0.5h, 0.8h), b, turn);
                    rough = b.a;
                    half2 bump = (a.ba - 0.5h) * 0.8h + (b.rg - 0.5h) * 1.5h * near;
                    half3 along = lerp(half3(bump.x, bump.y, bump.x), half3(bump.x, 0, bump.y), up);
                    half lumps = a.r - 0.5h, grain = b.b - 0.5h;
                    if (kind == SNOW)
                    {
                        n = normalize(n + along * 0.42h);
                        base *= 1.0h + lumps * 0.14h + grain * 0.22h;
                        // Single crystals flash in the sun.
                        half flash = Noise(t.xz * 1.6 + eye.xz * 0.35).g;
                        gloss = 0.1h + smoothstep(0.8h, 0.95h, flash) * near * 1.6h; shine = 14.0h;
                    }
                    else if (kind == ICE)
                    {
                        n = normalize(n + along * 0.22h);
                        base *= 0.86h + 0.34h * a.r;
                        // White cracks.
                        half crack = max(saturate(-grain * 2.6h), 1.0h - saturate(abs(lumps + grain * 0.12h) * (22.0h - 13.0h * _SlideStorm.w)));
                        base = lerp(base, lerp(half3(0.9, 0.97, 1), half3(0.01, 0.05, 0.16), _SlideStorm.w), crack * (0.45h + 0.45h * _SlideStorm.w));
                        gloss = 0.5h; shine = 90.0h; mirror = 0.95h * (1.0h - 0.75h * rough); least = 0.24h;
                    }
                    else if (kind == EARTH)
                    {
                        n = normalize(n + along * 0.5h);
                        base *= (1.0h + lumps * 0.3h) * (1.0h + grain * (which == M_GRASS ? 1.3h : 0.55h));
                    }
                    else
                    {
                        if (kind == STRATA)
                        {
                            // Layers of old sea floor, bent a little.
                            float y = t.y + lumps * 2.2;
                            half band = Noise(float2(0.31, y * 0.031)).r, thin = Noise(float2(0.77, y * 0.17)).g;
                            half3 pale = half3(0.86, 0.62, 0.4), deep = half3(0.4, 0.13, 0.06);
                            half wall = 1.0h - up * 0.65h;
                            base = lerp(base, band > 0.5h ? pale : deep, saturate(abs(band - 0.5h) * 3.2h) * 0.62h * wall);
                            base *= 1.0h - (0.5h - thin) * 0.8h * wall;
                        }
                        n = normalize(n + along * 1.25h);
                        base *= (0.98h + lumps * 0.8h) * (1.0h + grain * 1.1h);
                    }
                }

                // Sand and snow stream over the ground.
                if (_SlideDrift.a > 0.01h && kind != RIVER && kind != PLAIN && kind != CLOTH && kind != FUR && kind != WING)
                {
                    float2 way = _SlideWind.xz / max(length(_SlideWind.xz), 0.001), at = i.world.xz;
                    float2 flow = float2(dot(at, way) * 0.03 - _Time.y * 0.42, dot(at, float2(-way.y, way.x)) * 0.17);
                    half stream = smoothstep(0.42h, 0.8h, Noise(flow).r) * saturate(n.y * 1.6h - 0.4h) * saturate(1.3h - dist * 0.012h);
                    base = lerp(base, _SlideDrift.rgb, stream * _SlideDrift.a);
                }
                // Rain makes everything that faces up dark and shiny.
                half damp = max(_SlideStorm.z, _SlideShine.y);
                if (damp > 0.01h && kind != RIVER && kind != WATER && kind != CLOTH && kind != FUR && kind != PLAIN && kind != METAL && kind != ICE)
                {
                    // Puddles stay in the low places; a storm fills them up until everything is wet.
                    half pool = smoothstep(0.34h, 0.56h, Noise(i.world.xz * 0.045).r);
                    half wet = max(_SlideStorm.z, _SlideShine.y * (0.35h + 0.65h * pool)) * saturate(i.normal.y * 3.0h - 1.9h);
                    n = normalize(lerp(n, normalize(i.normal), wet * 0.85h));
                    base *= 1.0h - 0.35h * wet;
                    gloss = max(gloss, 0.55h * wet); shine = lerp(shine, 60.0h, wet); mirror = max(mirror, 0.85h * wet); least = max(least, 0.1h * wet);
                }

                Light sun = SlideSun(i.world);
                half lit = saturate(dot(n, sun.direction)) * sun.shadowAttenuation;
                half3 ambient = lerp(_SlideAmbientDown.rgb, _SlideAmbientUp.rgb, n.y * 0.5h + 0.5h);
                half facing = saturate(dot(n, eye)), away = 1.0h - facing;
                half rim = away * away * away * away * 0.14h;
                half3 col = base * (ambient + sun.color * lit) + _SlideAmbientUp.rgb * rim * i.color.a;
                if (mirror > 0.0h)
                {
                    half3 back = reflect(-eye, n);
                    half3 seen = Around(back);
                    #if !_SLIDE_SIMPLE
                    if (_SlideShine.x < 0.99h && i.normal.y > 0.6h && kind != PLAIN && kind != METAL)
                    {
                        // Phones without the mirror camera see mountains and trees as dark shapes above the horizon.
                        float round = back.x / (abs(back.x) + abs(back.z) + 0.001);
                        half high = Noise(float2(round * 0.55 + 0.2, 0.37)).r * 0.42h + Noise(float2(round * 2.6, 0.71)).g * 0.1h;
                        half3 dark = lerp(_SlideHaze.rgb, _SlideAmbientDown.rgb, 0.45h) * lerp(0.45h, 0.75h, saturate(back.y * 4.0h));
                        seen = lerp(seen, dark, smoothstep(high + 0.03h, high - 0.03h, back.y) * 0.8h * (1.0h - _SlideShine.x));
                    }
                    if (_SlideShine.x > 0.01h && i.normal.y > 0.6h && kind != PLAIN && kind != METAL)
                    {
                        // The picture of the mirror camera, moved a little by the ripples.
                        float2 at = GetNormalizedScreenSpaceUV(i.pos) + (n.xz - i.normal.xz) * float2(0.045, 0.075) / (1 + dist * 0.05);
                        half4 real = SAMPLE_TEXTURE2D(_SlideMirror, sampler_SlideMirror, at);
                        seen = lerp(seen, real.rgb, real.a * _SlideShine.x * saturate(2.1h - dist * 0.03h));
                    }
                    #endif
                    // A shadow on water also takes light from what is mirrored there.
                    seen *= lerp(deepShade, 1.0h, sun.shadowAttenuation);
                    if (kind == METAL) seen *= lerp(base * 2.9h, half3(1, 1, 1), away * away * away);
                    col = lerp(col, seen, saturate(least + (1.0h - least) * away * away * away) * mirror * (kind == WATER || kind == RIVER ? 1.0h : i.color.a));
                }
                #if !_SLIDE_SIMPLE
                if (rough > 0.0h)
                {
                    // How real materials shine: small and bright when smooth, wide and dull when rough, more at flat angles.
                    half3 mid = normalize(sun.direction + eye);
                    half r2 = rough * rough * rough * rough + 0.002h, nh = saturate(dot(n, mid)), lh = saturate(dot(sun.direction, mid));
                    half d = nh * nh * (r2 - 1.0h) + 1.00001h;
                    col += sun.color * (lit * min(r2 / (d * d * max(0.1h, lh * lh) * (rough * rough * 4.0h + 2.0h)), 12.0h) * 0.05h * i.color.a);
                }
                #endif
                if (gloss > 0.0h) col += sun.color * sun.shadowAttenuation * gloss * pow(saturate(dot(n, normalize(sun.direction + eye))), shine);
                // Neon tubes (they carry their own "how lit" value) lose power now and then in the rain. Slow and soft, never a strobe.
                if (_SlideStorm.z > 0.01h && abs(i.color.a * 255.0h - 10.0h) < 0.6h)
                {
                    float2 cell = floor(i.world.xz * 0.12);
                    half power = Noise(float2(dot(cell, float2(0.173, 0.291)), _Time.y * 0.035)).r;
                    base *= lerp(1.0h, 0.35h + 0.65h * smoothstep(0.36h, 0.5h, power), saturate(_SlideStorm.z * 2.0h));
                }
                col = lerp(base * 1.15h, col, own);
                col = Film(col);
                col = lerp(col, _Glow.rgb, _Glow.a);
                return half4(HAZE(col, dist, eye, i), 1);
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
            #include "Slide.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 vert(Attributes v) : SV_POSITION
            {
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(SlideWorld(v), TransformObjectToWorldNormal(v.normal), _LightDirection)));
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
