using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Lumines.Audio;
using Lumines.Core;
using Lumines.Gameplay;
using Lumines.Skins;
using Lumines.UI;
using Lumines.Visualizer;

namespace Lumines.Editor
{
    /// <summary>
    /// Generates all replaceable per-level block prefabs, procedural meshes, URP materials,
    /// BlockSkinSet assets, LevelThemeConfig assets, URP Bloom volume profile, and the playable LuminesMain.unity scene.
    /// Can be run from the Unity menu (Lumines/Setup Complete Project) or via Unity CLI batchmode.
    /// </summary>
    [InitializeOnLoad]
    public static class LuminesProjectSetup
    {
        private const string PrefabsRoot = "Assets/Prefabs/Levels";
        private const string MeshesRoot = "Assets/Art/ProceduralMeshes";
        private const string MaterialsRoot = "Assets/Art/Materials";
        private const string LevelsRoot = "Assets/ScriptableObjects/Levels";
        private const string ShadertoysRoot = "Assets/ScriptableObjects/Shadertoys";
        private const string ScenePath = "Assets/Scenes/LuminesMain.unity";
        private const string VolumeProfilePath = "Assets/Settings/LuminesVolumeProfile.asset";

        static LuminesProjectSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(Path.Combine(Application.dataPath, "Scenes/LuminesMain.unity")))
                {
                    SetupCompleteProject();
                }
            };
        }

        [MenuItem("Lumines/Setup Complete Project")]
        public static void SetupCompleteProject()
        {
            EnsureFolder("Assets/Art");
            EnsureFolder(MeshesRoot);
            EnsureFolder(MaterialsRoot);
            EnsureFolder("Assets/Prefabs");
            EnsureFolder(PrefabsRoot);
            EnsureFolder("Assets/ScriptableObjects");
            EnsureFolder(LevelsRoot);
            EnsureFolder(ShadertoysRoot);
            EnsureFolder("Assets/Scenes");
            EnsureFolder("Assets/Settings");

            PlayerSettings.productName = "Lumines Neon";
            PlayerSettings.companyName = "LuminesStudio";

            var level1 = BuildLevelPack(
                folderKey: "Level1_NeonPulse",
                levelName: "Neon Pulse",
                subtitle: "Synesthesia Awakening",
                bpm: 118f,
                beatsPerSweep: 8f,
                dropInterval: 0.85f,
                squaresToAdvance: 12,
                shapeStyle: ProceduralMeshBuilder.BlockShapeStyle.BeveledCube,
                colorA: new Color(0.08f, 0.88f, 1.00f, 1f),
                colorB: new Color(1.00f, 0.22f, 0.62f, 1f),
                stoneColor: new Color(0.32f, 0.36f, 0.44f, 1f),
                timelineColor: new Color(0.25f, 1.00f, 0.85f, 1f),
                skyColor: new Color(0.025f, 0.035f, 0.085f, 1f),
                metallic: 0.32f,
                smoothness: 0.84f,
                vizPreset: VisualizerPresetType.HarmonicSphere,
                music: SynthMusicProfile.NeonMinor(),
                spawns: SpecialSpawnProfile.DefaultBalanced());

            var level2 = BuildLevelPack(
                folderKey: "Level2_CrystalDrift",
                levelName: "Crystal Drift",
                subtitle: "Refracted Echoes",
                bpm: 126f,
                beatsPerSweep: 8f,
                dropInterval: 0.72f,
                squaresToAdvance: 15,
                shapeStyle: ProceduralMeshBuilder.BlockShapeStyle.CrystalFaceted,
                colorA: new Color(0.20f, 1.00f, 0.72f, 1f),
                colorB: new Color(0.64f, 0.34f, 1.00f, 1f),
                stoneColor: new Color(0.36f, 0.42f, 0.48f, 1f),
                timelineColor: new Color(0.62f, 0.96f, 1.00f, 1f),
                skyColor: new Color(0.030f, 0.025f, 0.095f, 1f),
                metallic: 0.18f,
                smoothness: 0.94f,
                vizPreset: VisualizerPresetType.CrystalVortex,
                music: SynthMusicProfile.CrystalLydian(),
                spawns: new SpecialSpawnProfile
                {
                    SpecialChancePerCell = 0.19f,
                    ChainWeight = 1.5f,
                    FreezeWeight = 1.3f,
                    OverdriveWeight = 1.1f,
                    ReverseWeight = 1.2f,
                    BombWeight = 1.0f,
                    ColorDrainWeight = 0.8f,
                    DrillWeight = 1.0f,
                    ChameleonWeight = 1.5f,
                    PaintWeight = 1.1f,
                    MagnetWeight = 1.1f,
                    HeavyStoneWeight = 0.9f,
                    LockedIceWeight = 1.4f,
                    GhostWeight = 1.1f
                });

            var level3 = BuildLevelPack(
                folderKey: "Level3_CyberForge",
                levelName: "Cyber Forge",
                subtitle: "Overclock Protocol",
                bpm: 136f,
                beatsPerSweep: 6f,
                dropInterval: 0.62f,
                squaresToAdvance: 18,
                shapeStyle: ProceduralMeshBuilder.BlockShapeStyle.OctagonalPlate,
                colorA: new Color(1.00f, 0.62f, 0.10f, 1f),
                colorB: new Color(0.16f, 0.62f, 1.00f, 1f),
                stoneColor: new Color(0.28f, 0.30f, 0.34f, 1f),
                timelineColor: new Color(1.00f, 0.78f, 0.25f, 1f),
                skyColor: new Color(0.055f, 0.025f, 0.065f, 1f),
                metallic: 0.72f,
                smoothness: 0.76f,
                vizPreset: VisualizerPresetType.SynthwaveTerrain,
                music: SynthMusicProfile.CyberPhrygian(),
                spawns: new SpecialSpawnProfile
                {
                    SpecialChancePerCell = 0.21f,
                    ChainWeight = 1.4f,
                    FreezeWeight = 1.1f,
                    OverdriveWeight = 1.5f,
                    ReverseWeight = 1.3f,
                    BombWeight = 1.4f,
                    ColorDrainWeight = 1.0f,
                    DrillWeight = 1.4f,
                    ChameleonWeight = 1.2f,
                    PaintWeight = 1.2f,
                    MagnetWeight = 1.3f,
                    HeavyStoneWeight = 1.1f,
                    LockedIceWeight = 1.1f,
                    GhostWeight = 1.1f
                });

            var level4 = BuildLevelPack(
                folderKey: "Level4_SolarisVoid",
                levelName: "Solaris Void",
                subtitle: "Event Horizon",
                bpm: 144f,
                beatsPerSweep: 6f,
                dropInterval: 0.54f,
                squaresToAdvance: 20,
                shapeStyle: ProceduralMeshBuilder.BlockShapeStyle.SteppedMonolith,
                colorA: new Color(1.00f, 0.90f, 0.24f, 1f),
                colorB: new Color(0.96f, 0.16f, 0.36f, 1f),
                stoneColor: new Color(0.25f, 0.24f, 0.32f, 1f),
                timelineColor: new Color(1.00f, 0.45f, 0.70f, 1f),
                skyColor: new Color(0.040f, 0.015f, 0.055f, 1f),
                metallic: 0.48f,
                smoothness: 0.88f,
                vizPreset: VisualizerPresetType.NebulaConstellation,
                music: SynthMusicProfile.SolarisDorian(),
                spawns: new SpecialSpawnProfile
                {
                    SpecialChancePerCell = 0.24f,
                    ChainWeight = 1.6f,
                    FreezeWeight = 1.2f,
                    OverdriveWeight = 1.5f,
                    ReverseWeight = 1.5f,
                    BombWeight = 1.4f,
                    ColorDrainWeight = 1.2f,
                    DrillWeight = 1.3f,
                    ChameleonWeight = 1.4f,
                    PaintWeight = 1.2f,
                    MagnetWeight = 1.2f,
                    HeavyStoneWeight = 1.3f,
                    LockedIceWeight = 1.3f,
                    GhostWeight = 1.4f
                });

            var shadertoyDay584 = BuildShadertoyPreset(
                fileKey: "Shadertoy_Day584_sfSyWD",
                shaderName: ShadertoyVisualizer.DefaultExampleShaderName,
                displayName: "Day 584 (sfSyWD)",
                author: "kukovisuals",
                sourceUrl: "https://www.shadertoy.com/view/sfSyWD",
                licenseName: "CC BY-NC-SA 4.0",
                licenseUrl: "https://creativecommons.org/licenses/by-nc-sa/4.0/deed.en");

            var shadertoyFractalPyramid = BuildShadertoyPreset(
                fileKey: "Shadertoy_FractalPyramid_tsXBzS",
                shaderName: ShadertoyVisualizer.FractalPyramidShaderName,
                displayName: "Fractal Pyramid (tsXBzS)",
                author: "bradjamesgrant",
                sourceUrl: "https://www.shadertoy.com/view/tsXBzS",
                licenseName: "CC BY-NC-SA 4.0",
                licenseUrl: "https://creativecommons.org/licenses/by-nc-sa/4.0/deed.en");

            var shadertoy1130H = BuildShadertoyPreset(
                fileKey: "Shadertoy_1130H_7cSyDW",
                shaderName: ShadertoyVisualizer.Shader1130HImageName,
                displayName: "1130 H (7cSyDW)",
                author: "metaglsl",
                sourceUrl: "https://www.shadertoy.com/view/7cSyDW",
                licenseName: "CC BY-NC-SA 4.0",
                licenseUrl: "https://creativecommons.org/licenses/by-nc-sa/4.0/deed.en",
                bufferAShaderName: ShadertoyVisualizer.Shader1130HBufferAName,
                bufferAScale: 0.70f);

            var volumeProfile = BuildUrpVolumeProfile();
            BuildMainScene(new[] { level1, level2, level3, level4 }, volumeProfile, new[] { shadertoyDay584, shadertoyFractalPyramid, shadertoy1130H });

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[LuminesProjectSetup] Complete! Generated 4 replaceable per-level block packs, Shadertoy presets (Day 584, Fractal Pyramid & 1130 H), ScriptableObjects, and Assets/Scenes/LuminesMain.unity.");
        }

        private static ShadertoyPresetAsset BuildShadertoyPreset(
            string fileKey,
            string shaderName,
            string displayName,
            string author,
            string sourceUrl,
            string licenseName,
            string licenseUrl,
            string bufferAShaderName = null,
            float bufferAScale = 0.75f)
        {
            Shader shader = Shader.Find(shaderName);
            Material mat = null;
            if (shader != null)
            {
                string matPath = $"{MaterialsRoot}/{fileKey}.mat";
                var created = new Material(shader) { name = fileKey };
                SaveOrReplaceAsset(created, matPath);
                mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            }

            Shader bufAShader = !string.IsNullOrEmpty(bufferAShaderName) ? Shader.Find(bufferAShaderName) : null;
            Material bufAMat = null;
            if (bufAShader != null)
            {
                string bufMatPath = $"{MaterialsRoot}/{fileKey}_BufferA.mat";
                var createdBuf = new Material(bufAShader) { name = $"{fileKey}_BufferA" };
                SaveOrReplaceAsset(createdBuf, bufMatPath);
                bufAMat = AssetDatabase.LoadAssetAtPath<Material>(bufMatPath);
            }

            string presetPath = $"{ShadertoysRoot}/{fileKey}.asset";
            var preset = AssetDatabase.LoadAssetAtPath<ShadertoyPresetAsset>(presetPath);
            if (preset == null)
            {
                preset = ScriptableObject.CreateInstance<ShadertoyPresetAsset>();
                AssetDatabase.CreateAsset(preset, presetPath);
            }

            preset.DisplayName = displayName;
            preset.Author = author;
            preset.SourceUrl = sourceUrl;
            preset.LicenseName = licenseName;
            preset.LicenseUrl = licenseUrl;
            preset.ShaderAsset = shader;
            preset.MaterialOverride = mat;
            preset.BufferAShaderAsset = bufAShader;
            preset.BufferAMaterialOverride = bufAMat;
            preset.BufferAResolutionScale = bufferAScale;
            preset.BindAudioSpectrumToChannel0 = bufAShader == null;
            preset.TimeScale = 1.0f;
            preset.ReactToTimelineDirection = true;
            preset.ReactToFreezeAndOverdrive = true;
            EditorUtility.SetDirty(preset);
            return preset;
        }

        public static void SetupAllFromBatchmode()
        {
            SetupCompleteProject();
        }

        private static LevelThemeConfig BuildLevelPack(
            string folderKey,
            string levelName,
            string subtitle,
            float bpm,
            float beatsPerSweep,
            float dropInterval,
            int squaresToAdvance,
            ProceduralMeshBuilder.BlockShapeStyle shapeStyle,
            Color colorA,
            Color colorB,
            Color stoneColor,
            Color timelineColor,
            Color skyColor,
            float metallic,
            float smoothness,
            VisualizerPresetType vizPreset,
            SynthMusicProfile music,
            SpecialSpawnProfile spawns)
        {
            string levelPrefabDir = $"{PrefabsRoot}/{folderKey}";
            EnsureFolder(levelPrefabDir);

            // 1. Save procedural block mesh asset for this level
            string meshPath = $"{MeshesRoot}/{folderKey}_BlockMesh.asset";
            Mesh blockMesh = ProceduralMeshBuilder.BuildBlockMesh(shapeStyle, $"{folderKey}_BlockMesh");
            SaveOrReplaceAsset(blockMesh, meshPath);
            blockMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);

            // 2. Save URP Lit materials for Color A, Color B, and Heavy Stone
            Material matA = SaveMaterialAsset($"{MaterialsRoot}/{folderKey}_MatA.mat", colorA, colorA * 0.55f, metallic, smoothness);
            Material matB = SaveMaterialAsset($"{MaterialsRoot}/{folderKey}_MatB.mat", colorB, colorB * 0.55f, metallic, smoothness);
            Material matStone = SaveMaterialAsset($"{MaterialsRoot}/{folderKey}_MatStone.mat", stoneColor, stoneColor * 0.08f, 0.65f, 0.35f);

            // 3. Create replaceable Block Prefabs for this level!
            GameObject prefabA = CreateAndSaveBlockPrefab($"{levelPrefabDir}/{folderKey}_ColorA.prefab", blockMesh, matA);
            GameObject prefabB = CreateAndSaveBlockPrefab($"{levelPrefabDir}/{folderKey}_ColorB.prefab", blockMesh, matB);
            GameObject prefabStone = CreateAndSaveBlockPrefab($"{levelPrefabDir}/{folderKey}_HeavyStone.prefab", blockMesh, matStone);

            // 4. Create BlockSkinSet ScriptableObject
            string skinPath = $"{LevelsRoot}/{folderKey}_SkinSet.asset";
            var skin = AssetDatabase.LoadAssetAtPath<BlockSkinSet>(skinPath);
            if (skin == null)
            {
                skin = ScriptableObject.CreateInstance<BlockSkinSet>();
                AssetDatabase.CreateAsset(skin, skinPath);
            }

            skin.SkinName = $"{levelName} ({shapeStyle})";
            skin.FallbackShapeStyle = shapeStyle;
            skin.ColorABlockPrefab = prefabA;
            skin.ColorBBlockPrefab = prefabB;
            skin.HeavyStonePrefab = prefabStone;
            skin.ColorA = colorA;
            skin.ColorB = colorB;
            skin.HeavyStoneColor = stoneColor;
            skin.TimelineBarColor = timelineColor;
            skin.BoardFrameColor = Color.Lerp(skyColor, colorA, 0.22f);
            skin.Metallic = metallic;
            skin.Smoothness = smoothness;
            EditorUtility.SetDirty(skin);

            // 5. Create LevelThemeConfig ScriptableObject
            string themePath = $"{LevelsRoot}/{folderKey}_Theme.asset";
            var theme = AssetDatabase.LoadAssetAtPath<LevelThemeConfig>(themePath);
            if (theme == null)
            {
                theme = ScriptableObject.CreateInstance<LevelThemeConfig>();
                AssetDatabase.CreateAsset(theme, themePath);
            }

            theme.LevelName = levelName;
            theme.Subtitle = subtitle;
            theme.Bpm = bpm;
            theme.BeatsPerSweep = beatsPerSweep;
            theme.GravityDropInterval = dropInterval;
            theme.SquaresToAdvance = squaresToAdvance;
            theme.BlockSkins = skin;
            theme.SpecialSpawns = spawns;
            theme.VisualizerPreset = vizPreset;
            theme.VisualizerPrimaryColor = colorA;
            theme.VisualizerSecondaryColor = colorB;
            theme.VisualizerAccentColor = timelineColor;
            theme.SkyBackgroundColor = skyColor;
            theme.MusicProfile = music;
            EditorUtility.SetDirty(theme);

            return theme;
        }

        private static Material SaveMaterialAsset(string path, Color baseColor, Color emission, float metallic, float smoothness)
        {
            var mat = MaterialHelper.CreateLitMaterial(baseColor, emission, metallic, smoothness, false, Path.GetFileNameWithoutExtension(path));
            SaveOrReplaceAsset(mat, path);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        private static GameObject CreateAndSaveBlockPrefab(string prefabPath, Mesh mesh, Material mat)
        {
            var temp = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            var mf = temp.AddComponent<MeshFilter>();
            var mr = temp.AddComponent<MeshRenderer>();
            mf.sharedMesh = mesh;
            mr.sharedMaterial = mat;

            var view = temp.AddComponent<BlockVisualView>();
            view.BodyRenderer = mr;

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
            Object.DestroyImmediate(temp);
            return savedPrefab;
        }

        private static VolumeProfile BuildUrpVolumeProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            if (!profile.TryGet<Bloom>(out var bloom))
            {
                bloom = profile.Add<Bloom>(true);
            }
            bloom.active = true;
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.82f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.72f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.68f;

            if (!profile.TryGet<Vignette>(out var vignette))
            {
                vignette = profile.Add<Vignette>(true);
            }
            vignette.active = true;
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.28f;

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static void BuildMainScene(LevelThemeConfig[] themes, VolumeProfile volumeProfile, ShadertoyPresetAsset[] defaultShadertoys)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Main Camera (positioned cleanly in front of 16x10 board + 3D background canvas behind it)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0.55f, 0.25f, -16.8f);
            camGo.transform.rotation = Quaternion.Euler(2.5f, 0f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.025f, 0.035f, 0.085f, 1f);
            cam.fieldOfView = 47f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 120f;
            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            camGo.AddComponent<AudioListener>();

            // 2. URP Post-Processing Volume (Bloom + Vignette)
            var volGo = new GameObject("GlobalVolume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = volumeProfile;

            // 3. Key & Fill 3D Lights
            var keyLightGo = new GameObject("Directional Key Light");
            keyLightGo.transform.rotation = Quaternion.Euler(34f, -26f, 0f);
            var keyLight = keyLightGo.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.intensity = 1.65f;
            keyLight.color = new Color(0.95f, 0.97f, 1f);

            var fillLightGo = new GameObject("Fill Rim Light");
            fillLightGo.transform.rotation = Quaternion.Euler(-20f, 145f, 0f);
            var fillLight = fillLightGo.AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.intensity = 0.75f;
            fillLight.color = new Color(0.55f, 0.78f, 1f);

            // 4. 3D Reactive Background Canvas & Input Hub
            var vizGo = new GameObject("BackgroundVisualizer3D");
            var vizHub = vizGo.AddComponent<VisualizerInputHub>();
            var vizStage = vizGo.AddComponent<BackgroundVisualizerStage>();
            vizStage.InputHub = vizHub;
            vizStage.MainCamera = cam;
            vizStage.KeyLight = keyLight;
            if (defaultShadertoys != null)
            {
                foreach (var st in defaultShadertoys)
                {
                    if (st != null) vizStage.ShadertoyPresets.Add(st);
                }
            }

            // 5. Board View Controller
            var boardViewGo = new GameObject("BoardViewController");
            var boardView = boardViewGo.AddComponent<BoardViewController>();

            // 6. Procedural Synth Audio Engine
            var audioGo = new GameObject("ProceduralSynthAudio");
            var synthAudio = audioGo.AddComponent<ProceduralSynthAudio>();

            // 7. Game Manager & HUD
            var gmGo = new GameObject("LuminesGameManager");
            var gm = gmGo.AddComponent<LuminesGameManager>();
            var hud = gmGo.AddComponent<LuminesHUD>();
            gm.LevelThemes = themes;
            gm.BoardView = boardView;
            gm.VisualizerStage = vizStage;
            gm.VisualizerHub = vizHub;
            gm.SynthAudio = synthAudio;
            gm.Hud = hud;

            EditorSceneManager.SaveScene(scene, ScenePath);

            // Register LuminesMain as the primary build scene
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
        }

        private static void SaveOrReplaceAsset(Object asset, string path)
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null)
            {
                AssetDatabase.DeleteAsset(path);
            }
            AssetDatabase.CreateAsset(asset, path);
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;
            string parent = Path.GetDirectoryName(folderPath)?.Replace('\\', '/');
            string leaf = Path.GetFileName(folderPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
