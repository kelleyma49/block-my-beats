using System;
using UnityEngine;
using Lumines.Core;
using Lumines.Skins;

namespace Lumines.Audio
{
    /// <summary>
    /// Real-time procedural electronic synthesizer & SFX engine synced to BeatClock.
    /// Produces kick, snare, hi-hat, bassline, and arpeggios tailored to each LevelThemeConfig,
    /// plus crisp gameplay/special SFX and live 8-band spectrum energy for the 3D visualizer.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class ProceduralSynthAudio : MonoBehaviour
    {
        [Range(0f, 1f)] public float MasterVolume = 0.42f;
        public bool IsMuted = false;

        // Thread-safe shared synth parameters
        private volatile float _bpm = 118f;
        private volatile float _synthBrightness = 0.55f;
        private volatile float _bassPunch = 0.8f;
        private volatile int _rootMidi = 45;
        private volatile int _arpSubdivision = 2;
        private volatile bool _isFrozen = false;
        private volatile bool _isOverdrive = false;
        private volatile bool _isPlaying = true;
        private int[] _scale = { 0, 3, 5, 7, 10, 12, 15, 17 };

#if !UNITY_WEBGL || UNITY_EDITOR
        // Audio DSP state (accessed on audio thread)
        private double _sampleRate = 48000.0;
        private double _phaseBeat = 0.0;
        private int _lastStep16 = -1;

        private float _kickEnv;
        private double _kickPhase;
        private float _snareEnv;
        private float _hatEnv;
        private float _bassEnv;
        private double _bassPhase;
        private float _bassFreq = 110f;
        private float _arpEnv;
        private double _arpPhase;
        private float _arpFreq = 440f;

        // One-shot SFX voice (thread-safe trigger)
        private volatile float _sfxReqFreq;
        private volatile float _sfxReqEndFreq;
        private volatile float _sfxReqDuration;
        private volatile float _sfxReqNoise;
        private volatile int _sfxReqId;
        private int _sfxConsumedId;

        private float _sfxEnv;
        private float _sfxTime;
        private float _sfxDuration = 0.2f;
        private float _sfxStartFreq = 440f;
        private float _sfxEndFreq = 880f;
        private float _sfxNoiseMix = 0f;
        private double _sfxPhase;

        private uint _noiseState = 0x12345678u;
#endif

        // Live 8-band energy read by main thread for 3D Visualizer
        private readonly float[] _liveBands = new float[8];

#if UNITY_WEBGL && !UNITY_EDITOR
        private AudioSource _audioSource;
        private AudioClip _webglLoopClip;
        private float _webglBeatCursor;
        private int _webglLastStep16 = -1;
        private float _webglKickEnv, _webglSnareEnv, _webglHatEnv, _webglBassEnv, _webglArpEnv, _webglSfxEnv;
        private bool _webglUnlocked;
#endif

        private void Awake()
        {
            var src = GetComponent<AudioSource>();
            src.playOnAwake = true;
            src.loop = true;
            src.spatialBlend = 0f;

#if UNITY_WEBGL && !UNITY_EDITOR
            _audioSource = src;
            RebuildWebGLLoopClip();
#else
            _sampleRate = AudioSettings.outputSampleRate > 0 ? AudioSettings.outputSampleRate : 48000.0;
            // Attach a silent dummy AudioClip so Unity always invokes OnAudioFilterRead
            if (src.clip == null)
            {
                var silentClip = AudioClip.Create("ProceduralSynthCarrier", 4096, 1, (int)_sampleRate, false);
                src.clip = silentClip;
            }
            if (!src.isPlaying) src.Play();
#endif
        }

        public void ApplyTheme(float bpm, SynthMusicProfile profile)
        {
            _bpm = Mathf.Clamp(bpm, 60f, 220f);
            _rootMidi = profile.RootMidiNote > 0 ? profile.RootMidiNote : 45;
            _synthBrightness = Mathf.Clamp01(profile.SynthBrightness);
            _bassPunch = Mathf.Clamp01(profile.BassPunch);
            _arpSubdivision = Mathf.Clamp(profile.ArpSubdivision, 1, 4);
            if (profile.ScaleSemitones != null && profile.ScaleSemitones.Length > 0)
            {
                _scale = (int[])profile.ScaleSemitones.Clone();
            }
#if UNITY_WEBGL && !UNITY_EDITOR
            RebuildWebGLLoopClip();
#endif
        }

        public void SetPlaybackState(bool playing, bool frozen, bool overdrive)
        {
            _isPlaying = playing;
            _isFrozen = frozen;
            _isOverdrive = overdrive;
#if UNITY_WEBGL && !UNITY_EDITOR
            if (_audioSource != null)
            {
                _audioSource.volume = IsMuted ? 0f : MasterVolume;
                _audioSource.pitch = _isFrozen ? 0.5f : (_isOverdrive ? 1.12f : 1.0f);
                if (!playing && _audioSource.isPlaying) _audioSource.Pause();
                else if (playing && _webglUnlocked && !_audioSource.isPlaying && _audioSource.clip != null) _audioSource.Play();
            }
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        private void Update()
        {
            // Browser Web Audio API requires a user gesture before playback starts
            if (!_webglUnlocked && (UnityEngine.InputSystem.Keyboard.current?.anyKey.wasPressedThisFrame == true ||
                                    UnityEngine.InputSystem.Mouse.current?.leftButton.wasPressedThisFrame == true))
            {
                _webglUnlocked = true;
                if (_audioSource != null && _audioSource.clip != null && !_audioSource.isPlaying && _isPlaying)
                {
                    _audioSource.volume = IsMuted ? 0f : MasterVolume;
                    _audioSource.Play();
                }
            }

            if (!_isPlaying) return;
            float dt = Time.deltaTime;
            float bpmEff = (_isOverdrive ? _bpm * 1.12f : _bpm) * (_isFrozen ? 0.5f : 1f);
            _webglBeatCursor += dt * (bpmEff / 60f);

            int step16 = Mathf.FloorToInt(_webglBeatCursor * 4f);
            if (step16 != _webglLastStep16)
            {
                _webglLastStep16 = step16;
                int stepInBar = step16 & 15;
                if ((stepInBar & 3) == 0) _webglKickEnv = 1f;
                if (stepInBar == 4 || stepInBar == 12) _webglSnareEnv = 0.78f;
                if ((stepInBar & 1) == 1 || stepInBar == 2 || stepInBar == 10) _webglHatEnv = 0.55f;
                if (stepInBar == 0 || stepInBar == 3 || stepInBar == 6 || stepInBar == 8 || stepInBar == 11 || stepInBar == 14) _webglBassEnv = _bassPunch;
                int arpMod = Mathf.Max(1, 4 / _arpSubdivision);
                if ((stepInBar % arpMod) == 0) _webglArpEnv = 0.65f;
            }

            float decayFast = Mathf.Exp(-dt * 12f);
            float decayMed = Mathf.Exp(-dt * 7.5f);
            _webglKickEnv *= decayMed;
            _webglSnareEnv *= decayFast;
            _webglHatEnv *= decayFast;
            _webglBassEnv *= decayMed;
            _webglArpEnv *= decayMed;
            _webglSfxEnv *= decayFast;

            _liveBands[0] = Mathf.Clamp01(_webglKickEnv * 1.15f);
            _liveBands[1] = Mathf.Clamp01(_webglBassEnv * 1.25f);
            _liveBands[2] = Mathf.Clamp01(_webglKickEnv * 0.45f + _webglBassEnv * 0.75f);
            _liveBands[3] = Mathf.Clamp01(_webglSnareEnv * 1.25f + _webglSfxEnv * 0.5f);
            _liveBands[4] = Mathf.Clamp01(_webglArpEnv * 1.45f);
            _liveBands[5] = Mathf.Clamp01(_webglArpEnv * 1.15f + _webglSnareEnv * 0.5f);
            _liveBands[6] = Mathf.Clamp01(_webglHatEnv * 1.65f + _webglSfxEnv * 0.6f);
            _liveBands[7] = Mathf.Clamp01(_webglHatEnv * 1.35f + _webglArpEnv * 0.6f);
        }

        private void RebuildWebGLLoopClip()
        {
            if (_audioSource == null) return;
            const int sr = 22050;
            float beats = 16f; // 4-bar seamless loop
            int totalSamples = Mathf.Max(1024, Mathf.RoundToInt((beats * 60f / _bpm) * sr));
            float[] samples = new float[totalSamples];

            double invSr = 1.0 / sr;
            double beatsPerSample = (_bpm / 60.0) * invSr;
            double phaseBeat = 0.0;
            int lastStep = -1;
            int[] scale = _scale;
            int scaleLen = scale.Length;

            float kickEnv = 0f, snareEnv = 0f, hatEnv = 0f, bassEnv = 0f, arpEnv = 0f;
            double kickPhase = 0.0, bassPhase = 0.0, arpPhase = 0.0;
            float bassFreq = 110f, arpFreq = 440f;
            uint rng = 0x517CC1B7u;

            for (int i = 0; i < totalSamples; i++)
            {
                phaseBeat += beatsPerSample;
                int step16 = (int)(phaseBeat * 4.0);
                if (step16 != lastStep)
                {
                    lastStep = step16;
                    int stepInBar = step16 & 15;
                    if ((stepInBar & 3) == 0) { kickEnv = 1f; kickPhase = 0.0; }
                    if (stepInBar == 4 || stepInBar == 12) snareEnv = 0.72f;
                    if ((stepInBar & 1) == 1 || stepInBar == 2 || stepInBar == 10) hatEnv = (stepInBar & 3) == 2 ? 0.55f : 0.30f;
                    if (stepInBar == 0 || stepInBar == 3 || stepInBar == 6 || stepInBar == 8 || stepInBar == 11 || stepInBar == 14)
                    {
                        bassEnv = _bassPunch;
                        bassFreq = MidiToFreq(_rootMidi - 12 + scale[(stepInBar / 4) % Math.Min(4, scaleLen)]);
                    }
                    int arpMod = Math.Max(1, 4 / _arpSubdivision);
                    if ((stepInBar % arpMod) == 0)
                    {
                        arpEnv = 0.55f;
                        int arpIdx = (step16 / arpMod) % scaleLen;
                        int octShift = ((step16 / 16) % 2) * 12;
                        arpFreq = MidiToFreq(_rootMidi + 12 + octShift + scale[arpIdx]);
                    }
                }

                float kick = 0f;
                if (kickEnv > 0.001f)
                {
                    float kf = 46f + 135f * kickEnv * kickEnv;
                    kickPhase += kf * invSr * Math.PI * 2.0;
                    kick = (float)Math.Sin(kickPhase) * kickEnv * 0.75f;
                    kickEnv *= 0.9988f;
                }

                rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
                float noise = ((rng & 0xFFFF) / 32768f) - 1f;
                float snare = noise * snareEnv * 0.32f; snareEnv *= 0.9981f;
                float hat = noise * hatEnv * 0.14f; hatEnv *= 0.9952f;

                float bass = 0f;
                if (bassEnv > 0.001f)
                {
                    bassPhase += bassFreq * invSr;
                    if (bassPhase >= 1.0) bassPhase -= 1.0;
                    bass = ((float)Math.Sin(bassPhase * Math.PI * 2.0) * 0.72f + (float)(2.0 * bassPhase - 1.0) * 0.28f * _synthBrightness) * bassEnv * 0.42f;
                    bassEnv *= 0.9994f;
                }

                float arp = 0f;
                if (arpEnv > 0.001f)
                {
                    arpPhase += arpFreq * invSr;
                    if (arpPhase >= 1.0) arpPhase -= 1.0;
                    arp = ((float)Math.Sin(arpPhase * Math.PI * 2.0) * (1f - _synthBrightness * 0.5f) + (float)(1.0 - 4.0 * Math.Abs(arpPhase - 0.5)) * 0.35f) * arpEnv * 0.26f;
                    arpEnv *= 0.9992f;
                }

                samples[i] = (float)Math.Tanh(kick + snare + hat + bass + arp);
            }

            if (_webglLoopClip != null) Destroy(_webglLoopClip);
            _webglLoopClip = AudioClip.Create("WebGLSynthLoop", totalSamples, 1, sr, false);
            _webglLoopClip.SetData(samples, 0);
            _audioSource.clip = _webglLoopClip;
            _audioSource.volume = IsMuted ? 0f : MasterVolume;
            if (_webglUnlocked && _isPlaying) _audioSource.Play();
        }

        private void PlayWebGLOneShotSfx(float startFreq, float endFreq, float duration, float noiseMix)
        {
            _webglSfxEnv = 1f;
            if (_audioSource == null || IsMuted || !_webglUnlocked) return;
            const int sr = 22050;
            int count = Mathf.Clamp(Mathf.RoundToInt(duration * sr), 256, sr);
            float[] buf = new float[count];
            double phase = 0.0;
            uint rng = (uint)(Time.frameCount * 2654435761u + 17u);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float env = (1f - t) * (1f - t);
                float f = Mathf.Lerp(startFreq, endFreq, t);
                phase += (f / sr) * Math.PI * 2.0;
                rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
                float n = ((rng & 0xFFFF) / 32768f) - 1f;
                buf[i] = ((float)Math.Sin(phase) * (1f - noiseMix) + n * noiseMix) * env * 0.52f;
            }
            var clip = AudioClip.Create("WebGLSfx", count, 1, sr, false);
            clip.SetData(buf, 0);
            _audioSource.PlayOneShot(clip, MasterVolume);
            Destroy(clip, duration + 0.25f);
        }
#endif

        public void CopySpectrumBands(float[] target8)
        {
            if (target8 == null || target8.Length < 8) return;
            for (int i = 0; i < 8; i++)
            {
                target8[i] = Mathf.Lerp(target8[i], Mathf.Clamp01(_liveBands[i]), Time.deltaTime * 14f);
            }
        }

        public void PlayMoveSfx() => TriggerSfx(520f, 620f, 0.055f, 0.05f);
        public void PlayRotateSfx() => TriggerSfx(660f, 880f, 0.075f, 0.02f);
        public void PlayLockSfx() => TriggerSfx(180f, 95f, 0.11f, 0.12f);

        public void PlayClearSfx(int combo)
        {
            float baseFreq = 330f * Mathf.Pow(1.06f, Mathf.Clamp(combo, 0, 12));
            TriggerSfx(baseFreq, baseFreq * 1.5f, 0.28f, 0.05f);
        }

        public void PlaySpecialSfx(SpecialEventKind kind)
        {
            switch (kind)
            {
                case SpecialEventKind.Bomb:
                    TriggerSfx(140f, 38f, 0.45f, 0.65f);
                    break;
                case SpecialEventKind.Freeze:
                    TriggerSfx(1480f, 740f, 0.36f, 0.10f);
                    break;
                case SpecialEventKind.Overdrive:
                    TriggerSfx(320f, 1280f, 0.35f, 0.08f);
                    break;
                case SpecialEventKind.Reverse:
                    TriggerSfx(920f, 310f, 0.32f, 0.12f);
                    break;
                case SpecialEventKind.ColorDrain:
                    TriggerSfx(1100f, 180f, 0.48f, 0.25f);
                    break;
                case SpecialEventKind.Drill:
                    TriggerSfx(240f, 90f, 0.22f, 0.45f);
                    break;
                case SpecialEventKind.Paint:
                    TriggerSfx(420f, 780f, 0.18f, 0.15f);
                    break;
                case SpecialEventKind.Magnet:
                    TriggerSfx(260f, 520f, 0.24f, 0.05f);
                    break;
                case SpecialEventKind.IceCrack:
                    TriggerSfx(1650f, 980f, 0.16f, 0.35f);
                    break;
                case SpecialEventKind.LevelUp:
                case SpecialEventKind.AllClear:
                    TriggerSfx(440f, 1320f, 0.55f, 0.06f);
                    break;
                default:
                    TriggerSfx(520f, 840f, 0.22f, 0.08f);
                    break;
            }
        }

        private void TriggerSfx(float startFreq, float endFreq, float duration, float noiseMix)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            PlayWebGLOneShotSfx(startFreq, endFreq, duration, noiseMix);
#else
            _sfxReqFreq = startFreq;
            _sfxReqEndFreq = endFreq;
            _sfxReqDuration = duration;
            _sfxReqNoise = noiseMix;
            _sfxReqId++;
#endif
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        private void OnAudioFilterRead(float[] data, int channels)
        {
            if (!_isPlaying) return;

            double invSr = 1.0 / _sampleRate;
            float bpmEffective = _isOverdrive ? _bpm * 1.12f : _bpm;
            if (_isFrozen) bpmEffective *= 0.5f;
            double beatsPerSample = (bpmEffective / 60.0) * invSr;
            int[] scale = _scale;
            int scaleLen = scale.Length;

            // Consume pending SFX request
            if (_sfxReqId != _sfxConsumedId)
            {
                _sfxConsumedId = _sfxReqId;
                _sfxStartFreq = _sfxReqFreq;
                _sfxEndFreq = _sfxReqEndFreq;
                _sfxDuration = Math.Max(0.03f, _sfxReqDuration);
                _sfxNoiseMix = _sfxReqNoise;
                _sfxTime = 0f;
                _sfxEnv = 1f;
            }

            float vol = IsMuted ? 0f : MasterVolume;
            float dt = (float)invSr;

            for (int i = 0; i < data.Length; i += channels)
            {
                _phaseBeat += beatsPerSample;
                int step16 = (int)(_phaseBeat * 4.0);

                if (step16 != _lastStep16)
                {
                    _lastStep16 = step16;
                    int stepInBar = step16 & 15;

                    // Kick on every quarter note (0, 4, 8, 12)
                    if ((stepInBar & 3) == 0)
                    {
                        _kickEnv = 1f;
                        _kickPhase = 0.0;
                    }
                    // Snare on beats 2 and 4 (4, 12)
                    if (stepInBar == 4 || stepInBar == 12)
                    {
                        _snareEnv = 0.72f;
                    }
                    // Hi-hat on offbeats & 16th syncopation
                    if ((stepInBar & 1) == 1 || stepInBar == 2 || stepInBar == 10)
                    {
                        _hatEnv = (stepInBar & 3) == 2 ? 0.55f : 0.30f;
                    }
                    // Bassline on steps 0, 3, 6, 8, 11, 14
                    if (stepInBar == 0 || stepInBar == 3 || stepInBar == 6 || stepInBar == 8 || stepInBar == 11 || stepInBar == 14)
                    {
                        _bassEnv = _bassPunch;
                        int bassDeg = (stepInBar / 4) % Math.Min(4, scaleLen);
                        _bassFreq = MidiToFreq(_rootMidi - 12 + scale[bassDeg]);
                    }
                    // Arpeggio synth
                    int arpMod = Math.Max(1, 4 / _arpSubdivision);
                    if ((stepInBar % arpMod) == 0)
                    {
                        _arpEnv = 0.55f;
                        int arpIdx = (step16 / arpMod) % scaleLen;
                        int octShift = ((step16 / 16) % 2) * 12;
                        _arpFreq = MidiToFreq(_rootMidi + 12 + octShift + scale[arpIdx]);
                    }
                }

                // Synthesize Kick
                float kick = 0f;
                if (_kickEnv > 0.001f)
                {
                    float kFreq = 46f + 135f * _kickEnv * _kickEnv;
                    _kickPhase += kFreq * invSr * Math.PI * 2.0;
                    kick = (float)Math.Sin(_kickPhase) * _kickEnv * 0.75f;
                    _kickEnv *= 0.99945f;
                }

                // Synthesize Snare & Hi-hat (fast xorshift noise)
                float noise = NextNoise();
                float snare = noise * _snareEnv * 0.32f;
                _snareEnv *= 0.99915f;

                float hat = noise * _hatEnv * 0.14f;
                _hatEnv *= 0.9978f;

                // Synthesize Bass (sine + soft saw harmonic)
                float bass = 0f;
                if (_bassEnv > 0.001f)
                {
                    _bassPhase += _bassFreq * invSr;
                    if (_bassPhase >= 1.0) _bassPhase -= 1.0;
                    float sinB = (float)Math.Sin(_bassPhase * Math.PI * 2.0);
                    float sawB = (float)(2.0 * _bassPhase - 1.0);
                    bass = (sinB * 0.72f + sawB * 0.28f * _synthBrightness) * _bassEnv * 0.42f;
                    _bassEnv *= 0.99972f;
                }

                // Synthesize Arpeggio Lead
                float arp = 0f;
                if (_arpEnv > 0.001f)
                {
                    _arpPhase += _arpFreq * invSr;
                    if (_arpPhase >= 1.0) _arpPhase -= 1.0;
                    float sinA = (float)Math.Sin(_arpPhase * Math.PI * 2.0);
                    float triA = (float)(1.0 - 4.0 * Math.Abs(_arpPhase - 0.5));
                    float sqA = _arpPhase < 0.5 ? 0.65f : -0.65f;
                    arp = (sinA * (1f - _synthBrightness * 0.5f) + triA * 0.35f + sqA * _synthBrightness * 0.25f) * _arpEnv * 0.26f;
                    _arpEnv *= 0.99962f;
                }

                // Synthesize SFX
                float sfx = 0f;
                if (_sfxEnv > 0.001f)
                {
                    _sfxTime += dt;
                    float t = Math.Min(1f, _sfxTime / _sfxDuration);
                    _sfxEnv = (1f - t) * (1f - t);
                    float f = _sfxStartFreq + (_sfxEndFreq - _sfxStartFreq) * t;
                    _sfxPhase += f * invSr * Math.PI * 2.0;
                    float tone = (float)Math.Sin(_sfxPhase);
                    sfx = (tone * (1f - _sfxNoiseMix) + noise * _sfxNoiseMix) * _sfxEnv * 0.52f;
                }

                float mix = (kick + snare + hat + bass + arp + sfx) * vol;
                // Soft clip limiter
                mix = (float)Math.Tanh(mix);

                for (int c = 0; c < channels; c++)
                {
                    data[i + c] = mix;
                }
            }

            // Publish 8-band energy levels for the 3D background visualizer (works even when muted!)
            _liveBands[0] = Math.Min(1f, _kickEnv * 1.15f);
            _liveBands[1] = Math.Min(1f, _bassEnv * 1.25f);
            _liveBands[2] = Math.Min(1f, (_kickEnv * 0.45f + _bassEnv * 0.75f));
            _liveBands[3] = Math.Min(1f, _snareEnv * 1.25f + _sfxEnv * 0.5f);
            _liveBands[4] = Math.Min(1f, _arpEnv * 1.45f);
            _liveBands[5] = Math.Min(1f, _arpEnv * 1.15f + _snareEnv * 0.5f);
            _liveBands[6] = Math.Min(1f, _hatEnv * 1.65f + _sfxEnv * 0.6f);
            _liveBands[7] = Math.Min(1f, _hatEnv * 1.35f + _arpEnv * 0.6f);
        }

        private float NextNoise()
        {
            uint x = _noiseState;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _noiseState = x;
            return ((x & 0xFFFF) / 32768f) - 1f;
        }
#endif

        private static float MidiToFreq(int midi)
        {
            return 440f * Mathf.Pow(2f, (midi - 69) / 12f);
        }
    }
}
