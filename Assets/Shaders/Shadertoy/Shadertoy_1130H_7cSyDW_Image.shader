// =============================================================================
// Shadertoy Port: "1130 H" (Image Pass - Radial Bokeh Blur) by metaglsl
// Original URL:   https://www.shadertoy.com/view/7cSyDW
// License:        Creative Commons Attribution-NonCommercial-ShareAlike 4.0
//                 International License (CC BY-NC-SA 4.0)
//                 https://creativecommons.org/licenses/by-nc-sa/4.0/deed.en
//
// Reads Buffer A via iChannel0 (linear, clamp) and applies the original 48-tap
// golden-angle radial depth-of-field blur.
// =============================================================================

Shader "Lumines/Shadertoy/1130H_7cSyDW_Image"
{
    Properties
    {
        iChannel0 ("iChannel0 (Buffer A)", 2D) = "black" {}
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

            void mainImage(out float4 o, in float2 C)
            {
                float2 r = max(iResolution.xy, float2(1.0, 1.0));
                float2 uv = C / r;
                float edgeBlur = smoothstep(0.2, 0.625, length(uv - 0.5)) * r.y / 277.0;

                o = float4(0.0, 0.0, 0.0, 0.0);

                [loop]
                for (int i = 0; i < 48; i++)
                {
                    float fi = (float)i;
                    float2 offset = edgeBlur * sqrt(fi + 0.5) * cos(fi * 2.4 + float2(0.0, 11.0)) / r;
                    o += st_texture(TEXTURE2D_ARGS(iChannel0, sampler_iChannel0), saturate(uv + offset)) / 48.0;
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
