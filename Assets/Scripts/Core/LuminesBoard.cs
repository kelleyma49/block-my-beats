using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lumines.Core
{
    public struct ClearReport
    {
        public int CellsCleared;
        public int SquaresCleared;
        public int PointsEarned;
        public int ComboCount;
        public bool OverdriveBonus;
        public bool SingleColorBonus;
        public bool AllClearBonus;
        public List<ClearedCellInfo> ClearedCells;
    }

    public struct ClearedCellInfo
    {
        public int X;
        public int Y;
        public BlockColor Color;
        public SpecialBlockType Special;
        public SpecialEventKind Cause;
    }

    public struct SpecialTriggerInfo
    {
        public SpecialEventKind Kind;
        public int X;
        public int Y;
        public BlockColor Color;
        public string Label;
    }

    /// <summary>
    /// Spawn weights controlling how often special blocks appear on a given level.
    /// </summary>
    [Serializable]
    public struct SpecialSpawnProfile
    {
        [Range(0f, 0.5f)] public float SpecialChancePerCell;
        public float ChainWeight;
        public float FreezeWeight;
        public float OverdriveWeight;
        public float ReverseWeight;
        public float BombWeight;
        public float ColorDrainWeight;
        public float DrillWeight;
        public float ChameleonWeight;
        public float PaintWeight;
        public float MagnetWeight;
        public float HeavyStoneWeight;
        public float LockedIceWeight;
        public float GhostWeight;

        public static SpecialSpawnProfile DefaultBalanced() => new SpecialSpawnProfile
        {
            SpecialChancePerCell = 0.16f,
            ChainWeight = 1.6f,
            FreezeWeight = 1.0f,
            OverdriveWeight = 1.0f,
            ReverseWeight = 1.0f,
            BombWeight = 1.1f,
            ColorDrainWeight = 0.7f,
            DrillWeight = 1.0f,
            ChameleonWeight = 1.2f,
            PaintWeight = 1.0f,
            MagnetWeight = 1.0f,
            HeavyStoneWeight = 0.8f,
            LockedIceWeight = 1.0f,
            GhostWeight = 0.9f
        };
    }

    /// <summary>
    /// Pure C# Lumines gameplay rules engine.
    /// Implements 16x10 board, independent column gravity, 2x2 square matching,
    /// sweeping timeline, Chain flood-fill, and all 12 special block mechanics.
    /// </summary>
    public class LuminesBoard
    {
        public const int Width = 16;
        public const int Height = 10;
        public const int TotalHeight = 12; // 10 visible + 2 spawn buffer rows
        public const int DrillMaxDepth = 3;
        public const float FreezeDurationBeats = 2.0f;
        public const int OverdriveSweepsGrant = 2;
        public const float OverdriveSpeedMultiplier = 1.75f;
        public const int MagnetPullRange = 4;

        private readonly BlockCell[,] _grid = new BlockCell[Width, TotalHeight];
        private readonly List<GridCoord> _matchedSquareOrigins = new List<GridCoord>();
        private readonly Queue<ActivePiece> _nextQueue = new Queue<ActivePiece>();
        private readonly System.Random _rng;

        public ActivePiece ActivePiece { get; private set; }
        public IReadOnlyCollection<ActivePiece> NextQueue => _nextQueue;
        public IReadOnlyList<GridCoord> MatchedSquareOrigins => _matchedSquareOrigins;

        // Timeline state
        public float TimelineX { get; private set; }
        public int TimelineDirection { get; private set; } = 1; // +1 = L->R, -1 = R->L
        public float BeatsPerSweep { get; set; } = 8f;
        public float FreezeBeatsRemaining { get; private set; }
        public int OverdriveSweepsRemaining { get; private set; }
        public bool IsTimelineFrozen => FreezeBeatsRemaining > 0f;
        public bool IsOverdriveActive => OverdriveSweepsRemaining > 0;
        public float EffectiveTimelineSpeedMultiplier => IsOverdriveActive ? OverdriveSpeedMultiplier : 1f;

        // Score & Progression state
        public int Score { get; private set; }
        public int TotalSquaresCleared { get; private set; }
        public int TotalBlocksCleared { get; private set; }
        public int SweepCombo { get; private set; }
        public int CurrentMultiplier => (Mathf.Max(1, SweepCombo)) * (IsOverdriveActive ? 2 : 1);
        public bool IsGameOver { get; private set; }

        public SpecialSpawnProfile SpawnProfile { get; set; } = SpecialSpawnProfile.DefaultBalanced();

        private int _lastTimelineColumn = -1;
        private bool _clearedAnyInCurrentSweep;

        // Events for View, Audio, and 3D Visualizer
        public event Action<ClearReport> OnBlocksCleared;
        public event Action<SpecialTriggerInfo> OnSpecialTriggered;
        public event Action OnPieceLocked;
        public event Action OnPieceMoved;
        public event Action OnPieceRotated;
        public event Action OnGameOver;
        public event Action OnBoardChanged;

        public LuminesBoard(int? seed = null)
        {
            _rng = seed.HasValue ? new System.Random(seed.Value) : new System.Random();
        }

        public BlockCell GetCell(int x, int y)
        {
            if (x < 0 || x >= Width || y < 0 || y >= TotalHeight) return null;
            return _grid[x, y];
        }

        public void SetCellDirect(int x, int y, BlockCell cell)
        {
            if (x < 0 || x >= Width || y < 0 || y >= TotalHeight) return;
            _grid[x, y] = cell;
        }

        public void Reset(bool spawnInitialPieces = true)
        {
            Array.Clear(_grid, 0, _grid.Length);
            _matchedSquareOrigins.Clear();
            _nextQueue.Clear();
            ActivePiece = null;

            TimelineX = 0f;
            TimelineDirection = 1;
            FreezeBeatsRemaining = 0f;
            OverdriveSweepsRemaining = 0;
            _lastTimelineColumn = -1;
            _clearedAnyInCurrentSweep = false;

            Score = 0;
            TotalSquaresCleared = 0;
            TotalBlocksCleared = 0;
            SweepCombo = 0;
            IsGameOver = false;

            if (spawnInitialPieces)
            {
                for (int i = 0; i < 3; i++)
                    _nextQueue.Enqueue(GenerateRandomPiece());
                SpawnNextPiece();
            }

            OnBoardChanged?.Invoke();
        }

        /// <summary>
        /// Fraction of visible cells currently occupied (0..1), fed into 3D visualizer BoardDensity.
        /// </summary>
        public float CalculateBoardDensity()
        {
            int count = 0;
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                    if (_grid[x, y] != null) count++;
            return count / (float)(Width * Height);
        }

        // ==================== PIECE GENERATION & MOVEMENT ====================

        public ActivePiece GenerateRandomPiece()
        {
            return new ActivePiece(
                GenerateRandomCell(),
                GenerateRandomCell(),
                GenerateRandomCell(),
                GenerateRandomCell(),
                startX: Width / 2 - 1,
                startY: Height
            );
        }

        private BlockCell GenerateRandomCell()
        {
            BlockColor color = _rng.Next(2) == 0 ? BlockColor.ColorA : BlockColor.ColorB;
            SpecialBlockType special = RollSpecialType();
            return new BlockCell(color, special);
        }

        private SpecialBlockType RollSpecialType()
        {
            if (_rng.NextDouble() >= SpawnProfile.SpecialChancePerCell)
                return SpecialBlockType.Normal;

            float total =
                SpawnProfile.ChainWeight +
                SpawnProfile.FreezeWeight +
                SpawnProfile.OverdriveWeight +
                SpawnProfile.ReverseWeight +
                SpawnProfile.BombWeight +
                SpawnProfile.ColorDrainWeight +
                SpawnProfile.DrillWeight +
                SpawnProfile.ChameleonWeight +
                SpawnProfile.PaintWeight +
                SpawnProfile.MagnetWeight +
                SpawnProfile.HeavyStoneWeight +
                SpawnProfile.LockedIceWeight +
                SpawnProfile.GhostWeight;

            if (total <= 0.0001f) return SpecialBlockType.Normal;

            double r = _rng.NextDouble() * total;
            if ((r -= SpawnProfile.ChainWeight) < 0) return SpecialBlockType.Chain;
            if ((r -= SpawnProfile.FreezeWeight) < 0) return SpecialBlockType.Freeze;
            if ((r -= SpawnProfile.OverdriveWeight) < 0) return SpecialBlockType.Overdrive;
            if ((r -= SpawnProfile.ReverseWeight) < 0) return SpecialBlockType.Reverse;
            if ((r -= SpawnProfile.BombWeight) < 0) return SpecialBlockType.Bomb;
            if ((r -= SpawnProfile.ColorDrainWeight) < 0) return SpecialBlockType.ColorDrain;
            if ((r -= SpawnProfile.DrillWeight) < 0) return SpecialBlockType.Drill;
            if ((r -= SpawnProfile.ChameleonWeight) < 0) return SpecialBlockType.Chameleon;
            if ((r -= SpawnProfile.PaintWeight) < 0) return SpecialBlockType.Paint;
            if ((r -= SpawnProfile.MagnetWeight) < 0) return SpecialBlockType.Magnet;
            if ((r -= SpawnProfile.HeavyStoneWeight) < 0) return SpecialBlockType.HeavyStone;
            if ((r -= SpawnProfile.LockedIceWeight) < 0) return SpecialBlockType.LockedIce;
            return SpecialBlockType.Ghost;
        }

        /// <summary>
        /// Replaces the bottom-left cell of the active piece with a specific special block
        /// so players can test/showcase any special block on demand.
        /// </summary>
        public void InjectSpecialIntoActivePiece(SpecialBlockType special, BlockColor? colorOverride = null)
        {
            if (ActivePiece == null) return;
            BlockColor c = special == SpecialBlockType.HeavyStone
                ? BlockColor.Neutral
                : (colorOverride ?? (ActivePiece.BottomLeft.Color == BlockColor.Neutral ? BlockColor.ColorA : ActivePiece.BottomLeft.Color));
            ActivePiece.BottomLeft = new BlockCell(c, special);
            OnBoardChanged?.Invoke();
        }

        public bool SpawnNextPiece()
        {
            if (IsGameOver) return false;

            int spawnX = Width / 2 - 1; // columns 7 and 8
            if (_grid[spawnX, Height - 1] != null || _grid[spawnX + 1, Height - 1] != null)
            {
                IsGameOver = true;
                ActivePiece = null;
                OnGameOver?.Invoke();
                return false;
            }

            if (_nextQueue.Count == 0)
                _nextQueue.Enqueue(GenerateRandomPiece());

            ActivePiece = _nextQueue.Dequeue();
            ActivePiece.X = spawnX;
            ActivePiece.Y = Height;
            _nextQueue.Enqueue(GenerateRandomPiece());
            OnBoardChanged?.Invoke();
            return true;
        }

        public bool CanPlacePieceAt(int x, int y)
        {
            if (x < 0 || x + 1 >= Width || y < 0) return false;
            for (int dx = 0; dx <= 1; dx++)
            {
                for (int dy = 0; dy <= 1; dy++)
                {
                    int gx = x + dx;
                    int gy = y + dy;
                    if (gy < TotalHeight && _grid[gx, gy] != null)
                        return false;
                }
            }
            return true;
        }

        public bool MoveHorizontal(int dx)
        {
            if (ActivePiece == null || IsGameOver) return false;
            int targetX = ActivePiece.X + dx;
            if (!CanPlacePieceAt(targetX, ActivePiece.Y)) return false;

            ActivePiece.X = targetX;
            OnPieceMoved?.Invoke();
            return true;
        }

        public void RotateClockwise()
        {
            if (ActivePiece == null || IsGameOver) return;
            ActivePiece.RotateClockwise();
            OnPieceRotated?.Invoke();
        }

        public void RotateCounterClockwise()
        {
            if (ActivePiece == null || IsGameOver) return;
            ActivePiece.RotateCounterClockwise();
            OnPieceRotated?.Invoke();
        }

        /// <summary>
        /// Steps active piece down by 1 row. If obstructed, locks and splits columns with independent gravity.
        /// Returns true if piece moved down, false if it locked.
        /// </summary>
        public bool StepDown()
        {
            if (ActivePiece == null || IsGameOver) return false;

            if (CanPlacePieceAt(ActivePiece.X, ActivePiece.Y - 1))
            {
                ActivePiece.Y -= 1;
                return true;
            }

            LockActivePiece();
            return false;
        }

        public void HardDrop()
        {
            if (ActivePiece == null || IsGameOver) return;
            while (CanPlacePieceAt(ActivePiece.X, ActivePiece.Y - 1))
            {
                ActivePiece.Y -= 1;
            }
            LockActivePiece();
        }

        /// <summary>
        /// Locks the active 2x2 piece into the board with authentic independent column gravity,
        /// then triggers on-settle special block abilities (Drill, Paint, Magnet) and recalculates 2x2 matches.
        /// </summary>
        public void LockActivePiece()
        {
            if (ActivePiece == null) return;

            var piece = ActivePiece;
            ActivePiece = null;

            var settledPositions = new List<GridCoord>(4);

            // Drop each column independently: bottom cell first, then top cell
            for (int dx = 0; dx <= 1; dx++)
            {
                int col = piece.X + dx;
                for (int dy = 0; dy <= 1; dy++)
                {
                    BlockCell cell = piece.GetLocal(dx, dy);
                    int startY = piece.Y + dy;
                    int landedY = DropSingleCellIntoColumn(col, startY, cell);
                    if (landedY >= 0 && landedY < TotalHeight)
                    {
                        settledPositions.Add(new GridCoord(col, landedY));
                    }
                }
            }

            // Re-run gravity in case a Drill destroyed blocks underneath a cell placed in the same lock
            ApplyColumnGravity();

            // Resolve on-settle special blocks (Paint & Magnet)
            ResolveOnSettleSpecials(settledPositions);

            // Check top-out condition (any block stuck above visible height)
            for (int x = 0; x < Width; x++)
            {
                for (int y = Height; y < TotalHeight; y++)
                {
                    if (_grid[x, y] != null)
                    {
                        IsGameOver = true;
                        OnGameOver?.Invoke();
                        break;
                    }
                }
                if (IsGameOver) break;
            }

            RecalculateMatches();
            OnPieceLocked?.Invoke();

            if (!IsGameOver)
            {
                SpawnNextPiece();
            }
            else
            {
                OnBoardChanged?.Invoke();
            }
        }

        private int DropSingleCellIntoColumn(int col, int startY, BlockCell cell)
        {
            // Find highest occupied cell below startY
            int landingY = 0;
            for (int y = Mathf.Min(startY, TotalHeight - 1); y >= 0; y--)
            {
                if (_grid[col, y] != null)
                {
                    landingY = y + 1;
                    break;
                }
            }

            // DRILL / PIERCER: punches straight through up to 3 blocks beneath it!
            if (cell.Special == SpecialBlockType.Drill && landingY > 0)
            {
                int drilled = 0;
                int drillY = landingY - 1;
                while (drillY >= 0 && drilled < DrillMaxDepth && _grid[col, drillY] != null)
                {
                    _grid[col, drillY] = null;
                    drilled++;
                    drillY--;
                }

                if (drilled > 0)
                {
                    landingY = drillY + 1;
                    OnSpecialTriggered?.Invoke(new SpecialTriggerInfo
                    {
                        Kind = SpecialEventKind.Drill,
                        X = col,
                        Y = landingY,
                        Color = cell.Color,
                        Label = $"DRILL x{drilled}!"
                    });
                }
            }

            if (landingY >= TotalHeight)
                landingY = TotalHeight - 1;

            cell.VisualYOffset = Mathf.Max(0f, startY - landingY);
            _grid[col, landingY] = cell;
            return landingY;
        }

        private void ResolveOnSettleSpecials(List<GridCoord> settledCoords)
        {
            // Locate final positions of Paint and Magnet cells that just settled
            bool boardMutated = false;

            foreach (var coord in settledCoords)
            {
                // Find the cell in its column (in case gravity shifted it slightly after Drill)
                int cx = coord.X;
                int cy = coord.Y;
                if (cy < 0 || cy >= Height) continue;
                var cell = _grid[cx, cy];
                if (cell == null) continue;

                // PAINT / INFECTION: converts orthogonally adjacent blocks (left, right, below) to its color
                if (cell.Special == SpecialBlockType.Paint && cell.Color != BlockColor.Neutral)
                {
                    int converted = 0;
                    GridCoord[] dirs =
                    {
                        new GridCoord(cx - 1, cy),
                        new GridCoord(cx + 1, cy),
                        new GridCoord(cx, cy - 1)
                    };

                    foreach (var n in dirs)
                    {
                        var neighbor = GetCell(n.X, n.Y);
                        if (neighbor == null) continue;
                        if (neighbor.Special == SpecialBlockType.HeavyStone) continue;
                        if (neighbor.Special == SpecialBlockType.Chameleon) continue;
                        if (neighbor.Color != cell.Color)
                        {
                            neighbor.Color = cell.Color;
                            converted++;
                        }
                    }

                    if (converted > 0)
                    {
                        boardMutated = true;
                        OnSpecialTriggered?.Invoke(new SpecialTriggerInfo
                        {
                            Kind = SpecialEventKind.Paint,
                            X = cx,
                            Y = cy,
                            Color = cell.Color,
                            Label = $"PAINT x{converted}!"
                        });
                    }
                }

                // MAGNET / GRAVITY-FLIP: pulls neighboring same-color blocks horizontally toward itself
                if (cell.Special == SpecialBlockType.Magnet && cell.Color != BlockColor.Neutral)
                {
                    int pulled = TriggerMagnetPull(cx, cy, cell.Color);
                    if (pulled > 0)
                    {
                        boardMutated = true;
                        OnSpecialTriggered?.Invoke(new SpecialTriggerInfo
                        {
                            Kind = SpecialEventKind.Magnet,
                            X = cx,
                            Y = cy,
                            Color = cell.Color,
                            Label = $"MAGNET x{pulled}!"
                        });
                    }
                }
            }

            if (boardMutated)
            {
                ApplyColumnGravity();
            }
        }

        /// <summary>
        /// Pulls same-color blocks horizontally across empty gaps toward (cx, cy) within MagnetPullRange.
        /// </summary>
        public int TriggerMagnetPull(int cx, int cy, BlockColor targetColor)
        {
            int pulledCount = 0;

            // Pull from left side toward cx - 1
            for (int step = 1; step <= MagnetPullRange; step++)
            {
                int sx = cx - step;
                if (sx < 0) break;
                var candidate = _grid[sx, cy];
                if (candidate == null) continue;
                if (candidate.Special == SpecialBlockType.HeavyStone) break; // Stone blocks magnetic pull
                if (!candidate.MatchesColor(targetColor)) break;

                // Slide candidate right as far as empty cells allow
                int destX = sx;
                while (destX + 1 < cx && _grid[destX + 1, cy] == null)
                {
                    destX++;
                }

                if (destX != sx)
                {
                    _grid[destX, cy] = candidate;
                    _grid[sx, cy] = null;
                    pulledCount++;
                }
            }

            // Pull from right side toward cx + 1
            for (int step = 1; step <= MagnetPullRange; step++)
            {
                int sx = cx + step;
                if (sx >= Width) break;
                var candidate = _grid[sx, cy];
                if (candidate == null) continue;
                if (candidate.Special == SpecialBlockType.HeavyStone) break;
                if (!candidate.MatchesColor(targetColor)) break;

                // Slide candidate left as far as empty cells allow
                int destX = sx;
                while (destX - 1 > cx && _grid[destX - 1, cy] == null)
                {
                    destX--;
                }

                if (destX != sx)
                {
                    _grid[destX, cy] = candidate;
                    _grid[sx, cy] = null;
                    pulledCount++;
                }
            }

            return pulledCount;
        }

        /// <summary>
        /// Independent column gravity: drops every floating cell cleanly to the bottom of its column.
        /// </summary>
        public bool ApplyColumnGravity()
        {
            bool movedAny = false;
            for (int x = 0; x < Width; x++)
            {
                int writeY = 0;
                for (int y = 0; y < TotalHeight; y++)
                {
                    var cell = _grid[x, y];
                    if (cell == null) continue;

                    if (y != writeY)
                    {
                        _grid[x, writeY] = cell;
                        _grid[x, y] = null;
                        cell.VisualYOffset += (y - writeY);
                        movedAny = true;
                    }
                    writeY++;
                }
            }
            return movedAny;
        }

        // ==================== 2x2 MATCH DETECTION ====================

        /// <summary>
        /// Scans the 16x10 grid for all 2x2 same-color squares (with Chameleon wildcards).
        /// Overlapping squares are supported natively just like authentic Lumines.
        /// </summary>
        public int RecalculateMatches()
        {
            _matchedSquareOrigins.Clear();

            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    var cell = _grid[x, y];
                    if (cell != null)
                    {
                        cell.IsMatched = false;
                    }
                }
            }

            for (int x = 0; x < Width - 1; x++)
            {
                for (int y = 0; y < Height - 1; y++)
                {
                    var bl = _grid[x, y];
                    var br = _grid[x + 1, y];
                    var tl = _grid[x, y + 1];
                    var tr = _grid[x + 1, y + 1];

                    if (bl == null || br == null || tl == null || tr == null) continue;

                    bool matchA = bl.MatchesColor(BlockColor.ColorA) &&
                                  br.MatchesColor(BlockColor.ColorA) &&
                                  tl.MatchesColor(BlockColor.ColorA) &&
                                  tr.MatchesColor(BlockColor.ColorA);

                    bool matchB = bl.MatchesColor(BlockColor.ColorB) &&
                                  br.MatchesColor(BlockColor.ColorB) &&
                                  tl.MatchesColor(BlockColor.ColorB) &&
                                  tr.MatchesColor(BlockColor.ColorB);

                    if (matchA || matchB)
                    {
                        BlockColor matchedColor = matchA ? BlockColor.ColorA : BlockColor.ColorB;
                        _matchedSquareOrigins.Add(new GridCoord(x, y));

                        bl.IsMatched = true; bl.MatchedAsColor = matchedColor;
                        br.IsMatched = true; br.MatchedAsColor = matchedColor;
                        tl.IsMatched = true; tl.MatchedAsColor = matchedColor;
                        tr.IsMatched = true; tr.MatchedAsColor = matchedColor;
                    }
                }
            }

            return _matchedSquareOrigins.Count;
        }

        // ==================== TIMELINE SWEEP & CLEARING ====================

        /// <summary>
        /// Advances the sweeping timeline by elapsedBeats (from BeatClock).
        /// Handles Freeze pauses, Overdrive speed, Reverse bounces, and contiguous match clearing.
        /// </summary>
        public void AdvanceTimeline(float elapsedBeats)
        {
            if (IsGameOver || elapsedBeats <= 0f) return;

            // FREEZE / STOPPER: pauses timeline at current position while FreezeBeatsRemaining > 0
            if (FreezeBeatsRemaining > 0f)
            {
                FreezeBeatsRemaining = Mathf.Max(0f, FreezeBeatsRemaining - elapsedBeats);
                return;
            }

            float columnsDelta = (Width / Mathf.Max(1f, BeatsPerSweep)) * elapsedBeats * EffectiveTimelineSpeedMultiplier;
            float targetX = TimelineX + (columnsDelta * TimelineDirection);

            // Step column-by-column so high overdrive speeds never skip a column!
            int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(targetX - TimelineX) * 2f));
            float subStep = (targetX - TimelineX) / steps;

            for (int s = 0; s < steps; s++)
            {
                if (FreezeBeatsRemaining > 0f) break;

                TimelineX += subStep;

                // Boundary handling
                if (TimelineDirection > 0 && TimelineX >= Width)
                {
                    ExecutePendingClear();
                    FinishSweepPass();
                    TimelineX = 0f;
                    _lastTimelineColumn = -1;
                    break;
                }
                else if (TimelineDirection < 0 && TimelineX <= 0f)
                {
                    ExecutePendingClear();
                    FinishSweepPass();
                    TimelineDirection = 1; // Return to normal left-to-right sweep after completing reverse pass
                    TimelineX = 0f;
                    _lastTimelineColumn = -1;
                    break;
                }

                int currentCol = Mathf.Clamp(Mathf.FloorToInt(TimelineX), 0, Width - 1);
                if (currentCol != _lastTimelineColumn)
                {
                    _lastTimelineColumn = currentCol;
                    bool reversedOrFrozen = ProcessTimelineColumn(currentCol);
                    if (reversedOrFrozen) break;
                }
            }
        }

        private void FinishSweepPass()
        {
            if (!_clearedAnyInCurrentSweep)
            {
                SweepCombo = 0;
            }
            _clearedAnyInCurrentSweep = false;

            if (OverdriveSweepsRemaining > 0)
            {
                OverdriveSweepsRemaining--;
            }
        }

        /// <summary>
        /// Processes the timeline entering column `col`.
        /// Returns true if a Freeze or Reverse altered timeline traversal immediately.
        /// </summary>
        private bool ProcessTimelineColumn(int col)
        {
            // 1. Check for armed Freeze block hit by timeline in this column
            for (int y = 0; y < Height; y++)
            {
                var cell = _grid[col, y];
                if (cell != null && cell.Special == SpecialBlockType.Freeze && !cell.FreezeConsumed)
                {
                    cell.FreezeConsumed = true;
                    FreezeBeatsRemaining += FreezeDurationBeats;
                    OnSpecialTriggered?.Invoke(new SpecialTriggerInfo
                    {
                        Kind = SpecialEventKind.Freeze,
                        X = col,
                        Y = y,
                        Color = cell.Color,
                        Label = "TIMELINE FREEZE!"
                    });
                    return true;
                }
            }

            // 2. Check for matched cells in this column
            bool colHasMatched = false;
            BlockCell reverseCell = null;
            int reverseY = -1;

            for (int y = 0; y < Height; y++)
            {
                var cell = _grid[col, y];
                if (cell != null && cell.IsMatched)
                {
                    colHasMatched = true;
                    cell.IsPendingClear = true;

                    if (cell.Special == SpecialBlockType.Reverse && !cell.ReverseConsumed)
                    {
                        reverseCell = cell;
                        reverseY = y;
                    }
                }
            }

            // 3. REVERSE BLOCK: when timeline sweeps over a cleared Reverse block, clear & bounce backward!
            if (reverseCell != null)
            {
                reverseCell.ReverseConsumed = true;
                ExecutePendingClear();
                TimelineDirection = -TimelineDirection;
                _lastTimelineColumn = col;
                OnSpecialTriggered?.Invoke(new SpecialTriggerInfo
                {
                    Kind = SpecialEventKind.Reverse,
                    X = col,
                    Y = reverseY,
                    Color = reverseCell.Color,
                    Label = "TIMELINE REVERSE!"
                });
                return true;
            }

            // 4. Authentic Lumines sweep rule:
            // When timeline enters a column with NO matched cells, flush any pending swept matched cells!
            if (!colHasMatched && HasAnyPendingClear())
            {
                ExecutePendingClear();
            }

            return false;
        }

        private bool HasAnyPendingClear()
        {
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                    if (_grid[x, y] != null && _grid[x, y].IsPendingClear)
                        return true;
            return false;
        }

        /// <summary>
        /// Clears all currently pending swept blocks and resolves Chain, Bomb, Color-Drain (EMP),
        /// Overdrive, Freeze, HeavyStone adjacency, and LockedIce 2-sweep mechanics.
        /// </summary>
        public ClearReport ExecutePendingClear()
        {
            var toClear = new HashSet<GridCoord>();
            var forceDestroy = new HashSet<GridCoord>(); // Bypasses LockedIce shield (e.g., Bomb) & destroys HeavyStone
            var clearCause = new Dictionary<GridCoord, SpecialEventKind>();
            var processingQueue = new Queue<GridCoord>();

            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    var cell = _grid[x, y];
                    if (cell != null && cell.IsPendingClear)
                    {
                        var coord = new GridCoord(x, y);
                        toClear.Add(coord);
                        clearCause[coord] = SpecialEventKind.NormalClear;
                        processingQueue.Enqueue(coord);
                    }
                }
            }

            if (toClear.Count == 0)
            {
                return default;
            }

            // Count distinct matched squares participating in this clear
            int squaresInClear = 0;
            foreach (var sq in _matchedSquareOrigins)
            {
                if (toClear.Contains(sq) ||
                    toClear.Contains(new GridCoord(sq.X + 1, sq.Y)) ||
                    toClear.Contains(new GridCoord(sq.X, sq.Y + 1)) ||
                    toClear.Contains(new GridCoord(sq.X + 1, sq.Y + 1)))
                {
                    squaresInClear++;
                }
            }
            squaresInClear = Mathf.Max(1, squaresInClear);

            // Expand special block chain reactions
            var triggeredSpecials = new HashSet<GridCoord>();

            while (processingQueue.Count > 0)
            {
                var coord = processingQueue.Dequeue();
                var cell = _grid[coord.X, coord.Y];
                if (cell == null) continue;

                if (triggeredSpecials.Add(coord))
                {
                    switch (cell.Special)
                    {
                        // CLASSIC CHAIN BLOCK: flood-fill orthogonally adjacent same-color blocks
                        case SpecialBlockType.Chain:
                        {
                            BlockColor chainColor = cell.Color != BlockColor.Neutral ? cell.Color : cell.MatchedAsColor;
                            int chainAdded = ExpandChainFloodFill(coord, chainColor, toClear, clearCause, processingQueue);
                            OnSpecialTriggered?.Invoke(new SpecialTriggerInfo
                            {
                                Kind = SpecialEventKind.Chain,
                                X = coord.X,
                                Y = coord.Y,
                                Color = chainColor,
                                Label = $"CHAIN +{chainAdded}!"
                            });
                            break;
                        }

                        // BOMB / CROSS-CLEAR: 3x3 blast regardless of color (breaks HeavyStone & LockedIce!)
                        case SpecialBlockType.Bomb:
                        {
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                for (int dy = -1; dy <= 1; dy++)
                                {
                                    int bx = coord.X + dx;
                                    int by = coord.Y + dy;
                                    if (bx < 0 || bx >= Width || by < 0 || by >= Height) continue;
                                    if (_grid[bx, by] == null) continue;

                                    var bCoord = new GridCoord(bx, by);
                                    forceDestroy.Add(bCoord);
                                    if (toClear.Add(bCoord))
                                    {
                                        clearCause[bCoord] = SpecialEventKind.Bomb;
                                        processingQueue.Enqueue(bCoord);
                                    }
                                }
                            }
                            OnSpecialTriggered?.Invoke(new SpecialTriggerInfo
                            {
                                Kind = SpecialEventKind.Bomb,
                                X = coord.X,
                                Y = coord.Y,
                                Color = cell.Color,
                                Label = "BOMB BLAST!"
                            });
                            break;
                        }

                        // COLOR-DRAIN (EMP): vaporizes EVERY block of this color across the entire board!
                        case SpecialBlockType.ColorDrain:
                        {
                            BlockColor drainColor = cell.Color != BlockColor.Neutral ? cell.Color : cell.MatchedAsColor;
                            int drained = 0;
                            for (int ex = 0; ex < Width; ex++)
                            {
                                for (int ey = 0; ey < Height; ey++)
                                {
                                    var target = _grid[ex, ey];
                                    if (target == null) continue;
                                    if (target.Special == SpecialBlockType.HeavyStone) continue;
                                    if (target.Color == drainColor)
                                    {
                                        var eCoord = new GridCoord(ex, ey);
                                        if (toClear.Add(eCoord))
                                        {
                                            clearCause[eCoord] = SpecialEventKind.ColorDrain;
                                            processingQueue.Enqueue(eCoord);
                                            drained++;
                                        }
                                    }
                                }
                            }
                            OnSpecialTriggered?.Invoke(new SpecialTriggerInfo
                            {
                                Kind = SpecialEventKind.ColorDrain,
                                X = coord.X,
                                Y = coord.Y,
                                Color = drainColor,
                                Label = $"EMP DRAIN x{drained + 1}!"
                            });
                            break;
                        }

                        // OVERDRIVE: speeds up timeline for next 2 sweeps + 2x score multiplier
                        case SpecialBlockType.Overdrive:
                        {
                            OverdriveSweepsRemaining += OverdriveSweepsGrant;
                            OnSpecialTriggered?.Invoke(new SpecialTriggerInfo
                            {
                                Kind = SpecialEventKind.Overdrive,
                                X = coord.X,
                                Y = coord.Y,
                                Color = cell.Color,
                                Label = "OVERDRIVE x2!"
                            });
                            break;
                        }

                        // FREEZE (if cleared without prior contact trigger)
                        case SpecialBlockType.Freeze:
                        {
                            if (!cell.FreezeConsumed)
                            {
                                cell.FreezeConsumed = true;
                                FreezeBeatsRemaining += FreezeDurationBeats;
                                OnSpecialTriggered?.Invoke(new SpecialTriggerInfo
                                {
                                    Kind = SpecialEventKind.Freeze,
                                    X = coord.X,
                                    Y = coord.Y,
                                    Color = cell.Color,
                                    Label = "TIMELINE FREEZE!"
                                });
                            }
                            break;
                        }
                    }
                }
            }

            // HEAVY / STONE ADJACENCY: stone blocks orthogonally adjacent to any clearing block shatter!
            var stonesToDestroy = new List<GridCoord>();
            int[] adjX = { -1, 1, 0, 0 };
            int[] adjY = { 0, 0, -1, 1 };

            foreach (var coord in toClear)
            {
                for (int d = 0; d < 4; d++)
                {
                    int nx = coord.X + adjX[d];
                    int ny = coord.Y + adjY[d];
                    if (nx < 0 || nx >= Width || ny < 0 || ny >= Height) continue;
                    var neighbor = _grid[nx, ny];
                    if (neighbor != null && neighbor.Special == SpecialBlockType.HeavyStone)
                    {
                        var stoneCoord = new GridCoord(nx, ny);
                        if (!toClear.Contains(stoneCoord))
                        {
                            stonesToDestroy.Add(stoneCoord);
                        }
                    }
                }
            }

            foreach (var sc in stonesToDestroy)
            {
                toClear.Add(sc);
                forceDestroy.Add(sc);
                clearCause[sc] = SpecialEventKind.StoneBreak;
            }

            // Execute removal (respecting LockedIce 2-sweep shield unless force-destroyed by Bomb)
            var clearedList = new List<ClearedCellInfo>(toClear.Count);
            foreach (var coord in toClear)
            {
                var cell = _grid[coord.X, coord.Y];
                if (cell == null) continue;

                bool forced = forceDestroy.Contains(coord);
                if (!forced && cell.Special == SpecialBlockType.LockedIce && !cell.IceCracked)
                {
                    // First sweep cracks the ice!
                    cell.IceCracked = true;
                    cell.IsPendingClear = false;
                    OnSpecialTriggered?.Invoke(new SpecialTriggerInfo
                    {
                        Kind = SpecialEventKind.IceCrack,
                        X = coord.X,
                        Y = coord.Y,
                        Color = cell.Color,
                        Label = "ICE CRACKED!"
                    });
                    continue;
                }

                clearCause.TryGetValue(coord, out var cause);
                clearedList.Add(new ClearedCellInfo
                {
                    X = coord.X,
                    Y = coord.Y,
                    Color = cell.Color,
                    Special = cell.Special,
                    Cause = cause
                });
                _grid[coord.X, coord.Y] = null;
            }

            if (clearedList.Count == 0)
            {
                RecalculateMatches();
                OnBoardChanged?.Invoke();
                return default;
            }

            // Scoring & Bonuses
            _clearedAnyInCurrentSweep = true;
            SweepCombo++;
            TotalBlocksCleared += clearedList.Count;
            TotalSquaresCleared += squaresInClear;

            bool overdriveActive = IsOverdriveActive;
            int mult = CurrentMultiplier;
            int points = clearedList.Count * 40 * mult;

            // Check Single-Color Bonus & All-Clear Bonus
            int countA = 0, countB = 0, totalRemaining = 0;
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    var rem = _grid[x, y];
                    if (rem == null) continue;
                    totalRemaining++;
                    if (rem.Color == BlockColor.ColorA) countA++;
                    else if (rem.Color == BlockColor.ColorB) countB++;
                }
            }

            bool allClear = totalRemaining == 0;
            bool singleColor = !allClear && ((countA > 0 && countB == 0) || (countB > 0 && countA == 0));

            if (allClear)
            {
                points += 10000;
                OnSpecialTriggered?.Invoke(new SpecialTriggerInfo
                {
                    Kind = SpecialEventKind.AllClear,
                    X = Width / 2,
                    Y = Height / 2,
                    Color = BlockColor.Neutral,
                    Label = "ALL CLEAR! +10,000"
                });
            }
            else if (singleColor)
            {
                points += 1000;
                OnSpecialTriggered?.Invoke(new SpecialTriggerInfo
                {
                    Kind = SpecialEventKind.SingleColorBonus,
                    X = Width / 2,
                    Y = Height / 2,
                    Color = countA > 0 ? BlockColor.ColorA : BlockColor.ColorB,
                    Label = "SINGLE COLOR! +1,000"
                });
            }

            Score += points;

            // Settle gravity and re-evaluate newly formed matches
            ApplyColumnGravity();
            RecalculateMatches();

            var report = new ClearReport
            {
                CellsCleared = clearedList.Count,
                SquaresCleared = squaresInClear,
                PointsEarned = points,
                ComboCount = SweepCombo,
                OverdriveBonus = overdriveActive,
                SingleColorBonus = singleColor,
                AllClearBonus = allClear,
                ClearedCells = clearedList
            };

            OnBlocksCleared?.Invoke(report);
            OnBoardChanged?.Invoke();
            return report;
        }

        private int ExpandChainFloodFill(
            GridCoord origin,
            BlockColor chainColor,
            HashSet<GridCoord> toClear,
            Dictionary<GridCoord, SpecialEventKind> clearCause,
            Queue<GridCoord> processingQueue)
        {
            int added = 0;
            var visited = new HashSet<GridCoord> { origin };
            var bfs = new Queue<GridCoord>();
            bfs.Enqueue(origin);

            int[] dx = { -1, 1, 0, 0 };
            int[] dy = { 0, 0, -1, 1 };

            while (bfs.Count > 0)
            {
                var cur = bfs.Dequeue();
                for (int i = 0; i < 4; i++)
                {
                    int nx = cur.X + dx[i];
                    int ny = cur.Y + dy[i];
                    if (nx < 0 || nx >= Width || ny < 0 || ny >= Height) continue;

                    var next = new GridCoord(nx, ny);
                    if (!visited.Add(next)) continue;

                    var cell = _grid[nx, ny];
                    if (cell == null) continue;
                    if (!cell.MatchesColor(chainColor)) continue;

                    bfs.Enqueue(next);
                    if (toClear.Add(next))
                    {
                        clearCause[next] = SpecialEventKind.Chain;
                        processingQueue.Enqueue(next);
                        added++;
                    }
                }
            }

            return added;
        }
    }
}
