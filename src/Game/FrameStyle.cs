using System;
using System.Collections.Generic;
using ArtGallery.Core;
using UnityEngine;

namespace ArtGallery
{
    /// <summary>How a surface looks. The texture is the image in assets with the same name.</summary>
    internal sealed class Finish
    {
        public readonly string Texture;
        public readonly float Gloss, Metal;

        private Finish(string texture, float gloss, float metal)
        {
            Texture = texture;
            Gloss = gloss;
            Metal = metal;
        }

        // Wood, with the grain along the frame
        public static readonly Finish Pine = new Finish("pine", 0.08f, 0f);
        public static readonly Finish Honey = new Finish("honey", 0.08f, 0f);
        public static readonly Finish Weathered = new Finish("weathered", 0.04f, 0f);
        public static readonly Finish Dark = new Finish("dark", 0.3f, 0f);
        // Painted. The texture goes from the color of the lowest parts on the left to that of the highest on the right.
        public static readonly Finish Gold = new Finish("gold", 0.5f, 0.35f);
        public static readonly Finish Bronze = new Finish("bronze", 0.4f, 0.25f);
        public static readonly Finish Navy = new Finish("navy", 0.45f, 0.15f);
        public static readonly Finish Black = new Finish("black", 0.4f, 0.15f);

        /// <summary>For theatre signs: dark to bright red up to 0.3, orange around 0.5, and dark to bright silver from 0.7.</summary>
        public static readonly Finish Marquee = new Finish("marquee", 0.08f, 0f);

        /// <summary>The stand of desktop frames.</summary>
        public static readonly Finish Card = new Finish("card", 0.04f, 0f);

        public static readonly Finish[] All = { Pine, Honey, Weathered, Dark, Gold, Bronze, Navy, Black, Marquee, Card };
    }

    /// <summary>A strip of the frame that goes all around the picture.</summary>
    internal sealed class Moulding
    {
        public Finish Finish;
        /// <summary>
        /// The cross section, from the picture outwards: distance from the picture and height above the back, in metres.
        /// For painted finishes, the third number is the color, from 0 to 1.
        /// </summary>
        public Vector3[] Points;
        /// <summary>For wood: how often the texture repeats per metre across the grain.</summary>
        public float Repeat = 1f;
        public bool Painted;
    }

    /// <summary>
    /// Everything that makes one kind of frame different from the others. A new frame is a new entry in <see cref="All"/>,
    /// with names in <see cref="Pieces"/> and icons. Its desktop version is made from it.
    /// </summary>
    internal sealed class FrameStyle
    {
        /// <summary>Thickness of every piece, the same as the signs of Rune Rails Metro Map.</summary>
        public const float Depth = 0.08f;

        /// <summary>Part of the names in saved worlds. Never change it.</summary>
        public string Id;
        /// <summary>The style that this one shares its models with.</summary>
        public string ModelId;
        /// <summary>A small frame that leans back on a stand. Its model is the same as that of the frame for walls.</summary>
        public bool Desktop;
        public IReadOnlyList<Shape> Shapes = Shape.Ratios;
        /// <summary>Null for a panel without a frame.</summary>
        public Moulding[] Mouldings;
        /// <summary>Width of the frame around the picture, with everything that sticks out.</summary>
        public float Border;
        /// <summary>Adds ornaments, for a picture of the given size.</summary>
        public Action<Carver, float, float> Carve;
        /// <summary>Lets the outer edge swing out. Gets half the length of a side and the place on it, from -1 to 1.</summary>
        public Func<float, float, float> Swing;
        /// <summary>Radius of the outer corners. Only theatre signs, which also have light bulbs, are round.</summary>
        public float Round;
        /// <summary>For an oval opening: the height of the board with the hole.</summary>
        public float OvalHeight;
        /// <summary>Height of the picture above the back.</summary>
        public float PictureHeight = 0.045f;
        /// <summary>
        /// How far the back is behind the origin. Frames have their origin on the back, to hang flat on a wall. Panels
        /// have it in the middle, where the snap points of poles and beams are.
        /// </summary>
        public float Behind;
        public FitMode Fit = FitMode.Crop;
        public string Material = "Wood";
        public int Amount = 4;

        public string Prefab => "ArtGallery_" + Id;

        /// <summary>The finishes of the parts of the model, in order.</summary>
        public Finish[] Finishes
        {
            get
            {
                var finishes = new List<Finish>();
                foreach (Moulding m in Mouldings ?? new Moulding[0]) if (!finishes.Contains(m.Finish)) finishes.Add(m.Finish);
                if (finishes.Count == 0) finishes.Add(Finish.Pine);
                return finishes.ToArray();
            }
        }

