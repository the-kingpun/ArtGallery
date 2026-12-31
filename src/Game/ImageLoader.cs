using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using ArtGallery.Core;
using Jotunn.Utils;
using UnityEngine;
using UnityEngine.Networking;
using Object = UnityEngine.Object;

namespace ArtGallery
{
    /// <summary>An image in memory. Frames with the same image share it.</summary>
    internal sealed class SharedImage
    {
        public string Key;
        /// <summary>Without see-through parts. They have the color of an empty canvas.</summary>
        public Texture2D Texture;
        /// <summary>The same image with its see-through parts, or null when it has none.</summary>
        public Texture2D Clear;
        public string Problem;
        public bool Loading = true;
        public int Users;
    }

    internal static class ImageLoader
    {
        /// <summary>Longest side of the copy that other players get, in pixels.</summary>
        public const int CopySize = 1024;
        private const int CopyQuality = 90;
        private const int LargestPng = 2 * 1024 * 1024;
        private const int LargestFile = 64 * 1024 * 1024;
        private const int LongestSide = 16384;
        private const long MostPixels = 50_000_000;
        private const int DownloadSeconds = 60;

        private static readonly Dictionary<string, SharedImage> Images = new Dictionary<string, SharedImage>();

        /// <param name="key">A web address, or the hash of a shared copy.</param>
        public static SharedImage Take(string key)
        {
            if (!Images.TryGetValue(key, out SharedImage image) || image.Problem != null)
            {
                image = new SharedImage { Key = key };
                Images[key] = image;
                Plugin.Instance.StartCoroutine(Load(image));
            }
            image.Users++;
            return image;
        }

        public static void Release(SharedImage image)
        {
            if (image == null || --image.Users > 0) return;
            if (Images.TryGetValue(image.Key, out SharedImage current) && current == image) Images.Remove(image.Key);
            if (image.Texture != null) Object.Destroy(image.Texture);
            if (image.Clear != null) Object.Destroy(image.Clear);
        }

        private static IEnumerator Load(SharedImage image)
        {
            var file = new Result();
            if (ImageData.IsHash(image.Key)) yield return ReadShared(image.Key, file);
            else yield return Download(image.Key, file);

            if (image.Users > 0 && file.Problem == null)
            {
                Texture2D texture = Decode(file.Data, Settings.LargestImage.Value, out Color32[] pixels, out byte[] alpha);
                if (texture == null) file.Problem = "$artgallery_not_image";
                else if (alpha == null) image.Texture = Finish(texture);
                else
                {
                    image.Texture = Finish(Copy(texture, Flatten(pixels)));
                    // Far beyond the edges, for the smaller versions of the texture that are used at a distance.
                    int[] from = Transparency.Neighbours(alpha, texture.width, texture.height, 64);
                    var filled = new Color32[pixels.Length];
                    for (int i = 0; i < filled.Length; i++)
                    {
                        filled[i] = pixels[from[i]];
                        filled[i].a = pixels[i].a;
                    }
                    texture.SetPixels32(filled);
                    image.Clear = Finish(texture);
                }
            }
            image.Problem = file.Problem;
            image.Loading = false;
        }

        private sealed class Result
        {
            public byte[] Data;
            public string Problem;
        }

        private static IEnumerator ReadShared(string hash, Result result)
        {
            // The player who chose the image sees the original, as long as the file is still the same.
            string original = ImageStore.UnchangedPathOf(hash);
            if (original != null)
            {
                yield return ReadFile(original, result);
                if (result.Problem == null) yield break;
                result.Problem = null;
            }
            for (int attempt = 0; attempt < 3 && !ImageStore.Has(hash); attempt++)
            {
                ImageStore.Request(hash);
                for (float end = Time.realtimeSinceStartup + 20f; Time.realtimeSinceStartup < end && !ImageStore.Has(hash);)
                    yield return new WaitForSecondsRealtime(0.25f);
            }
            result.Data = ImageStore.Read(hash);
            result.Problem = result.Data == null ? "$artgallery_not_shared" : Check(result.Data);
        }

        private static IEnumerator ReadFile(string path, Result result)
        {
            // A network folder can take many seconds to answer, so this must not hold up the game.
            Task<byte[]> task = Task.Run(() =>
            {
                var info = new FileInfo(path);
                if (!info.Exists) throw new FileNotFoundException();
                return info.Length > LargestFile ? null : File.ReadAllBytes(path);
            });
            while (!task.IsCompleted) yield return null;
            if (task.IsFaulted)
            {
                Exception e = task.Exception.GetBaseException();
                Plugin.Log.LogWarning("Could not read an image file. " + e.GetType().Name + ": " + e.Message);
                result.Problem = e is FileNotFoundException || e is DirectoryNotFoundException ? "$artgallery_no_file" : "$artgallery_unreadable";
                yield break;
            }
            result.Data = task.Result;
            result.Problem = result.Data == null ? "$artgallery_too_large" : Check(result.Data);
        }

