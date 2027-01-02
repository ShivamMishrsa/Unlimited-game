// Light, haze and surfaces shared by everything solid and by leaves.
#ifndef SLIDE_INCLUDED
#define SLIDE_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

CBUFFER_START(UnityPerMaterial)
    half4 _Tint, _Glow;
    half _HazeAmount;
CBUFFER_END
half4 _SlideHaze;       // rgb colour
float4 _SlideHazeRange; // x start, y 1/(end-start)
half4 _SlideAmbientUp, _SlideAmbientDown, _SlideSkyMiddle, _SlideSkyTop;
float4 _SlideSunDir;
float4 _SlideWind;      // xyz where it blows to, w how strong
half4 _SlideStorm;      // x how strong, y lightning, z how wet, w cracks in the ice
float4 _SlideRider, _SlideRiderWay; // where a ride floats, w how much wake; its way, w how fast it drifts to the side
float4 _SlideWave;      // x how high, y time
half4 _SlideShine;      // x how much of the mirror picture can be used, y how wet or polished the ground of this world is
half4 _SlideMist;       // low mist in the light of this world, a how thick
float4 _SlideMistPlane; // the slope below the rider: height over it is dot(xyz, place) + w
half4 _SlideAura;       // light that hangs in the air around the big sight ahead
float4 _SlideAhead;     // where that sight stands
half4 _SlideDrift;      // dust that streams over the ground, a how much
TEXTURE2D(_SlideNoise); SAMPLER(sampler_SlideNoise);
TEXTURE2D(_SlideMirror); SAMPLER(sampler_SlideMirror); // the world upside down; alpha 0 where only sky is
TEXTURE2D_ARRAY(_SlideMaterials); SAMPLER(sampler_SlideMaterials); // real surfaces from Tools/make_surfaces.py: rg slope, b height, a roughness
// _SlideNoise: r soft lumps, g fine grain, ba slope of the lumps
TEXTURE2D(_SlideLeaves); SAMPLER(sampler_SlideLeaves); // r shade, g where snow lies, a shape

// The same numbers as the enum Surface.
#define PLAIN 0
#define SNOW 1
#define ROCK 2
#define WOOD 3
#define WATER 4
#define EARTH 5
#define BRICK 6
#define ROOF 7
#define FACADE 8
#define ICE 10
#define STRATA 11
#define WING 12
#define STREET 13
#define CLOTH 14
#define FUR 15
#define LAVA 16
#define METAL 17
#define RIVER 18     // water with waves; skin is (across, how much it may move, along, kind)

struct Attributes { float4 pos : POSITION; float3 normal : NORMAL; half4 color : COLOR; float4 skin : TEXCOORD0; };

// The same numbers as in Waves.cs. x: height, yz: how steep it is across and along.
float3 RiverWave(float3 skin)
{
    const float part = 0.15707963;
    float3 p = float3(5 * part * skin.z + 0.25 * skin.x - 2.6 * _SlideWave.y, 8 * part * skin.z - 0.6 * skin.x - 3.7 * _SlideWave.y, 3 * part * skin.z + 0.8 * skin.x - 1.9 * _SlideWave.y);
    float3 s, c;
    sincos(p, s, c);
    const float3 big = float3(0.48, 0.24, 0.28);
    float side = saturate((5.6 - abs(skin.x)) / 1.6);
    float high = _SlideWave.x * skin.y * side * side * (3 - 2 * side);
    return high * float3(dot(big, s), dot(big * float3(0.25, -0.6, 0.8), c), dot(big * part * float3(5, 8, 3), c));
}

float3 SlideWorld(Attributes v)
{
    // Legs of animals: they swing from the hip.
    float leg = v.skin.w - floor(v.skin.w + 0.5);
    if (abs(leg) > 0.05) { float swing = sin(_Time.y * 8.0) * leg * max(0, 0.75 - v.pos.y); v.pos.z += swing * 1.6; v.pos.y += max(0, cos(_Time.y * 8.0) * leg) * 0.35 * saturate(0.5 - v.pos.y); }
    float3 world = TransformObjectToWorld(v.pos.xyz);
    // Wings beat; the far end moves most.
    if (v.skin.w > 11.5 && v.skin.w < 12.5) world.y += sin(_Time.y * 9 + world.z * 0.7) * pow(abs(v.skin.x), 1.4) * 0.5;
    if (v.skin.w > 17.5) world += TransformObjectToWorldNormal(v.normal) * RiverWave(v.skin.xyz).x;
    return world;
}

half4 Noise(float2 uv) { return SAMPLE_TEXTURE2D(_SlideNoise, sampler_SlideNoise, uv); }

