using NUnit.Framework;
using UnityEngine;
using Lumines.Core;
using Lumines.Skins;

namespace Lumines.Tests
{
    public class LuminesBoardTests
    {
        private LuminesBoard CreateEmptyBoard()
        {
            var board = new LuminesBoard(seed: 42);
            board.Reset(spawnInitialPieces: false);
            return board;
        }

        private void Place2x2(LuminesBoard board, int x, int y, BlockColor color,
            SpecialBlockType bl = SpecialBlockType.Normal,
            SpecialBlockType br = SpecialBlockType.Normal,
            SpecialBlockType tl = SpecialBlockType.Normal,
            SpecialBlockType tr = SpecialBlockType.Normal)
        {
            board.SetCellDirect(x, y, new BlockCell(color, bl));
            board.SetCellDirect(x + 1, y, new BlockCell(color, br));
            board.SetCellDirect(x, y + 1, new BlockCell(color, tl));
            board.SetCellDirect(x + 1, y + 1, new BlockCell(color, tr));
        }

        [Test]
        public void Standard2x2Square_MatchesAndClearsOnTimelineSweep()
        {
            var board = CreateEmptyBoard();
            Place2x2(board, 2, 0, BlockColor.ColorA);

            int matched = board.RecalculateMatches();
            Assert.AreEqual(1, matched);
            Assert.IsTrue(board.GetCell(2, 0).IsMatched);

            // Sweep timeline across the board
            board.AdvanceTimeline(8.1f);

            Assert.IsNull(board.GetCell(2, 0));
            Assert.IsNull(board.GetCell(3, 1));
            Assert.Greater(board.Score, 0);
            Assert.AreEqual(4, board.TotalBlocksCleared);
        }

        [Test]
        public void IndependentColumnGravity_SplitsFallingPieceOverLedge()
        {
            var board = CreateEmptyBoard();
            // Pillar in column 7 up to y=3; column 8 is empty
            for (int y = 0; y < 4; y++)
                board.SetCellDirect(7, y, new BlockCell(BlockColor.ColorB));

            // Spawn active piece and place at x=7, y=4
            board.Reset(spawnInitialPieces: false);
            for (int y = 0; y < 4; y++)
                board.SetCellDirect(7, y, new BlockCell(BlockColor.ColorB));

            board.SpawnNextPiece();
            board.HardDrop();

            // Column 7 should have height 6 (4 original + 2 from piece), Column 8 should have height 2 (dropped to bottom!)
            Assert.IsNotNull(board.GetCell(7, 5));
            Assert.IsNull(board.GetCell(7, 6));
            Assert.IsNotNull(board.GetCell(8, 0));
            Assert.IsNotNull(board.GetCell(8, 1));
            Assert.IsNull(board.GetCell(8, 2));
        }

        [Test]
        public void ChainBlock_FloodFillsOrthogonallyAdjacentSameColor()
        {
            var board = CreateEmptyBoard();
            Place2x2(board, 2, 0, BlockColor.ColorA, bl: SpecialBlockType.Chain);
            // Attach a tail of ColorA blocks extending right
            board.SetCellDirect(4, 0, new BlockCell(BlockColor.ColorA));
            board.SetCellDirect(5, 0, new BlockCell(BlockColor.ColorA));
            board.SetCellDirect(5, 1, new BlockCell(BlockColor.ColorA));
            // Neighbor of different color should survive
            board.SetCellDirect(6, 0, new BlockCell(BlockColor.ColorB));

            board.RecalculateMatches();
            board.AdvanceTimeline(8.1f);

            Assert.IsNull(board.GetCell(4, 0));
            Assert.IsNull(board.GetCell(5, 0));
            Assert.IsNull(board.GetCell(5, 1));
            Assert.IsNotNull(board.GetCell(6, 0));
            Assert.AreEqual(7, board.TotalBlocksCleared);
        }

        [Test]
        public void FreezeBlock_PausesTimelineForTwoBeats()
        {
            var board = CreateEmptyBoard();
            board.SetCellDirect(3, 0, new BlockCell(BlockColor.ColorA, SpecialBlockType.Freeze));

            // Advance timeline until it reaches column 3 (at 8 beats per 16 columns, col 3 is ~1.5 beats)
            board.AdvanceTimeline(2.0f);

            Assert.IsTrue(board.IsTimelineFrozen, "Timeline should freeze upon hitting Freeze block");
            float frozenX = board.TimelineX;

            // Advance 1.0 beat while frozen -> position must remain paused!
            board.AdvanceTimeline(1.0f);
            Assert.AreEqual(frozenX, board.TimelineX, 0.001f);

            // Advance past remaining freeze duration -> timeline resumes!
            board.AdvanceTimeline(1.5f);
            Assert.IsFalse(board.IsTimelineFrozen);
            board.AdvanceTimeline(0.5f);
            Assert.Greater(board.TimelineX, frozenX);
        }

