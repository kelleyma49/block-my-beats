// =============================================================================
// Shadertoy Port: "1130 H" (Buffer A Pass) by metaglsl
// Original URL:   https://www.shadertoy.com/view/7cSyDW
// License:        Creative Commons Attribution-NonCommercial-ShareAlike 4.0
//                 International License (CC BY-NC-SA 4.0)
//                 https://creativecommons.org/licenses/by-nc-sa/4.0/deed.en
//
// Modifications for Lumines Neon (CC BY-NC-SA 4.0 ShareAlike):
//   - Ported Buffer A volumetric fractal tunnel from Shadertoy GLSL to Unity URP HLSL
//     via ShadertoyCompat.hlsl with NaN-safe math for Metal/URP compatibility.
//   - Bound to Lumines VisualizerInputHub reactive inputs (_BeatInput, _ComboEnergy,
//     _ShockwavePulse, _FreezeAmount, _VisualIntensity, _HueShift, and reactive iTime).
// =============================================================================

Shader "Lumines/Shadertoy/1130H_7cSyDW_BufferA"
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
        }

        Pass
        {
            Name "ShadertoyBufferAPass"
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex ShadertoyVert
            #pragma fragment ShadertoyFrag
            #pragma target 3.5

            #include "ShadertoyCompat.hlsl"

            // Exact GLSL equivalent of `v * mat2(cos(a + vec4(0, 33, 11, 0)))`
            float2 rotN(float2 v, float a)
            {
                float4 m = cos(a + float4(0.0, 33.0, 11.0, 0.0));
                return float2(v.x * m.x + v.y * m.y, v.x * m.z + v.y * m.w);
            }

            void mainImage(out float4 o, in float2 C)
            {
                float t = iTime;
                float3 res = max(iResolution.xyz, float3(1.0, 1.0, 1.0));
                float3 d = normalize(float3(C - 0.5 * res.xy, res.y));

                d.xy = rotN(d.xy, sin(t));
                d.yz = rotN(d.yz, cos(t * 0.4) * 0.15);
                d.xz = rotN(d.xz, -sin(t * 0.3) * 0.2);

                o = float4(0.0, 0.0, 0.0, 1.0);
                float g = 0.0;
                float e = 0.0;
                float R = 1.0;
                float r = 1.0;
                float s = 0.0;

                // Subtle Lumines reactive tunnel breathing & luminance boost
                float tunnelRadius = 2.5 + _BeatInput * 0.14 + _ShockwavePulse * 0.18;
                float intensity = max(0.2, _VisualIntensity);
                float reactiveBoost = (1.0 + _BeatInput * 0.35 + _ComboEnergy * 0.45 + _ShockwavePulse * 0.60) * intensity;

                [loop]
                for (int i = 0; i < 80; i++)
                {
                    float3 p = d * g;
                    p.z += t;

                    p.xy += float2(
                        cos(t * 0.5) + sin(t * 0.3) - sin(p.z * 0.3),
                        sin(t * 0.5) + cos(t * 0.2) - cos(p.z * 0.2)
                    );
                    float lenPxy = max(length(p.xy), 1e-4);
                    e = tunnelRadius - lenPxy;

                    float3 v = float3(
                        rotN(p.xy, sin(t)) + 0.35 * float2(sin(p.z * 0.5 + t * 0.3), cos(p.z * 0.4 + t * 0.2)),
                        p.z * 0.5
                    );

                    // Matches GLSL `for (s; s++ < 4.;)`
                    [loop]
                    while (s < 4.0)
                    {
                        s += 1.0;
                        v += sin(v.yzx * s * 0.6 + t * 0.5) * 0.6 / s;
                    }

                    r = max(length(v.xy), 1e-4);
                    R = r;
                    s = atan2(v.x, v.y) - t;
                    v = float3(log(R) + s * 0.3183 - t, sin(5.0 * s) * 0.5, v.y / R + p.z * 0.3) + 0.5;

                    [unroll]
                    for (int j = 0; j < 9; j++)
                    {
                        v -= round(v);
                        s = dot(v, v) + 0.25;
                        R *= s;
                        v /= s;
                    }

                    e = max(e, -R * 8.0);

                    // Original outer loop increment/accumulation step
                    e = abs(e) * 0.6 + 0.003;
                    g += e;

                    v = 0.5 * exp(-sin(float3(4.0, 5.0, 1.0) + 4.0 / r));
                    s = 1.0 - abs(dot(p.xy, d.xy)) / lenPxy;
                    s = s * s * s * exp(-g * 0.3);
                    v = st_mix(v, float3(0.6, 0.85, 1.0), s * 0.8);

                    o.rgb += (exp(-e * 9.0) * (1.0 + s) / 70.0 + exp(-R * 300.0) / 40.0) * v * reactiveBoost
                           + (exp(-e * 600.0) / float3(3.0, 6.0, 12.0) / 100.0) * reactiveBoost;
                }

                o.rgb = max(o.rgb - log(1.0 + abs(e)) * 0.3, 0.0);
                o.rgb = max(0.0, st_hueShift(o.rgb, _HueShift));

                if (_FreezeAmount > 0.01)
                {
                    o.rgb = lerp(o.rgb, o.rgb * float3(0.55, 1.15, 1.45), _FreezeAmount * 0.65);
                }

                o.a = 1.0;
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
