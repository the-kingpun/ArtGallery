using System.Collections.Generic;

namespace ArtGallery.Core
{
    /// <summary>A picture size the player can choose, in metres.</summary>
    public sealed class Shape
    {
        public readonly string Label;
        public readonly float Width, Height;

        private Shape(string label, float width, float height)
        {
            Label = label;
            Width = width;
            Height = height;
        }

        /// <summary>
        /// The ratios for frames. The size is that of the picture, not of the frame around it. Its short side is always
        /// one metre. Placed frames save their position in this list, so only add to the end.
        /// </summary>
        public static readonly IReadOnlyList<Shape> Ratios = MakeRatios();

        /// <summary>The sizes of the game's own building pieces. Only add to the end.</summary>
        public static readonly IReadOnlyList<Shape> Panels = new[]
        {
            Panel(1, 1), Panel(2, 1), Panel(1, 2), Panel(2, 2), Panel(4, 2), Panel(2, 4), Panel(4, 4), Panel(4, 1), Panel(1, 4)
        };

        /// <summary>How a banner stands. Its size depends on its style. Only add to the end.</summary>
        public static readonly IReadOnlyList<Shape> Stands = new[] { new Shape("$artgallery_on_wall", 0f, 0f), new Shape("$artgallery_on_pole", 0f, 0f) };

        private static Shape Panel(int width, int height) => new Shape(width + " x " + height + " m", width, height);

        private static List<Shape> MakeRatios()
        {
            var shapes = new List<Shape>();
            foreach (var r in new[] { (2, 3), (4, 5), (3, 4), (5, 7), (1, 1), (9, 16), (9, 21) })
            {
                float longSide = (float)r.Item2 / r.Item1;
                if (r.Item1 == r.Item2)
                {
                    shapes.Add(new Shape("1:1", 1f, 1f));
                    continue;
                }
                // Photo ratios are named short side first, screen ratios long side first.
                string name = r.Item1 == 9 ? r.Item2 + ":" + r.Item1 : r.Item1 + ":" + r.Item2;
                shapes.Add(new Shape(name + " $artgallery_vertical", 1f, longSide));
                shapes.Add(new Shape(name + " $artgallery_horizontal", longSide, 1f));
            }
            return shapes;
        }

        public static int Next(int index, int step, int count) => ((index + step) % count + count) % count;
    }
}
