// =============================================================================
// Shadertoy Port: "Day 584" by kukovisuals
// Original URL:   https://www.shadertoy.com/view/sfSyWD
// License:        Creative Commons Attribution-NonCommercial-ShareAlike 4.0
//                 International License (CC BY-NC-SA 4.0)
//                 https://creativecommons.org/licenses/by-nc-sa/4.0/deed.en
//
// Original notes & credits:
//   - Inspired by "awakening of ultron" server/circuit tunnel with translucent cubes.
//   - Transparency & glow accumulation technique adapted from @Shane.
//   - sdBox SDF by Inigo Quilez (iq).
//
// Modifications for Lumines Neon (CC BY-NC-SA 4.0 ShareAlike):
//   - Ported from Shadertoy GLSL to Unity URP HLSL via ShadertoyCompat.hlsl.
//   - Bound to Lumines VisualizerInputHub reactive inputs (_BeatInput, _ComboEnergy,
//     _ShockwavePulse, _VisualIntensity, _HueShift, and beat-synced iTime).
// =============================================================================

Shader "Lumines/Shadertoy/Day584_sfSyWD"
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

            // vec3 to float hash (original Day 584)
            float hash31(float3 p)
            {
                return st_fract(sin(dot(p, float3(12.989, 78.233, 57.263))) * 43758.5453);
            }

            // iq sdBox
            float sdBox(float3 p, float3 b)
            {
                float3 q = abs(p) - b;
                return length(max(q, 0.0)) + min(max(q.x, max(q.y, q.z)), 0.0);
            }

            // Encapsulated @Shane-style global state for clean Metal/URP compatibility
            struct Day584State
            {
                float3 gID;
                float  gCore;
                float  gCoreD;
                float3 gCoreID;
                float4 gGlow;
            };

            float map(float3 p, inout Day584State st)
            {
                float3 p1 = p;
                float3 p2 = p;

                float2 a = abs(p1.xy);
                p1.xy = a;
                p1.y -= 8.0;
                p1.y = abs(p1.y) - 4.0;

                float celx = 2.0;
                float celz = 2.0;

                float2 id1 = floor(p1.xz / celx) + 0.5;

                // GLSL floored repetition
                p1 = float3(
                    st_mod(p1.x, celx) - 0.5 * celx,
                    p1.y,
                    st_mod(p1.z, celx) - 0.5 * celx
                );

                // Side boxes repeat in y, z
                p2.x = abs(p2.x) - 5.0;
                float2 id2 = floor(float2((p2.y + 4.0) / celz, p2.z / celx)) + 0.5;

                p2 = float3(
                    p2.x,
                    st_mod(p2.y, celz) - 0.5 * celz,
                    st_mod(p2.z, celx) - 0.5 * celx
                );

                // Box heights
                float h1 = hash31(float3(id1, 1.0)) * 0.5 + 0.6;
                float h2 = hash31(float3(id2, 2.0)) * 0.5 + 0.4;

                // Lights animation
                st.gGlow.w = smoothstep(0.992, 0.997, sin(h1 * 6.2831 + iTime * 0.25) * 0.5 + 0.5);

                // Subtle beat-reactive expansion of the inner glowing cores
                float coreExpand = 1.0 + _BeatInput * 0.22 + _ShockwavePulse * 0.18;

                // Top/bottom tunnel boxes & cores
                float d1 = abs(sdBox(p1, float3(h2, h1, 0.5))) - 0.01;
                float d4 = abs(sdBox(p1, float3(0.7 / 4.0, h1 / 4.0, 0.5 / 4.0) * coreExpand));

                // Remove overlapping boxes
                if (id1.x < 3.0 && id1.x > 2.0)
                {
                    d1 = 1e5;
                    d4 = 1e5;
                }

                // Left/right tunnel boxes & cores
                float d2 = abs(sdBox(p2, float3(h2, h1, 0.5))) - 0.01;
                float d3 = abs(sdBox(p2, float3(h2 / 3.0, 0.2, 0.15) * coreExpand));

                st.gID     = min(d1, d4) < min(d2, d3) ? float3(id1, 1.0) : float3(id2, 2.0);
                st.gCore   = min(d3, d4) < min(d1, d2) ? 1.0 : 0.0;
                st.gCoreD  = min(d3, d4);
                st.gCoreID = d4 < d3 ? float3(id1, 1.0) : float3(id2, 2.0);

                return min(min(min(d1, d4), d3), d2);
            }

            void mainImage(out float4 O, in float2 I)
            {
                const float GLOW_FALLOFF = 220.0;

                float2 R = max(iResolution.xy, float2(1.0, 1.0));
                float2 uv = (2.0 * I - R) / R.y;

                float3 ro = float3(0.0, 0.0, -iTime * 3.0);
                float3 rd = normalize(float3(uv, -1.0));
                float3 col = float3(0.0, 0.0, 0.1);

                float dt = 0.0;
                float layers = 0.0;

                // Unit ray jitter (original @Shane / Day 584)
                rd *= 0.985 + hash31(rd) * 0.05;

                // Surface distance threshold
                float thD = 0.015;

                // Lumines reactive glow multiplier
                float intensity = max(0.2, _VisualIntensity);
                float reactiveBoost = (1.0 + _BeatInput * 0.45 + _ComboEnergy * 0.55 + _ShockwavePulse * 0.65) * intensity;

                Day584State st;
                st.gID = 0.0;
                st.gCore = 0.0;
                st.gCoreD = 1.0;
                st.gCoreID = 0.0;
                st.gGlow = 0.0;

                [loop]
                for (int i = 0; i < 70; i++)
                {
                    if (layers > 20.0 || col.x < 0.0 || dt > 20.0) break;

                    float3 p = ro + rd * dt;
                    float h = map(p, st);

                    // Nearest core color: red-orange or cyan-blue (shifted by HUD HueShift)
                    float3 coreCol = hash31(st.gCoreID + float3(0.0, 0.0, 70.0)) > 0.5
                        ? float3(1.0, 0.12, 0.04)
                        : float3(0.1, 0.45, 1.0);
                    coreCol = max(0.0, st_hueShift(coreCol, _HueShift));

                    // Cryo tint when Timeline Freeze is active
                    if (_FreezeAmount > 0.01)
                    {
                        coreCol = lerp(coreCol, float3(0.30, 0.92, 1.0), _FreezeAmount * 0.55);
                    }

                    float aD = (thD - abs(h) * (5.0 / 15.0)) / thD;

                    if (aD > 0.0)
                    {
                        float3 albedo = float3(1.0, 1.0, 1.0);

                        float s = hash31(st.gID + float3(0.0, 0.0, 50.0));
                        float r = hash31(st.gID + float3(0.0, 0.0, 20.0));

                        float w = 0.1 + 0.3 * sin(iTime * 6.0 + r * 6.2831);
                        float g = step(0.5, s) * smoothstep(0.1, 0.5, w);

                        if (st.gCore > 0.5)
                        {
                            float c = hash31(st.gID + float3(0.0, 0.0, 70.0));
                            float3 baseCore = c > 0.5
                                ? float3(1.0, 0.12, 0.04)
                                : float3(0.1, 0.45, 1.0);
                            baseCore = max(0.0, st_hueShift(baseCore, _HueShift));
                            albedo = baseCore * 2.5 * (0.5 + 5.0 * g) * reactiveBoost;
                        }

                        col += albedo * aD * aD * (5.0 - 2.0 * aD) / (1.0 + dt * dt * 0.2) * 0.31 * (0.2 + 1.0 * g);
                        layers += 1.0;
                    }

                    float stp    = max(abs(h) * 0.5, thD * 1.2);
                    float dFrame = st.gCoreD;
                    float fall   = 2.0 / (1.0 + dFrame * dFrame * GLOW_FALLOFF);
                    float mask   = 1.0 - smoothstep(0.0, 2.0, abs(dFrame));

                    col += coreCol * 40.0 * stp * fall * mask * reactiveBoost / (1.0 + dt * dt * 0.2);

                    dt += stp;
                }

                // Exponential tone mapping (original Day 584)
                col = 1.0 - exp(-col);
                O = float4(col, 1.0);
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
