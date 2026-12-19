using System;

namespace Lumines.Core
{
    /// <summary>
    /// Data state for a single block cell on the grid or inside a 2x2 falling piece.
    /// </summary>
    [Serializable]
    public class BlockCell
    {
        private static int _nextId = 1;

        public int Id { get; }
        public BlockColor Color;
        public SpecialBlockType Special;

        // Dynamic gameplay flags
        public bool IsMatched;
        public BlockColor MatchedAsColor;
        public bool IsPendingClear;

        // Special-piece state flags
        public bool IceCracked;       // For LockedIce: true after surviving 1st sweep
        public bool FreezeConsumed;   // Prevents a single Freeze block from re-triggering infinitely
        public bool ReverseConsumed;  // Prevents a single Reverse block from double-bouncing

        // Visual tracking (for smooth drop animations)
        public float VisualYOffset;

        public BlockCell(BlockColor color, SpecialBlockType special = SpecialBlockType.Normal)
        {
            Id = _nextId++;
            Color = special == SpecialBlockType.HeavyStone ? BlockColor.Neutral : color;
            Special = special;
        }

        public BlockCell Clone()
        {
            return new BlockCell(Color, Special)
            {
                IsMatched = IsMatched,
                MatchedAsColor = MatchedAsColor,
                IsPendingClear = IsPendingClear,
                IceCracked = IceCracked,
                FreezeConsumed = FreezeConsumed,
                ReverseConsumed = ReverseConsumed,
                VisualYOffset = VisualYOffset
            };
        }

        /// <summary>
        /// Returns true if this block can participate in a 2x2 square of targetColor.
        /// Chameleon acts as a wildcard for both ColorA and ColorB.
        /// HeavyStone can never be matched in a 2x2 square.
        /// </summary>
        public bool MatchesColor(BlockColor targetColor)
        {
            if (targetColor == BlockColor.Neutral) return false;
            if (Special == SpecialBlockType.HeavyStone || Color == BlockColor.Neutral) return false;
            if (Special == SpecialBlockType.Chameleon) return true;
            return Color == targetColor;
        }
    }
}
