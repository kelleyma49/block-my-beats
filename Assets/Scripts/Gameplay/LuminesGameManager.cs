using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Lumines.Audio;
using Lumines.Core;
using Lumines.Skins;
using Lumines.UI;
using Lumines.Visualizer;

namespace Lumines.Gameplay
{
    /// <summary>
    /// Top-level orchestrator connecting BeatClock, LuminesBoard, BoardViewController,
    /// ProceduralSynthAudio, VisualizerInputHub, BackgroundVisualizerStage, and LuminesHUD.
    /// </summary>
    public class LuminesGameManager : MonoBehaviour
    {
        [Header("Replaceable Level Themes (Ordered Progression)")]
        public LevelThemeConfig[] LevelThemes;

        [Header("Scene Systems")]
        public BoardViewController BoardView;
        public BackgroundVisualizerStage VisualizerStage;
        public VisualizerInputHub VisualizerHub;
        public ProceduralSynthAudio SynthAudio;
        public LuminesHUD Hud;

        public LuminesBoard Board { get; private set; }
        public BeatClock BeatClock { get; private set; }
        public int CurrentLevelIndex { get; private set; }
        public LevelThemeConfig ActiveTheme =>
            (LevelThemes != null && LevelThemes.Length > 0)
                ? LevelThemes[CurrentLevelIndex % LevelThemes.Length]
                : null;

        public bool IsPaused { get; private set; }
        public int SquaresSinceLevelStart { get; private set; }

        // Toast notifications for special blocks & level-ups
        public string ActiveToastMessage { get; private set; }
        public Color ActiveToastColor { get; private set; } = Color.white;
        public float ToastTimer { get; private set; }

        private float _gravityTimer;
        private float _dasTimer;
        private int _heldDir;
        private const float DasDelay = 0.16f;
        private const float ArrInterval = 0.055f;

        private void Awake()
        {
            EnsureSubsystems();
            EnsureDefaultThemesIfEmpty();

            Board = new LuminesBoard();
            BeatClock = new BeatClock();

            BeatClock.OnBeat += HandleBeat;
            Board.OnBlocksCleared += HandleBlocksCleared;
            Board.OnSpecialTriggered += HandleSpecialTriggered;
            Board.OnPieceMoved += () => SynthAudio?.PlayMoveSfx();
            Board.OnPieceRotated += () => SynthAudio?.PlayRotateSfx();
            Board.OnPieceLocked += () => SynthAudio?.PlayLockSfx();
            Board.OnGameOver += () => ShowToast("GAME OVER — Press R to Restart", new Color(1f, 0.3f, 0.35f), 4f);
        }

        private void Start()
        {
            StartNewGame();
        }

        private void EnsureSubsystems()
        {
            if (VisualizerHub == null) VisualizerHub = FindFirstObjectByType<VisualizerInputHub>() ?? gameObject.AddComponent<VisualizerInputHub>();
            if (VisualizerStage == null)
            {
                VisualizerStage = FindFirstObjectByType<BackgroundVisualizerStage>();
                if (VisualizerStage == null)
                {
                    var go = new GameObject("BackgroundVisualizerStage");
                    VisualizerStage = go.AddComponent<BackgroundVisualizerStage>();
                }
            }
            VisualizerStage.InputHub = VisualizerHub;

            if (BoardView == null)
            {
                BoardView = FindFirstObjectByType<BoardViewController>();
                if (BoardView == null)
                {
                    var go = new GameObject("BoardViewController");
                    BoardView = go.AddComponent<BoardViewController>();
                }
            }

            if (SynthAudio == null)
            {
                SynthAudio = FindFirstObjectByType<ProceduralSynthAudio>();
                if (SynthAudio == null)
                {
                    var go = new GameObject("ProceduralSynthAudio");
                    SynthAudio = go.AddComponent<ProceduralSynthAudio>();
                }
            }

            if (Hud == null)
            {
                Hud = FindFirstObjectByType<LuminesHUD>() ?? gameObject.AddComponent<LuminesHUD>();
            }
            Hud.Bind(this);
        }

