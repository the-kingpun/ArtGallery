using System;
using UnityEngine;

namespace ArtGallery
{
    /// <summary>
    /// Everything that makes one kind of banner different from the others. The cloth comes from tools/make_banners.py, which
    /// uses the same sizes. A new banner is a new entry in <see cref="All"/>, with texts in <see cref="Banners"/>.
    /// </summary>
    internal sealed class BannerStyle
    {
        /// <summary>Part of the names in saved worlds. Never change it.</summary>
        public string Id;
        /// <summary>Size of the whole cloth in metres, with the part that goes over the rod.</summary>
        public float Width, Length;
        /// <summary>Hex color of the cloth without an image.</summary>
        public string Color;
        /// <summary>The part without holes and torn edges, for images that are shown whole. From 0 to 1, from the top left.</summary>
        public Rect Safe = new Rect(0.06f, 0.08f, 0.88f, 0.84f);
        /// <summary>0 for the beam of the game's own banners, which the cloth goes through. Otherwise the cloth goes over the rod.</summary>
        public float Rod;
        public Finish RodFinish;
        /// <summary>Adds the ends of the rod. Gets the end, and 1 for the right one or -1.</summary>
        public Action<BannerMesh, Vector3, float> Tip;
        /// <summary>Adds an ornament that stands on the given point.</summary>
        public Action<BannerMesh, Vector3> Crest;
        public float CrestHeight;
        /// <summary>Metal on the cloth, which moves with it.</summary>
        public Action<Carver, float> Clasps;
        /// <summary>How far below the rod the clasps keep the cloth from moving.</summary>
        public float Held;

        public string Prefab => "ArtGallery_banner_" + Id;
        /// <summary>How far the rod reaches from its middle, without its tips.</summary>
        public float Reach => Width / 2f + 0.09f;
        /// <summary>How far the cloth is in front of the middle of the rod.</summary>
        public float Front => Rod > 0f ? Rod + 0.007f : 0f;
        /// <summary>Where the cloth begins, and where it ends, measured from the rod.</summary>
        public float Top => Rod > 0f ? Front : 0.048f;
        public float Bottom => Rod > 0f ? Mathf.PI * Front - Length : Top - Length;

        public static readonly BannerStyle[] All =
        {
            // The size, shape and beam of the game's own banners
            new BannerStyle { Id = "classic", Width = 1.18f, Length = 2.974f, Color = "2F4A7C", Safe = new Rect(0.06f, 0.05f, 0.88f, 0.77f) },
            new BannerStyle
            {
                Id = "straight", Width = 1.2f, Length = 2.4f, Color = "7A5A1E", Rod = 0.028f, RodFinish = Finish.Dark, Safe = new Rect(0.05f, 0.08f, 0.9f, 0.88f),
                Tip = BannerOrnaments.Knob
            },
            new BannerStyle
            {
                Id = "tattered", Width = 1f, Length = 3f, Color = "8E1C12", Rod = 0.024f, RodFinish = Finish.Gold, Safe = new Rect(0.12f, 0.09f, 0.76f, 0.49f),
                Tip = BannerOrnaments.Spear, Crest = BannerOrnaments.Wings, CrestHeight = 0.24f, Clasps = BannerOrnaments.Clasps, Held = 0.4f
            },
            new BannerStyle
            {
                Id = "swallowtail", Width = 1.2f, Length = 2.8f, Color = "17557F", Rod = 0.024f, RodFinish = Finish.Gold, Safe = new Rect(0.12f, 0.14f, 0.76f, 0.62f),
                Tip = BannerOrnaments.Claw, Crest = BannerOrnaments.Horns, CrestHeight = 0.24f
            }
        };

        public static BannerStyle Find(string id) => Array.Find(All, s => s.Id == id);
    }
}
