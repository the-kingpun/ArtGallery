namespace ArtGallery.Core
{
    /// <summary>The part of an image that is shown, from 0 to 1 on both axes.</summary>
    public struct ImagePart
    {
        public float X, Y, Width, Height;
    }

    /// <summary>What to do with an image that has other proportions than its frame. Frames save the number.</summary>
    public enum FitMode { Crop, Stretch, Matte, ClearMatte }

    public static class ImageFit
    {
        /// <summary>How many there are for frames and banners. Only pictures without a frame have the clear matte, which is the last.</summary>
        public const int Modes = 3, PanelModes = 4;

        /// <summary>The largest size with the image's proportions that fits in the frame, made smaller by some percent.</summary>
        public static void Matte(float imageWidth, float imageHeight, float frameWidth, float frameHeight, float smaller,
            out float width, out float height)
        {
            float scale = System.Math.Min(frameWidth / imageWidth, frameHeight / imageHeight) * (1f - smaller / 100f);
            width = imageWidth * scale;
            height = imageHeight * scale;
        }

        /// <summary>Fills the frame and keeps the proportions. What does not fit is cut off evenly on both sides.</summary>
        public static ImagePart Crop(float imageWidth, float imageHeight, float frameWidth, float frameHeight)
        {
            float image = imageWidth / imageHeight, frame = frameWidth / frameHeight;
            float width = image > frame ? frame / image : 1f, height = image > frame ? 1f : image / frame;
            return new ImagePart { X = (1f - width) / 2f, Y = (1f - height) / 2f, Width = width, Height = height };
        }

        /// <summary>The size an image gets when its long side may not be longer than this. Never larger than before.</summary>
        public static void Limit(ref int width, ref int height, int longest)
        {
            int side = width > height ? width : height;
            if (side <= longest) return;
            width = System.Math.Max(1, (int)System.Math.Round((double)width * longest / side));
            height = System.Math.Max(1, (int)System.Math.Round((double)height * longest / side));
        }
    }
}
