using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Jotunn.Utils;

namespace ArtGallery
{
    [BepInPlugin(Guid, Name, Version)]
    [BepInDependency(Jotunn.Main.ModGuid)]
    // Not needed, but when it is there, load after it.
    [BepInDependency("infinity_hammer", BepInDependency.DependencyFlags.SoftDependency)]
    [NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Minor)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "kingpun.artgallery";
        public const string Name = "Art Gallery";
        public const string Version = "1.0.0";

        public static Plugin Instance { get; private set; }
        public static ManualLogSource Log { get; private set; }
        private Harmony _harmony;

        private void Awake()
        {
            Instance = this;
            Log = Logger;
            Settings.Bind(Config);
            ImageStore.Register();
            Pieces.Register();
            Banners.Register();
            InvokeRepeating(nameof(StepLights), Marquee.Interval, Marquee.Interval);
            _harmony = new Harmony(Guid);
            _harmony.PatchAll(typeof(BuildTags));
            _harmony.PatchAll(typeof(RatioChoice));
        }

        private void StepLights() => Marquee.Step();

        private void OnDestroy() => _harmony?.UnpatchSelf();
    }
}
