namespace ArtGallery.Core
{
    /// <summary>The part of an image that is shown, from 0 to 1 on both axes.</summary>
    public struct ImagePart
    {
        public float X, Y, Width, Height;
    }

    public static class ImageFit
    {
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
