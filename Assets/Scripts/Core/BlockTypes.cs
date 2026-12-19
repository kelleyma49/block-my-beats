using System;

namespace Lumines.Core
{
    /// <summary>
    /// Logical color identity of a block on the Lumines grid.
    /// Visual colors are defined per-level by the active BlockSkinSet.
    /// </summary>
    public enum BlockColor
    {
        ColorA = 0,
        ColorB = 1,
        Neutral = 2
    }

    /// <summary>
    /// Standard block plus classic Chain block and all 12 special Lumines block types.
    /// </summary>
    public enum SpecialBlockType
    {
        // Standard & Classic
        Normal = 0,
        Chain = 1,          // Classic gem: flood-fills orthogonally adjacent same-color blocks on clear

        // 1. Timeline-Reactive Pieces
        Freeze = 2,         // Pauses timeline for 2 beats when hit or cleared
        Overdrive = 3,      // Speeds up timeline for 2 sweeps + 2x score multiplier
        Reverse = 4,        // Bounces timeline backward when swept in a cleared square

        // 2. Destruction & Area-of-Effect Pieces
        Bomb = 5,           // Detonates a 3x3 blast regardless of color (destroys Heavy/Stone & Ice)
        ColorDrain = 6,     // EMP: vaporizes every block of its color across the entire board
        Drill = 7,          // Punches through up to 3 blocks below it upon landing

        // 3. Physics & Manipulation Pieces
        Chameleon = 8,      // Wildcard: cycles colors on the beat & matches BOTH colors in 2x2 squares
        Paint = 9,          // On settle, converts orthogonally adjacent blocks to its color
        Magnet = 10,        // On settle, pulls same-color blocks horizontally toward itself

        // 4. Risk / Obstacle Pieces
        HeavyStone = 11,    // Cannot form 2x2 squares; destroyed only adjacent to a clear, by Bomb, or by Drill
        LockedIce = 12,     // Takes 2 timeline sweeps: 1st sweep cracks the ice, 2nd sweep clears it
        Ghost = 13          // Fades into background on every odd beat, testing player memory
    }

    /// <summary>
    /// Semantic event types emitted to the 3D background visualizer and audio engine.
    /// </summary>
    public enum SpecialEventKind
    {
        None = 0,
        NormalClear = 1,
        Chain = 2,
        Freeze = 3,
        Overdrive = 4,
        Reverse = 5,
        Bomb = 6,
        ColorDrain = 7,
        Drill = 8,
        Chameleon = 9,
        Paint = 10,
        Magnet = 11,
        IceCrack = 12,
        StoneBreak = 13,
        AllClear = 14,
        SingleColorBonus = 15,
        LevelUp = 16
    }

    public readonly struct GridCoord : IEquatable<GridCoord>
    {
        public readonly int X;
        public readonly int Y;

        public GridCoord(int x, int y)
        {
            X = x;
            Y = y;
        }

        public bool Equals(GridCoord other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is GridCoord other && Equals(other);
        public override int GetHashCode() => (X * 397) ^ Y;
        public override string ToString() => $"({X},{Y})";
    }
}