// Very bright places keep some of their shape instead of turning flat white.
half3 Film(half3 c)
{
    half3 over = max(c - 0.72h, 0);
    return min(c, 0.72h) + over / (1.0h + over * 3.4h);
}

// What can be seen in a shiny thing: sky above, a bright edge at the horizon, the sun and the ground.
half3 Around(half3 dir)
{
    half3 sky = lerp(_SlideHaze.rgb, _SlideSkyMiddle.rgb, smoothstep(0.0h, 0.2h, dir.y));
    sky = lerp(sky, _SlideSkyTop.rgb, smoothstep(0.15h, 0.6h, dir.y));
    half3 ground = _SlideAmbientDown.rgb * (0.55h + 0.45h * saturate(1.0h + dir.y));
    half3 c = lerp(ground, sky, smoothstep(-0.09h, 0.05h, dir.y));
    return c + _MainLightColor.rgb * pow(saturate(dot(dir, (half3)_SlideSunDir.xyz)), 60.0h) * 1.4h;
}

// The sun, with shadows that fade out in the distance instead of ending at a line.
Light SlideSun(float3 world)
{
    Light sun = GetMainLight(TransformWorldToShadowCoord(world));
    sun.shadowAttenuation = lerp(sun.shadowAttenuation, 1.0h, GetMainLightShadowFade(world));
    return sun;
}

// What the air adds between the eye and a place: rgb is its colour, a how much of it there is.
struct SlideAir { half4 mist, far; };

SlideAir AirAt(float dist, half3 toEye)
{
    SlideAir air;
    half haze = saturate((dist - _SlideHazeRange.x) * _SlideHazeRange.y);
    half toSun = pow(saturate(dot(-toEye, (half3)_SlideSunDir.xyz)), 6.0h);
    half ahead = saturate(dot(-toEye, (half3)_SlideAhead.xyz));
    ahead *= ahead; ahead *= ahead; ahead *= ahead;
    half3 glow = _MainLightColor.rgb * toSun * 0.18h + _SlideAura.rgb * ahead;
    // Mist lies low over the slope and fills the valleys beside it. It moves slowly.
    float3 world = _WorldSpaceCameraPos - (float3)toEye * dist;
    half high = (half)clamp(dot(world, _SlideMistPlane.xyz) + _SlideMistPlane.w, -60, 60);
    half thick = saturate(0.14h - high * 0.055h);
    #if _MIST_MOVES
        thick *= 0.45h + 1.1h * Noise(world.xz * 0.017 + float2(_Time.y * 0.012, _Time.y * 0.007)).r;
    #endif
    half way = saturate((dist - 12) * 0.0125);
    air.mist = half4(_SlideMist.rgb + glow, saturate(thick * way * (2.0h - way)) * _SlideMist.a);
    // Far things take the colour of the sky behind them, so they melt into it.
    air.far = half4(lerp(_SlideHaze.rgb, _SlideSkyMiddle.rgb, smoothstep(-0.03h, 0.15h, -toEye.y) * 0.75h) + glow, haze * haze * (1.5h - 0.5h * haze) * _HazeAmount);
    return air;
}

half3 Haze(half3 col, half4 mist, half4 far)
{
    // Clear colours with a little more depth in the shadows.
    // Dull places gain the most, so nothing that is bright already gets loud.
    half most = max(col.r, max(col.g, col.b)), dull = 1.0h - saturate((most - min(col.r, min(col.g, col.b))) / max(most, 0.01h));
    col = lerp(dot(col, half3(0.3, 0.59, 0.11)).xxx, col, 1.02h + 0.24h * dull);
    col = max(0.0h, lerp(col, col * col * (3.0h - 2.0h * col), step(col, 1.0h) * 0.16h));
    return lerp(lerp(col, mist.rgb, mist.a), far.rgb, far.a);
}

half3 Haze(half3 col, float dist, half3 toEye)
{
    SlideAir air = AirAt(dist, toEye);
    return Haze(col, air.mist, air.far);
}

// On slow phones the air is worked out at the corners only.
#if _SLIDE_SIMPLE
    #define AIR_PASS(n, m) half4 mist : TEXCOORD##n; half4 far : TEXCOORD##m;
    #define AIR_CORNER(o, place) { float3 way = _WorldSpaceCameraPos - place; float dist = length(way); SlideAir air = AirAt(dist, (half3)(way / dist)); o.mist = air.mist; o.far = air.far; }
    #define HAZE(col, dist, eye, i) Haze(col, i.mist, i.far)
#else
    #define AIR_PASS(n, m)
    #define AIR_CORNER(o, place)
    #define HAZE(col, dist, eye, i) Haze(col, dist, eye)
#endif
#endif
