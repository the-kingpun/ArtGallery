using System;
using BepInEx.Configuration;
using UnityEngine;

namespace ArtGallery
{
    internal static class Settings
    {
        public static ConfigEntry<string> BuildCategories { get; private set; }
        public static ConfigEntry<KeyCode> RatioKey { get; private set; }
        public static ConfigEntry<int> LargestImage { get; private set; }
        public static ConfigEntry<int> StoreLimit { get; private set; }
        public static ConfigEntry<bool> SoftEdges { get; private set; }

        public static ConfigEntry<float> MatteMargin { get; private set; }
        public static ConfigEntry<string> MatteColor { get; private set; }

        public static event Action Changed;

        public static void Bind(ConfigFile config)
        {
            BuildCategories = config.Bind("General", "Build menu categories", "Decor", new ConfigDescription(
                "Categories of the build menu that show the pieces of this mod, with commas in between, as in " +
                "Decor, Furniture. A name that is not in the menu yet becomes a new category. Empty for Decor."));
            RatioKey = config.Bind("General", "Ratio key", KeyCode.N,
                "Changes the ratio of a picture frame before it is placed. Together with Shift it goes back.");
            MatteMargin = config.Bind("Matte", "Matte size", 5f, new ConfigDescription(
                "How much smaller than the frame an image with a matte is, in percent. On a server, the server's setting counts.",
                new AcceptableValueRange<float>(0f, 50f), new ConfigurationManagerAttributes { IsAdminOnly = true }));
            MatteColor = config.Bind("Matte", "Default matte color", "F4EFE4", new ConfigDescription(
                "Hex color for the mattes of frames that you place from now on. Frames that are already placed keep their " +
                "color. Every frame can also get its own color with Alt and the Use key."));
            LargestImage = config.Bind("Images", "Largest image size", 2048, new ConfigDescription(
                "Images with a longer side than this, in pixels, are made smaller in memory. Lower it if the game runs out of memory.",
                new AcceptableValueRange<int>(256, 4096)));
            SoftEdges = config.Bind("Images", "Soft transparency", false, new ConfigDescription(
                "For frameless pictures with see-through parts. Off: every pixel is either visible or not, and shadows fall " +
                "on the picture. On: half see-through pixels stay so, but the picture is too bright in the shade."));
            StoreLimit = config.Bind("Images", "Space for shared images", 500, new ConfigDescription(
                "How many MB of images from players a server keeps. After that it takes no new ones. On a server, the server's setting counts.",
                new AcceptableValueRange<int>(10, 10000)));
            config.SettingChanged += (_, __) => Changed?.Invoke();
        }
    }
}
