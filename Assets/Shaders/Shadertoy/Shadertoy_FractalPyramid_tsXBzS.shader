// =============================================================================
// Shadertoy Port: "fractal pyramid" by bradjamesgrant
// Original URL:   https://www.shadertoy.com/view/tsXBzS
// License:        Creative Commons Attribution-NonCommercial-ShareAlike 4.0
//                 International License (CC BY-NC-SA 4.0)
//                 https://creativecommons.org/licenses/by-nc-sa/4.0/deed.en
//
// Original description:
//   "Creating multiple shapes with one SDF evaluation by repeatedly rotating
//    and folding space"
//
// Modifications for Lumines Neon (CC BY-NC-SA 4.0 ShareAlike):
//   - Ported from Shadertoy GLSL to Unity URP HLSL via ShadertoyCompat.hlsl.
//   - Bound to Lumines VisualizerInputHub reactive inputs (_BeatInput, _ComboEnergy,
//     _ShockwavePulse, _FreezeAmount, _VisualIntensity, _HueShift, and reactive iTime).
// =============================================================================

Shader "Lumines/Shadertoy/FractalPyramid_tsXBzS"
{
    Properties
    {
        iChannel0 ("iChannel0", 2D) = "black" {}
        iChannel1 ("iChannel1", 2D) = "black" {}
        iChannel2 ("iChannel2", 2D) = "black" {}
        iChannel3 ("iChannel3", 2D) = "black" {}
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Background"
        }

        Pass
        {
            Name "ShadertoyImagePass"
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex ShadertoyVert
            #pragma fragment ShadertoyFrag
            #pragma target 3.5

            #include "ShadertoyCompat.hlsl"

            float3 palette(float d)
            {
                float3 colA = float3(0.2, 0.7, 0.9);
                float3 colB = float3(1.0, 0.0, 1.0);
                float3 c = st_mix(colA, colB, d);
                c = st_hueShift(c, _HueShift);
                if (_FreezeAmount > 0.01)
                {
                    c = lerp(c, float3(0.32, 0.94, 1.0), _FreezeAmount * 0.55);
                }
                return max(0.0, c);
            }

            // Explicit equivalent of GLSL `p * mat2(c, s, -s, c)` (column-major)
            float2 rotate2D(float2 p, float a)
            {
                float c = cos(a);
                float s = sin(a);
                return float2(p.x * c + p.y * s, -p.x * s + p.y * c);
            }

            float map(float3 p, float foldOffset)
            {
                float t = iTime * 0.2;
                [unroll]
                for (int i = 0; i < 8; ++i)
                {
                    p.xz = rotate2D(p.xz, t);
                    p.xy = rotate2D(p.xy, t * 1.89);
                    p.xz = abs(p.xz);
                    p.xz -= foldOffset;
                }
                return dot(sign(p), p) / 5.0;
            }

            float4 rm(float3 ro, float3 rd)
            {
                float t = 0.0;
                float3 col = float3(0.0, 0.0, 0.0);
                float d = 1.0;

                // Beat & shockwave subtly breathe the fractal fold spacing & volumetric glow
                float foldOffset = 0.5 + _BeatInput * 0.055 + _ShockwavePulse * 0.07;
                float intensity = max(0.2, _VisualIntensity);
                float glowBoost = (1.0 + _BeatInput * 0.40 + _ComboEnergy * 0.55 + _ShockwavePulse * 0.65) * intensity;

                [loop]
                for (int i = 0; i < 64; i++)
                {
                    float3 p = ro + rd * t;
                    d = map(p, foldOffset) * 0.5;
                    if (d < 0.02)
                    {
                        break;
                    }
                    if (d > 100.0)
                    {
                        break;
                    }
                    col += palette(length(p) * 0.1) * glowBoost / (400.0 * max(d, 0.001));
                    t += d;
                }

                // Soft HDR rolloff so URP Bloom stays vivid without clipping
                col = max(0.0, col);
                return float4(col, 1.0);
            }

            void mainImage(out float4 fragColor, in float2 fragCoord)
            {
                float2 R = max(iResolution.xy, float2(1.0, 1.0));
                float2 uv = (fragCoord - (R * 0.5)) / R.x;

                float3 ro = float3(0.0, 0.0, -50.0);
                ro.xz = rotate2D(ro.xz, iTime);

                float3 cf = normalize(-ro);
                float3 cs = normalize(cross(cf, float3(0.0, 1.0, 0.0)));
                float3 cu = normalize(cross(cf, cs));

                float3 uuv = ro + cf * 3.0 + uv.x * cs + uv.y * cu;
                float3 rd = normalize(uuv - ro);

                fragColor = rm(ro, rd);
            }

            half4 ShadertoyFrag(ShadertoyVaryings IN) : SV_Target
            {
                float2 fragCoord = IN.uv * max(iResolution.xy, float2(1.0, 1.0));
                float4 fragColor = 0.0;
                mainImage(fragColor, fragCoord);
                return half4(fragColor);
            }
            ENDHLSL
        }
    }
}
