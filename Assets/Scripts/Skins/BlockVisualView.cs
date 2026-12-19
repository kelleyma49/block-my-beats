using UnityEngine;
using Lumines.Core;

namespace Lumines.Skins
{
    /// <summary>
    /// Attached to every instantiated block GameObject (including replaceable per-level prefabs).
    /// Handles visual coloring, special-block emblems, beat-synced synesthesia animations,
    /// Ghost odd-beat vanishing, Chameleon beat cycling, Bomb ticking, and LockedIce cracking.
    /// </summary>
    public class BlockVisualView : MonoBehaviour
    {
        [Header("Prefab Visual Slots (auto-bound if left null)")]
        public MeshRenderer BodyRenderer;
        public MeshRenderer EmblemRenderer;
        public Transform EmblemTransform;
        public GameObject IceShellObject;
        public MeshRenderer IceShellRenderer;
        public GameObject MatchGlowFrame;
        public MeshRenderer MatchGlowRenderer;

        private Material _bodyMatInstance;
        private Material _emblemMatInstance;
        private Material _iceMatInstance;
        private Material _matchMatInstance;

        private BlockCell _cell;
        private BlockSkinSet _skin;
        private Vector3 _baseScale = Vector3.one;
        private Vector3 _emblemBaseScale = Vector3.one;
        private bool _configuredTransparent;

        public BlockCell BoundCell => _cell;

        public void Initialize(BlockCell cell, BlockSkinSet skin)
        {
            _cell = cell;
            _skin = skin;
            _baseScale = transform.localScale;
            if (EmblemTransform != null) _emblemBaseScale = EmblemTransform.localScale;

            EnsureUniqueMaterials();
            ApplyStaticVisuals();
        }

        private void EnsureUniqueMaterials()
        {
            if (BodyRenderer == null) BodyRenderer = GetComponentInChildren<MeshRenderer>();

            if (BodyRenderer != null)
            {
                _bodyMatInstance = new Material(BodyRenderer.sharedMaterial != null
                    ? BodyRenderer.sharedMaterial
                    : MaterialHelper.CreateLitMaterial(Color.white));
                BodyRenderer.material = _bodyMatInstance;
            }

            if (EmblemRenderer != null)
            {
                _emblemMatInstance = new Material(EmblemRenderer.sharedMaterial != null
                    ? EmblemRenderer.sharedMaterial
                    : MaterialHelper.CreateLitMaterial(Color.white));
                EmblemRenderer.material = _emblemMatInstance;
            }

            if (IceShellRenderer != null)
            {
                _iceMatInstance = new Material(IceShellRenderer.sharedMaterial != null
                    ? IceShellRenderer.sharedMaterial
                    : MaterialHelper.CreateLitMaterial(new Color(0.65f, 0.94f, 1f, 0.48f), new Color(0.3f, 0.8f, 1f), 0.1f, 0.95f, true));
                IceShellRenderer.material = _iceMatInstance;
            }

            if (MatchGlowRenderer != null)
            {
                _matchMatInstance = new Material(MatchGlowRenderer.sharedMaterial != null
                    ? MatchGlowRenderer.sharedMaterial
                    : MaterialHelper.CreateUnlitMaterial(Color.white, true));
                MatchGlowRenderer.material = _matchMatInstance;
            }
        }

        private void ApplyStaticVisuals()
        {
            if (_cell == null || _skin == null) return;

            bool needsTransparency = _cell.Special == SpecialBlockType.Ghost;
            if (_bodyMatInstance != null)
            {
                if (needsTransparency)
                {
                    MaterialHelper.ConfigureTransparent(_bodyMatInstance);
                    _configuredTransparent = true;
                }
                else if (_configuredTransparent)
                {
                    MaterialHelper.ConfigureOpaque(_bodyMatInstance);
                    _configuredTransparent = false;
                }
            }

            if (IceShellObject != null)
            {
                IceShellObject.SetActive(_cell.Special == SpecialBlockType.LockedIce);
            }

            if (EmblemRenderer != null)
            {
                Color emblemColor = GetSpecialAccentColor(_cell.Special);
                MaterialHelper.SetBaseColor(_emblemMatInstance, emblemColor);
                MaterialHelper.SetEmission(_emblemMatInstance, emblemColor * 2.1f);
            }
        }

