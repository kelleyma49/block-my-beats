using UnityEngine;

namespace Lumines.Skins
{
    /// <summary>
    /// Reusable ScriptableObject defining a Shadertoy background shader entry.
    /// Create via Assets -> Create -> Lumines -> Shadertoy Preset to plug in any
    /// Shadertoy shader built with Assets/Shaders/Shadertoy/ShadertoyCompat.hlsl.
    /// </summary>
    [CreateAssetMenu(fileName = "ShadertoyPreset", menuName = "Lumines/Shadertoy Preset")]
    public class ShadertoyPresetAsset : ScriptableObject
    {
        [Header("Shadertoy Metadata & Attribution")]
        public string DisplayName = "Day 584 (sfSyWD)";
        public string Author = "kukovisuals";
        public string SourceUrl = "https://www.shadertoy.com/view/sfSyWD";
        public string LicenseName = "CC BY-NC-SA 4.0";
        public string LicenseUrl = "https://creativecommons.org/licenses/by-nc-sa/4.0/deed.en";

        [Header("Image Pass Shader / Material")]
        [Tooltip("Unity shader for the Image pass written using ShadertoyCompat.hlsl.")]
        public Shader ShaderAsset;

        [Tooltip("Optional pre-configured Image material. If assigned, its shader & defaults are cloned at runtime.")]
        public Material MaterialOverride;

        [Header("Optional Multi-Pass Buffer A (Bound to Image iChannel0)")]
        [Tooltip("Optional Buffer A shader rendered each frame to a RenderTexture and bound to Image pass iChannel0.")]
        public Shader BufferAShaderAsset;

        [Tooltip("Optional pre-configured Buffer A material.")]
        public Material BufferAMaterialOverride;

        [Tooltip("Resolution scale for Buffer A RenderTexture (0.5 - 1.0). Lower values boost FPS on high-DPI Retina displays.")]
        [Range(0.25f, 1.0f)] public float BufferAResolutionScale = 0.75f;

        public bool HasBufferAPass => BufferAShaderAsset != null || BufferAMaterialOverride != null;

        [Header("Shadertoy iChannel0..3 Bindings")]
        [Tooltip("When enabled and Channel0 is unassigned, binds a live Shadertoy-format audio FFT/waveform texture driven by ProceduralSynthAudio.")]
        public bool BindAudioSpectrumToChannel0 = true;
        public Texture2D Channel0;
        public Texture2D Channel1;
        public Texture2D Channel2;
        public Texture2D Channel3;

        [Header("Lumines Reactive Playback")]
        [Range(0.1f, 3.0f)] public float TimeScale = 1.0f;
        public bool ReactToTimelineDirection = true;
        public bool ReactToFreezeAndOverdrive = true;
    }
}
