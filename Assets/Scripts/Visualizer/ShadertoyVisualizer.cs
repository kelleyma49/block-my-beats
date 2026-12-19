using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Lumines.Skins;

namespace Lumines.Visualizer
{
    /// <summary>
    /// Reusable Shadertoy 3D background visualization canvas.
    /// Renders any Shadertoy shader built with ShadertoyCompat.hlsl on a full-frustum 3D backdrop
    /// behind the translucent Lumines board, feeding both standard Shadertoy uniforms
    /// (iResolution, iTime, iTimeDelta, iFrame, iMouse, iDate, iChannel0..3) and all
    /// Lumines VisualizerInputHub reactive inputs.
    /// </summary>
    public class ShadertoyVisualizer : VisualizerModuleBase
    {
        public const string DefaultExampleShaderName = "Lumines/Shadertoy/Day584_sfSyWD";
        public const string FractalPyramidShaderName = "Lumines/Shadertoy/FractalPyramid_tsXBzS";

        [Header("Shadertoy Presets (Add any ShadertoyPresetAsset here)")]
        public List<ShadertoyPresetAsset> Presets = new List<ShadertoyPresetAsset>();

        [SerializeField] private int _activePresetIndex;

        public int ActivePresetIndex => _activePresetIndex;

        public ShadertoyPresetAsset GetPreset(int index)
        {
            if (Presets == null || index < 0 || index >= Presets.Count) return null;
            return Presets[index];
        }

        public ShadertoyPresetAsset ActiveShadertoyPreset =>
            (Presets != null && Presets.Count > 0)
                ? Presets[Mathf.Clamp(_activePresetIndex, 0, Presets.Count - 1)]
                : null;

        public override string DisplayName
        {
            get
            {
                var p = ActiveShadertoyPreset;
                return p != null ? $"Shadertoy: {p.DisplayName}" : "Shadertoy: Day 584 (sfSyWD)";
            }
        }

        public string ActiveAttributionLine
        {
            get
            {
                var p = ActiveShadertoyPreset;
                if (p != null)
                    return $"\"{p.DisplayName}\" by {p.Author} ({p.LicenseName})";
                return "\"Day 584\" by kukovisuals (CC BY-NC-SA 4.0)";
            }
        }

        public int PresetCount => Presets != null ? Presets.Count : 0;

        private MeshRenderer _quadRenderer;
        private Transform _quadTransform;
        private Material _runtimeMat;
        private Texture2D _audioChannelTex;
        private Color32[] _audioPixels;

        private float _shaderTime;
        private int _frameCount;
        private Vector4 _mouseUniform;
        private bool _geometryBuilt;

        // Cached Shadertoy & Lumines uniform property IDs
        private static readonly int IdResolution = Shader.PropertyToID("iResolution");
        private static readonly int IdTime = Shader.PropertyToID("iTime");
        private static readonly int IdTimeDelta = Shader.PropertyToID("iTimeDelta");
        private static readonly int IdFrame = Shader.PropertyToID("iFrame");
        private static readonly int IdMouse = Shader.PropertyToID("iMouse");
        private static readonly int IdDate = Shader.PropertyToID("iDate");
        private static readonly int IdChannel0 = Shader.PropertyToID("iChannel0");
        private static readonly int IdChannel1 = Shader.PropertyToID("iChannel1");
        private static readonly int IdChannel2 = Shader.PropertyToID("iChannel2");
        private static readonly int IdChannel3 = Shader.PropertyToID("iChannel3");
        private static readonly int IdChanRes0 = Shader.PropertyToID("iChannelResolution0");
        private static readonly int IdChanRes1 = Shader.PropertyToID("iChannelResolution1");
        private static readonly int IdChanRes2 = Shader.PropertyToID("iChannelResolution2");
        private static readonly int IdChanRes3 = Shader.PropertyToID("iChannelResolution3");

