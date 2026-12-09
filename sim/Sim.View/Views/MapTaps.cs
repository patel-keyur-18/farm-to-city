using System.Collections.Generic;

namespace Sim.View.Views
{
    /// <summary>One picture's tap area on the map: a box in world units, what it opens and how far in front it is drawn.</summary>
    public readonly struct PictureBox
    {
        public readonly float Left, Right, Bottom, Top;
        public readonly int Order;
        public readonly int Tile;

        public PictureBox(float left, float right, float bottom, float top, int order, int tile)
        {
            Left = left; Right = right; Bottom = bottom; Top = top; Order = order; Tile = tile;
        }

        public bool Contains(float x, float y) { return x >= Left && x <= Right && y >= Bottom && y <= Top; }
    }

    /// <summary>
    /// Taps on tall pictures (US-299, F21.4). A rendered building stands several acres' height over its own acre, so a tap on its roof lands
    /// on the acre or the tree behind it. A picture is tapped inside a box over its drawn size (a little in from the sides and the foot, where
    /// the picture is clear), and the picture drawn in front wins. The map's presenter builds these boxes from its sprites.
    /// </summary>
    public static class MapTaps
    {
        /// <summary>The share of a picture's width a tap on it counts at (the middle; the sides are mostly clear).</summary>
        public const float WidthShare = 0.7f;

        /// <summary>The foot and the apex left out of the box, as a share of the picture's height.</summary>
        public const float FootShare = 0.06f, ApexShare = 0.04f;

        /// <summary>A picture's tap box from where it stands: its middle x, its bottom y, its drawn width and height.</summary>
        public static PictureBox Box(float centreX, float bottom, float width, float height, int order, int tile)
        {
            float half = width * WidthShare / 2f;
            return new PictureBox(centreX - half, centreX + half, bottom + height * FootShare, bottom + height * (1f - ApexShare), order, tile);
        }

        /// <summary>The tile of the frontmost box holding the point, or -1.</summary>
        public static int Pick(IReadOnlyList<PictureBox> boxes, float x, float y, out int order)
        {
            int tile = -1;
            order = int.MinValue;
            for (int i = 0; i < boxes.Count; i++)
                if (boxes[i].Contains(x, y) && boxes[i].Order > order) { order = boxes[i].Order; tile = boxes[i].Tile; }
            return tile;
        }

        /// <summary>A newcomer's cart by the square opens the square's sheet, which lists it (as a pitch does), or -1 with no cart.</summary>
        public static int CartOpens(MapVm map) { return map.NewcomerCart == null ? -1 : map.SquareTile; }
    }
}
