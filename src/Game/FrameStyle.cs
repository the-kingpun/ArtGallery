using System.Collections.Generic;
using ArtGallery.Core;
using UnityEngine;

namespace ArtGallery
{
    /// <summary>
    /// Everything that makes one kind of frame different from the others. A new frame is a new entry in <see cref="All"/>,
    /// with two texts in <see cref="Pieces"/> and an icon.
    /// </summary>
    internal sealed class FrameStyle
    {
        /// <summary>Thickness of every piece, the same as the signs of Rune Rails Metro Map.</summary>
        public const float Depth = 0.08f;

        public string Id;
        public IReadOnlyList<Shape> Shapes;
        /// <summary>
        /// The cross section, from the edge of the picture outwards. X is the distance from the picture and Y the height
        /// above the back, in metres. Null for a panel without a frame.
        /// </summary>
        public Vector2[] Profile;
        /// <summary>Height of the picture above the back.</summary>
        public float PictureHeight = Depth;
        /// <summary>
        /// How far the back is behind the origin. Frames have their origin on the back, to hang flat on a wall. Panels
        /// have it in the middle, where the snap points of poles and beams are.
        /// </summary>
        public float Behind;
        public int Wood;

        /// <summary>Width of the frame around the picture.</summary>
        public float Border => Profile == null ? 0f : Profile[Profile.Length - 1].x;
        public string Prefab => "ArtGallery_" + Id;

        public static readonly FrameStyle[] All =
        {
            new FrameStyle
            {
                Id = "pine", Shapes = Shape.Ratios, PictureHeight = 0.055f, Wood = 4,
                Profile = new[]
                {
                    new Vector2(0f, 0.05f), new Vector2(0f, 0.072f), new Vector2(0.008f, Depth), new Vector2(0.094f, Depth),
                    new Vector2(0.1f, 0.074f), new Vector2(0.1f, 0f)
                }
            },
            new FrameStyle { Id = "panel", Shapes = Shape.Panels, Behind = Depth / 2f, Wood = 2 }
        };

        public static FrameStyle Find(string id) => System.Array.Find(All, s => s.Id == id);
    }
}
