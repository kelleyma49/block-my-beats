using System.Collections.Generic;
using UnityEngine;
using Lumines.Skins;

namespace Lumines.Visualizer
{
    /// <summary>
    /// Orchestrates the 3D background visualization canvas behind the Lumines playfield.
    /// Manages preset switching, reactive 3D stage lighting, sky color, and smooth parallax camera sway.
    /// </summary>
    public class BackgroundVisualizerStage : MonoBehaviour
    {
        public VisualizerInputHub InputHub;
        public Camera MainCamera;
        public Light KeyLight;
        public Light RimLight;

        [Header("Shadertoy Background Presets")]
        public List<ShadertoyPresetAsset> ShadertoyPresets = new List<ShadertoyPresetAsset>();

        [SerializeField] private VisualizerPresetType _activePreset = VisualizerPresetType.HarmonicSphere;
        public VisualizerPresetType ActivePreset => _activePreset;

        private readonly Dictionary<VisualizerPresetType, VisualizerModuleBase> _modules = new();
        private ShadertoyVisualizer _shadertoyModule;
        private Vector3 _cameraBasePos;
        private Quaternion _cameraBaseRot;
        private bool _cameraCaptured;
        private float _elapsed;

        public string ActivePresetName => _modules.TryGetValue(_activePreset, out var m) ? m.DisplayName : _activePreset.ToString();
        public ShadertoyVisualizer ShadertoyModule => _shadertoyModule;
        public string ActiveShadertoyAttribution =>
            (_activePreset == VisualizerPresetType.Shadertoy && _shadertoyModule != null)
                ? _shadertoyModule.ActiveAttributionLine
                : null;

        private void Awake()
        {
            if (InputHub == null) InputHub = GetComponent<VisualizerInputHub>() ?? gameObject.AddComponent<VisualizerInputHub>();
            if (MainCamera == null) MainCamera = Camera.main;
            EnsureStageLights();
            BuildAllModules();
            SetPreset(_activePreset);
        }

        private void Start()
        {
            CaptureCameraBase();
        }

        private void CaptureCameraBase()
        {
            if (MainCamera == null) MainCamera = Camera.main;
            if (MainCamera != null && !_cameraCaptured)
            {
                _cameraBasePos = MainCamera.transform.position;
                _cameraBaseRot = MainCamera.transform.rotation;
                _cameraCaptured = true;
            }
        }

        private void EnsureStageLights()
        {
            if (RimLight == null)
            {
                var rimGo = new GameObject("VisualizerRimLight");
                rimGo.transform.SetParent(transform, false);
                rimGo.transform.localPosition = new Vector3(0f, 3f, 12f);
                RimLight = rimGo.AddComponent<Light>();
                RimLight.type = LightType.Point;
                RimLight.range = 18f;
                RimLight.intensity = 6f;
            }
        }

        private void BuildAllModules()
        {
            if (_modules.Count > 0) return;

            RegisterModule<HarmonicSphereVisualizer>(VisualizerPresetType.HarmonicSphere, "Module_HarmonicSphere");
            RegisterModule<SynthwaveTerrainVisualizer>(VisualizerPresetType.SynthwaveTerrain, "Module_SynthwaveTerrain");
            RegisterModule<CrystalVortexVisualizer>(VisualizerPresetType.CrystalVortex, "Module_CrystalVortex");
            RegisterModule<NebulaConstellationVisualizer>(VisualizerPresetType.NebulaConstellation, "Module_NebulaConstellation");

            Transform stExisting = transform.Find("Module_Shadertoy");
            GameObject stGo = stExisting != null ? stExisting.gameObject : new GameObject("Module_Shadertoy");
            stGo.transform.SetParent(transform, false);
            _shadertoyModule = stGo.GetComponent<ShadertoyVisualizer>() ?? stGo.AddComponent<ShadertoyVisualizer>();
            if (ShadertoyPresets != null && ShadertoyPresets.Count > 0)
            {
                _shadertoyModule.SetPresets(ShadertoyPresets);
            }
            _shadertoyModule.BuildSceneGeometry();
            _modules[VisualizerPresetType.Shadertoy] = _shadertoyModule;
        }

