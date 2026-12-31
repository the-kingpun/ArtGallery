using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using ArtGallery.Core;
using UnityEngine;

namespace ArtGallery
{
    /// <summary>The picture that a banner shows: the image on the cloth, with folds and a torn outline. Banners that look the same share it.</summary>
    internal sealed class ClothImage
    {
        /// <summary>Null until it is drawn.</summary>
        public Texture2D Texture { get; private set; }
        private readonly string _key;
        private int _users;

        private static readonly Dictionary<string, ClothImage> Made = new Dictionary<string, ClothImage>();
        private static readonly Dictionary<string, Color32[]> Assets = new Dictionary<string, Color32[]>();

        private ClothImage(string key) => _key = key;

        /// <summary>Where the image is on the texture of the cloth. Scale and offset turn a place on the cloth into one on the image, both from 0 to 1.</summary>
        private struct Place
        {
            public Vector2 Scale, Offset;
        }

        /// <param name="image">Null for a banner without an image.</param>
        /// <param name="scale">The scale of the piece, so that images keep their proportions on a stretched banner.</param>
        public static ClothImage Take(BannerStyle style, SharedImage image, FitMode fit, string color, Vector2 scale)
        {
            Texture2D source = image == null ? null : image.Clear != null ? image.Clear : image.Texture;
            string key = style.Id + "/" + color;
            var place = new Place();
            if (source != null)
            {
                place = PlaceOf(style, source.width, source.height, fit, scale);
                key += "/" + image.Key + "/" + place.Scale.ToString("F4") + place.Offset.ToString("F4");
            }
            if (!Made.TryGetValue(key, out ClothImage cloth))
            {
                Made[key] = cloth = new ClothImage(key);
                // The image is read right now, because it can be gone later.
                cloth.Start(style, source, place, color);
            }
            cloth._users++;
            return cloth;
        }

        public static void Release(ClothImage cloth)
        {
            if (cloth == null || --cloth._users > 0) return;
            Made.Remove(cloth._key);
            if (cloth.Texture != null) Object.Destroy(cloth.Texture);
        }

        private static Place PlaceOf(BannerStyle style, int wide, int tall, FitMode fit, Vector2 scale)
        {
            float width = style.Width * scale.x, height = style.Length * scale.y;
            if (fit == FitMode.Stretch) return new Place { Scale = Vector2.one };
            if (fit == FitMode.Crop)
            {
                ImagePart part = ImageFit.Crop(wide, tall, width, height);
                return new Place { Scale = new Vector2(part.Width, part.Height), Offset = new Vector2(part.X, part.Y) };
            }
            Rect safe = style.Safe;
            ImageFit.Matte(wide, tall, width * safe.width, height * safe.height, Settings.MatteMargin.Value, out float w, out float h);
            w /= width;
            h /= height;
            // The rectangle counts from the top, textures from the bottom.
            return new Place { Scale = new Vector2(1f / w, 1f / h), Offset = new Vector2(0.5f - safe.center.x / w, 0.5f - (1f - safe.center.y) / h) };
        }

        private void Start(BannerStyle style, Texture2D source, Place place, string color)
        {
            Color32[] folds = Asset("banner_" + style.Id, out int width, out int height), trim = null, picture = null;
            int times = 1;
            if (source == null) trim = Asset("trim_" + style.Id, out _, out _);
            else
            {
                // Twice as fine when the image has that much detail.
                if (source.height / place.Scale.y > height * 1.25f || source.width / place.Scale.x > width * 1.25f) times = 2;
                picture = Read(source, width * times, height * times, place);
            }
            HexColor.Split(color, out byte r, out byte g, out byte b);
            Task<Color32[]> task = Task.Run(() => ClothPainter.Paint(folds, width, height, times, new Color32(r, g, b, 255), trim, picture, place.Scale, place.Offset));
            Plugin.Instance.StartCoroutine(Finish(task, width * times, height * times));
        }

        private IEnumerator Finish(Task<Color32[]> task, int width, int height)
        {
            while (!task.IsCompleted) yield return null;
            if (task.IsFaulted)
            {
                Plugin.Log.LogError(task.Exception.GetBaseException());
                yield break;
            }
            if (_users <= 0) yield break;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 8
            };
            texture.SetPixels32(task.Result);
            texture.Apply(true, true);
            Texture = texture;
        }

        /// <summary>Copies an image from the graphics card, already in its place on the cloth.</summary>
        private static Color32[] Read(Texture2D source, int width, int height, Place place)
        {
            RenderTexture target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture before = RenderTexture.active;
            Graphics.Blit(source, target, place.Scale, place.Offset);
            RenderTexture.active = target;
            var copy = new Texture2D(width, height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(target);
            Color32[] pixels = copy.GetPixels32();
            Object.Destroy(copy);
            return pixels;
        }

        private static readonly Dictionary<string, Vector2Int> Sizes = new Dictionary<string, Vector2Int>();

        private static Color32[] Asset(string name, out int width, out int height)
        {
            if (!Assets.TryGetValue(name, out Color32[] pixels))
            {
                Texture2D texture = Pieces.Texture(name + ".png");
                Assets[name] = pixels = texture.GetPixels32();
                Sizes[name] = new Vector2Int(texture.width, texture.height);
                Object.Destroy(texture);
            }
            width = Sizes[name].x;
            height = Sizes[name].y;
            return pixels;
        }

        /// <summary>The slant of the folds, for the light in the game.</summary>
        public static Texture2D Slant(BannerStyle style)
        {
            Color32[] folds = Asset("banner_" + style.Id, out int width, out int height);
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true, true)
            {
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4
            };
            texture.SetPixels32(ClothPainter.Slant(folds));
            texture.Apply(true, true);
            return texture;
        }
    }
}
