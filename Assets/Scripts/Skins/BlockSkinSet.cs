using System;
using UnityEngine;
using Lumines.Core;
using Lumines.Visualizer;

namespace Lumines.Skins
{
    /// <summary>
    /// Allows a level to bind a completely custom Unity Prefab to any specific SpecialBlockType
    /// (optionally scoped to a specific BlockColor, or matching both colors when MatchAnyColor is true).
    /// </summary>
    [Serializable]
    public struct SpecialBlockPrefabEntry
    {
        public SpecialBlockType SpecialType;
        public bool MatchAnyColor;
        public BlockColor ColorFilter;
        public GameObject Prefab;
    }

    /// <summary>
    /// Replaceable per-level block skin asset!
    /// Swap this ScriptableObject on any LevelThemeConfig (or swap any Prefab slot inside it)
    /// to completely change the 3D models, materials, emblems, and palette of blocks for that level.
    /// </summary>
    [CreateAssetMenu(fileName = "BlockSkinSet", menuName = "Lumines/Block Skin Set")]
    public class BlockSkinSet : ScriptableObject
    {
        [Header("Identity")]
        public string SkinName = "Neon Pulse";
        public ProceduralMeshBuilder.BlockShapeStyle FallbackShapeStyle = ProceduralMeshBuilder.BlockShapeStyle.BeveledCube;

        [Header("Replaceable Base Block Prefabs (Per Level)")]
        [Tooltip("Prefab used for standard Color A blocks on this level. Replace in Inspector with any custom prefab!")]
        public GameObject ColorABlockPrefab;

        [Tooltip("Prefab used for standard Color B blocks on this level. Replace in Inspector with any custom prefab!")]
        public GameObject ColorBBlockPrefab;

        [Tooltip("Prefab used for Heavy / Stone obstacle blocks on this level.")]
        public GameObject HeavyStonePrefab;

        [Header("Optional Per-Special-Type Prefab Overrides")]
        [Tooltip("Assign custom prefabs for any special block type (Chain, Freeze, Bomb, Drill, etc.) for this level.")]
        public SpecialBlockPrefabEntry[] SpecialPrefabOverrides = Array.Empty<SpecialBlockPrefabEntry>();

        [Header("Level Palette & Materials")]
        public Color ColorA = new Color(0.08f, 0.88f, 1.00f, 1f);
        public Color ColorB = new Color(1.00f, 0.22f, 0.62f, 1f);
        public Color HeavyStoneColor = new Color(0.32f, 0.35f, 0.42f, 1f);
        public Color MatchedHighlightColor = new Color(1.00f, 0.96f, 0.72f, 1f);
        public Color TimelineBarColor = new Color(0.25f, 1.00f, 0.85f, 1f);
        public Color BoardFrameColor = new Color(0.12f, 0.16f, 0.26f, 0.85f);

        [Range(0f, 1f)] public float Metallic = 0.30f;
        [Range(0f, 1f)] public float Smoothness = 0.82f;
        [Range(0f, 3f)] public float BaseEmissionIntensity = 0.55f;
        [Range(0f, 5f)] public float MatchedEmissionIntensity = 1.95f;

        /// <summary>
        /// Resolves the best replaceable prefab for the given block color and special type.
        /// Priority:
        /// 1) Exact (SpecialType + Color) override in SpecialPrefabOverrides
        /// 2) Wildcard (SpecialType + MatchAnyColor) override in SpecialPrefabOverrides
        /// 3) HeavyStonePrefab for HeavyStone
        /// 4) ColorABlockPrefab / ColorBBlockPrefab
        /// </summary>
        public GameObject ResolvePrefab(BlockColor color, SpecialBlockType special)
        {
            if (SpecialPrefabOverrides != null)
            {
                GameObject wildcardMatch = null;
                for (int i = 0; i < SpecialPrefabOverrides.Length; i++)
                {
                    var entry = SpecialPrefabOverrides[i];
                    if (entry.Prefab == null || entry.SpecialType != special) continue;
                    if (!entry.MatchAnyColor && entry.ColorFilter == color)
                        return entry.Prefab;
                    if (entry.MatchAnyColor && wildcardMatch == null)
                        wildcardMatch = entry.Prefab;
                }
                if (wildcardMatch != null) return wildcardMatch;
            }

            if (special == SpecialBlockType.HeavyStone && HeavyStonePrefab != null)
                return HeavyStonePrefab;

            if (color == BlockColor.ColorB && ColorBBlockPrefab != null)
                return ColorBBlockPrefab;

            if (ColorABlockPrefab != null)
                return ColorABlockPrefab;

            return ColorBBlockPrefab;
        }

        public Color ResolveBaseColor(BlockColor color)
        {
            return color switch
            {
                BlockColor.ColorA => ColorA,
                BlockColor.ColorB => ColorB,
                _ => HeavyStoneColor
            };
        }
    }
}