        private void EnsureDefaultThemesIfEmpty()
        {
            if (LevelThemes != null && LevelThemes.Length > 0) return;

            var list = new List<LevelThemeConfig>
            {
                CreateRuntimeTheme("Neon Pulse", "Synesthesia Awakening", 118f, 8f, 12,
                    ProceduralMeshBuilder.BlockShapeStyle.BeveledCube,
                    new Color(0.08f, 0.88f, 1.00f), new Color(1.00f, 0.22f, 0.62f),
                    VisualizerPresetType.HarmonicSphere, SynthMusicProfile.NeonMinor()),

                CreateRuntimeTheme("Crystal Drift", "Refracted Echoes", 126f, 8f, 15,
                    ProceduralMeshBuilder.BlockShapeStyle.CrystalFaceted,
                    new Color(0.22f, 1.00f, 0.72f), new Color(0.62f, 0.36f, 1.00f),
                    VisualizerPresetType.CrystalVortex, SynthMusicProfile.CrystalLydian()),

                CreateRuntimeTheme("Cyber Forge", "Overclock Protocol", 136f, 6f, 18,
                    ProceduralMeshBuilder.BlockShapeStyle.OctagonalPlate,
                    new Color(1.00f, 0.64f, 0.12f), new Color(0.18f, 0.62f, 1.00f),
                    VisualizerPresetType.SynthwaveTerrain, SynthMusicProfile.CyberPhrygian()),

                CreateRuntimeTheme("Solaris Void", "Event Horizon", 144f, 6f, 20,
                    ProceduralMeshBuilder.BlockShapeStyle.SteppedMonolith,
                    new Color(1.00f, 0.92f, 0.28f), new Color(0.95f, 0.18f, 0.38f),
                    VisualizerPresetType.NebulaConstellation, SynthMusicProfile.SolarisDorian())
            };

            LevelThemes = list.ToArray();
        }

        private LevelThemeConfig CreateRuntimeTheme(
            string name, string sub, float bpm, float sweepBeats, int targetSquares,
            ProceduralMeshBuilder.BlockShapeStyle shape, Color colA, Color colB,
            VisualizerPresetType vizPreset, SynthMusicProfile music)
        {
            var skin = ScriptableObject.CreateInstance<BlockSkinSet>();
            skin.SkinName = name;
            skin.FallbackShapeStyle = shape;
            skin.ColorA = colA;
            skin.ColorB = colB;
            skin.TimelineBarColor = Color.Lerp(colA, Color.white, 0.35f);

            var theme = ScriptableObject.CreateInstance<LevelThemeConfig>();
            theme.LevelName = name;
            theme.Subtitle = sub;
            theme.Bpm = bpm;
            theme.BeatsPerSweep = sweepBeats;
            theme.SquaresToAdvance = targetSquares;
            theme.BlockSkins = skin;
            theme.VisualizerPreset = vizPreset;
            theme.VisualizerPrimaryColor = colA;
            theme.VisualizerSecondaryColor = colB;
            theme.VisualizerAccentColor = Color.Lerp(colA, colB, 0.5f);
            theme.SkyBackgroundColor = new Color(0.025f, 0.035f, 0.075f, 1f);
            theme.MusicProfile = music;
            theme.SpecialSpawns = SpecialSpawnProfile.DefaultBalanced();
            return theme;
        }

        public void StartNewGame()
        {
            IsPaused = false;
            CurrentLevelIndex = 0;
            SquaresSinceLevelStart = 0;
            _gravityTimer = 0f;

            var theme = ActiveTheme;
            Board.SpawnProfile = theme.SpecialSpawns;
            Board.BeatsPerSweep = theme.BeatsPerSweep;
            Board.Reset(spawnInitialPieces: true);
            BeatClock.Reset(theme.Bpm);

            BoardView.Initialize(Board, theme.BlockSkins);
            ApplyLevelTheme(0, showBanner: false);
            ShowToast($"LEVEL 1: {theme.LevelName.ToUpper()}", theme.VisualizerPrimaryColor, 2.2f);
        }

        public void TogglePause()
        {
            if (Board.IsGameOver) return;
            IsPaused = !IsPaused;
            SynthAudio?.SetPlaybackState(!IsPaused, Board.IsTimelineFrozen, Board.IsOverdriveActive);
        }

        public void SelectLevel(int index)
        {
            if (LevelThemes == null || LevelThemes.Length == 0) return;
            int clamped = ((index % LevelThemes.Length) + LevelThemes.Length) % LevelThemes.Length;
            CurrentLevelIndex = clamped;
            SquaresSinceLevelStart = 0;
            ApplyLevelTheme(clamped, showBanner: true);
        }

        public void NextLevel()
        {
            SelectLevel(CurrentLevelIndex + 1);
        }

