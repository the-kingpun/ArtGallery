using System;
using System.Security.Cryptography;
using System.Text;

namespace ArtGallery.Core
{
    /// <summary>
    /// Looks at the bytes of an image without decoding it. A tiny file can claim a huge size and use up all memory, so the
    /// size is checked before the game opens the image.
    /// </summary>
    public static class ImageData
    {
        public static bool ReadSize(byte[] data, out int width, out int height)
        {
            width = height = 0;
            if (data == null) return false;
            return (IsPng(data) ? ReadPng(data, out width, out height) : ReadJpg(data, out width, out height)) && width > 0 && height > 0;
        }

        private static bool IsPng(byte[] d) => d.Length > 24 && d[0] == 0x89 && d[1] == 'P' && d[2] == 'N' && d[3] == 'G';

        private static bool ReadPng(byte[] d, out int width, out int height)
        {
            width = d[16] << 24 | d[17] << 16 | d[18] << 8 | d[19];
            height = d[20] << 24 | d[21] << 16 | d[22] << 8 | d[23];
            return true;
        }

        private static bool ReadJpg(byte[] d, out int width, out int height)
        {
            width = height = 0;
            if (d.Length < 4 || d[0] != 0xFF || d[1] != 0xD8) return false;
            int i = 2;
            while (i + 9 < d.Length)
            {
                if (d[i] != 0xFF) return false;
                int marker = d[i + 1];
                if (marker == 0xFF) { i++; continue; }
                // Markers without content
                if (marker == 0x01 || marker >= 0xD0 && marker <= 0xD8) { i += 2; continue; }
                bool frame = marker >= 0xC0 && marker <= 0xCF && marker != 0xC4 && marker != 0xC8 && marker != 0xCC;
                if (frame)
                {
                    height = d[i + 5] << 8 | d[i + 6];
                    width = d[i + 7] << 8 | d[i + 8];
                    return true;
                }
                if (marker == 0xD9 || marker == 0xDA) return false;
                int length = d[i + 2] << 8 | d[i + 3];
                if (length < 2) return false;
                i += 2 + length;
            }
            return false;
        }

        private const int HashLength = 32;

        /// <summary>A name for an image that only depends on its content.</summary>
        public static string Hash(byte[] data)
        {
            using (SHA256 sha = SHA256.Create())
            {
                var text = new StringBuilder();
                byte[] hash = sha.ComputeHash(data);
                for (int i = 0; i < HashLength / 2; i++) text.Append(hash[i].ToString("x2"));
                return text.ToString();
            }
        }

        /// <summary>Hashes from other players become file names, so nothing else may get through.</summary>
        public static bool IsHash(string text)
        {
            if (text == null || text.Length != HashLength) return false;
            foreach (char c in text)
                if (!(c >= '0' && c <= '9' || c >= 'a' && c <= 'f')) return false;
            return true;
        }
    }
}
