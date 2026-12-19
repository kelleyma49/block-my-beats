using UnityEngine;
using Lumines.Skins;

namespace Lumines.Visualizer
{
    /// <summary>
    /// Preset 3: Nebula Constellation.
    /// Orbiting 3D starfield nodes with a beat-expanding energy orb and timeline aurora arcs.
    /// </summary>
    public class NebulaConstellationVisualizer : VisualizerModuleBase
    {
        public override string DisplayName => "Nebula Constellation";

        private const int StarCount = 56;
        private Transform _energyOrb;
        private Material _orbMat;
        private Transform[] _stars;
        private Vector4[] _starParams; // x=radius, y=angle, z=height, w=speed
        private Material _starMatA;
        private Material _starMatB;
        private Transform[] _auroraRings;
        private Material _auroraMat;
        private float _orbitPhase;

        public override void BuildSceneGeometry()
        {
            var orbGo = new GameObject("NebulaBeatOrb");
            orbGo.transform.SetParent(transform, false);
            orbGo.transform.localPosition = new Vector3(0f, 0.5f, 13.5f);
            var mf = orbGo.AddComponent<MeshFilter>();
            var mr = orbGo.AddComponent<MeshRenderer>();
            mf.sharedMesh = ProceduralMeshBuilder.BuildIcosphere(3.0f, 2, flatShaded: false, "NebulaOrbSphere");
            _orbMat = MaterialHelper.CreateLitMaterial(Color.cyan, Color.cyan * 1.4f, 0.2f, 0.95f);
            mr.sharedMaterial = _orbMat;
            _energyOrb = orbGo.transform;

            _stars = new Transform[StarCount];
            _starParams = new Vector4[StarCount];
            Mesh starMesh = ProceduralMeshBuilder.BuildOctahedron(0.28f, 0.28f, 0.28f, "ConstellationNode");
            _starMatA = MaterialHelper.CreateLitMaterial(Color.white, Color.cyan * 1.8f, 0.1f, 0.9f);
            _starMatB = MaterialHelper.CreateLitMaterial(Color.white, Color.magenta * 1.8f, 0.1f, 0.9f);

            for (int i = 0; i < StarCount; i++)
            {
                var go = new GameObject($"StarNode_{i}");
                go.transform.SetParent(transform, false);
                var smf = go.AddComponent<MeshFilter>();
                var smr = go.AddComponent<MeshRenderer>();
                smf.sharedMesh = starMesh;
                smr.sharedMaterial = (i % 2 == 0) ? _starMatA : _starMatB;

                float r = 5.5f + (i % 9) * 1.55f;
                float a = i * 2.39996f; // golden angle
                float y = ((i % 11) - 5) * 1.45f;
                float sp = 0.18f + (i % 4) * 0.11f;
                _starParams[i] = new Vector4(r, a, y, sp);
                _stars[i] = go.transform;
            }

            _auroraRings = new Transform[2];
            _auroraMat = MaterialHelper.CreateLitMaterial(Color.green, Color.green * 1.6f, 0.15f, 0.9f);
            for (int i = 0; i < 2; i++)
            {
                var rGo = new GameObject($"AuroraRing_{i}");
                rGo.transform.SetParent(transform, false);
                rGo.transform.localPosition = new Vector3(0f, 0.5f, 13.5f);
                var rmf = rGo.AddComponent<MeshFilter>();
                var rmr = rGo.AddComponent<MeshRenderer>();
                rmf.sharedMesh = ProceduralMeshBuilder.BuildTorus(6.2f + i * 2.6f, 0.08f, 64, 10, $"AuroraTorus_{i}");
                rmr.sharedMaterial = _auroraMat;
                _auroraRings[i] = rGo.transform;
            }
        }

        public override void UpdateVisualizer(VisualizerInputHub hub, float dt, float elapsedTime)
        {
            if (_energyOrb == null) return;

            float beat = hub.EffectiveBeat;
            float intensity = hub.VisualIntensity;
            float freezeDamp = Mathf.Lerp(1f, 0.06f, hub.FreezeAmount);
            _orbitPhase += dt * (1f + hub.ComboEnergy * 1.5f + hub.OverdriveAmount) * hub.OrbitSpeedMultiplier * freezeDamp * hub.TimelineDirection;

            Color primary = hub.EffectivePrimary;
            Color secondary = hub.EffectiveSecondary;
            Color accent = hub.EffectiveAccent;

            // Beat-expanding energy orb
            float orbScale = 1f + beat * hub.BeatSphereExpansionAmount * 1.2f * intensity + hub.ShockwavePulse * 0.22f;
            _energyOrb.localScale = Vector3.one * orbScale;
            _energyOrb.localRotation = Quaternion.Euler(_orbitPhase * 18f, _orbitPhase * 30f, 0f);
            MaterialHelper.SetBaseColor(_orbMat, primary);
            MaterialHelper.SetEmission(_orbMat, primary * ((0.85f + beat * 1.7f + hub.ComboEnergy) * intensity));

            MaterialHelper.SetBaseColor(_starMatA, accent);
            MaterialHelper.SetEmission(_starMatA, accent * ((1.1f + beat * 1.4f) * intensity));
            MaterialHelper.SetBaseColor(_starMatB, secondary);
            MaterialHelper.SetEmission(_starMatB, secondary * ((1.1f + beat * 1.4f) * intensity));

            for (int i = 0; i < StarCount; i++)
            {
                Vector4 p = _starParams[i];
                float band = hub.SpectrumBands[i % 8];
                float a = p.y + _orbitPhase * p.w;
                float r = p.x + band * 1.8f + beat * 0.55f * intensity;
                float y = p.z + Mathf.Sin(elapsedTime * 0.9f + i * 0.4f) * 1.1f;

                _stars[i].localPosition = new Vector3(Mathf.Cos(a) * r, y, 15f + Mathf.Sin(a) * r * 0.48f);
                _stars[i].localScale = Vector3.one * (0.7f + band * 1.2f + beat * 0.4f * intensity);
                _stars[i].localRotation = Quaternion.Euler(elapsedTime * 40f + i * 11f, elapsedTime * 55f, 0f);
            }

            MaterialHelper.SetBaseColor(_auroraMat, accent);
            MaterialHelper.SetEmission(_auroraMat, accent * ((0.9f + beat * 1.3f) * intensity));

            for (int i = 0; i < _auroraRings.Length; i++)
            {
                float waveTilt = Mathf.Lerp(-35f, 35f, hub.TimelineProgress);
                _auroraRings[i].localRotation = Quaternion.Euler(65f + waveTilt * (i == 0 ? 1f : -1f), _orbitPhase * (22f - i * 38f), i * 45f);
                _auroraRings[i].localScale = Vector3.one * (1f + beat * 0.12f * intensity);
            }
        }
    }
}
