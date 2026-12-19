using UnityEngine;
using Lumines.Skins;

namespace Lumines.Visualizer
{
    /// <summary>
    /// Preset 0: Harmonic Sphere & Orbital Rings.
    /// Features a centerpiece faceted 3D geodesic sphere that expands on every BeatInput pulse,
    /// surrounded by counter-rotating torus orbital rings, a 16-bar 3D audio spectrum halo,
    /// orbiting parallax cubes, a timeline-sweeping 3D light ribbon, and expanding shockwave rings.
    /// </summary>
    public class HarmonicSphereVisualizer : VisualizerModuleBase
    {
        public override string DisplayName => "Harmonic Sphere";

        private Transform _centralSphere;
        private Material _centralSphereMat;
        private Transform _innerCore;
        private Material _innerCoreMat;

        private Transform[] _orbitalRings;
        private Material[] _orbitalRingMats;

        private Transform[] _spectrumBars;
        private Material[] _spectrumBarMats;

        private Transform[] _floatingCubes;
        private Vector3[] _cubeOrbits;
        private Material _cubeMat;

        private Transform _timelineBeam;
        private Material _timelineBeamMat;

        private Transform _shockwaveRing;
        private Material _shockwaveMat;

        private float _spinAccumulator;

        public override void BuildSceneGeometry()
        {
            // 1. Central beat-reactive geodesic 3D sphere
            var sphereGo = new GameObject("BeatReactiveSphere");
            sphereGo.transform.SetParent(transform, false);
            sphereGo.transform.localPosition = new Vector3(0f, 0.5f, 12f);
            var sphereMf = sphereGo.AddComponent<MeshFilter>();
            var sphereMr = sphereGo.AddComponent<MeshRenderer>();
            sphereMf.sharedMesh = ProceduralMeshBuilder.BuildIcosphere(3.4f, 2, flatShaded: true, "HarmonicCoreSphere");
            _centralSphereMat = MaterialHelper.CreateLitMaterial(
                new Color(0.12f, 0.72f, 1f), new Color(0.08f, 0.55f, 0.95f), 0.55f, 0.88f, false, "HarmonicSphereMat");
            sphereMr.sharedMaterial = _centralSphereMat;
            _centralSphere = sphereGo.transform;

            // Inner glowing pulse core
            var coreGo = new GameObject("InnerPulseCore");
            coreGo.transform.SetParent(_centralSphere, false);
            var coreMf = coreGo.AddComponent<MeshFilter>();
            var coreMr = coreGo.AddComponent<MeshRenderer>();
            coreMf.sharedMesh = ProceduralMeshBuilder.BuildOctahedron(2.1f, 2.1f, 2.1f, "InnerOctaCore");
            _innerCoreMat = MaterialHelper.CreateLitMaterial(
                Color.white, Color.cyan * 2f, 0.1f, 0.95f, false, "InnerCoreMat");
            coreMr.sharedMaterial = _innerCoreMat;
            _innerCore = coreGo.transform;

            // 2. Three counter-rotating 3D orbital torus rings
            _orbitalRings = new Transform[3];
            _orbitalRingMats = new Material[3];
            float[] radii = { 5.4f, 7.2f, 9.4f };
            float[] tubes = { 0.11f, 0.09f, 0.08f };
            Vector3[] tilts =
            {
                new Vector3(68f, 15f, 0f),
                new Vector3(-52f, 38f, 20f),
                new Vector3(25f, -64f, 45f)
            };

            for (int i = 0; i < 3; i++)
            {
                var ringGo = new GameObject($"OrbitalRing_{i}");
                ringGo.transform.SetParent(transform, false);
                ringGo.transform.localPosition = new Vector3(0f, 0.5f, 12f);
                ringGo.transform.localEulerAngles = tilts[i];
                var mf = ringGo.AddComponent<MeshFilter>();
                var mr = ringGo.AddComponent<MeshRenderer>();
                mf.sharedMesh = ProceduralMeshBuilder.BuildTorus(radii[i], tubes[i], 56, 12, $"OrbitalTorus_{i}");
                _orbitalRingMats[i] = MaterialHelper.CreateLitMaterial(
                    Color.cyan, Color.cyan * 1.6f, 0.3f, 0.9f, false, $"OrbitalRingMat_{i}");
                mr.sharedMaterial = _orbitalRingMats[i];
                _orbitalRings[i] = ringGo.transform;
            }

            // 3. 16-bar 3D Audio Spectrum Halo around the central sphere
            const int barCount = 16;
            _spectrumBars = new Transform[barCount];
            _spectrumBarMats = new Material[barCount];
            Mesh barMesh = ProceduralMeshBuilder.BuildBeveledBox(0.45f, 1.0f, 0.45f, 0.08f, "SpectrumBarMesh");

            for (int i = 0; i < barCount; i++)
            {
                float angle = (i / (float)barCount) * Mathf.PI * 2f;
                var barGo = new GameObject($"SpectrumHaloBar_{i}");
                barGo.transform.SetParent(transform, false);
                barGo.transform.localPosition = new Vector3(
                    Mathf.Cos(angle) * 8.2f,
                    0.5f + Mathf.Sin(angle) * 5.2f,
                    15.5f);
                barGo.transform.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg - 90f);

                var mf = barGo.AddComponent<MeshFilter>();
                var mr = barGo.AddComponent<MeshRenderer>();
                mf.sharedMesh = barMesh;
                _spectrumBarMats[i] = MaterialHelper.CreateLitMaterial(Color.magenta, Color.magenta * 1.4f, 0.25f, 0.85f);
                mr.sharedMaterial = _spectrumBarMats[i];
                _spectrumBars[i] = barGo.transform;
            }