        private static readonly int IdBeatInput = Shader.PropertyToID("_BeatInput");
        private static readonly int IdBarInput = Shader.PropertyToID("_BarInput");
        private static readonly int IdTimelineProgress = Shader.PropertyToID("_TimelineProgress");
        private static readonly int IdTimelineDirection = Shader.PropertyToID("_TimelineDirection");
        private static readonly int IdComboEnergy = Shader.PropertyToID("_ComboEnergy");
        private static readonly int IdBoardDensity = Shader.PropertyToID("_BoardDensity");
        private static readonly int IdShockwavePulse = Shader.PropertyToID("_ShockwavePulse");
        private static readonly int IdFreezeAmount = Shader.PropertyToID("_FreezeAmount");
        private static readonly int IdOverdriveAmount = Shader.PropertyToID("_OverdriveAmount");
        private static readonly int IdVisualIntensity = Shader.PropertyToID("_VisualIntensity");
        private static readonly int IdHueShift = Shader.PropertyToID("_HueShift");
        private static readonly int IdPrimaryColor = Shader.PropertyToID("_PrimaryColor");
        private static readonly int IdSecondaryColor = Shader.PropertyToID("_SecondaryColor");
        private static readonly int IdAccentColor = Shader.PropertyToID("_AccentColor");

        public void SetPresets(List<ShadertoyPresetAsset> presets)
        {
            if (presets != null && presets.Count > 0)
            {
                Presets = new List<ShadertoyPresetAsset>(presets);
                _activePresetIndex = Mathf.Clamp(_activePresetIndex, 0, Presets.Count - 1);
                if (_geometryBuilt) RebuildActiveMaterial();
            }
        }

        public void SelectShadertoyPreset(int index)
        {
            if (Presets == null || Presets.Count == 0) return;
            _activePresetIndex = ((index % Presets.Count) + Presets.Count) % Presets.Count;
            _shaderTime = 0f;
            _frameCount = 0;
            RebuildActiveMaterial();
        }

        public void CycleShadertoyPreset()
        {
            if (Presets == null || Presets.Count <= 1) return;
            SelectShadertoyPreset(_activePresetIndex + 1);
        }

        public override void BuildSceneGeometry()
        {
            if (_geometryBuilt) return;
            _geometryBuilt = true;

            EnsureAudioTexture();
            EnsureDefaultPreset();

            var quadGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quadGo.name = "ShadertoyBackdropQuad";
            quadGo.transform.SetParent(transform, false);
            var col = quadGo.GetComponent<Collider>();
            if (col != null) Destroy(col);

            _quadTransform = quadGo.transform;
            _quadRenderer = quadGo.GetComponent<MeshRenderer>();
            _quadRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _quadRenderer.receiveShadows = false;

            RebuildActiveMaterial();
        }

