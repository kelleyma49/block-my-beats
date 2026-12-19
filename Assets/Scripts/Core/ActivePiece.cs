namespace Lumines.Core
{
    /// <summary>
    /// Represents the active 2x2 falling block cluster.
    /// Layout relative to (X, Y) = bottom-left corner:
    ///   TopLeft  (0,1) | TopRight    (1,1)
    ///   BotLeft  (0,0) | BotRight    (1,0)
    /// </summary>
    public class ActivePiece
    {
        public int X;
        public int Y;

        public BlockCell BottomLeft;
        public BlockCell BottomRight;
        public BlockCell TopLeft;
        public BlockCell TopRight;

        public ActivePiece(BlockCell bl, BlockCell br, BlockCell tl, BlockCell tr, int startX = 7, int startY = 10)
        {
            BottomLeft = bl;
            BottomRight = br;
            TopLeft = tl;
            TopRight = tr;
            X = startX;
            Y = startY;
        }

        public BlockCell GetLocal(int dx, int dy)
        {
            if (dx == 0 && dy == 0) return BottomLeft;
            if (dx == 1 && dy == 0) return BottomRight;
            if (dx == 0 && dy == 1) return TopLeft;
            return TopRight;
        }

        /// <summary>
        /// Rotates the 4 cells 90 degrees clockwise.
        /// TL -> TR -> BR -> BL -> TL
        /// </summary>
        public void RotateClockwise()
        {
            var oldTL = TopLeft;
            TopLeft = BottomLeft;
            BottomLeft = BottomRight;
            BottomRight = TopRight;
            TopRight = oldTL;
        }

        /// <summary>
        /// Rotates the 4 cells 90 degrees counter-clockwise.
        /// TL -> BL -> BR -> TR -> TL
        /// </summary>
        public void RotateCounterClockwise()
        {
            var oldTL = TopLeft;
            TopLeft = TopRight;
            TopRight = BottomRight;
            BottomRight = BottomLeft;
            BottomLeft = oldTL;
        }
    }
}
