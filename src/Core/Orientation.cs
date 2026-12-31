namespace ArtGallery.Core
{
    /// <summary>
    /// Cameras and phones often save a photo as the sensor saw it, with a note in the file that says how to turn it. The
    /// game ignores the note.
    /// </summary>
    public static class Orientation
    {
        /// <summary>The number from 1 to 8 that is in the file, or 1 (upright) without one.</summary>
        public static int Read(byte[] d)
        {
            if (d == null || d.Length < 4 || d[0] != 0xFF || d[1] != 0xD8) return 1;
            int i = 2;
            while (i + 10 < d.Length && d[i] == 0xFF)
            {
                int marker = d[i + 1], length = d[i + 2] << 8 | d[i + 3];
                if (marker == 0xDA || marker == 0xD9 || length < 2) return 1;
                if (marker == 0xE1 && d[i + 4] == 'E' && d[i + 5] == 'x' && d[i + 6] == 'i' && d[i + 7] == 'f')
                    return ReadExif(d, i + 10, System.Math.Min(d.Length, i + 2 + length));
                i += 2 + length;
            }
            return 1;
        }

        private static int ReadExif(byte[] d, int start, int end)
        {
            if (start + 8 > end) return 1;
            bool little = d[start] == 'I';
            int Two(int at) => little ? d[at] | d[at + 1] << 8 : d[at] << 8 | d[at + 1];
            long Four(int at) => little ? Two(at) + Two(at + 2) * 65536L : Two(at) * 65536L + Two(at + 2);
            long table = start + Four(start + 4);
            if (table + 2 > end) return 1;
            int count = Two((int)table);
            for (int k = 0; k < count; k++)
            {
                long entry = table + 2 + k * 12L;
                if (entry + 12 > end) return 1;
                if (Two((int)entry) != 0x0112) continue;
                int value = Two((int)entry + 8);
                return value >= 1 && value <= 8 ? value : 1;
            }
            return 1;
        }

        public static bool SwapsSides(int orientation) => orientation >= 5;

        /// <summary>
        /// Turns an image. Rows go from bottom to top, as in Unity. Width and height are those of the image as it is now.
        /// </summary>
        public static T[] Apply<T>(int orientation, T[] pixels, int width, int height)
        {
            if (orientation <= 1 || orientation > 8) return pixels;
            bool swap = SwapsSides(orientation);
            int wide = swap ? height : width, tall = swap ? width : height;
            var turned = new T[pixels.Length];
            for (int row = 0; row < tall; row++)
            for (int x = 0; x < wide; x++)
            {
                // From here on, rows count from the top.
                int y = tall - 1 - row, fromX, fromY;
                switch (orientation)
                {
                    case 2: fromX = width - 1 - x; fromY = y; break;
                    case 3: fromX = width - 1 - x; fromY = height - 1 - y; break;
                    case 4: fromX = x; fromY = height - 1 - y; break;
                    case 5: fromX = y; fromY = x; break;
                    case 6: fromX = y; fromY = height - 1 - x; break;
                    case 7: fromX = width - 1 - y; fromY = height - 1 - x; break;
                    default: fromX = width - 1 - y; fromY = x; break;
                }
                turned[row * wide + x] = pixels[(height - 1 - fromY) * width + fromX];
            }
            return turned;
        }
    }
}