        private void EnsureAudioTexture()
        {
            if (_audioChannelTex != null) return;
            // Shadertoy-compatible 64x2 audio texture: row 0 = FFT spectrum, row 1 = waveform
            _audioChannelTex = new Texture2D(64, 2, TextureFormat.RGBA32, false, true)
            {
                name = "ShadertoyAudioChannel0",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            _audioPixels = new Color32[64 * 2];
        }

        private void EnsureDefaultPreset()
        {
            if (Presets != null && Presets.Count > 0) return;

            var day584 = ScriptableObject.CreateInstance<ShadertoyPresetAsset>();
            day584.DisplayName = "Day 584 (sfSyWD)";
            day584.Author = "kukovisuals";
            day584.SourceUrl = "https://www.shadertoy.com/view/sfSyWD";
            day584.LicenseName = "CC BY-NC-SA 4.0";
            day584.LicenseUrl = "https://creativecommons.org/licenses/by-nc-sa/4.0/deed.en";
            day584.ShaderAsset = Shader.Find(DefaultExampleShaderName);
            day584.BindAudioSpectrumToChannel0 = true;
            day584.TimeScale = 1.0f;

            var fractalPyramid = ScriptableObject.CreateInstance<ShadertoyPresetAsset>();
            fractalPyramid.DisplayName = "Fractal Pyramid (tsXBzS)";
            fractalPyramid.Author = "bradjamesgrant";
            fractalPyramid.SourceUrl = "https://www.shadertoy.com/view/tsXBzS";
            fractalPyramid.LicenseName = "CC BY-NC-SA 4.0";
            fractalPyramid.LicenseUrl = "https://creativecommons.org/licenses/by-nc-sa/4.0/deed.en";
            fractalPyramid.ShaderAsset = Shader.Find(FractalPyramidShaderName);
            fractalPyramid.BindAudioSpectrumToChannel0 = true;
            fractalPyramid.TimeScale = 1.0f;

            Presets = new List<ShadertoyPresetAsset> { day584, fractalPyramid };
            _activePresetIndex = 0;
        }

        private void RebuildActiveMaterial()
        {
            if (_quadRenderer == null) return;
            if (_runtimeMat != null) Destroy(_runtimeMat);

            var preset = ActiveShadertoyPreset;
            if (preset != null && preset.MaterialOverride != null)
            {
                _runtimeMat = new Material(preset.MaterialOverride);
            }
            else
            {
                Shader shader = preset != null && preset.ShaderAsset != null
                    ? preset.ShaderAsset
                    : Shader.Find(DefaultExampleShaderName);

                if (shader == null)
                {
                    Debug.LogWarning($"[ShadertoyVisualizer] Could not find shader '{DefaultExampleShaderName}'. Falling back to URP Unlit.");
                    shader = MaterialHelper.FindUnlitShader();
                }

                _runtimeMat = new Material(shader)
                {
                    name = preset != null ? $"ShadertoyMat_{preset.DisplayName}" : "ShadertoyMat_Runtime"
                };
            }

            BindChannelTextures(preset);
            _quadRenderer.sharedMaterial = _runtimeMat;
        }

        private void BindChannelTextures(ShadertoyPresetAsset preset)
        {
            if (_runtimeMat == null) return;

            Texture ch0 = preset != null && preset.Channel0 != null
                ? preset.Channel0
                : (preset == null || preset.BindAudioSpectrumToChannel0 ? _audioChannelTex : Texture2D.blackTexture);
            Texture ch1 = preset != null && preset.Channel1 != null ? preset.Channel1 : Texture2D.blackTexture;
            Texture ch2 = preset != null && preset.Channel2 != null ? preset.Channel2 : Texture2D.blackTexture;
            Texture ch3 = preset != null && preset.Channel3 != null ? preset.Channel3 : Texture2D.blackTexture;

            SetChannel(IdChannel0, IdChanRes0, ch0);
            SetChannel(IdChannel1, IdChanRes1, ch1);
            SetChannel(IdChannel2, IdChanRes2, ch2);
            SetChannel(IdChannel3, IdChanRes3, ch3);
        }

        private void SetChannel(int texId, int resId, Texture tex)
        {
            if (tex == null) return;
            if (_runtimeMat.HasProperty(texId)) _runtimeMat.SetTexture(texId, tex);
            if (_runtimeMat.HasProperty(resId)) _runtimeMat.SetVector(resId, new Vector4(tex.width, tex.height, 1f, 0f));
        }

        public override void UpdateVisualizer(VisualizerInputHub hub, float dt, float elapsedTime)
        {
            if (_runtimeMat == null || _quadTransform == null) return;

            FitQuadBehindBoardToCamera();
            UpdateAudioChannelTexture(hub, elapsedTime);
            UpdateMouseUniform();

            var preset = ActiveShadertoyPreset;
            float timeScale = preset != null ? preset.TimeScale : 1.0f;
            float freezeDamp = (preset == null || preset.ReactToFreezeAndOverdrive)
                ? Mathf.Lerp(1f, 0.08f, hub.FreezeAmount)
                : 1f;
            float overdriveBoost = (preset == null || preset.ReactToFreezeAndOverdrive)
                ? (1f + hub.OverdriveAmount * 0.85f)
                : 1f;
            float dir = (preset == null || preset.ReactToTimelineDirection)
                ? hub.TimelineDirection
                : 1f;

            float speedFactor = hub.OrbitSpeedMultiplier * timeScale * freezeDamp * overdriveBoost * dir;
            _shaderTime += dt * speedFactor;
            _frameCount++;

            // Standard Shadertoy uniforms
            float w = Mathf.Max(1f, Screen.width);
            float h = Mathf.Max(1f, Screen.height);
            _runtimeMat.SetVector(IdResolution, new Vector4(w, h, 1f, 0f));
            _runtimeMat.SetFloat(IdTime, _shaderTime);
            _runtimeMat.SetFloat(IdTimeDelta, dt);
            _runtimeMat.SetFloat(IdFrame, _frameCount);
            _runtimeMat.SetVector(IdMouse, _mouseUniform);

            DateTime now = DateTime.Now;
            float secsOfDay = now.Hour * 3600f + now.Minute * 60f + now.Second + now.Millisecond * 0.001f;
            _runtimeMat.SetVector(IdDate, new Vector4(now.Year, now.Month - 1, now.Day, secsOfDay));

            // Lumines VisualizerInputHub reactive uniforms
            _runtimeMat.SetFloat(IdBeatInput, hub.EffectiveBeat);
            _runtimeMat.SetFloat(IdBarInput, hub.BarInput);
            _runtimeMat.SetFloat(IdTimelineProgress, hub.TimelineProgress);
            _runtimeMat.SetFloat(IdTimelineDirection, hub.TimelineDirection);
            _runtimeMat.SetFloat(IdComboEnergy, hub.ComboEnergy);
            _runtimeMat.SetFloat(IdBoardDensity, hub.BoardDensity);
            _runtimeMat.SetFloat(IdShockwavePulse, hub.ShockwavePulse);
            _runtimeMat.SetFloat(IdFreezeAmount, hub.FreezeAmount);
            _runtimeMat.SetFloat(IdOverdriveAmount, hub.OverdriveAmount);
            _runtimeMat.SetFloat(IdVisualIntensity, hub.VisualIntensity);
            _runtimeMat.SetFloat(IdHueShift, hub.HueShift);
            _runtimeMat.SetVector(IdPrimaryColor, hub.EffectivePrimary);
            _runtimeMat.SetVector(IdSecondaryColor, hub.EffectiveSecondary);
            _runtimeMat.SetVector(IdAccentColor, hub.EffectiveAccent);
        }

        private void FitQuadBehindBoardToCamera()
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            // Place strictly behind the 3D playfield (board is at z = 0, camera at z ~ -16.8)
            float distance = 62f;
            float frustumHeight = 2f * distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.12f;
            float frustumWidth = frustumHeight * cam.aspect;

            _quadTransform.position = cam.transform.position + cam.transform.forward * distance;
            _quadTransform.rotation = cam.transform.rotation;
            _quadTransform.localScale = new Vector3(frustumWidth, frustumHeight, 1f);
        }