            // 4. 24 floating parallax 3D cubes
            const int cubeCount = 24;
            _floatingCubes = new Transform[cubeCount];
            _cubeOrbits = new Vector3[cubeCount];
            Mesh cubeMesh = ProceduralMeshBuilder.BuildBeveledBox(0.75f, 0.75f, 0.75f, 0.12f, "BgFloatCube");
            _cubeMat = MaterialHelper.CreateLitMaterial(
                new Color(0.22f, 0.32f, 0.55f), new Color(0.15f, 0.45f, 0.8f), 0.6f, 0.85f);

            for (int i = 0; i < cubeCount; i++)
            {
                var cubeGo = new GameObject($"FloatingCube_{i}");
                cubeGo.transform.SetParent(transform, false);
                var mf = cubeGo.AddComponent<MeshFilter>();
                var mr = cubeGo.AddComponent<MeshRenderer>();
                mf.sharedMesh = cubeMesh;
                mr.sharedMaterial = _cubeMat;

                float radius = 10f + (i % 5) * 2.8f;
                float angle = (i / (float)cubeCount) * Mathf.PI * 2f;
                float ySpread = ((i % 7) - 3) * 2.1f;
                _cubeOrbits[i] = new Vector3(radius, angle, ySpread);
                _floatingCubes[i] = cubeGo.transform;
            }

            // 5. 3D Timeline Sweeping Light Ribbon across the background stage
            var beamGo = new GameObject("TimelineLightRibbon");
            beamGo.transform.SetParent(transform, false);
            beamGo.transform.localPosition = new Vector3(0f, 0.5f, 9f);
            var beamMf = beamGo.AddComponent<MeshFilter>();
            var beamMr = beamGo.AddComponent<MeshRenderer>();
            beamMf.sharedMesh = ProceduralMeshBuilder.BuildBeveledBox(0.32f, 18f, 0.32f, 0.05f, "TimelineRibbonMesh");
            _timelineBeamMat = MaterialHelper.CreateUnlitMaterial(new Color(0.4f, 1f, 0.9f, 0.42f), transparent: true);
            beamMr.sharedMaterial = _timelineBeamMat;
            _timelineBeam = beamGo.transform;

            // 6. Shockwave Ring
            var swGo = new GameObject("ShockwaveRing");
            swGo.transform.SetParent(transform, false);
            swGo.transform.localPosition = new Vector3(0f, 0.5f, 11.5f);
            var swMf = swGo.AddComponent<MeshFilter>();
            var swMr = swGo.AddComponent<MeshRenderer>();
            swMf.sharedMesh = ProceduralMeshBuilder.BuildTorus(1.0f, 0.08f, 48, 10, "ShockwaveTorus");
            _shockwaveMat = MaterialHelper.CreateUnlitMaterial(new Color(1f, 1f, 1f, 0f), transparent: true);
            swMr.sharedMaterial = _shockwaveMat;
            _shockwaveRing = swGo.transform;
        }