        private void ApplyLevelTheme(int index, bool showBanner)
        {
            var theme = LevelThemes[index % LevelThemes.Length];
            BeatClock.SetBpm(theme.Bpm);
            Board.BeatsPerSweep = theme.BeatsPerSweep;
            Board.SpawnProfile = theme.SpecialSpawns;

            // Live-replace ALL blocks on screen with the new level's replaceable block prefabs!
            BoardView.ApplySkin(theme.BlockSkins);

            // Switch 3D background visualizer & palette
            VisualizerHub.ApplyThemePalette(
                theme.VisualizerPrimaryColor,
                theme.VisualizerSecondaryColor,
                theme.VisualizerAccentColor,
                theme.SkyBackgroundColor);
            VisualizerStage.SetPreset(theme.VisualizerPreset);

            // Update procedural synth music
            SynthAudio?.ApplyTheme(theme.Bpm, theme.MusicProfile);

            if (showBanner)
            {
                VisualizerHub.TriggerSpecialReaction(SpecialEventKind.LevelUp, theme.VisualizerAccentColor);
                SynthAudio?.PlaySpecialSfx(SpecialEventKind.LevelUp);
                ShowToast($"LEVEL {index + 1}: {theme.LevelName.ToUpper()} — NEW BLOCK SKIN!", theme.VisualizerAccentColor, 2.8f);
            }
        }

        public void InjectSpecialBlock(SpecialBlockType special)
        {
            if (Board == null || Board.IsGameOver) return;
            Board.InjectSpecialIntoActivePiece(special);
            ShowToast($"INJECTED: {special.ToString().ToUpper()} BLOCK", BlockVisualView.GetSpecialAccentColor(special), 1.4f);
        }

        public void ShowToast(string msg, Color color, float duration = 1.8f)
        {
            ActiveToastMessage = msg;
            ActiveToastColor = color;
            ToastTimer = duration;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (ToastTimer > 0f) ToastTimer = Mathf.Max(0f, ToastTimer - dt);

            HandleGlobalHotkeys();

            if (!IsPaused && !Board.IsGameOver)
            {
                HandleGameplayInput(dt);

                double elapsedBeats = BeatClock.Advance(dt);
                Board.AdvanceTimeline((float)elapsedBeats);

                // Gravity step for active 2x2 piece
                float dropInterval = ActiveTheme != null ? ActiveTheme.GravityDropInterval : 0.85f;
                var kb = Keyboard.current;
                bool softDrop = kb != null && (kb.downArrowKey.isPressed || kb.sKey.isPressed);
                float effectiveInterval = softDrop ? 0.055f : dropInterval;

                _gravityTimer += dt;
                if (_gravityTimer >= effectiveInterval)
                {
                    _gravityTimer = 0f;
                    Board.StepDown();
                }
            }

            // Push live inputs to 3D Background Visualizer Input Hub
            if (VisualizerHub != null && Board != null)
            {
                VisualizerHub.PushClockAndBoardInputs(
                    BeatClock.BeatPulse,
                    BeatClock.BarPulse,
                    Board.TimelineX / LuminesBoard.Width,
                    Board.TimelineDirection,
                    Board.CalculateBoardDensity(),
                    Board.IsTimelineFrozen,
                    Board.IsOverdriveActive,
                    dt);

                if (SynthAudio != null)
                {
                    SynthAudio.SetPlaybackState(!IsPaused && !Board.IsGameOver, Board.IsTimelineFrozen, Board.IsOverdriveActive);
                    SynthAudio.CopySpectrumBands(VisualizerHub.SpectrumBands);
                }
            }

            // Sync 3D Board Visuals
            BoardView.SyncAllViews(
                BeatClock.BeatPulse,
                BeatClock.BeatPhase,
                BeatClock.CurrentBeatIndex,
                BeatClock.IsOddBeat,
                Time.time);
        }

