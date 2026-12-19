using UnityEngine;
using Lumines.Skins;

namespace Lumines.Visualizer
{
    /// <summary>
    /// Preset 2: Crystalline Matrix Vortex.
    /// A deep spiraling tunnel of 3D prism shards with a beat-expanding core sphere
    /// that reverses spin direction whenever a Reverse block flips the timeline!
    /// </summary>
    public class CrystalVortexVisualizer : VisualizerModuleBase
    {
        public override string DisplayName => "Crystal Vortex";

        private const int RingCount = 8;
        private const int ShardsPerRing = 10;

        private Transform[] _rings;
        private Material[] _ringMats;
        private Transform _vortexSphere;
        private Material _vortexSphereMat;
        private float _tunnelPhase;

        public override void BuildSceneGeometry()
        {
            // Beat-expanding central sphere at the vanishing point
            var coreGo = new GameObject("VortexBeatSphere");
            coreGo.transform.SetParent(transform, false);
            coreGo.transform.localPosition = new Vector3(0f, 0.5f, 18f);
            var cMf = coreGo.AddComponent<MeshFilter>();
            var cMr = coreGo.AddComponent<MeshRenderer>();
            cMf.sharedMesh = ProceduralMeshBuilder.BuildIcosphere(3.2f, 2, flatShaded: true, "VortexCoreSphere");
            _vortexSphereMat = MaterialHelper.CreateLitMaterial(Color.white, Color.magenta * 1.5f, 0.4f, 0.92f);
            cMr.sharedMaterial = _vortexSphereMat;
            _vortexSphere = coreGo.transform;

            Mesh shardMesh = ProceduralMeshBuilder.BuildOctahedron(0.55f, 1.35f, 0.55f, "CrystalVortexShard");
            _rings = new Transform[RingCount];
            _ringMats = new Material[RingCount];

            for (int r = 0; r < RingCount; r++)
            {
                var ringRoot = new GameObject($"CrystalRing_{r}");
                ringRoot.transform.SetParent(transform, false);
                _ringMats[r] = MaterialHelper.CreateLitMaterial(Color.cyan, Color.cyan * 1.3f, 0.35f, 0.92f);

                float radius = 6.8f + (r % 2) * 1.4f;
                for (int s = 0; s < ShardsPerRing; s++)
                {
                    float a = (s / (float)ShardsPerRing) * Mathf.PI * 2f;
                    var shardGo = new GameObject($"Shard_{r}_{s}");
                    shardGo.transform.SetParent(ringRoot.transform, false);
                    shardGo.transform.localPosition = new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius * 0.72f, 0f);
                    shardGo.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 90f);

                    var mf = shardGo.AddComponent<MeshFilter>();
                    var mr = shardGo.AddComponent<MeshRenderer>();
                    mf.sharedMesh = shardMesh;
                    mr.sharedMaterial = _ringMats[r];
                }

                _rings[r] = ringRoot.transform;
            }
        }

        public override void UpdateVisualizer(VisualizerInputHub hub, float dt, float elapsedTime)
        {
            if (_vortexSphere == null) return;

            float beat = hub.EffectiveBeat;
            float intensity = hub.VisualIntensity;
            float freezeDamp = Mathf.Lerp(1f, 0.05f, hub.FreezeAmount);
            float speed = (1.1f + hub.ComboEnergy * 1.8f + hub.OverdriveAmount * 1.6f) * hub.OrbitSpeedMultiplier * freezeDamp * hub.TimelineDirection;
            _tunnelPhase += dt * speed;

            Color primary = hub.EffectivePrimary;
            Color secondary = hub.EffectiveSecondary;
            Color accent = hub.EffectiveAccent;

            // Beat-expanding sphere
            float sScale = 1f + beat * hub.BeatSphereExpansionAmount * 1.25f * intensity + hub.ShockwavePulse * 0.2f;
            _vortexSphere.localScale = Vector3.one * sScale;
            _vortexSphere.localRotation = Quaternion.Euler(_tunnelPhase * 22f, _tunnelPhase * 34f, 0f);
            MaterialHelper.SetBaseColor(_vortexSphereMat, accent);
            MaterialHelper.SetEmission(_vortexSphereMat, accent * ((0.9f + beat * 1.8f + hub.ComboEnergy) * intensity));

            for (int r = 0; r < RingCount; r++)
            {
                float t = Mathf.Repeat((r / (float)RingCount) - _tunnelPhase * 0.22f, 1f);
                float z = Mathf.Lerp(7.5f, 30f, t);
                float bandVal = hub.SpectrumBands[r % 8];
                float ringScale = Mathf.Lerp(1.35f, 0.65f, t) * (1f + beat * 0.10f * intensity + bandVal * 0.22f);

                _rings[r].localPosition = new Vector3(
                    Mathf.Sin(elapsedTime * 0.6f + r * 0.6f) * 1.2f,
                    0.5f + Mathf.Cos(elapsedTime * 0.5f + r * 0.5f) * 0.8f,
                    z);
                _rings[r].localRotation = Quaternion.Euler(0f, 0f, _tunnelPhase * (28f + r * 5f) + r * 22f);
                _rings[r].localScale = Vector3.one * ringScale;

                Color rc = Color.Lerp(primary, secondary, t);
                MaterialHelper.SetBaseColor(_ringMats[r], rc);
                MaterialHelper.SetEmission(_ringMats[r], rc * ((0.6f + beat * 1.2f + bandVal * 1.4f) * intensity));
            }
        }
    }
}
