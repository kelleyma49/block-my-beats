using UnityEngine;
using Lumines.Core;

namespace Lumines.Visualizer
{
    /// <summary>
    /// Centralized reactive input bus for the 3D background visualization canvas.
    /// Inputs can be driven by the BeatClock, LuminesBoard, ProceduralSynthAudio,
    /// Unity Inspector sliders, runtime HUD controls, or external scripts.
    /// </summary>
    public class VisualizerInputHub : MonoBehaviour
    {
        [Header("Live Rhythmic & Gameplay Inputs (0..1)")]
        [Range(0f, 1f)] public float BeatInput;
        [Range(0f, 1f)] public float BarInput;
        [Range(0f, 1f)] public float TimelineProgress;
        public int TimelineDirection = 1; // +1 L->R, -1 R->L
        [Range(0f, 1f)] public float ComboEnergy;
        [Range(0f, 1f)] public float BoardDensity;
        [Range(0f, 1f)] public float ShockwavePulse;
        [Range(0f, 1f)] public float FreezeAmount;
        [Range(0f, 1f)] public float OverdriveAmount;

        [Header("Audio Spectrum Bands (8 bands, 0..1)")]
        public float[] SpectrumBands = new float[8];

        [Header("Interactive User Visual Controls")]
        [Tooltip("How much the central 3D sphere expands on each BeatInput pulse.")]
        [Range(0f, 0.75f)] public float BeatSphereExpansionAmount = 0.24f;

        [Tooltip("Master multiplier for 3D visual motion and HDR glow intensity.")]
        [Range(0.2f, 2.5f)] public float VisualIntensity = 1.0f;

        [Tooltip("Controls rotation speed and direction of 3D background geometry.")]
        [Range(-3f, 3f)] public float OrbitSpeedMultiplier = 1.0f;

        [Tooltip("Shifts the hue of the entire 3D background palette (0..1).")]
        [Range(0f, 1f)] public float HueShift = 0f;

        [Tooltip("Amplitude of subtle 3D parallax camera sway.")]
        [Range(0f, 2f)] public float CameraSwayAmount = 0.55f;

        [Tooltip("When true, automatic game BeatClock pulses are ignored so you can drive BeatInput manually.")]
        public bool ManualBeatOverride = false;

        [Header("Theme Palette")]
        public Color PrimaryColor = new Color(0.10f, 0.78f, 1.00f, 1f);
        public Color SecondaryColor = new Color(0.95f, 0.18f, 0.65f, 1f);
        public Color AccentColor = new Color(0.50f, 1.00f, 0.82f, 1f);
        public Color SkyColor = new Color(0.03f, 0.04f, 0.09f, 1f);
        public Color ShockwaveColor = Color.white;

        private float _manualBeatPulse;
        private float _manualShockwave;
        private float _targetComboEnergy;

        public Color EffectivePrimary => ApplyHueShift(PrimaryColor, HueShift);
        public Color EffectiveSecondary => ApplyHueShift(SecondaryColor, HueShift);
        public Color EffectiveAccent => ApplyHueShift(AccentColor, HueShift);

        /// <summary>Effective beat signal combining automatic music beat and manual beat triggers.</summary>
        public float EffectiveBeat => Mathf.Clamp01(ManualBeatOverride ? _manualBeatPulse : Mathf.Max(BeatInput, _manualBeatPulse));

        private void Awake()
        {
            if (SpectrumBands == null || SpectrumBands.Length != 8)
                SpectrumBands = new float[8];
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _manualBeatPulse = Mathf.MoveTowards(_manualBeatPulse, 0f, dt * 3.5f);
            _manualShockwave = Mathf.MoveTowards(_manualShockwave, 0f, dt * 1.4f);
            ShockwavePulse = Mathf.Max(Mathf.MoveTowards(ShockwavePulse, 0f, dt * 1.35f), _manualShockwave);
            _targetComboEnergy = Mathf.MoveTowards(_targetComboEnergy, 0f, dt * 0.14f);
            ComboEnergy = Mathf.Lerp(ComboEnergy, _targetComboEnergy, dt * 4.5f);
        }

