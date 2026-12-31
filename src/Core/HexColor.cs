namespace ArtGallery.Core
{
    /// <summary>Colors as six hex digits, such as F4EFE4.</summary>
    public static class HexColor
    {
        /// <summary>Accepts RRGGBB and the short form RGB, with or without a # in front. Returns null for anything else.</summary>
        public static string Parse(string text)
        {
            string hex = (text ?? "").Trim().TrimStart('#').ToUpperInvariant();
            foreach (char c in hex)
                if (!(c >= '0' && c <= '9' || c >= 'A' && c <= 'F')) return null;
            if (hex.Length == 3) hex = new string(new[] { hex[0], hex[0], hex[1], hex[1], hex[2], hex[2] });
            return hex.Length == 6 ? hex : null;
        }

        public static void Split(string hex, out byte r, out byte g, out byte b)
        {
            int value = System.Convert.ToInt32(hex, 16);
            r = (byte)(value >> 16);
            g = (byte)(value >> 8);
            b = (byte)value;
        }

        /// <summary>
        /// The color of the cut edge of a matte: a little darker for light colors and lighter for dark ones, so that the
        /// edge can be seen in any light.
        /// </summary>
        public static string Edge(string hex)
        {
            Split(hex, out byte r, out byte g, out byte b);
            bool light = 0.299f * r + 0.587f * g + 0.114f * b > 140f;
            byte Change(byte c) => (byte)(light ? c * 0.8f : c + (255 - c) * 0.35f);
            return Change(r).ToString("X2") + Change(g).ToString("X2") + Change(b).ToString("X2");
        }
    }
}
