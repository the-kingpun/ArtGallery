using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArtGallery.Core;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ArtGallery
{
    /// <summary>
    /// Shares images from files with the other players. The server keeps a small copy of each, and players ask it for the
    /// ones they do not have. A path that another player typed is never opened here: it could point to a private file, or
    /// make Windows send the player's login name to a foreign computer.
    /// </summary>
    internal static class ImageStore
    {
        /// <summary>A copy of 1024 x 1024 pixels is far below this.</summary>
        private const int LargestCopy = 4 * 1024 * 1024;
        private const float AskInterval = 15f;

        private const byte Want = 1, Image = 2, WhoHas = 3;

        private static CustomRPC _rpc;
        private static long _used = -1;
        /// <summary>On the server: players who wait for an image that is not here yet.</summary>
        private static readonly Dictionary<string, HashSet<long>> Waiting = new Dictionary<string, HashSet<long>>();
        private static readonly Dictionary<string, float> Asked = new Dictionary<string, float>();

        private static bool IsServer => ZNet.instance != null && ZNet.instance.IsServer();
        // Beside the worlds, because this must survive as long as they do.
        private static string Folder => Path.Combine(Utils.GetSaveDataPath(FileHelpers.FileSource.Local), "ArtGallery");
        private static readonly string[] Endings = { ".jpg", ".png" };

        /// <summary>The file with a copy, or null.</summary>
        private static string FileOf(string hash) => Endings.Select(e => Path.Combine(Folder, hash + e)).FirstOrDefault(File.Exists);

        public static void Register() => _rpc = NetworkManager.Instance.AddRPC("ArtGallery_Images", OnServer, OnClient);

        public static bool Has(string hash) => ImageData.IsHash(hash) && FileOf(hash) != null;

        public static byte[] Read(string hash)
        {
            if (!Has(hash)) return null;
            try
            {
                string file = FileOf(hash);
                byte[] data = File.ReadAllBytes(file);
                if (ImageData.Hash(data) == hash) return data;
                Plugin.Log.LogWarning("The shared image " + hash + " is damaged and will be fetched again.");
                File.Delete(file);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Plugin.Log.LogWarning("Could not read a shared image. " + e.Message);
            }
            return null;
        }

        private static bool Write(string hash, byte[] data)
        {
            if (Has(hash)) return true;
            try
            {
                Directory.CreateDirectory(Folder);
                // The first byte of every JPG is FF.
                string file = Path.Combine(Folder, hash + (data[0] == 0xFF ? ".jpg" : ".png")), part = file + ".part";
                File.WriteAllBytes(part, data);
                File.Move(part, file);
                if (_used >= 0) _used += data.Length;
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Plugin.Log.LogWarning("Could not save a shared image. " + e.Message);
                return false;
            }
        }

        /// <summary>Keeps the copy of an image that this player chose, and gives it to the server.</summary>
        public static bool Share(string hash, byte[] copy, string path)
        {
            if (!Write(hash, copy)) return false;
            Remember(hash, path);
            if (IsServer) Deliver(hash, copy);
            else SendToServer(Image, hash, copy);
            return true;
        }

        public static void Request(string hash)
        {
            if (IsServer) AskPlayers(hash);
            else SendToServer(Want, hash);
        }

        private static ZPackage Pack(byte kind, string hash, byte[] data)
        {
            var package = new ZPackage();
            package.Write(kind);
            package.Write(hash);
            if (data != null) package.Write(data);
            return package;
        }

        private static void SendToServer(byte kind, string hash, byte[] data = null)
        {
            if (ZNet.instance != null && ZRoutedRpc.instance != null)
                _rpc.SendPackage(ZRoutedRpc.instance.GetServerPeerID(), Pack(kind, hash, data));
        }

        private static bool IsValid(string hash, byte[] data) =>
            data.Length <= LargestCopy && ImageData.Hash(data) == hash &&
            ImageData.ReadSize(data, out int width, out int height) && Math.Max(width, height) <= ImageLoader.CopySize;

        private static IEnumerator OnServer(long sender, ZPackage package)
        {
            byte kind = package.ReadByte();
            string hash = package.ReadString();
            if (!ImageData.IsHash(hash)) yield break;
            if (kind == Want)
            {
                byte[] data = Read(hash);
                if (data != null)
                {
                    _rpc.SendPackage(sender, Pack(Image, hash, data));
                    yield break;
                }
                if (!Waiting.TryGetValue(hash, out HashSet<long> players)) Waiting[hash] = players = new HashSet<long>();
                players.Add(sender);
                AskPlayers(hash);
            }
            else if (kind == Image)
            {
                byte[] data = package.ReadByteArray();
                if (!IsValid(hash, data))
                {
                    Plugin.Log.LogWarning("Refused an image from a player. It is damaged, too large or not an image.");
                    yield break;
                }
                if (!Has(hash) && Used() + data.Length > Settings.StoreLimit.Value * 1024L * 1024L)
                {
                    Plugin.Log.LogWarning("Refused an image from a player. The space for shared images is full, see the settings.");
                    yield break;
                }
                if (Write(hash, data)) Deliver(hash, data);
            }
        }

        private static long Used()
        {
            if (_used < 0) _used = Directory.Exists(Folder) ? new DirectoryInfo(Folder).GetFiles().Where(f => Endings.Contains(f.Extension)).Sum(f => f.Length) : 0;
            return _used;
        }

        private static void Deliver(string hash, byte[] data)
        {
            if (!Waiting.TryGetValue(hash, out HashSet<long> players)) return;
            Waiting.Remove(hash);
            foreach (long player in players) _rpc.SendPackage(player, Pack(Image, hash, data));
        }

        /// <summary>The server lacks an image, perhaps because the world was moved here. Someone may still have it.</summary>
        private static void AskPlayers(string hash)
        {
            float now = Time.realtimeSinceStartup;
            if (Asked.TryGetValue(hash, out float last) && now - last < AskInterval) return;
            Asked[hash] = now;
            if (ZNet.instance.GetPeers().Count > 0) _rpc.SendPackage(ZNet.instance.GetPeers(), Pack(WhoHas, hash, null));
        }

        private static IEnumerator OnClient(long sender, ZPackage package)
        {
            if (sender != ZRoutedRpc.instance.GetServerPeerID()) yield break;
            byte kind = package.ReadByte();
            string hash = package.ReadString();
            if (!ImageData.IsHash(hash)) yield break;
            if (kind == WhoHas)
            {
                byte[] mine = Read(hash);
                if (mine != null) SendToServer(Image, hash, mine);
            }
            else if (kind == Image)
            {
                byte[] data = package.ReadByteArray();
                if (IsValid(hash, data)) Write(hash, data);
            }
        }

        // Which file this player chose for which copy. This stays on this computer.

        private sealed class Original
        {
            public string Path;
            public long Length, Time;
        }

        private static Dictionary<string, Original> _originals;
        private static string OriginalsFile => Path.Combine(Folder, "my_files.txt");

        private static Dictionary<string, Original> Originals
        {
            get
            {
                if (_originals != null) return _originals;
                _originals = new Dictionary<string, Original>();
                try
                {
                    if (File.Exists(OriginalsFile))
                        foreach (string line in File.ReadAllLines(OriginalsFile))
                        {
                            string[] part = line.Split(new[] { '\t' }, 4);
                            if (part.Length == 4 && long.TryParse(part[1], out long length) && long.TryParse(part[2], out long time))
                                _originals[part[0]] = new Original { Length = length, Time = time, Path = part[3] };
                        }
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    Plugin.Log.LogWarning("Could not read the list of your images. " + e.Message);
                }
                return _originals;
            }
        }

        private static void Remember(string hash, string path)
        {
            try
            {
                var info = new FileInfo(path);
                Originals[hash] = new Original { Length = info.Length, Time = info.LastWriteTimeUtc.Ticks, Path = path };
                File.WriteAllLines(OriginalsFile, Originals.Select(o => $"{o.Key}\t{o.Value.Length}\t{o.Value.Time}\t{o.Value.Path}"));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Plugin.Log.LogWarning("Could not save the list of your images. " + e.Message);
            }
        }

        /// <summary>The path this player typed for a copy, or null.</summary>
        public static string PathOf(string hash) => Originals.TryGetValue(hash, out Original original) ? original.Path : null;

        /// <summary>Same, but only when the file can be read and is what it was. Network folders are not checked here, they could be slow.</summary>
        public static string UnchangedPathOf(string hash)
        {
            if (!Originals.TryGetValue(hash, out Original original) || original.Path.StartsWith("\\\\", StringComparison.Ordinal)) return null;
            try
            {
                var info = new FileInfo(original.Path);
                return info.Exists && info.Length == original.Length && info.LastWriteTimeUtc.Ticks == original.Time ? original.Path : null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return null;
            }
        }
    }
}