        public override void UpdateVisualizer(VisualizerInputHub hub, float dt, float elapsedTime)
        {
            if (_centralSphere == null) return;

            float beat = hub.EffectiveBeat;
            float energy = hub.ComboEnergy;
            float intensity = hub.VisualIntensity;
            float freezeDamp = Mathf.Lerp(1f, 0.08f, hub.FreezeAmount);
            float overdriveBoost = 1f + hub.OverdriveAmount * 1.15f;
            float dir = hub.TimelineDirection;

            _spinAccumulator += dt * hub.OrbitSpeedMultiplier * freezeDamp * overdriveBoost * (1f + energy * 1.4f) * dir;

            Color primary = hub.EffectivePrimary;
            Color secondary = hub.EffectiveSecondary;
            Color accent = hub.EffectiveAccent;

            // 1. Central 3D sphere expands slightly on every BeatInput!
            float beatExpansion = 1f + (beat * hub.BeatSphereExpansionAmount * intensity) + (hub.BarInput * 0.08f);
            float densityScale = 1f + hub.BoardDensity * 0.14f;
            _centralSphere.localScale = Vector3.one * (beatExpansion * densityScale);
            _centralSphere.localRotation = Quaternion.Euler(
                _spinAccumulator * 16f,
                _spinAccumulator * 28f,
                Mathf.Sin(elapsedTime * 0.5f) * 14f);

            Color sphereBase = Color.Lerp(primary, new Color(0.55f, 0.95f, 1f), hub.FreezeAmount * 0.7f);
            MaterialHelper.SetBaseColor(_centralSphereMat, sphereBase);
            MaterialHelper.SetEmission(_centralSphereMat, sphereBase * ((0.45f + beat * 1.45f + energy * 0.9f) * intensity));

            _innerCore.localRotation = Quaternion.Euler(-_spinAccumulator * 45f, _spinAccumulator * 60f, 0f);
            _innerCore.localScale = Vector3.one * (0.88f + beat * 0.25f);
            MaterialHelper.SetBaseColor(_innerCoreMat, secondary);
            MaterialHelper.SetEmission(_innerCoreMat, secondary * ((1.2f + beat * 1.8f) * intensity));

            // 2. Orbital rings spin & breathe with beat/energy
            for (int i = 0; i < _orbitalRings.Length; i++)
            {
                float speed = (18f + i * 11f) * (i % 2 == 0 ? 1f : -1f);
                _orbitalRings[i].Rotate(new Vector3(speed * 0.35f, speed, speed * 0.2f) * dt * hub.OrbitSpeedMultiplier * freezeDamp * overdriveBoost * dir, Space.Self);
                float ringScale = 1f + beat * (0.07f + i * 0.03f) * intensity + hub.ShockwavePulse * 0.12f;
                _orbitalRings[i].localScale = Vector3.one * ringScale;

                Color rc = i == 0 ? accent : (i == 1 ? secondary : primary);
                MaterialHelper.SetBaseColor(_orbitalRingMats[i], rc);
                MaterialHelper.SetEmission(_orbitalRingMats[i], rc * ((0.85f + beat * 1.3f + energy * 0.8f) * intensity));
            }

            // 3. 3D Audio Spectrum Halo
            for (int i = 0; i < _spectrumBars.Length; i++)
            {
                float bandVal = hub.SpectrumBands[i % hub.SpectrumBands.Length];
                float h = 0.65f + (bandVal * 3.8f + beat * 0.85f) * intensity;
                _spectrumBars[i].localScale = new Vector3(1f, h, 1f);

                Color bc = Color.Lerp(primary, secondary, i / (float)_spectrumBars.Length);
                MaterialHelper.SetBaseColor(_spectrumBarMats[i], bc);
                MaterialHelper.SetEmission(_spectrumBarMats[i], bc * ((0.5f + bandVal * 2.2f + beat * 0.8f) * intensity));
            }

            // 4. Floating Parallax Cubes
            MaterialHelper.SetBaseColor(_cubeMat, Color.Lerp(primary, accent, 0.35f));
            MaterialHelper.SetEmission(_cubeMat, primary * ((0.35f + beat * 0.7f + energy * 0.6f) * intensity));

            for (int i = 0; i < _floatingCubes.Length; i++)
            {
                float r = _cubeOrbits[i].x + beat * 0.55f * intensity;
                float a = _cubeOrbits[i].y + _spinAccumulator * (0.18f + (i % 3) * 0.08f);
                float y = _cubeOrbits[i].z + Mathf.Sin(elapsedTime * 1.1f + i) * 0.8f;
                _floatingCubes[i].localPosition = new Vector3(Mathf.Cos(a) * r, y, 16f + Mathf.Sin(a) * 6.5f);
                _floatingCubes[i].localRotation = Quaternion.Euler(elapsedTime * 22f + i * 17f, elapsedTime * 31f + i * 29f, 0f);
                _floatingCubes[i].localScale = Vector3.one * (0.65f + beat * 0.25f * intensity);
            }

            // 5. Timeline Sweeping 3D Light Ribbon
            float beamX = Mathf.Lerp(-12.5f, 12.5f, hub.TimelineProgress);
            _timelineBeam.localPosition = new Vector3(beamX, 0.5f, 8.8f);
            _timelineBeam.localScale = new Vector3(1f + beat * 0.9f, 1f, 1f);
            Color beamColor = hub.FreezeAmount > 0.2f ? new Color(0.35f, 0.95f, 1f, 0.55f) : accent;
            beamColor.a = 0.22f + beat * 0.28f + energy * 0.25f;
            MaterialHelper.SetBaseColor(_timelineBeamMat, beamColor);

            // 6. Shockwave Ring
            float sw = hub.ShockwavePulse;
            if (sw > 0.01f)
            {
                _shockwaveRing.gameObject.SetActive(true);
                float expand = Mathf.Lerp(15f, 2.8f, sw);
                _shockwaveRing.localScale = Vector3.one * expand;
                Color sc = hub.ShockwaveColor;
                sc.a = sw * 0.85f;
                MaterialHelper.SetBaseColor(_shockwaveMat, sc);
            }
            else if (_shockwaveRing.gameObject.activeSelf)
            {
                _shockwaveRing.gameObject.SetActive(false);
            }
        }
    }
}