        [Test]
        public void OverdriveBlock_SpeedsUpTimelineAndDoublesMultiplier()
        {
            var board = CreateEmptyBoard();
            Place2x2(board, 2, 0, BlockColor.ColorA, br: SpecialBlockType.Overdrive);
            board.RecalculateMatches();

            // Sweep past column 4 so square clears mid-sweep
            board.AdvanceTimeline(2.6f);

            Assert.IsTrue(board.IsOverdriveActive);
            Assert.AreEqual(LuminesBoard.OverdriveSweepsGrant, board.OverdriveSweepsRemaining);
            Assert.AreEqual(LuminesBoard.OverdriveSpeedMultiplier, board.EffectiveTimelineSpeedMultiplier, 0.001f);
            Assert.GreaterOrEqual(board.CurrentMultiplier, 2);
        }

        [Test]
        public void ReverseBlock_BouncesTimelineBackward()
        {
            var board = CreateEmptyBoard();
            Place2x2(board, 6, 0, BlockColor.ColorB, bl: SpecialBlockType.Reverse);
            board.RecalculateMatches();

            Assert.AreEqual(1, board.TimelineDirection);
            // Sweep up to column 6
            board.AdvanceTimeline(3.5f);

            Assert.AreEqual(-1, board.TimelineDirection, "Timeline must flip to right-to-left on Reverse block");
            float xAfterBounce = board.TimelineX;
            board.AdvanceTimeline(0.5f);
            Assert.Less(board.TimelineX, xAfterBounce, "Timeline should move leftward after bouncing");
        }

        [Test]
        public void BombBlock_Destroys3x3AreaRegardlessOfColorIncludingStoneAndIce()
        {
            var board = CreateEmptyBoard();
            Place2x2(board, 4, 1, BlockColor.ColorA, bl: SpecialBlockType.Bomb);
            // Surround Bomb at (4,1) with opposite color, HeavyStone, and LockedIce
            board.SetCellDirect(3, 0, new BlockCell(BlockColor.ColorB));
            board.SetCellDirect(4, 0, new BlockCell(BlockColor.Neutral, SpecialBlockType.HeavyStone));
            board.SetCellDirect(3, 1, new BlockCell(BlockColor.ColorB, SpecialBlockType.LockedIce));
            board.SetCellDirect(3, 2, new BlockCell(BlockColor.ColorB));
            // Outside 3x3 should survive
            board.SetCellDirect(1, 0, new BlockCell(BlockColor.ColorB));

            board.RecalculateMatches();
            board.AdvanceTimeline(8.1f);

            Assert.IsNull(board.GetCell(3, 0));
            Assert.IsNull(board.GetCell(4, 0));
            Assert.IsNull(board.GetCell(3, 1));
            Assert.IsNull(board.GetCell(3, 2));
            Assert.IsNotNull(board.GetCell(1, 0));
        }

        [Test]
        public void ColorDrainEmpBlock_VaporizesAllBlocksOfThatColorAcrossBoard()
        {
            var board = CreateEmptyBoard();
            Place2x2(board, 2, 0, BlockColor.ColorA, bl: SpecialBlockType.ColorDrain);
            // Scattered ColorA across the far side of the board
            board.SetCellDirect(12, 0, new BlockCell(BlockColor.ColorA));
            board.SetCellDirect(15, 0, new BlockCell(BlockColor.ColorA));
            // ColorB should remain intact
            board.SetCellDirect(10, 0, new BlockCell(BlockColor.ColorB));

            board.RecalculateMatches();
            board.AdvanceTimeline(8.1f);

            Assert.IsNull(board.GetCell(12, 0));
            Assert.IsNull(board.GetCell(15, 0));
            Assert.IsNotNull(board.GetCell(10, 0));
        }

