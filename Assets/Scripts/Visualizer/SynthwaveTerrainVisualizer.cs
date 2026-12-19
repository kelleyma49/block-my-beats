using UnityEngine;
using Lumines.Skins;

namespace Lumines.Visualizer
{
    /// <summary>
    /// Preset 1: Synthwave Terrain & Pulse Core.
    /// Features a real-time undulating 3D faceted terrain mesh reacting to TimelineProgress and SpectrumBands,
    /// a beat-expanding 3D solar sphere on the horizon, and 16 flanking equalizer monoliths.
    /// </summary>
    public class SynthwaveTerrainVisualizer : VisualizerModuleBase
    {
        public override string DisplayName => "Synthwave Terrain";

        private const int GridW = 24;
        private const int GridD = 14;

        private Mesh _terrainMesh;
        private Vector3[] _baseVerts;
        private Vector3[] _liveVerts;
        private Material _terrainMat;

        private Transform _solarSphere;
        private Material _solarMat;

        private Transform[] _monoliths;
        private Material _monolithMat;

        private float _scrollPhase;

        public override void BuildSceneGeometry()
        {
            // 1. Undulating 3D Terrain Floor
            var terrainGo = new GameObject("SynthwaveTerrainFloor");
            terrainGo.transform.SetParent(transform, false);
            terrainGo.transform.localPosition = new Vector3(0f, -6.5f, 15f);

            var mf = terrainGo.AddComponent<MeshFilter>();
            var mr = terrainGo.AddComponent<MeshRenderer>();

            _terrainMesh = new Mesh { name = "SynthwaveTerrainMesh" };
            _baseVerts = new Vector3[(GridW + 1) * (GridD + 1)];
            _liveVerts = new Vector3[_baseVerts.Length];
            var uvs = new Vector2[_baseVerts.Length];
            var tris = new int[GridW * GridD * 6];

            int vi = 0;
            for (int z = 0; z <= GridD; z++)
            {
                for (int x = 0; x <= GridW; x++)
                {
                    float px = (x / (float)GridW - 0.5f) * 34f;
                    float pz = (z / (float)GridD - 0.5f) * 24f;
                    _baseVerts[vi] = new Vector3(px, 0f, pz);
                    _liveVerts[vi] = _baseVerts[vi];
                    uvs[vi] = new Vector2(x / (float)GridW, z / (float)GridD);
                    vi++;
                }
            }

            int ti = 0;
            int stride = GridW + 1;
            for (int z = 0; z < GridD; z++)
            {
                for (int x = 0; x < GridW; x++)
                {
                    int a = z * stride + x;
                    int b = a + 1;
                    int c = (z + 1) * stride + x;
                    int d = c + 1;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                    tris[ti++] = b; tris[ti++] = c; tris[ti++] = d;
                }
            }

            _terrainMesh.vertices = _liveVerts;
            _terrainMesh.uv = uvs;
            _terrainMesh.triangles = tris;
            _terrainMesh.RecalculateNormals();
            mf.sharedMesh = _terrainMesh;

            _terrainMat = MaterialHelper.CreateLitMaterial(
                new Color(0.18f, 0.08f, 0.32f), new Color(0.35f, 0.12f, 0.65f), 0.5f, 0.85f);
            mr.sharedMaterial = _terrainMat;

            // 2. Beat-Expanding 3D Horizon Solar Sphere
            var sunGo = new GameObject("BeatSolarSphere");
            sunGo.transform.SetParent(transform, false);
            sunGo.transform.localPosition = new Vector3(0f, 3.2f, 22f);
            var sunMf = sunGo.AddComponent<MeshFilter>();
            var sunMr = sunGo.AddComponent<MeshRenderer>();
            sunMf.sharedMesh = ProceduralMeshBuilder.BuildIcosphere(4.6f, 2, flatShaded: true, "SolarSphereMesh");
            _solarMat = MaterialHelper.CreateLitMaterial(
                new Color(1f, 0.45f, 0.25f), new Color(1f, 0.35f, 0.55f) * 1.5f, 0.2f, 0.9f);
            sunMr.sharedMaterial = _solarMat;
            _solarSphere = sunGo.transform;

            // 3. 16 Flanking 3D Equalizer Monoliths
            _monoliths = new Transform[16];
            Mesh pillarMesh = ProceduralMeshBuilder.BuildBeveledBox(0.9f, 1.0f, 0.9f, 0.12f, "HorizonMonolith");
            _monolithMat = MaterialHelper.CreateLitMaterial(Color.cyan, Color.cyan * 1.4f, 0.4f, 0.85f);

            for (int i = 0; i < 16; i++)
            {
                bool right = i >= 8;
                int idx = i % 8;
                float x = (right ? 1f : -1f) * (9.5f + idx * 1.35f);
                float z = 11f + idx * 1.6f;

                var mGo = new GameObject($"HorizonMonolith_{i}");
                mGo.transform.SetParent(transform, false);
                mGo.transform.localPosition = new Vector3(x, -4.5f, z);
                var mMf = mGo.AddComponent<MeshFilter>();
                var mMr = mGo.AddComponent<MeshRenderer>();
                mMf.sharedMesh = pillarMesh;
                mMr.sharedMaterial = _monolithMat;
                _monoliths[i] = mGo.transform;
            }
        }

