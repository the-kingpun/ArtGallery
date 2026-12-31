using System;

namespace ArtGallery.Core
{
    public enum PathKind { Empty, Web, File, Invalid }

    /// <summary>Reads what the player typed.</summary>
    public static class ImagePath
    {
        /// <summary>
        /// The game's text window turns \n and \t into a line break and a tab, which breaks paths such as D:\new\tree.png.
        /// This puts them back. It also removes the quotes that Windows adds with "Copy as path".
        /// </summary>
        public static string Clean(string text) =>
            (text ?? "").Replace("\r", "").Replace("\n", "\\n").Replace("\t", "\\t").Trim().Trim('"').Trim();

        public static PathKind Kind(string path)
        {
            if (string.IsNullOrEmpty(path)) return PathKind.Empty;
            if (IsWeb(path)) return PathKind.Web;
            if (path.IndexOf("://", StringComparison.Ordinal) >= 0) return PathKind.Invalid;
            bool drive = path.Length > 3 && char.IsLetter(path[0]) && path[1] == ':' && (path[2] == '\\' || path[2] == '/');
            bool share = path.Length > 2 && path.StartsWith("\\\\", StringComparison.Ordinal);
            return drive || share || path[0] == '/' ? PathKind.File : PathKind.Invalid;
        }

        public static bool IsWeb(string path) =>
            Uri.TryCreate(path, UriKind.Absolute, out Uri uri) && uri.Host.Length > 0 &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

        /// <summary>Only the name of the file. Folder names can give away who somebody is, so other players never get them.</summary>
        public static string FileName(string path) => path.Substring(path.LastIndexOfAny(new[] { '\\', '/' }) + 1);
    }
}
