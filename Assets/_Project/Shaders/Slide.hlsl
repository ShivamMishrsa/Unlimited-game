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
half4 _SlideDrift;      // dust that streams over the ground, a how much
TEXTURE2D(_SlideNoise); SAMPLER(sampler_SlideNoise);   // r soft lumps, g fine grain, ba slope of the lumps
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

struct Attributes { float4 pos : POSITION; float3 normal : NORMAL; half4 color : COLOR; float4 skin : TEXCOORD0; };

float3 SlideWorld(Attributes v)
{
    float3 world = TransformObjectToWorld(v.pos.xyz);
    // Wings beat; the far end moves most.
    if (v.skin.w > 11.5 && v.skin.w < 12.5) world.y += sin(_Time.y * 9 + world.z * 0.7) * pow(abs(v.skin.x), 1.4) * 0.5;
    return world;
}

half4 Noise(float2 uv) { return SAMPLE_TEXTURE2D(_SlideNoise, sampler_SlideNoise, uv); }

half3 Haze(half3 col, float dist, half3 toEye)
{
    // Less candy, more daylight.
    col = lerp(dot(col, half3(0.3, 0.59, 0.11)).xxx, col, 0.88h);
    half haze = saturate((dist - _SlideHazeRange.x) * _SlideHazeRange.y);
    half toSun = pow(saturate(dot(-toEye, (half3)_SlideSunDir.xyz)), 6.0h);
    half3 far = _SlideHaze.rgb + _MainLightColor.rgb * toSun * 0.18h;
    return lerp(col, far, haze * haze * _HazeAmount);
}
#endif
