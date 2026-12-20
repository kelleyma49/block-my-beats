using UnityEngine;
using Lumines.Core;
using Lumines.Gameplay;
using Lumines.Skins;
using Lumines.Visualizer;

namespace Lumines.UI
{
    /// <summary>
    /// Sleek translucent HUD for Lumines gameplay, active timeline effects,
    /// interactive 3D Background Visualizer Input controls, per-level skin switcher,
    /// and Special Block Quick-Inject Lab.
    /// </summary>
    public class LuminesHUD : MonoBehaviour
    {
        public bool ShowVisualizerPanel = true;
        public bool ShowSpecialLabPanel = false;

        private LuminesGameManager _game;
        private Texture2D _panelBgTex;
        private Texture2D _accentBarTex;
        private Texture2D _btnBgTex;
        private Texture2D _btnHoverTex;

        private GUIStyle _panelStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _scoreStyle;
        private GUIStyle _badgeStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _toastStyle;
        private bool _stylesReady;

        private static readonly (SpecialBlockType Type, string ShortName)[] SpecialButtons =
        {
            (SpecialBlockType.Chain, "Chain"),
            (SpecialBlockType.Freeze, "Freeze"),
            (SpecialBlockType.Overdrive, "Overdrive"),
            (SpecialBlockType.Reverse, "Reverse"),
            (SpecialBlockType.Bomb, "Bomb"),
            (SpecialBlockType.ColorDrain, "EMP Drain"),
            (SpecialBlockType.Drill, "Drill"),
            (SpecialBlockType.Chameleon, "Chameleon"),
            (SpecialBlockType.Paint, "Paint"),
            (SpecialBlockType.Magnet, "Magnet"),
            (SpecialBlockType.HeavyStone, "Stone"),
            (SpecialBlockType.LockedIce, "Locked Ice"),
            (SpecialBlockType.Ghost, "Ghost")
        };

        public void Bind(LuminesGameManager manager)
        {
            _game = manager;
        }