        private void HandleGlobalHotkeys()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.pKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame) TogglePause();
            if (kb.rKey.wasPressedThisFrame) StartNewGame();
            if (kb.lKey.wasPressedThisFrame) NextLevel();
            if (kb.tabKey.wasPressedThisFrame)
            {
                VisualizerStage.CyclePreset();
                ShowToast($"3D VISUALIZER: {VisualizerStage.ActivePresetName.ToUpper()}", VisualizerHub.EffectiveAccent, 1.5f);
            }
            if (kb.bKey.wasPressedThisFrame)
            {
                // Manual beat pulse input -> expands the 3D sphere immediately!
                VisualizerHub.TriggerBeat(1f, isBarDownbeat: true);
            }
            if (kb.nKey.wasPressedThisFrame)
            {
                VisualizerHub.TriggerShockwave(VisualizerHub.EffectiveSecondary, 1f);
                VisualizerHub.AddEnergy(0.45f);
            }
            if (kb.mKey.wasPressedThisFrame && SynthAudio != null)
            {
                SynthAudio.IsMuted = !SynthAudio.IsMuted;
                ShowToast(SynthAudio.IsMuted ? "AUDIO MUTED" : "AUDIO ON", Color.white, 1.1f);
            }
            if (kb.vKey.wasPressedThisFrame && Hud != null)
            {
                Hud.ShowVisualizerPanel = !Hud.ShowVisualizerPanel;
            }
            if (kb.tKey.wasPressedThisFrame && Hud != null)
            {
                Hud.ShowSpecialLabPanel = !Hud.ShowSpecialLabPanel;
            }
        }

        private void HandleGameplayInput(float dt)
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            bool leftPressed = kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame;
            bool rightPressed = kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame;
            bool leftHeld = kb.leftArrowKey.isPressed || kb.aKey.isPressed;
            bool rightHeld = kb.rightArrowKey.isPressed || kb.dKey.isPressed;

            if (leftPressed)
            {
                Board.MoveHorizontal(-1);
                _heldDir = -1;
                _dasTimer = DasDelay;
            }
            else if (rightPressed)
            {
                Board.MoveHorizontal(1);
                _heldDir = 1;
                _dasTimer = DasDelay;
            }
            else if ((_heldDir == -1 && leftHeld) || (_heldDir == 1 && rightHeld))
            {
                _dasTimer -= dt;
                if (_dasTimer <= 0f)
                {
                    Board.MoveHorizontal(_heldDir);
                    _dasTimer = ArrInterval;
                }
            }
            else
            {
                _heldDir = 0;
            }

            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame)
            {
                Board.RotateClockwise();
            }

            if (kb.qKey.wasPressedThisFrame || kb.zKey.wasPressedThisFrame)
            {
                Board.RotateCounterClockwise();
            }

            if (kb.spaceKey.wasPressedThisFrame)
            {
                Board.HardDrop();
                _gravityTimer = 0f;
            }
        }

        private void HandleBeat(int beatIndex, bool isBarStart)
        {
            if (VisualizerHub != null && !VisualizerHub.ManualBeatOverride)
            {
                VisualizerHub.TriggerBeat(1f, isBarStart);
            }
        }

        private void HandleBlocksCleared(ClearReport report)
        {
            BoardView.SpawnClearBursts(report);
            SynthAudio?.PlayClearSfx(report.ComboCount);
            VisualizerHub?.AddEnergy(Mathf.Clamp01(0.15f + report.CellsCleared * 0.035f));

            if (report.ComboCount >= 2)
            {
                ShowToast($"COMBO x{report.ComboCount}! +{report.PointsEarned:N0}", VisualizerHub.EffectiveAccent, 1.5f);
            }

            SquaresSinceLevelStart += report.SquaresCleared;
            int target = ActiveTheme != null ? ActiveTheme.SquaresToAdvance : 12;
            if (SquaresSinceLevelStart >= target)
            {
                SquaresSinceLevelStart = 0;
                NextLevel();
            }
        }

        private void HandleSpecialTriggered(SpecialTriggerInfo info)
        {
            Color accent = info.Kind switch
            {
                SpecialEventKind.Freeze => new Color(0.35f, 0.95f, 1f),
                SpecialEventKind.Overdrive => new Color(1f, 0.65f, 0.12f),
                SpecialEventKind.Reverse => new Color(1f, 0.25f, 0.95f),
                SpecialEventKind.Bomb => new Color(1f, 0.30f, 0.12f),
                SpecialEventKind.ColorDrain => new Color(0.60f, 0.38f, 1f),
                SpecialEventKind.Drill => new Color(1f, 0.85f, 0.20f),
                SpecialEventKind.Paint => new Color(1f, 0.45f, 0.88f),
                SpecialEventKind.Magnet => new Color(0.30f, 0.62f, 1f),
                SpecialEventKind.Chain => new Color(1f, 0.95f, 0.30f),
                SpecialEventKind.IceCrack => new Color(0.75f, 0.98f, 1f),
                _ => VisualizerHub != null ? VisualizerHub.EffectiveAccent : Color.white
            };

            BoardView.SpawnSpecialBurst(info.X, info.Y, accent, count: 10);
            SynthAudio?.PlaySpecialSfx(info.Kind);
            VisualizerHub?.TriggerSpecialReaction(info.Kind, accent);
            if (!string.IsNullOrEmpty(info.Label))
            {
                ShowToast(info.Label, accent, 1.7f);
            }
        }
    }
}