        [Test]
        public void DrillBlock_PunchesThroughThreeBlocksBeneathIt()
        {
            var board = CreateEmptyBoard();
            // Build a 4-high stack in column 7 (rows 0, 1, 2, 3)
            for (int y = 0; y < 4; y++)
                board.SetCellDirect(7, y, new BlockCell(BlockColor.ColorB, y == 2 ? SpecialBlockType.HeavyStone : SpecialBlockType.Normal));

            board.SpawnNextPiece();
            board.InjectSpecialIntoActivePiece(SpecialBlockType.Drill, BlockColor.ColorA);
            board.HardDrop();

            // Drill was bottom-left (col 7). It punches through rows 3, 2, 1 (3 blocks!) and lands at y=1!
            // Row 0 survives, Drill lands at y=1, and top-left of piece lands at y=2!
            Assert.IsNotNull(board.GetCell(7, 0));
            Assert.AreEqual(BlockColor.ColorB, board.GetCell(7, 0).Color);
            Assert.AreEqual(SpecialBlockType.Drill, board.GetCell(7, 1).Special);
            Assert.IsNotNull(board.GetCell(7, 2));
            Assert.IsNull(board.GetCell(7, 3));
        }

        [Test]
        public void ChameleonBlock_ActsAsWildcardForBothColorsSimultaneously()
        {
            var board = CreateEmptyBoard();
            // Place a Chameleon at (5,0) shared between a ColorA square on left (4..5, 0..1) and ColorB square on right (5..6, 0..1)
            board.SetCellDirect(4, 0, new BlockCell(BlockColor.ColorA));
            board.SetCellDirect(4, 1, new BlockCell(BlockColor.ColorA));
            board.SetCellDirect(5, 1, new BlockCell(BlockColor.ColorA));
            board.SetCellDirect(5, 0, new BlockCell(BlockColor.ColorA, SpecialBlockType.Chameleon));

            // Also test matching 3 ColorB + 1 Chameleon
            board.SetCellDirect(9, 0, new BlockCell(BlockColor.ColorB));
            board.SetCellDirect(9, 1, new BlockCell(BlockColor.ColorB));
            board.SetCellDirect(10, 1, new BlockCell(BlockColor.ColorB));
            board.SetCellDirect(10, 0, new BlockCell(BlockColor.ColorA, SpecialBlockType.Chameleon));

            int squares = board.RecalculateMatches();
            Assert.AreEqual(2, squares, "Chameleon must match both ColorA and ColorB squares!");
        }

        [Test]
        public void PaintBlock_ConvertsAdjacentBlocksToItsOwnColorOnSettle()
        {
            var board = CreateEmptyBoard();
            board.SetCellDirect(6, 1, new BlockCell(BlockColor.ColorB));
            board.SetCellDirect(6, 0, new BlockCell(BlockColor.ColorB));
            board.SetCellDirect(7, 0, new BlockCell(BlockColor.ColorB)); // below col 7 landing at y=1

            board.SpawnNextPiece();
            board.InjectSpecialIntoActivePiece(SpecialBlockType.Paint, BlockColor.ColorA);
            board.HardDrop();

            // Paint landed at (7, 1); left (6, 1) and below (7, 0) should now be ColorA!
            Assert.AreEqual(BlockColor.ColorA, board.GetCell(6, 1).Color);
            Assert.AreEqual(BlockColor.ColorA, board.GetCell(7, 0).Color);
        }

        [Test]
        public void MagnetBlock_PullsSameColorBlocksHorizontallyTowardItself()
        {
            var board = CreateEmptyBoard();
            // Place Magnet at (7, 0) and a ColorA block separated by a 2-cell gap at (4, 0) and (10, 0)
            board.SetCellDirect(7, 0, new BlockCell(BlockColor.ColorA, SpecialBlockType.Magnet));
            board.SetCellDirect(4, 0, new BlockCell(BlockColor.ColorA));
            board.SetCellDirect(10, 0, new BlockCell(BlockColor.ColorA));

            int pulled = board.TriggerMagnetPull(7, 0, BlockColor.ColorA);

            Assert.AreEqual(2, pulled);
            Assert.IsNotNull(board.GetCell(6, 0));
            Assert.IsNotNull(board.GetCell(8, 0));
            Assert.IsNull(board.GetCell(4, 0));
            Assert.IsNull(board.GetCell(10, 0));
        }