        private void EnsureStyles()
        {
            if (_stylesReady) return;
            _stylesReady = true;

            _panelBgTex = MakeSolidTex(new Color(0.05f, 0.07f, 0.14f, 0.78f));
            _accentBarTex = MakeSolidTex(new Color(0.18f, 0.90f, 1.00f, 0.92f));
            _btnBgTex = MakeSolidTex(new Color(0.14f, 0.19f, 0.32f, 0.88f));
            _btnHoverTex = MakeSolidTex(new Color(0.22f, 0.34f, 0.56f, 0.95f));

            _panelStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _panelBgTex, textColor = Color.white },
                padding = new RectOffset(10, 10, 8, 8)
            };

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.35f, 0.95f, 1f) }
            };

            _headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.75f, 0.88f, 1f) }
            };

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                normal = { textColor = new Color(0.88f, 0.92f, 0.98f) }
            };

            _scoreStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };

            _badgeStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { background = _btnBgTex, textColor = Color.white }
            };

            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                normal = { background = _btnBgTex, textColor = Color.white },
                hover = { background = _btnHoverTex, textColor = Color.white },
                active = { background = _accentBarTex, textColor = Color.black }
            };

            _toastStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 20,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { background = _panelBgTex, textColor = Color.white }
            };
        }

        private static Texture2D MakeSolidTex(Color c)
        {
            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, c);
            tex.Apply();
            return tex;
        }

        private void OnGUI()
        {
            if (_game == null || _game.Board == null) return;
            EnsureStyles();

            DrawTopLeftScorePanel();
            DrawVisualizerInputsPanel();
            DrawRightToolsPanel();
            DrawTopCenterToastAndBadges();

            if (_game.IsPaused)
            {
                DrawModalOverlay("PAUSED", "Press P / ESC to Resume  •  Press R to Restart");
            }
            else if (_game.Board.IsGameOver)
            {
                DrawModalOverlay("GAME OVER", $"Final Score: {_game.Board.Score:N0}   •   Press R to Play Again");
            }
        }

        private void DrawTopLeftScorePanel()
        {
            var board = _game.Board;
            var theme = _game.ActiveTheme;

            GUILayout.BeginArea(new Rect(14, 14, 245, 220), _panelStyle);
            GUILayout.Label("LUMINES NEON", _titleStyle);

            if (theme != null)
            {
                GUILayout.Label($"LVL {_game.CurrentLevelIndex + 1}: {theme.LevelName} ({theme.Bpm:0} BPM)", _headerStyle);
                GUILayout.Label($"Skin: {theme.BlockSkins?.SkinName ?? "Default"}", _labelStyle);
            }

            GUILayout.Space(4);
            GUILayout.Label($"{board.Score:N0}", _scoreStyle);

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Mult: x{board.CurrentMultiplier}", _labelStyle);
            GUILayout.Label($"Cleared: {board.TotalSquaresCleared} sq", _labelStyle);
            GUILayout.EndHorizontal();

            // Progress bar to next level
            int target = theme != null ? Mathf.Max(1, theme.SquaresToAdvance) : 12;
            float progress = Mathf.Clamp01(_game.SquaresSinceLevelStart / (float)target);
            GUILayout.Label($"Next Skin: {_game.SquaresSinceLevelStart}/{target} squares", _labelStyle);
            Rect barBg = GUILayoutUtility.GetRect(210, 8);
            GUI.DrawTexture(barBg, _btnBgTex);
            Rect barFill = new Rect(barBg.x, barBg.y, barBg.width * progress, barBg.height);
            GUI.DrawTexture(barFill, _accentBarTex);

            GUILayout.Space(6);
            GUILayout.Label("Move: A/D or Arrows  •  Rot: W/Q", _labelStyle);
            GUILayout.Label("Drop: Space  •  Skin: L  •  Viz: Tab", _labelStyle);
            GUILayout.EndArea();
        }

        private void DrawVisualizerInputsPanel()
        {
            var hub = _game.VisualizerHub;
            var stage = _game.VisualizerStage;
            if (hub == null || stage == null) return;

            float y = 246f;
            if (!ShowVisualizerPanel)
            {
                if (GUI.Button(new Rect(14, y, 185, 28), "3D Visualizer Inputs (V)", _buttonStyle))
                    ShowVisualizerPanel = true;
                return;
            }

            int stCount = stage.ShadertoyModule != null ? stage.ShadertoyModule.PresetCount : 0;
            int stRows = Mathf.CeilToInt(stCount / 2f);
            float panelHeight = 385f + stRows * 26f;

            GUILayout.BeginArea(new Rect(14, y, 245, panelHeight), _panelStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Label("3D VISUALIZER INPUTS", _headerStyle);
            if (GUILayout.Button("Hide", _buttonStyle, GUILayout.Width(44))) ShowVisualizerPanel = false;
            GUILayout.EndHorizontal();

            GUILayout.Label($"Canvas: {stage.ActivePresetName}", _labelStyle);
            if (GUILayout.Button("Cycle Canvas (Tab)", _buttonStyle))
            {
                stage.CyclePreset();
            }

            if (stCount > 0)
            {
                for (int i = 0; i < stCount; i += 2)
                {
                    GUILayout.BeginHorizontal();
                    for (int j = i; j < Mathf.Min(i + 2, stCount); j++)
                    {
                        var sp = stage.ShadertoyModule.GetPreset(j);
                        string shortTitle = sp != null ? sp.DisplayName.Split('(')[0].Trim() : $"Shader {j + 1}";
                        bool isCurrent = stage.ActivePreset == VisualizerPresetType.Shadertoy && stage.ShadertoyModule.ActivePresetIndex == j;
                        if (GUILayout.Button(isCurrent ? $"▶ {shortTitle}" : shortTitle, _buttonStyle))
                        {
                            stage.SelectShadertoyPreset(j);
                        }
                    }
                    GUILayout.EndHorizontal();
                }
            }

            string attribution = stage.ActiveShadertoyAttribution;
            if (!string.IsNullOrEmpty(attribution))
            {
                GUILayout.Label(attribution, _labelStyle);
            }

            GUILayout.Space(4);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("BEAT PULSE (B)", _buttonStyle, GUILayout.Height(28)))
            {
                hub.TriggerBeat(1f, true);
            }
            if (GUILayout.Button("SHOCKWAVE (N)", _buttonStyle, GUILayout.Height(28)))
            {
                hub.TriggerShockwave(hub.EffectiveSecondary, 1f);
                hub.AddEnergy(0.45f);
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4);
            hub.ManualBeatOverride = GUILayout.Toggle(hub.ManualBeatOverride, " Manual Beat Input Mode");

            hub.BeatSphereExpansionAmount = DrawLabeledSlider("Beat Sphere Expand", hub.BeatSphereExpansionAmount, 0f, 0.75f);
            hub.VisualIntensity = DrawLabeledSlider("Visual Intensity", hub.VisualIntensity, 0.25f, 2.2f);
            hub.OrbitSpeedMultiplier = DrawLabeledSlider("Orbit Speed", hub.OrbitSpeedMultiplier, -2.5f, 2.5f);
            hub.HueShift = DrawLabeledSlider("Hue Shift", hub.HueShift, 0f, 1f);
            hub.CameraSwayAmount = DrawLabeledSlider("3D Camera Sway", hub.CameraSwayAmount, 0f, 1.5f);

            GUILayout.Space(4);
            GUILayout.Label($"Live Beat: {hub.EffectiveBeat:0.00}  •  Energy: {hub.ComboEnergy:0.00}", _labelStyle);
            GUILayout.EndArea();
        }

        private void DrawRightToolsPanel()
        {
            float panelW = 215f;
            float x = Screen.width - panelW - 14f;

            // Level & Block Skin Switcher (top-right)
            GUILayout.BeginArea(new Rect(x, 14, panelW, 138), _panelStyle);
            GUILayout.Label("LEVEL / BLOCK SKINS (L)", _headerStyle);

            if (_game.LevelThemes != null)
            {
                for (int i = 0; i < _game.LevelThemes.Length; i += 2)
                {
                    GUILayout.BeginHorizontal();
                    for (int j = i; j < Mathf.Min(i + 2, _game.LevelThemes.Length); j++)
                    {
                        string prefix = j == _game.CurrentLevelIndex ? "▶ " : "";
                        if (GUILayout.Button($"{prefix}{j + 1}: {_game.LevelThemes[j].LevelName}", _buttonStyle))
                        {
                            _game.SelectLevel(j);
                        }
                    }
                    GUILayout.EndHorizontal();
                }
            }

            GUILayout.Space(4);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(_game.SynthAudio != null && _game.SynthAudio.IsMuted ? "Audio: OFF (M)" : "Audio: ON (M)", _buttonStyle))
            {
                if (_game.SynthAudio != null) _game.SynthAudio.IsMuted = !_game.SynthAudio.IsMuted;
            }
            if (GUILayout.Button("Restart (R)", _buttonStyle))
            {
                _game.StartNewGame();
            }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            // Special Block Lab (bottom-right)
            float labY = Screen.height - (ShowSpecialLabPanel ? 250f : 42f);
            if (!ShowSpecialLabPanel)
            {
                if (GUI.Button(new Rect(x, labY, panelW, 28), "Special Block Lab (T)", _buttonStyle))
                    ShowSpecialLabPanel = true;
                return;
            }

            GUILayout.BeginArea(new Rect(x, labY, panelW, 236), _panelStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Label("SPECIAL BLOCK LAB (T)", _headerStyle);
            if (GUILayout.Button("Hide", _buttonStyle, GUILayout.Width(42))) ShowSpecialLabPanel = false;
            GUILayout.EndHorizontal();
            GUILayout.Label("Inject into active 2x2 piece:", _labelStyle);

            for (int i = 0; i < SpecialButtons.Length; i += 2)
            {
                GUILayout.BeginHorizontal();
                for (int j = i; j < Mathf.Min(i + 2, SpecialButtons.Length); j++)
                {
                    var item = SpecialButtons[j];
                    if (GUILayout.Button(item.ShortName, _buttonStyle))
                    {
                        _game.InjectSpecialBlock(item.Type);
                    }
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndArea();
        }

        private void DrawTopCenterToastAndBadges()
        {
            var board = _game.Board;
            float cx = Screen.width * 0.5f;

            // Active timeline modifier badges
            GUILayout.BeginArea(new Rect(cx - 210, 12, 420, 32));
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (board.IsTimelineFrozen)
            {
                GUI.contentColor = new Color(0.4f, 0.96f, 1f);
                GUILayout.Box($"❄ FREEZE {board.FreezeBeatsRemaining:0.0}b", _badgeStyle, GUILayout.Width(120));
            }
            if (board.IsOverdriveActive)
            {
                GUI.contentColor = new Color(1f, 0.7f, 0.2f);
                GUILayout.Box($"⚡ OVERDRIVE x2 ({board.OverdriveSweepsRemaining})", _badgeStyle, GUILayout.Width(155));
            }
            if (board.TimelineDirection < 0)
            {
                GUI.contentColor = new Color(1f, 0.35f, 0.95f);
                GUILayout.Box("◀◀ REVERSE SWEEP", _badgeStyle, GUILayout.Width(135));
            }
            GUI.contentColor = Color.white;
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            // Event callout toast
            if (_game.ToastTimer > 0f && !string.IsNullOrEmpty(_game.ActiveToastMessage))
            {
                float alpha = Mathf.Clamp01(_game.ToastTimer * 1.4f);
                Color prev = GUI.color;
                Color tc = _game.ActiveToastColor;
                tc.a = alpha;
                GUI.color = tc;
                GUI.Box(new Rect(cx - 210, 48, 420, 40), _game.ActiveToastMessage, _toastStyle);
                GUI.color = prev;
            }
        }

        private void DrawModalOverlay(string title, string subtitle)
        {
            float w = 420f, h = 110f;
            Rect r = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            GUILayout.BeginArea(r, _panelStyle);
            GUILayout.FlexibleSpace();
            GUILayout.Label(title, _toastStyle);
            GUILayout.Label(subtitle, _badgeStyle);
            GUILayout.FlexibleSpace();
            GUILayout.EndArea();
        }

        private float DrawLabeledSlider(string label, float value, float min, float max)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{label}: {value:0.00}", _labelStyle, GUILayout.Width(138));
            float next = GUILayout.HorizontalSlider(value, min, max);
            GUILayout.EndHorizontal();
            return next;
        }
    }
}