        /// <summary>The picture of a desktop frame is this many metres wide or high, whichever is less.</summary>
        public const float DesktopScale = 0.3f;
        /// <summary>How far a desktop frame leans back, in degrees.</summary>
        public const float Lean = 15f;

        private static FrameStyle[] WithDesktop(params FrameStyle[] styles)
        {
            var all = new List<FrameStyle>(styles);
            foreach (FrameStyle style in styles)
            {
                style.ModelId = style.Id;
                if (style.Mouldings == null || style.Round > 0f) continue;
                var desktop = (FrameStyle)style.MemberwiseClone();
                desktop.Id = style.Id + "_desk";
                desktop.Desktop = true;
                desktop.Amount = Math.Max(1, style.Amount / 2);
                all.Add(desktop);
            }
            return all.ToArray();
        }

        private static Vector3 P(float x, float height, float color = 0f) => new Vector3(x, height, color);

        public static readonly FrameStyle[] All = WithDesktop(
            new FrameStyle
            {
                Id = "pine", PictureHeight = 0.055f, Border = 0.1f,
                Mouldings = new[]
                {
                    new Moulding { Finish = Finish.Pine, Points = new[] { P(0f, 0.05f), P(0f, 0.072f), P(0.008f, 0.08f), P(0.094f, 0.08f), P(0.1f, 0.074f), P(0.1f, 0f) } }
                }
            },
            new FrameStyle { Id = "panel", Shapes = Shape.Panels, PictureHeight = Depth, Behind = Depth / 2f, Amount = 2 },
            new FrameStyle
            {
                Id = "slim", PictureHeight = 0.055f, Border = 0.035f, Fit = FitMode.Matte, Material = "FineWood", Amount = 2,
                Mouldings = new[]
                {
                    new Moulding { Finish = Finish.Dark, Repeat = 2f, Points = new[] { P(0f, 0.05f), P(0f, 0.077f), P(0.003f, 0.08f), P(0.032f, 0.08f), P(0.035f, 0.077f), P(0.035f, 0f) } }
                }
            },
            new FrameStyle
            {
                Id = "rustic", Border = 0.2f, Amount = 6,
                Mouldings = new[]
                {
                    new Moulding { Finish = Finish.Honey, Points = new[] { P(0f, 0.04f), P(0f, 0.06f), P(0.003f, 0.063f), P(0.029f, 0.063f), P(0.032f, 0.06f), P(0.032f, 0.05f) } },
                    new Moulding { Finish = Finish.Weathered, Repeat = 4f, Points = new[] { P(0.032f, 0.05f), P(0.034f, 0.056f), P(0.038f, 0.058f), P(0.15f, 0.066f), P(0.154f, 0.064f), P(0.156f, 0.055f) } },
                    new Moulding { Finish = Finish.Honey, Points = new[] { P(0.156f, 0.055f), P(0.156f, 0.077f), P(0.159f, 0.08f), P(0.196f, 0.08f), P(0.2f, 0.076f), P(0.2f, 0f) } }
                }
            },
            new FrameStyle
            {
                Id = "carved", Border = 0.15f, Material = "FineWood", Carve = Ornaments.Carved,
                Mouldings = new[]
                {
                    new Moulding
                    {
                        Finish = Finish.Bronze, Painted = true, Points = new[]
                        {
                            P(0f, 0.04f, 0.15f), P(0f, 0.054f, 0.5f), P(0.004f, 0.056f, 0.6f), P(0.006f, 0.052f, 0.2f), P(0.028f, 0.054f, 0.2f),
                            P(0.03f, 0.06f, 0.7f), P(0.036f, 0.0615f, 0.85f), P(0.04f, 0.058f, 0.4f), P(0.05f, 0.058f, 0.62f), P(0.064f, 0.062f, 0.8f),
                            P(0.076f, 0.0695f, 0.92f), P(0.084f, 0.0705f, 1f), P(0.089f, 0.069f, 0.75f), P(0.091f, 0.0615f, 0.2f), P(0.137f, 0.0615f, 0.18f),
                            P(0.139f, 0.07f, 0.45f), P(0.146f, 0.07f, 0.4f), P(0.15f, 0.066f, 0.25f), P(0.15f, 0f, 0.1f)
                        }
                    }
                }
            },
            new FrameStyle
            {
                Id = "gilded", Border = 0.338f, Material = "FineWood", Amount = 6, Carve = Ornaments.Gilded,
                Mouldings = new[]
                {
                    new Moulding
                    {
                        Finish = Finish.Gold, Painted = true, Points = new[]
                        {
                            P(0f, 0.04f, 0.2f), P(0f, 0.05f, 0.5f), P(0.008f, 0.054f, 0.8f), P(0.012f, 0.05f, 0.25f), P(0.066f, 0.052f, 0.25f),
                            P(0.07f, 0.06f, 0.7f), P(0.078f, 0.063f, 0.9f), P(0.094f, 0.063f, 0.85f), P(0.104f, 0.058f, 0.6f), P(0.13f, 0.048f, 0.45f),
                            P(0.17f, 0.042f, 0.42f), P(0.215f, 0.043f, 0.5f), P(0.25f, 0.048f, 0.62f), P(0.268f, 0.05f, 0.7f), P(0.275f, 0.046f, 0.5f), P(0.275f, 0f, 0.2f)
                        }
                    }
                }
            },
            new FrameStyle
            {
                Id = "baroque", Border = 0.258f, Material = "FineWood", Amount = 6, Carve = Ornaments.Baroque, Swing = Ornaments.BaroqueSwing,
                Mouldings = new[]
                {
                    new Moulding
                    {
                        Finish = Finish.Navy, Painted = true, Points = new[]
                        {
                            P(0f, 0.04f, 0.05f), P(0f, 0.05f, 0.2f), P(0.012f, 0.054f, 0.25f), P(0.022f, 0.054f, 0.15f), P(0.025f, 0.048f, 0.05f), P(0.052f, 0.048f, 0.05f),
                            P(0.055f, 0.055f, 0.2f), P(0.064f, 0.057f, 0.3f), P(0.07f, 0.052f, 0.1f), P(0.09f, 0.05f, 0.12f), P(0.12f, 0.053f, 0.2f), P(0.15f, 0.06f, 0.28f),
                            P(0.175f, 0.0655f, 0.3f), P(0.19f, 0.0655f, 0.22f), P(0.196f, 0.063f, 0.1f), P(0.2f, 0.067f, 0.75f), P(0.206f, 0.067f, 0.8f), P(0.21f, 0.062f, 0.4f), P(0.21f, 0f, 0.05f)
                        }
                    }
                }
            },
            new FrameStyle
            {
                Id = "oval", Border = 0.15f, Material = "FineWood", Amount = 6, OvalHeight = 0.055f, Carve = Ornaments.Oval,
                Mouldings = new[]
                {
                    new Moulding
                    {
                        Finish = Finish.Black, Painted = true, Points = new[]
                        {
                            P(0.09f, 0.055f, 0.1f), P(0.092f, 0.051f, 0.05f), P(0.108f, 0.051f, 0.05f), P(0.11f, 0.06f, 0.5f), P(0.114f, 0.063f, 0.8f), P(0.118f, 0.061f, 0.35f),
                            P(0.122f, 0.066f, 0.55f), P(0.128f, 0.07f, 0.85f), P(0.133f, 0.067f, 0.3f), P(0.138f, 0.072f, 0.6f), P(0.145f, 0.074f, 0.9f), P(0.15f, 0.07f, 0.5f), P(0.15f, 0f, 0.1f)
                        }
                    }
                }
            },
            new FrameStyle
            {
                Id = "marquee", Border = 0.2f, Round = 0.1f, Material = "FineWood", Amount = 6,
                Mouldings = new[]
                {
                    new Moulding
                    {
                        Finish = Finish.Marquee, Painted = true, Points = new[]
                        {
                            P(0f, 0.04f, 0.75f), P(0f, 0.058f, 0.85f), P(0.003f, 0.061f, 0.97f), P(0.016f, 0.061f, 0.93f), P(0.018f, 0.059f, 0.8f), P(0.018f, 0.059f, 0.08f),
                            P(0.02f, 0.071f, 0.15f), P(0.026f, 0.076f, 0.28f), P(0.036f, 0.076f, 0.24f), P(0.042f, 0.071f, 0.12f), P(0.044f, 0.056f, 0.04f), P(0.044f, 0.056f, 0.5f),
                            P(0.166f, 0.056f, 0.5f), P(0.166f, 0.056f, 0.04f), P(0.168f, 0.072f, 0.14f), P(0.175f, 0.08f, 0.28f), P(0.187f, 0.08f, 0.24f), P(0.197f, 0.072f, 0.14f), P(0.2f, 0.06f, 0.1f), P(0.2f, 0f, 0.05f)
                        }
                    }
                }
            });

        public static FrameStyle Find(string id) => Array.Find(All, s => s.Id == id);
    }
}