        private void RegisterModule<T>(VisualizerPresetType preset, string goName) where T : VisualizerModuleBase
        {
            Transform existing = transform.Find(goName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(goName);
            go.transform.SetParent(transform, false);
            var mod = go.GetComponent<T>() ?? go.AddComponent<T>();
            mod.BuildSceneGeometry();
            _modules[preset] = mod;
        }

        public void SetPreset(VisualizerPresetType preset)
        {
            BuildAllModules();
            _activePreset = preset;
            foreach (var kvp in _modules)
            {
                kvp.Value.SetVisible(kvp.Key == preset);
            }
        }

        public void CyclePreset()
        {
            BuildAllModules();
            if (_activePreset == VisualizerPresetType.Shadertoy && _shadertoyModule != null && _shadertoyModule.PresetCount > 1)
            {
                if (_shadertoyModule.ActivePresetIndex + 1 < _shadertoyModule.PresetCount)
                {
                    _shadertoyModule.SelectShadertoyPreset(_shadertoyModule.ActivePresetIndex + 1);
                    return;
                }
            }

            int next = ((int)_activePreset + 1) % 5;
            if ((VisualizerPresetType)next == VisualizerPresetType.Shadertoy && _shadertoyModule != null)
            {
                _shadertoyModule.SelectShadertoyPreset(0);
            }
            SetPreset((VisualizerPresetType)next);
        }

        public void SelectShadertoyPreset(int index)
        {
            BuildAllModules();
            _shadertoyModule?.SelectShadertoyPreset(index);
            SetPreset(VisualizerPresetType.Shadertoy);
        }

        private void Update()
        {
            if (InputHub == null) return;
            float dt = Time.deltaTime;
            _elapsed += dt;

            if (_modules.TryGetValue(_activePreset, out var activeMod))
            {
                activeMod.UpdateVisualizer(InputHub, dt, _elapsed);
            }

            // Keep MainCamera rock-steady so the playing field never pulses or sways with the beat!
            if (MainCamera != null)
            {
                CaptureCameraBase();
                MainCamera.clearFlags = CameraClearFlags.SolidColor;
                Color bg = Color.Lerp(InputHub.SkyColor, InputHub.EffectivePrimary * 0.14f, InputHub.EffectiveBeat * 0.35f + InputHub.ComboEnergy * 0.25f);
                bg.a = 1f;
                MainCamera.backgroundColor = bg;
                MainCamera.transform.position = _cameraBasePos;
                MainCamera.transform.rotation = _cameraBaseRot;
            }

            // Apply 3D parallax sway exclusively to the background visualizer stage behind the board
            float sway = InputHub.CameraSwayAmount;
            float ox = Mathf.Sin(_elapsed * 0.42f) * 0.65f * sway;
            float oy = Mathf.Cos(_elapsed * 0.31f) * 0.35f * sway;
            transform.localPosition = new Vector3(ox, oy, 0f);
            transform.localRotation = Quaternion.Euler(-oy * 1.4f, ox * 1.8f, 0f);

            if (RimLight != null)
            {
                float lightX = Mathf.Lerp(-10f, 10f, InputHub.TimelineProgress);
                RimLight.transform.localPosition = new Vector3(lightX, 1.5f + InputHub.EffectiveBeat * 1.5f, 12.5f);
                RimLight.color = Color.Lerp(InputHub.EffectivePrimary, InputHub.EffectiveSecondary, InputHub.EffectiveBeat * 0.6f);
                RimLight.intensity = (5f + InputHub.EffectiveBeat * 8f + InputHub.ComboEnergy * 6f) * InputHub.VisualIntensity;
            }

            if (KeyLight != null)
            {
                KeyLight.color = Color.Lerp(Color.white, InputHub.EffectiveAccent, 0.18f + InputHub.FreezeAmount * 0.4f);
            }
        }
    }
}
