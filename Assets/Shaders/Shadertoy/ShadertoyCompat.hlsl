// =============================================================================
// ShadertoyCompat.hlsl
// Reusable Shadertoy -> Unity URP compatibility layer for Lumines 3D Background Canvas.
// Maps standard Shadertoy uniforms (iResolution, iTime, iTimeDelta, iFrame, iMouse,
// iDate, iChannel0..3) and Lumines VisualizerInputHub reactive inputs.
// =============================================================================

#ifndef LUMINES_SHADERTOY_COMPAT_INCLUDED
#define LUMINES_SHADERTOY_COMPAT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

// --- Standard Shadertoy Uniforms ---
CBUFFER_START(UnityPerMaterial)
    float4 iResolution;      // xy = viewport resolution (pixels), z = aspect/1.0
    float  iTime;            // shader playback time (seconds)
    float  iTimeDelta;       // render time (seconds)
    float  iFrame;           // shader playback frame
    float4 iMouse;           // xy = current mouse pixel coords, zw = click coords
    float4 iDate;            // year, month, day, time in seconds
    float4 iChannelResolution0;
    float4 iChannelResolution1;
    float4 iChannelResolution2;
    float4 iChannelResolution3;

    // --- Lumines VisualizerInputHub Reactive Inputs ---
    float  _BeatInput;
    float  _BarInput;
    float  _TimelineProgress;
    float  _TimelineDirection;
    float  _ComboEnergy;
    float  _BoardDensity;
    float  _ShockwavePulse;
    float  _FreezeAmount;
    float  _OverdriveAmount;
    float  _VisualIntensity;
    float  _HueShift;
    float4 _PrimaryColor;
    float4 _SecondaryColor;
    float4 _AccentColor;
CBUFFER_END

TEXTURE2D(iChannel0); SAMPLER(sampler_iChannel0);
TEXTURE2D(iChannel1); SAMPLER(sampler_iChannel1);
TEXTURE2D(iChannel2); SAMPLER(sampler_iChannel2);
TEXTURE2D(iChannel3); SAMPLER(sampler_iChannel3);

// --- GLSL -> HLSL Math Compatibility Helpers ---
// Note: GLSL mod(x, y) uses floor() and always returns the sign of y,
// unlike HLSL fmod() which preserves the sign of x.
inline float  st_mod(float x, float y)   { return x - y * floor(x / y); }
inline float2 st_mod(float2 x, float2 y) { return x - y * floor(x / y); }
inline float2 st_mod(float2 x, float y)  { return x - y * floor(x / y); }
inline float3 st_mod(float3 x, float3 y) { return x - y * floor(x / y); }
inline float3 st_mod(float3 x, float y)  { return x - y * floor(x / y); }
inline float4 st_mod(float4 x, float4 y) { return x - y * floor(x / y); }

inline float  st_fract(float x)  { return frac(x); }
inline float2 st_fract(float2 x) { return frac(x); }
inline float3 st_fract(float3 x) { return frac(x); }
inline float4 st_fract(float4 x) { return frac(x); }

inline float  st_mix(float a, float b, float t)    { return lerp(a, b, t); }
inline float2 st_mix(float2 a, float2 b, float t)  { return lerp(a, b, t); }
inline float3 st_mix(float3 a, float3 b, float t)  { return lerp(a, b, t); }
inline float4 st_mix(float4 a, float4 b, float t)  { return lerp(a, b, t); }

inline float4 st_texture(TEXTURE2D_PARAM(tex, samp), float2 uv)
{
    return SAMPLE_TEXTURE2D(tex, samp, uv);
}

// Fast Rodrigues hue rotation in RGB space for live HUD HueShift control
inline float3 st_hueShift(float3 col, float shift)
{
    if (abs(shift) < 0.0005) return col;
    float angle = shift * 6.2831853;
    float3 k = float3(0.57735, 0.57735, 0.57735);
    float cosA = cos(angle);
    return col * cosA + cross(k, col) * sin(angle) + k * dot(k, col) * (1.0 - cosA);
}

// Standard full-quad Shadertoy vertex stage
struct ShadertoyAttributes
{
    float4 positionOS : POSITION;
    float2 uv         : TEXCOORD0;
};

struct ShadertoyVaryings
{
    float4 positionHCS : SV_POSITION;
    float2 uv          : TEXCOORD0;
};

ShadertoyVaryings ShadertoyVert(ShadertoyAttributes IN)
{
    ShadertoyVaryings OUT;
    OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
    OUT.uv = IN.uv;
    return OUT;
}

#endif // LUMINES_SHADERTOY_COMPAT_INCLUDED