        /// <summary>
        /// Updates per-frame visual effects driven by BeatClock and live BlockCell state.
        /// </summary>
        public void UpdateVisual(float beatPulse, float beatPhase, int beatIndex, bool isOddBeat, float time)
        {
            if (_cell == null || _skin == null || _bodyMatInstance == null) return;

            // Base logical color
            Color baseColor = _skin.ResolveBaseColor(_cell.Color);
            float emissionBoost = _skin.BaseEmissionIntensity;
            float scalePulse = 1f;

            // CHAMELEON / WILDCARD: cycles between Color A and Color B every beat (snare/beat flash!)
            if (_cell.Special == SpecialBlockType.Chameleon)
            {
                float t = 0.5f + 0.5f * Mathf.Sin(beatIndex * Mathf.PI + beatPhase * Mathf.PI);
                baseColor = Color.Lerp(_skin.ColorA, _skin.ColorB, isOddBeat ? 1f - beatPulse * 0.35f : beatPulse * 0.35f);
                baseColor = Color.Lerp(baseColor, Color.Lerp(_skin.ColorA, _skin.ColorB, t), 0.45f);
                emissionBoost = 1.1f + beatPulse * 1.2f;
            }
            // GHOST / MIRAGE: fades into background on every odd beat!
            else if (_cell.Special == SpecialBlockType.Ghost)
            {
                float targetAlpha = isOddBeat ? 0.08f : 0.94f;
                baseColor.a = targetAlpha;
                emissionBoost = isOddBeat ? 0.05f : (0.75f + beatPulse * 0.5f);
                if (EmblemRenderer != null)
                {
                    Color ec = GetSpecialAccentColor(SpecialBlockType.Ghost);
                    ec.a = isOddBeat ? 0.12f : 0.95f;
                    MaterialHelper.SetBaseColor(_emblemMatInstance, ec);
                    MaterialHelper.SetEmission(_emblemMatInstance, ec * (isOddBeat ? 0.1f : 1.6f));
                }
            }
            // BOMB: ticks and pulses rhythmically with the tempo!
            else if (_cell.Special == SpecialBlockType.Bomb)
            {
                scalePulse = 1f + beatPulse * 0.09f;
                emissionBoost = 0.7f + beatPulse * 1.5f;
            }
            // LOCKED / ICED: show full ice shell before first sweep, fractured/dimmed after first sweep!
            else if (_cell.Special == SpecialBlockType.LockedIce)
            {
                if (IceShellObject != null)
                {
                    IceShellObject.SetActive(!_cell.IceCracked);
                }
                if (_cell.IceCracked)
                {
                    // Cracked shimmer so player sees one more sweep will clear it
                    emissionBoost = 0.85f + Mathf.PingPong(time * 3f, 0.5f);
                }
            }
            // HEAVY / STONE: armored matte sheen
            else if (_cell.Special == SpecialBlockType.HeavyStone)
            {
                emissionBoost = 0.08f;
            }

            // MATCHED & PENDING CLEAR STATES
            if (_cell.IsPendingClear)
            {
                float flash = 0.65f + 0.35f * Mathf.Sin(time * 28f);
                baseColor = Color.Lerp(baseColor, Color.white, 0.55f * flash);
                emissionBoost = _skin.MatchedEmissionIntensity * 1.75f;
                scalePulse = 1.04f + 0.04f * flash;
            }
            else if (_cell.IsMatched)
            {
                baseColor = Color.Lerp(baseColor, _skin.MatchedHighlightColor, 0.28f + beatPulse * 0.22f);
                emissionBoost = _skin.MatchedEmissionIntensity * (0.85f + beatPulse * 0.45f);
                scalePulse = 1f + beatPulse * 0.045f;
            }

            MaterialHelper.SetBaseColor(_bodyMatInstance, baseColor);
            Color hdrEmission = new Color(baseColor.r, baseColor.g, baseColor.b, 1f) * emissionBoost;
            MaterialHelper.SetEmission(_bodyMatInstance, hdrEmission);

            if (MatchGlowFrame != null)
            {
                bool showFrame = _cell.IsMatched || _cell.IsPendingClear;
                if (MatchGlowFrame.activeSelf != showFrame) MatchGlowFrame.SetActive(showFrame);
                if (showFrame && _matchMatInstance != null)
                {
                    Color frameColor = _cell.IsPendingClear ? Color.white : _skin.MatchedHighlightColor;
                    frameColor.a = _cell.IsPendingClear ? 0.95f : (0.55f + beatPulse * 0.4f);
                    MaterialHelper.SetBaseColor(_matchMatInstance, frameColor);
                }
            }

            transform.localScale = _baseScale * scalePulse;

            // Animate special emblem synced to beat
            if (EmblemTransform != null && _cell.Special != SpecialBlockType.Normal)
            {
                AnimateEmblem(beatPulse, time);
            }
        }