        [Test]
        public void HeavyStone_CannotMatchIn2x2_ButShattersAdjacentToClearingSquare()
        {
            var board = CreateEmptyBoard();
            // 4 HeavyStone in a 2x2 must NOT match
            Place2x2(board, 10, 0, BlockColor.Neutral,
                SpecialBlockType.HeavyStone, SpecialBlockType.HeavyStone,
                SpecialBlockType.HeavyStone, SpecialBlockType.HeavyStone);
            Assert.AreEqual(0, board.RecalculateMatches());

            // Place a valid ColorA 2x2 at (2..3, 0..1) and HeavyStone adjacent at (4, 0)
            Place2x2(board, 2, 0, BlockColor.ColorA);
            board.SetCellDirect(4, 0, new BlockCell(BlockColor.Neutral, SpecialBlockType.HeavyStone));

            Assert.AreEqual(1, board.RecalculateMatches());
            board.AdvanceTimeline(8.1f);

            Assert.IsNull(board.GetCell(4, 0), "HeavyStone adjacent to clearing square should shatter");
            Assert.IsNotNull(board.GetCell(10, 0), "Distant HeavyStone should remain intact");
        }

        [Test]
        public void LockedIce_CracksOnFirstSweepAndClearsOnSecondSweep()
        {
            var board = CreateEmptyBoard();
            Place2x2(board, 2, 0, BlockColor.ColorA, bl: SpecialBlockType.LockedIce);

            Assert.AreEqual(1, board.RecalculateMatches());

            // First sweep: normal 3 blocks clear, LockedIce survives with IceCracked = true!
            board.AdvanceTimeline(8.1f);
            var iceCell = board.GetCell(2, 0);
            Assert.IsNotNull(iceCell, "LockedIce must survive its first timeline sweep");
            Assert.AreEqual(SpecialBlockType.LockedIce, iceCell.Special);
            Assert.IsTrue(iceCell.IceCracked, "LockedIce must be cracked after 1st sweep");

            // Rebuild a 2x2 around the cracked LockedIce and sweep a second time
            board.SetCellDirect(3, 0, new BlockCell(BlockColor.ColorA));
            board.SetCellDirect(2, 1, new BlockCell(BlockColor.ColorA));
            board.SetCellDirect(3, 1, new BlockCell(BlockColor.ColorA));
            Assert.AreEqual(1, board.RecalculateMatches());

            board.AdvanceTimeline(8.1f);
            Assert.IsNull(board.GetCell(2, 0), "Cracked LockedIce must clear on the second sweep");
        }

        [Test]
        public void GhostBlock_MatchesLogicallyWhileBeatClockAlternatesOddEvenBeats()
        {
            var board = CreateEmptyBoard();
            var clock = new BeatClock();
            clock.Reset(120f); // 2 beats per second

            Assert.IsFalse(clock.IsOddBeat);
            clock.Advance(0.55f); // Beat 1 (odd -> Ghost vanishes visually)
            Assert.IsTrue(clock.IsOddBeat);
            clock.Advance(0.50f); // Beat 2 (even -> Ghost visible)
            Assert.IsFalse(clock.IsOddBeat);

            // Ghost block still holds its real color for 2x2 matching
            Place2x2(board, 2, 0, BlockColor.ColorB, tr: SpecialBlockType.Ghost);
            Assert.AreEqual(1, board.RecalculateMatches());
        }

        [Test]
        public void BlockSkinSet_ReplacesPrefabsPerLevelAndHonorsSpecialOverrides()
        {
            var skinL1 = ScriptableObject.CreateInstance<BlockSkinSet>();
            var skinL2 = ScriptableObject.CreateInstance<BlockSkinSet>();

            var prefabL1A = new GameObject("L1_ColorA");
            var prefabL2A = new GameObject("L2_ColorA");
            var prefabL2Bomb = new GameObject("L2_CustomBomb");

            try
            {
                skinL1.ColorABlockPrefab = prefabL1A;
                skinL2.ColorABlockPrefab = prefabL2A;
                skinL2.SpecialPrefabOverrides = new[]
                {
                    new SpecialBlockPrefabEntry
                    {
                        SpecialType = SpecialBlockType.Bomb,
                        MatchAnyColor = true,
                        Prefab = prefabL2Bomb
                    }
                };

                Assert.AreSame(prefabL1A, skinL1.ResolvePrefab(BlockColor.ColorA, SpecialBlockType.Normal));
                Assert.AreSame(prefabL2A, skinL2.ResolvePrefab(BlockColor.ColorA, SpecialBlockType.Normal));
                Assert.AreSame(prefabL2Bomb, skinL2.ResolvePrefab(BlockColor.ColorA, SpecialBlockType.Bomb));
            }
            finally
            {
                Object.DestroyImmediate(prefabL1A);
                Object.DestroyImmediate(prefabL2A);
                Object.DestroyImmediate(prefabL2Bomb);
                Object.DestroyImmediate(skinL1);
                Object.DestroyImmediate(skinL2);
            }
        }
    }
}
