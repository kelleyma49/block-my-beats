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

        [Header("Shader / Material")]
        [Tooltip("Unity shader written using ShadertoyCompat.hlsl (e.g., Lumines/Shadertoy/Day584_sfSyWD).")]
        public Shader ShaderAsset;

        [Tooltip("Optional pre-configured material. If assigned, its shader & defaults are cloned at runtime.")]
        public Material MaterialOverride;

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