        private void UpdateAudioChannelTexture(VisualizerInputHub hub, float elapsedTime)
        {
            if (_audioChannelTex == null || hub.SpectrumBands == null || hub.SpectrumBands.Length == 0) return;

            int bands = hub.SpectrumBands.Length;
            for (int x = 0; x < 64; x++)
            {
                float t = (x / 63f) * (bands - 1);
                int idx0 = Mathf.Clamp(Mathf.FloorToInt(t), 0, bands - 1);
                int idx1 = Mathf.Clamp(idx0 + 1, 0, bands - 1);
                float frac = t - idx0;

                float fft = Mathf.Clamp01(Mathf.Lerp(hub.SpectrumBands[idx0], hub.SpectrumBands[idx1], frac));
                byte fftByte = (byte)Mathf.RoundToInt(fft * 255f);
                _audioPixels[x] = new Color32(fftByte, fftByte, fftByte, 255);

                // Row 1: synthetic smooth waveform centered at 0.5
                float wave = 0.5f + 0.45f * fft * Mathf.Sin(elapsedTime * 18f + x * 0.35f);
                byte waveByte = (byte)Mathf.RoundToInt(Mathf.Clamp01(wave) * 255f);
                _audioPixels[64 + x] = new Color32(waveByte, waveByte, waveByte, 255);
            }

            _audioChannelTex.SetPixels32(_audioPixels);
            _audioChannelTex.Apply(false, false);
        }

        private void UpdateMouseUniform()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            Vector2 pos = mouse.position.ReadValue();
            if (mouse.leftButton.isPressed)
            {
                _mouseUniform.x = pos.x;
                _mouseUniform.y = pos.y;
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    _mouseUniform.z = pos.x;
                    _mouseUniform.w = pos.y;
                }
            }
            else if (_mouseUniform.z > 0f)
            {
                _mouseUniform.z = -Mathf.Abs(_mouseUniform.z);
                _mouseUniform.w = -Mathf.Abs(_mouseUniform.w);
            }
        }

        private void OnDestroy()
        {
            if (_runtimeMat != null) Destroy(_runtimeMat);
            if (_audioChannelTex != null) Destroy(_audioChannelTex);
        }
    }
}
