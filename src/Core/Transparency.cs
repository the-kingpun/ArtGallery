namespace ArtGallery.Core
{
    /// <summary>Images with see-through parts.</summary>
    public static class Transparency
    {
        /// <summary>Above this, a pixel counts as solid. Some programs save solid images with 254.</summary>
        public const byte Solid = 250;

        public static bool Has(byte[] alpha)
        {
            foreach (byte a in alpha) if (a < Solid) return true;
            return false;
        }

        /// <summary>
        /// For every pixel that is fully see-through, the place of a visible one nearby whose color it should get. Without
        /// this, the hidden color, often black or white, shows as a line around the visible parts.
        /// </summary>
        /// <param name="reach">How many pixels away to look.</param>
        /// <returns>The same number of places. Pixels that stay as they are have their own place.</returns>
        public static int[] Neighbours(byte[] alpha, int width, int height, int reach)
        {
            var from = new int[alpha.Length];
            // Goes outwards from the visible pixels, one step at a time. Each pixel is in the queue once at most.
            var queue = new int[alpha.Length];
            int end = 0;
            for (int i = 0; i < alpha.Length; i++)
            {
                from[i] = alpha[i] > 0 ? i : -1;
                int x = i % width;
                if (alpha[i] > 0 && (x > 0 && alpha[i - 1] == 0 || x < width - 1 && alpha[i + 1] == 0 ||
                                     i >= width && alpha[i - width] == 0 || i + width < alpha.Length && alpha[i + width] == 0))
                    queue[end++] = i;
            }
            int next = 0;
            for (int step = 0; step < reach && next < end; step++)
                for (int last = end; next < last; next++)
                {
                    int i = queue[next], x = i % width;
                    if (x > 0) Take(i - 1, i);
                    if (x < width - 1) Take(i + 1, i);
                    if (i >= width) Take(i - width, i);
                    if (i + width < alpha.Length) Take(i + width, i);
                }
            for (int i = 0; i < from.Length; i++) if (from[i] < 0) from[i] = i;
            return from;

            void Take(int to, int source)
            {
                if (from[to] >= 0) return;
                from[to] = from[source];
                queue[end++] = to;
            }
        }
    }
}
