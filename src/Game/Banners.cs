using System.Collections.Generic;
using System.Linq;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ArtGallery
{
    /// <summary>
    /// Creates the banners. They are copies of the game's own banner and keep its material, whose shader moves the cloth in
    /// the wind and lets players push it aside. The game has no other cloth simulation for banners.
    /// </summary>
    internal static class Banners
    {
        public const string BodyName = "Body", ClothName = "Cloth", ClaspName = "Clasps";
        private const string Vanilla = "piece_banner01", VanillaBeam = "woodbeam", VanillaCloth = "default", TouchName = "Touch";

        private static Material _vanilla, _clasps;
        private static readonly Dictionary<string, Material> Cloths = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();

        public static void Register()
        {
            AddTexts();
            PrefabManager.OnVanillaPrefabsAvailable += Create;
        }

        private static void Create()
        {
            PrefabManager.OnVanillaPrefabsAvailable -= Create;
            foreach (BannerStyle style in BannerStyle.All) Create(style);
            BuildTags.Apply();
        }

        private static void Create(BannerStyle style)
        {
            GameObject prefab = PrefabManager.Instance.CreateClonedPrefab(style.Prefab, Vanilla);
            if (_vanilla == null) _vanilla = prefab.transform.Find(VanillaCloth).GetComponent<MeshRenderer>().sharedMaterial;
            Transform beam = prefab.transform.Find(VanillaBeam);
            for (int i = prefab.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = prefab.transform.GetChild(i);
                if (child != beam || style.Rod > 0f) Object.DestroyImmediate(child.gameObject);
            }
            // It still points at the parts removed above.
            Object.DestroyImmediate(prefab.GetComponent<LODGroup>());

            Transform looks = new GameObject("New") { layer = prefab.layer }.transform;
            looks.SetParent(prefab.transform, false);
            Pieces.AddModel(looks, BodyName, BannerMesh.Finishes.Select(Pieces.Of).ToArray());
            Pieces.AddModel(looks, ClothName, Cloth(style));
            if (style.Clasps != null) Pieces.AddModel(looks, ClaspName, Clasps());
            prefab.AddComponent<BoxCollider>();
            // For aiming at the cloth. Players walk through it, as through the game's own banners.
            var touch = new GameObject(TouchName) { layer = LayerMask.NameToLayer("piece_nonsolid") };
            touch.transform.SetParent(prefab.transform, false);
            touch.AddComponent<BoxCollider>();

            // Lets Infinity Hammer change the size, and saves it with the piece.
            prefab.GetComponent<ZNetView>().m_syncInitialScale = true;
            prefab.AddComponent<Banner>().StyleId = style.Id;
            SetUp(prefab, style, false, true);

            var config = new PieceConfig
            {
                Name = "$artgallery_banner_" + style.Id,
                Description = "$artgallery_banner_" + style.Id + "_desc",
                PieceTable = "Hammer",
                Category = "Misc",
                CraftingStation = "piece_workbench",
                Icon = Pieces.Icon("piece_banner_" + style.Id + ".png"),
                Requirements = new[] { new RequirementConfig("FineWood", 2, 0, true), new RequirementConfig("LeatherScraps", 6, 0, true) }
            };
            PieceManager.Instance.AddPiece(new CustomPiece(prefab, false, config));
            BuildTags.Pieces.Add(prefab.GetComponent<Piece>());
        }

        /// <summary>The cloth of a banner without an image, in its first color. Banners show it until their own picture is ready.</summary>
        public static Material Cloth(BannerStyle style)
        {
            if (Cloths.TryGetValue(style.Id, out Material material) && material) return material;
            Cloths[style.Id] = material = new Material(_vanilla) { name = "ArtGallery_cloth_" + style.Id, color = Color.white };
            // Keeps the cloth still on the rod. Below it, the wind moves it as much as the game's banners.
            material.SetFloat("_UV2Height", 1f);
            // The folds are already painted on the cloth. This lets the light play over them.
            material.SetFloat("_BumpScale", 0.5f);
            material.mainTextureScale = Vector2.one;
            material.mainTextureOffset = Vector2.zero;
            if (GUIManager.IsHeadless()) return material;
            material.SetTexture("_BumpMap", ClothImage.Slant(style));
            ClothImage blank = ClothImage.Take(style, null, Core.FitMode.Crop, style.Color, Vector2.one);
            Plugin.Instance.StartCoroutine(Fill(material, blank));
            return material;
        }

        private static System.Collections.IEnumerator Fill(Material material, ClothImage blank)
        {
            while (blank.Texture == null) yield return null;
            material.mainTexture = blank.Texture;
        }

        /// <summary>Metal that uses the material of the cloth, so that it moves along.</summary>
        private static Material Clasps()
        {
            if (_clasps) return _clasps;
            _clasps = new Material(_vanilla) { name = "ArtGallery_clasps", color = Color.white, mainTexture = Pieces.Of(Finish.Gold).mainTexture };
            _clasps.SetTexture("_BumpMap", null);
            _clasps.SetFloat("_UV2Height", 1f);
            _clasps.SetFloat("_Metallic", 0.3f);
            _clasps.SetFloat("_Glossiness", 0.15f);
            return _clasps;
        }

        /// <param name="touch">Whether the cloth can be aimed at. Not in the preview, where it could stop the rod from reaching the wall.</param>
        public static void SetUp(GameObject piece, BannerStyle style, bool pole, bool touch)
        {
            Vector3 rod = BannerMesh.RodAt(style, pole);
            // On a pole it stands on the ground. The game's banners cannot be placed there.
            piece.GetComponent<Piece>().m_notOnFloor = !pole;

            Transform beam = piece.transform.Find(VanillaBeam);
            if (beam != null)
            {
                // The game's banner is sideways, and frames face the other way.
                beam.localRotation = Quaternion.identity;
                beam.localPosition = rod;
            }
            var box = piece.GetComponent<BoxCollider>();
            if (pole)
            {
                box.center = new Vector3(0f, rod.y / 2f, 0f);
                box.size = new Vector3(BannerMesh.Pole * 2f, rod.y, BannerMesh.Pole * 2f);
            }
            else
            {
                float top = style.Rod > 0f ? style.Rod + style.CrestHeight * 0.9f : 0.1f, half = style.Rod > 0f ? style.Rod : 0.1f;
                box.center = new Vector3(0f, (top - half) / 2f, (BannerMesh.Wall - half) / 2f);
                box.size = new Vector3(style.Reach * 2f, top + half, BannerMesh.Wall + half);
            }
            Transform cloth = piece.transform.Find(TouchName);
            cloth.localPosition = rod;
            var area = cloth.GetComponent<BoxCollider>();
            area.center = new Vector3(0f, (style.Top + style.Bottom) / 2f, -style.Front);
            area.size = new Vector3(style.Width, style.Top - style.Bottom, 0.1f);
            area.enabled = touch;

            if (GUIManager.IsHeadless()) return;
            Set(piece, style, BodyName, Vector3.zero, style.Id + (pole ? "/pole" : "/wall"), () => BannerMesh.Body(style, pole), false);
            Set(piece, style, ClothName, rod, style.Id + "/cloth", () => BannerMesh.Cloth(style), true);
            if (style.Clasps != null) Set(piece, style, ClaspName, rod, style.Id + "/clasps", () => BannerMesh.Clasps(style), true);
        }

        private static void Set(GameObject piece, BannerStyle style, string part, Vector3 at, string key, System.Func<MeshData> make, bool moves)
        {
            GameObject child = Pieces.Child(piece, part);
            child.transform.localPosition = at;
            if (!Meshes.TryGetValue(key, out Mesh mesh) || !mesh)
            {
                MeshData data = make();
                Meshes[key] = mesh = data.ToMesh("ArtGallery/banner/" + key);
                if (moves)
                {
                    mesh.SetUVs(1, data.Vertices.Select(v => new Vector2(0f, BannerMesh.Hang(style, v.y))).ToList());
                    // Room for the wind and for players who push it, so that it does not vanish at the edge of the screen.
                    Bounds bounds = mesh.bounds;
                    bounds.Expand(1f);
                    mesh.bounds = bounds;
                }
            }
            child.GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        private static void AddTexts()
        {
            string key = " Press " + Settings.RatioKey.Value + " to hang it on a wall or put it on a pole.";
            LocalizationManager.Instance.GetLocalization().AddTranslation("English", new Dictionary<string, string>
            {
                { "artgallery_banner_classic", "Custom Banner" },
                { "artgallery_banner_classic_desc", "The size and shape of a common banner, with an image of your choice." + key },
                { "artgallery_banner_straight", "Straight Custom Banner" },
                { "artgallery_banner_straight_desc", "Whole cloth without a point, for an image of your choice." + key },
                { "artgallery_banner_tattered", "Tattered Custom Banner" },
                { "artgallery_banner_tattered_desc", "It has seen many battles. Shows an image of your choice." + key },
                { "artgallery_banner_swallowtail", "Horned Custom Banner" },
                { "artgallery_banner_swallowtail_desc", "Torn cloth with two tails under golden horns, with an image of your choice." + key },
                { "artgallery_on_wall", "On a wall" },
                { "artgallery_on_pole", "On a pole" },
                { "artgallery_change_stand", "Wall or pole" },
                { "artgallery_fit_whole", "Whole image" },
                { "artgallery_cloth_color", "Cloth color" },
                { "artgallery_cloth_color_topic", "Cloth color as a hex code, such as 8E1C12. Empty for the first color." }
            });
        }
    }
}