        public override void UpdateVisualizer(VisualizerInputHub hub, float dt, float elapsedTime)
        {
            if (_terrainMesh == null) return;

            float beat = hub.EffectiveBeat;
            float intensity = hub.VisualIntensity;
            float freezeDamp = Mathf.Lerp(1f, 0.08f, hub.FreezeAmount);
            _scrollPhase += dt * (2.2f + hub.ComboEnergy * 3f + hub.OverdriveAmount * 2f) * hub.OrbitSpeedMultiplier * freezeDamp * hub.TimelineDirection;

            Color primary = hub.EffectivePrimary;
            Color secondary = hub.EffectiveSecondary;
            Color accent = hub.EffectiveAccent;

            // Beat-expanding Solar Sphere
            float sunScale = 1f + beat * hub.BeatSphereExpansionAmount * 1.15f * intensity + hub.ShockwavePulse * 0.18f;
            _solarSphere.localScale = Vector3.one * sunScale;
            _solarSphere.localRotation = Quaternion.Euler(0f, elapsedTime * 12f * hub.OrbitSpeedMultiplier, elapsedTime * 6f);
            MaterialHelper.SetBaseColor(_solarMat, secondary);
            MaterialHelper.SetEmission(_solarMat, secondary * ((1.1f + beat * 1.4f + hub.ComboEnergy * 0.8f) * intensity));

            // Undulating 3D Terrain reacting to timeline crest & audio spectrum
            float crestX = Mathf.Lerp(-17f, 17f, hub.TimelineProgress);
            for (int i = 0; i < _baseVerts.Length; i++)
            {
                Vector3 b = _baseVerts[i];
                float valleyMask = Mathf.Clamp01(Mathf.Abs(b.x) / 9.5f);
                int band = Mathf.Clamp(Mathf.FloorToInt(Mathf.Abs(b.x) * 0.45f) % 8, 0, 7);
                float wave = Mathf.Sin(b.x * 0.35f + _scrollPhase) * Mathf.Cos(b.z * 0.35f - _scrollPhase * 0.8f);
                float timelineCrest = Mathf.Exp(-Mathf.Pow((b.x - crestX) * 0.35f, 2f)) * (1.8f + beat * 1.4f);
                float y = (valleyMask * (2.6f + hub.SpectrumBands[band] * 4.2f) + wave * 1.1f + timelineCrest) * intensity;
                _liveVerts[i] = new Vector3(b.x, y, b.z);
            }

            _terrainMesh.vertices = _liveVerts;
            _terrainMesh.RecalculateNormals();

            MaterialHelper.SetBaseColor(_terrainMat, primary * 0.6f);
            MaterialHelper.SetEmission(_terrainMat, primary * ((0.45f + beat * 0.9f + hub.ComboEnergy * 0.7f) * intensity));

            // Monoliths
            MaterialHelper.SetBaseColor(_monolithMat, accent);
            MaterialHelper.SetEmission(_monolithMat, accent * ((0.7f + beat * 1.2f) * intensity));

            for (int i = 0; i < _monoliths.Length; i++)
            {
                float bandVal = hub.SpectrumBands[i % 8];
                float height = (2.2f + bandVal * 9.5f + beat * 2.1f) * intensity;
                _monoliths[i].localScale = new Vector3(1f, height, 1f);
                Vector3 p = _monoliths[i].localPosition;
                p.y = -6.5f + height * 0.5f;
                _monoliths[i].localPosition = p;
            }
        }
    }
}