        private void AnimateEmblem(float beatPulse, float time)
        {
            switch (_cell.Special)
            {
                case SpecialBlockType.Chain:
                case SpecialBlockType.Chameleon:
                    EmblemTransform.localRotation = Quaternion.Euler(0f, time * 95f, time * 45f);
                    EmblemTransform.localScale = _emblemBaseScale * (1f + beatPulse * 0.22f);
                    break;
                case SpecialBlockType.Freeze:
                    EmblemTransform.localRotation = Quaternion.Euler(0f, 0f, time * 40f);
                    EmblemTransform.localScale = _emblemBaseScale * (1f + beatPulse * 0.16f);
                    break;
                case SpecialBlockType.Overdrive:
                    float nudge = Mathf.Sin(time * 12f) * 0.04f;
                    EmblemTransform.localPosition = new Vector3(nudge, 0f, -0.37f);
                    EmblemTransform.localScale = _emblemBaseScale * (1f + beatPulse * 0.25f);
                    break;
                case SpecialBlockType.Reverse:
                    EmblemTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 5f) * 180f);
                    EmblemTransform.localScale = _emblemBaseScale * (1f + beatPulse * 0.18f);
                    break;
                case SpecialBlockType.Bomb:
                    EmblemTransform.localScale = _emblemBaseScale * (1f + beatPulse * 0.35f);
                    break;
                case SpecialBlockType.ColorDrain:
                    EmblemTransform.localRotation = Quaternion.Euler(time * 60f, time * 120f, 0f);
                    EmblemTransform.localScale = _emblemBaseScale * (1f + beatPulse * 0.28f);
                    break;
                case SpecialBlockType.Drill:
                    EmblemTransform.localRotation = Quaternion.Euler(0f, time * 260f, 0f);
                    break;
                case SpecialBlockType.Magnet:
                    EmblemTransform.localScale = _emblemBaseScale * (1f + beatPulse * 0.25f);
                    break;
                case SpecialBlockType.Paint:
                    EmblemTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 4f) * 18f);
                    EmblemTransform.localScale = _emblemBaseScale * (1f + beatPulse * 0.18f);
                    break;
                default:
                    EmblemTransform.localScale = _emblemBaseScale * (1f + beatPulse * 0.12f);
                    break;
            }
        }

        public static Color GetSpecialAccentColor(SpecialBlockType special)
        {
            return special switch
            {
                SpecialBlockType.Chain => new Color(1.00f, 0.96f, 0.35f, 1f),       // Golden gem
                SpecialBlockType.Freeze => new Color(0.35f, 0.95f, 1.00f, 1f),      // Cryo cyan
                SpecialBlockType.Overdrive => new Color(1.00f, 0.62f, 0.10f, 1f),   // Blazing amber
                SpecialBlockType.Reverse => new Color(1.00f, 0.22f, 0.95f, 1f),     // Neon magenta
                SpecialBlockType.Bomb => new Color(1.00f, 0.24f, 0.12f, 1f),        // Explosive red-orange
                SpecialBlockType.ColorDrain => new Color(0.55f, 0.35f, 1.00f, 1f),  // EMP violet
                SpecialBlockType.Drill => new Color(1.00f, 0.85f, 0.22f, 1f),       // Industrial yellow-gold
                SpecialBlockType.Chameleon => new Color(0.30f, 1.00f, 0.58f, 1f),   // Prism emerald
                SpecialBlockType.Paint => new Color(0.98f, 0.42f, 0.88f, 1f),       // Splash pink
                SpecialBlockType.Magnet => new Color(0.28f, 0.58f, 1.00f, 1f),      // Magnetic cobalt
                SpecialBlockType.HeavyStone => new Color(0.55f, 0.58f, 0.64f, 1f),  // Steel slate
                SpecialBlockType.LockedIce => new Color(0.75f, 0.96f, 1.00f, 1f),   // Glacial ice
                SpecialBlockType.Ghost => new Color(0.82f, 0.88f, 1.00f, 0.85f),    // Spectral mist
                _ => Color.white
            };
        }

        private void OnDestroy()
        {
            if (_bodyMatInstance != null) Destroy(_bodyMatInstance);
            if (_emblemMatInstance != null) Destroy(_emblemMatInstance);
            if (_iceMatInstance != null) Destroy(_iceMatInstance);
            if (_matchMatInstance != null) Destroy(_matchMatInstance);
        }
    }
}
