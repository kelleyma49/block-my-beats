using UnityEngine;
using UnityEngine.Rendering;

namespace Lumines.Skins
{
    /// <summary>
    /// Helper to create URP-compatible Lit and Unlit materials cleanly with HDR emission and transparency.
    /// </summary>
    public static class MaterialHelper
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        private static readonly int SurfaceId = Shader.PropertyToID("_Surface");
        private static readonly int BlendId = Shader.PropertyToID("_Blend");
        private static readonly int SrcBlendId = Shader.PropertyToID("_SrcBlend");
        private static readonly int DstBlendId = Shader.PropertyToID("_DstBlend");
        private static readonly int ZWriteId = Shader.PropertyToID("_ZWrite");

        public static Shader FindLitShader()
        {
            return Shader.Find("Universal Render Pipeline/Lit")
                   ?? Shader.Find("Standard")
                   ?? Shader.Find("Sprites/Default");
        }

        public static Shader FindUnlitShader()
        {
            return Shader.Find("Universal Render Pipeline/Unlit")
                   ?? Shader.Find("Unlit/Color")
                   ?? Shader.Find("Sprites/Default");
        }

        public static Material CreateLitMaterial(
            Color baseColor,
            Color emissionColor = default,
            float metallic = 0.25f,
            float smoothness = 0.78f,
            bool transparent = false,
            string name = "LuminesLitMat")
        {
            var mat = new Material(FindLitShader()) { name = name };
            SetBaseColor(mat, baseColor);
            if (mat.HasProperty(MetallicId)) mat.SetFloat(MetallicId, metallic);
            if (mat.HasProperty(SmoothnessId)) mat.SetFloat(SmoothnessId, smoothness);

            if (emissionColor.r > 0.001f || emissionColor.g > 0.001f || emissionColor.b > 0.001f)
            {
                SetEmission(mat, emissionColor);
            }

            if (transparent)
            {
                ConfigureTransparent(mat);
            }

            return mat;
        }

        public static Material CreateUnlitMaterial(Color color, bool transparent = false, string name = "LuminesUnlitMat")
        {
            var mat = new Material(FindUnlitShader()) { name = name };
            SetBaseColor(mat, color);
            if (transparent)
            {
                ConfigureTransparent(mat);
            }
            return mat;
        }

        public static void SetBaseColor(Material mat, Color color)
        {
            if (mat == null) return;
            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, color);
            if (mat.HasProperty(ColorId)) mat.SetColor(ColorId, color);
        }

        public static void SetEmission(Material mat, Color hdrEmission)
        {
            if (mat == null) return;
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty(EmissionColorId))
                mat.SetColor(EmissionColorId, hdrEmission);
        }

        public static void ConfigureTransparent(Material mat)
        {
            if (mat == null) return;
            if (mat.HasProperty(SurfaceId)) mat.SetFloat(SurfaceId, 1f);
            if (mat.HasProperty(BlendId)) mat.SetFloat(BlendId, 0f);
            if (mat.HasProperty(SrcBlendId)) mat.SetFloat(SrcBlendId, (float)BlendMode.SrcAlpha);
            if (mat.HasProperty(DstBlendId)) mat.SetFloat(DstBlendId, (float)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty(ZWriteId)) mat.SetFloat(ZWriteId, 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
        }

        public static void ConfigureOpaque(Material mat)
        {
            if (mat == null) return;
            if (mat.HasProperty(SurfaceId)) mat.SetFloat(SurfaceId, 0f);
            if (mat.HasProperty(SrcBlendId)) mat.SetFloat(SrcBlendId, (float)BlendMode.One);
            if (mat.HasProperty(DstBlendId)) mat.SetFloat(DstBlendId, (float)BlendMode.Zero);
            if (mat.HasProperty(ZWriteId)) mat.SetFloat(ZWriteId, 1f);
            mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Geometry;
        }
    }
}