        /// <summary>
        /// Fires a beat impulse (e.g., from BeatClock, a button, or hotkey) that expands the 3D sphere!
        /// </summary>
        public void TriggerBeat(float strength = 1f, bool isBarDownbeat = false)
        {
            float clamped = Mathf.Clamp01(strength);
            _manualBeatPulse = Mathf.Max(_manualBeatPulse, clamped);
            if (!ManualBeatOverride)
            {
                BeatInput = Mathf.Max(BeatInput, clamped);
            }
            if (isBarDownbeat)
            {
                BarInput = Mathf.Max(BarInput, clamped);
            }
        }

        /// <summary>
        /// Fires a radial 3D shockwave pulse across the background canvas.
        /// </summary>
        public void TriggerShockwave(Color color, float strength = 1f)
        {
            ShockwaveColor = color;
            _manualShockwave = Mathf.Max(_manualShockwave, Mathf.Clamp01(strength));
            ShockwavePulse = Mathf.Max(ShockwavePulse, _manualShockwave);
        }

        /// <summary>
        /// Adds combo energy (0..1) when squares clear or special blocks activate.
        /// </summary>
        public void AddEnergy(float amount)
        {
            _targetComboEnergy = Mathf.Clamp01(_targetComboEnergy + amount);
        }

        public void PushClockAndBoardInputs(
            float beatPulse,
            float barPulse,
            float timelineNorm,
            int timelineDir,
            float density,
            bool isFrozen,
            bool isOverdrive,
            float dt)
        {
            if (!ManualBeatOverride)
            {
                BeatInput = Mathf.Max(beatPulse, _manualBeatPulse);
            }
            else
            {
                BeatInput = _manualBeatPulse;
            }

            BarInput = barPulse;
            TimelineProgress = Mathf.Clamp01(timelineNorm);
            TimelineDirection = timelineDir >= 0 ? 1 : -1;
            BoardDensity = Mathf.Lerp(BoardDensity, Mathf.Clamp01(density), dt * 3f);
            FreezeAmount = Mathf.Lerp(FreezeAmount, isFrozen ? 1f : 0f, dt * 6f);
            OverdriveAmount = Mathf.Lerp(OverdriveAmount, isOverdrive ? 1f : 0f, dt * 4f);
        }

        public void TriggerSpecialReaction(SpecialEventKind kind, Color accent)
        {
            switch (kind)
            {
                case SpecialEventKind.Bomb:
                case SpecialEventKind.ColorDrain:
                case SpecialEventKind.AllClear:
                case SpecialEventKind.LevelUp:
                    TriggerShockwave(accent, 1.0f);
                    AddEnergy(0.45f);
                    break;
                case SpecialEventKind.Chain:
                case SpecialEventKind.Overdrive:
                case SpecialEventKind.Reverse:
                    TriggerShockwave(accent, 0.78f);
                    AddEnergy(0.32f);
                    break;
                case SpecialEventKind.Freeze:
                    TriggerShockwave(new Color(0.35f, 0.95f, 1f), 0.70f);
                    break;
                default:
                    TriggerShockwave(accent, 0.45f);
                    AddEnergy(0.18f);
                    break;
            }
        }

        public void ApplyThemePalette(Color primary, Color secondary, Color accent, Color sky)
        {
            PrimaryColor = primary;
            SecondaryColor = secondary;
            AccentColor = accent;
            SkyColor = sky;
        }

        public static Color ApplyHueShift(Color c, float shift)
        {
            if (Mathf.Abs(shift) < 0.001f) return c;
            Color.RGBToHSV(c, out float h, out float s, out float v);
            h = Mathf.Repeat(h + shift, 1f);
            Color shifted = Color.HSVToRGB(h, s, v);
            shifted.a = c.a;
            return shifted;
        }
    }
}
