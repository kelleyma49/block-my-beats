using System;
using UnityEngine;
using Lumines.Core;

namespace Lumines.Skins
{
    public enum VisualizerPresetType
    {
        HarmonicSphere = 0,       // Beat-expanding geodesic sphere + orbital rings + 8-band 3D halo
        SynthwaveTerrain = 1,     // Undulating 3D grid valley + beat sun + horizon equalizer monoliths
        CrystalVortex = 2,        // Rotating 3D crystal prism tunnel + dual reactive cores
        NebulaConstellation = 3,  // Orbiting 3D starfield + pulsing energy orb + aurora ribbons
        Shadertoy = 4             // Reusable Shadertoy GLSL->URP canvas (includes Day 584 / sfSyWD)
    }

    [Serializable]
    public struct SynthMusicProfile
    {
        [Tooltip("MIDI root note (e.g., 45 = A2, 48 = C3, 41 = F2, 50 = D3)")]
        public int RootMidiNote;
        [Tooltip("Scale intervals in semitones from root")]
        public int[] ScaleSemitones;
        [Tooltip("Lead synth brightness / waveform blend (0 = sine/warm, 1 = bright saw/square)")]
        [Range(0f, 1f)] public float SynthBrightness;
        [Tooltip("Bassline drive")]
        [Range(0f, 1f)] public float BassPunch;
        [Tooltip("Arpeggio density (steps per beat: 1, 2, or 4)")]
        public int ArpSubdivision;

        public static SynthMusicProfile NeonMinor() => new SynthMusicProfile
        {
            RootMidiNote = 45, // A2
            ScaleSemitones = new[] { 0, 3, 5, 7, 10, 12, 15, 17 },
            SynthBrightness = 0.55f,
            BassPunch = 0.80f,
            ArpSubdivision = 2
        };

        public static SynthMusicProfile CrystalLydian() => new SynthMusicProfile
        {
            RootMidiNote = 48, // C3
            ScaleSemitones = new[] { 0, 2, 4, 6, 7, 9, 11, 12 },
            SynthBrightness = 0.35f,
            BassPunch = 0.65f,
            ArpSubdivision = 4
        };

        public static SynthMusicProfile CyberPhrygian() => new SynthMusicProfile
        {
            RootMidiNote = 40, // E2
            ScaleSemitones = new[] { 0, 1, 3, 5, 7, 8, 10, 12 },
            SynthBrightness = 0.85f,
            BassPunch = 0.95f,
            ArpSubdivision = 4
        };

        public static SynthMusicProfile SolarisDorian() => new SynthMusicProfile
        {
            RootMidiNote = 50, // D3
            ScaleSemitones = new[] { 0, 2, 3, 5, 7, 9, 10, 12 },
            SynthBrightness = 0.68f,
            BassPunch = 0.78f,
            ArpSubdivision = 2
        };
    }

    /// <summary>
    /// Complete level theme definition: replaceable BlockSkinSet, tempo/BPM,
    /// special block spawn profile, procedural synth music profile, and 3D background visualizer preset.
    /// </summary>
    [CreateAssetMenu(fileName = "LevelTheme", menuName = "Lumines/Level Theme Config")]
    public class LevelThemeConfig : ScriptableObject
    {
        [Header("Level Identity & Progression")]
        public string LevelName = "Neon Pulse";
        public string Subtitle = "Synesthesia Awakening";
        public int SquaresToAdvance = 12;

        [Header("Rhythm & Timeline")]
        [Range(75f, 180f)] public float Bpm = 118f;
        [Range(4f, 16f)] public float BeatsPerSweep = 8f;
        [Range(0.25f, 2.0f)] public float GravityDropInterval = 0.85f;

        [Header("Replaceable Per-Level Block Skins")]
        public BlockSkinSet BlockSkins;

        [Header("Special Block Spawn Weights")]
        public SpecialSpawnProfile SpecialSpawns = SpecialSpawnProfile.DefaultBalanced();

        [Header("3D Background Canvas Visualizer")]
        public VisualizerPresetType VisualizerPreset = VisualizerPresetType.HarmonicSphere;
        public Color VisualizerPrimaryColor = new Color(0.10f, 0.75f, 1.00f, 1f);
        public Color VisualizerSecondaryColor = new Color(0.95f, 0.18f, 0.65f, 1f);
        public Color VisualizerAccentColor = new Color(0.50f, 1.00f, 0.82f, 1f);
        public Color SkyBackgroundColor = new Color(0.03f, 0.04f, 0.09f, 1f);

        [Header("Procedural Audio")]
        public SynthMusicProfile MusicProfile = SynthMusicProfile.NeonMinor();
    }
}
