using System;
using UnityEngine;

namespace Lumines.Core
{
    /// <summary>
    /// Precision musical beat clock that synchronizes gameplay timeline,
    /// special block animations (Chameleon, Ghost, Bomb), audio, and 3D visuals.
    /// </summary>
    public class BeatClock
    {
        public float Bpm { get; private set; } = 120f;
        public int BeatsPerBar { get; set; } = 4;

        public double TotalBeats { get; private set; }
        public int CurrentBeatIndex { get; private set; }
        public int CurrentBarIndex => CurrentBeatIndex / Math.Max(1, BeatsPerBar);
        public float BeatPhase => (float)(TotalBeats - Math.Floor(TotalBeats));
        public bool IsOddBeat => (CurrentBeatIndex & 1) == 1;

        /// <summary>Sharp impulse (1 -> 0) fired on every beat, ideal for driving 3D beat visuals.</summary>
        public float BeatPulse { get; private set; }

        /// <summary>Sharp impulse (1 -> 0) fired on every bar downbeat.</summary>
        public float BarPulse { get; private set; }

        public event Action<int, bool> OnBeat;

        public void Reset(float bpm = 120f)
        {
            Bpm = Mathf.Clamp(bpm, 40f, 240f);
            TotalBeats = 0.0;
            CurrentBeatIndex = 0;
            BeatPulse = 1f;
            BarPulse = 1f;
        }

        public void SetBpm(float bpm)
        {
            Bpm = Mathf.Clamp(bpm, 40f, 240f);
        }

        /// <summary>
        /// Advances the beat clock by deltaTime seconds and returns the number of beats elapsed this frame.
        /// </summary>
        public double Advance(float deltaTime)
        {
            if (deltaTime <= 0f) return 0.0;

            double beatsDelta = deltaTime * (Bpm / 60.0);
            TotalBeats += beatsDelta;

            // Smooth exponential decay on impulses
            BeatPulse = Mathf.MoveTowards(BeatPulse, 0f, deltaTime * 3.8f);
            BarPulse = Mathf.MoveTowards(BarPulse, 0f, deltaTime * 2.2f);

            int newBeatIndex = (int)Math.Floor(TotalBeats);
            if (newBeatIndex > CurrentBeatIndex)
            {
                for (int b = CurrentBeatIndex + 1; b <= newBeatIndex; b++)
                {
                    CurrentBeatIndex = b;
                    bool isBar = (b % Math.Max(1, BeatsPerBar)) == 0;
                    BeatPulse = 1f;
                    if (isBar) BarPulse = 1f;
                    OnBeat?.Invoke(b, isBar);
                }
            }

            return beatsDelta;
        }
    }
}