        private static IEnumerator Download(string address, Result result)
        {
            using (UnityWebRequest request = UnityWebRequest.Get(address))
            {
                request.timeout = DownloadSeconds;
                request.SendWebRequest();
                while (!request.isDone)
                {
                    if (request.downloadedBytes > LargestFile)
                    {
                        request.Abort();
                        result.Problem = "$artgallery_too_large";
                        yield break;
                    }
                    yield return null;
                }
                if (request.result != UnityWebRequest.Result.Success)
                {
                    Plugin.Log.LogWarning("Could not download an image. " + request.error);
                    result.Problem = "$artgallery_no_download";
                    yield break;
                }
                result.Data = request.downloadHandler.data;
                result.Problem = Check(result.Data);
            }
        }

        private static string Check(byte[] data)
        {
            if (!ImageData.ReadSize(data, out int width, out int height)) return "$artgallery_not_image";
            return width > LongestSide || height > LongestSide || (long)width * height > MostPixels ? "$artgallery_too_large" : null;
        }

        /// <summary>
        /// Makes a small copy of a file and sends it to the server. It is always a new file, because the original can contain
        /// the place where a photo was taken. It is a JPG, or a PNG when the image has see-through parts.
        /// </summary>
        /// <param name="done">Gets the hash of the copy, or a problem.</param>
        public static void Share(string path, Action<string, string> done) => Plugin.Instance.StartCoroutine(ShareRoutine(path, done));

        private static IEnumerator ShareRoutine(string path, Action<string, string> done)
        {
            var file = new Result();
            yield return ReadFile(path, file);
            if (file.Problem != null)
            {
                done(null, file.Problem);
                yield break;
            }
            byte[] copy = null;
            // A PNG of a photo can be large. A smaller picture is better than one that the server refuses.
            for (int size = CopySize; size >= CopySize / 4 && (copy == null || copy.Length > LargestPng); size /= 2)
            {
                Texture2D texture = Decode(file.Data, size, out Color32[] pixels, out byte[] alpha);
                if (texture == null)
                {
                    done(null, "$artgallery_not_image");
                    yield break;
                }
                if (alpha != null)
                {
                    // Hidden colors would only make the file larger.
                    for (int i = 0; i < pixels.Length; i++) if (pixels[i].a == 0) pixels[i] = default;
                    texture.SetPixels32(pixels);
                }
                copy = alpha != null ? texture.EncodeToPNG() : texture.EncodeToJPG(CopyQuality);
                Object.Destroy(texture);
                if (alpha == null) break;
            }
            string hash = ImageData.Hash(copy);
            if (!ImageStore.Share(hash, copy, path))
            {
                done(null, "$artgallery_no_space");
                yield break;
            }
            done(hash, null);
        }

        private static readonly Color32 Background = new Color32(236, 230, 216, 255);

        private static Color32[] Flatten(Color32[] pixels)
        {
            var flat = new Color32[pixels.Length];
            for (int i = 0; i < flat.Length; i++)
            {
                flat[i] = Color32.Lerp(Background, pixels[i], pixels[i].a / 255f);
                flat[i].a = 255;
            }
            return flat;
        }

        private static Texture2D NewTexture(int width, int height) => new Texture2D(width, height, TextureFormat.RGBA32, true)
        {
            wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 8
        };

        private static Texture2D Copy(Texture2D texture, Color32[] pixels)
        {
            Texture2D copy = NewTexture(texture.width, texture.height);
            copy.SetPixels32(pixels);
            return copy;
        }

        /// <summary>Moves a texture to the graphics card.</summary>
        private static Texture2D Finish(Texture2D texture)
        {
            texture.Apply(true, true);
            return texture;
        }

        /// <summary>Turns a file into a texture that is not larger than allowed and is the right way up.</summary>
        /// <param name="alpha">Null when the image has no see-through parts.</param>
        private static Texture2D Decode(byte[] data, int longest, out Color32[] pixels, out byte[] alpha)
        {
            pixels = null;
            alpha = null;
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear };
            if (!AssetUtils.LoadImage(source, data))
            {
                Object.Destroy(source);
                return null;
            }
            int width = source.width, height = source.height;
            ImageFit.Limit(ref width, ref height, longest);
            RenderTexture target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture before = RenderTexture.active;
            Graphics.Blit(source, target);
            RenderTexture.active = target;
            Texture2D texture = NewTexture(width, height);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(source);

            int orientation = Orientation.Read(data);
            pixels = Orientation.Apply(orientation, texture.GetPixels32(), width, height);
            if (Orientation.SwapsSides(orientation)) texture.Reinitialize(height, width, TextureFormat.RGBA32, true);
            if (orientation > 1) texture.SetPixels32(pixels);
            var see = new byte[pixels.Length];
            for (int i = 0; i < see.Length; i++) see[i] = pixels[i].a;
            if (Transparency.Has(see)) alpha = see;
            return texture;
        }
    }
}
