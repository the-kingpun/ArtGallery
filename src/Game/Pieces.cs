using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArtGallery.Core;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using Jotunn.Utils;
using UnityEngine;

namespace ArtGallery
{
    /// <summary>Creates the building pieces.</summary>
    internal static class Pieces
    {
        /// <summary>Snap points of panels: corners, middles of the sides, and the center. X and Y are from -1 to 1.</summary>
        private static readonly (string Name, int X, int Y)[] SnapPoints =
        {
            ("Center", 0, 0), ("Top left", -1, 1), ("Top", 0, 1), ("Top right", 1, 1), ("Right", 1, 0),
            ("Bottom right", 1, -1), ("Bottom", 0, -1), ("Bottom left", -1, -1), ("Left", -1, 0)
        };

        private static readonly Dictionary<Finish, Material> Finishes = new Dictionary<Finish, Material>();
        /// <summary>For frames without an image.</summary>
        public static Material Canvas { get; private set; }
        internal static Material Of(Finish finish) => Finishes[finish];

        public static void Register()
        {
            AddTexts();
            PrefabManager.OnVanillaPrefabsAvailable += Create;
            PrefabManager.OnPrefabsRegistered += UseStandardShader;
            Settings.Changed += BuildTags.Apply;
        }

        public static bool Contains(Piece piece) => piece != null && piece.GetComponent<PictureFrame>() != null;

        private static void Create()
        {
            PrefabManager.OnVanillaPrefabsAvailable -= Create;
            foreach (FrameStyle style in FrameStyle.All) Create(style);
            BuildTags.Apply();
        }

        private static void Create(FrameStyle style)
        {
            // Copies a vanilla piece for its build, damage and network behaviour, and strips its looks.
            GameObject prefab = PrefabManager.Instance.CreateClonedPrefab(style.Prefab, "woodwall");
            if (Canvas == null)
            {
                Material source = prefab.GetComponentInChildren<MeshRenderer>(true).sharedMaterial;
                foreach (Finish finish in Finish.All)
                    Finishes[finish] = new Material(source) { name = "ArtGallery_" + finish.Texture, mainTexture = Texture(finish.Texture + ".png") };
                Canvas = new Material(source) { name = "ArtGallery_canvas", mainTexture = Solid(new Color32(236, 230, 216, 255)) };
            }
            for (int i = prefab.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(prefab.transform.GetChild(i).gameObject);
            foreach (Component c in prefab.GetComponents<Component>())
                if (c is Collider || c is Renderer || c is MeshFilter || c is LODGroup) Object.DestroyImmediate(c);

            Transform looks = new GameObject("New") { layer = prefab.layer }.transform;
            looks.SetParent(prefab.transform, false);
            AddModel(looks, PictureFrame.BodyName, style.Finishes.Select(f => Finishes[f]).ToArray());
            AddModel(looks, PictureFrame.PictureName, Canvas);
            AddModel(looks, PictureFrame.MatteName, Canvas);
            AddModel(looks, PictureFrame.BevelName, Canvas);
            if (style.Desktop) AddModel(looks, PictureFrame.StandName, Finishes[Finish.Card]);
            if (style.Round > 0f) Marquee.Prepare(prefab, looks);
            prefab.AddComponent<BoxCollider>();
            // Not for frames: the snap points of walls are inside the wall, and would pull the frame in.
            foreach (var point in style.Mouldings == null ? SnapPoints : new (string Name, int X, int Y)[0])
            {
                var snap = new GameObject(point.Name) { tag = "snappoint" };
                snap.transform.SetParent(prefab.transform, false);
                snap.SetActive(false);
            }

            var wear = prefab.GetComponent<WearNTear>();
            wear.m_new = wear.m_worn = wear.m_broken = looks.gameObject;
            wear.m_noRoofWear = false;
            wear.m_noSupportWear = false;
            // These still pointed at the parts removed above.
            wear.m_autoCreateFragments = false;
            wear.m_fragmentRoots = new GameObject[0];
            var piece = prefab.GetComponent<Piece>();
            piece.m_groundPiece = false;
            piece.m_groundOnly = false;
            // The game then moves the piece until it touches the surface, so frames hang on walls and not inside them.
            piece.m_clipEverything = false;
            // Lets Infinity Hammer change the size, and saves it with the piece.
            prefab.GetComponent<ZNetView>().m_syncInitialScale = true;

            (style.Round > 0f ? prefab.AddComponent<Marquee>() : prefab.AddComponent<PictureFrame>()).StyleId = style.Id;
            SetSize(prefab, style, style.Shapes[0]);
            if (!GUIManager.IsHeadless()) SetModel(prefab, style, style.Shapes[0]);

            var config = new PieceConfig
            {
                Name = "$artgallery_" + style.Id,
                Description = "$artgallery_" + style.Id + "_desc",
                PieceTable = "Hammer",
                Category = "Misc",
                CraftingStation = "piece_workbench",
                Icon = Icon("piece_" + style.Id + ".png"),
                Requirements = new[] { new RequirementConfig(style.Material, style.Amount, 0, true) }
            };
            PieceManager.Instance.AddPiece(new CustomPiece(prefab, false, config));
            BuildTags.Pieces.Add(piece);
        }

        internal static void AddModel(Transform parent, string name, params Material[] materials)
        {
            var part = new GameObject(name) { layer = parent.gameObject.layer };
            part.transform.SetParent(parent, false);
            part.AddComponent<MeshFilter>();
            part.AddComponent<MeshRenderer>().sharedMaterials = materials;
        }

        public static GameObject Child(GameObject piece, string name) => piece.transform.Find("New/" + name).gameObject;

        private static readonly Dictionary<string, Material> Colors = new Dictionary<string, Material>();

        /// <summary>A plain material. The colors are shared by all frames.</summary>
        /// <param name="hex">Six hex digits.</param>
        public static Material Plain(string hex)
        {
            if (Colors.TryGetValue(hex, out Material material) && material) return material;
            HexColor.Split(hex, out byte r, out byte g, out byte b);
            return Colors[hex] = new Material(Canvas) { mainTexture = Solid(new Color32(r, g, b, 255)) };
        }

        public static void SetModel(GameObject piece, FrameStyle style, Shape shape)
        {
            Child(piece, PictureFrame.BodyName).GetComponent<MeshFilter>().sharedMesh = FrameMesh.Body(style, shape);
            Child(piece, PictureFrame.PictureName).GetComponent<MeshFilter>().sharedMesh = FrameMesh.Picture(style, shape);
            Child(piece, PictureFrame.MatteName).GetComponent<MeshFilter>().sharedMesh = null;
            Child(piece, PictureFrame.BevelName).GetComponent<MeshFilter>().sharedMesh = null;
            if (style.Desktop) Child(piece, PictureFrame.StandName).GetComponent<MeshFilter>().sharedMesh = FrameMesh.Stand(style, shape);
        }

        /// <summary>What the game needs to know about the size: where the piece can be touched, and where it snaps.</summary>
        public static void SetSize(GameObject piece, FrameStyle style, Shape shape)
        {
            var box = piece.GetComponent<BoxCollider>();
            if (style.Desktop)
            {
                // Not the scale of the piece itself, because that is for Infinity Hammer.
                Transform looks = piece.transform.Find("New");
                FrameMesh.Desktop(style, shape, out Vector3 position, out Vector3 space);
                looks.localPosition = position;
                looks.localRotation = Quaternion.Euler(FrameStyle.Lean, 0f, 0f);
                looks.localScale = Vector3.one * FrameStyle.DesktopScale;
                box.center = new Vector3(0f, space.y / 2f, 0f);
                box.size = space;
                return;
            }
            var size = new Vector3(shape.Width + style.Border * 2f, shape.Height + style.Border * 2f, FrameStyle.Depth);
            box.center = new Vector3(0f, 0f, style.Behind - FrameStyle.Depth / 2f);
            box.size = size;
            foreach (var point in SnapPoints)
            {
                Transform snap = piece.transform.Find(point.Name);
                if (snap != null) snap.localPosition = new Vector3(point.X * size.x / 2f, point.Y * size.y / 2f, 0f);
            }
        }

        /// <summary>
        /// The game's own shader for building pieces bends every surface a little. Unity's Standard shader does not, and
        /// shows images as they are.
        /// </summary>
        private static void UseStandardShader()
        {
            if (GUIManager.IsHeadless() || Canvas == null || Canvas.shader.name == "Standard") return;
            string from = "the game's pieces";
            Shader shader = ZNetScene.instance.m_prefabs.Where(p => p != null)
                .SelectMany(p => p.GetComponentsInChildren<MeshRenderer>(true)).SelectMany(r => r.sharedMaterials)
                .Where(m => m != null && m.shader != null && m.shader.name == "Standard").Select(m => m.shader).FirstOrDefault();
            if (shader == null)
            {
                from = "Jotunn";
                shader = PrefabManager.Cache.GetPrefab<Shader>("Standard");
            }
            if (shader == null)
            {
                from = "Unity";
                shader = Shader.Find("Standard");
            }
            if (shader == null)
            {
                Plugin.Log.LogWarning("Standard shader not found. Frames use the game's shader and will look a little bent.");
                return;
            }
            Plugin.Log.LogInfo("Standard shader found through " + from + ".");
            Clean(Canvas, shader, 0.08f, 0f);
            foreach (var finish in Finishes) Clean(finish.Value, shader, finish.Key.Gloss, finish.Key.Metal);
        }

        private static void Clean(Material material, Shader shader, float gloss, float metal)
        {
            Texture texture = material.mainTexture;
            var clean = new Material(shader);
            clean.SetFloat("_Glossiness", gloss);
            clean.SetFloat("_Metallic", metal);
            material.shader = shader;
            material.CopyPropertiesFromMaterial(clean);
            material.mainTexture = texture;
            Object.Destroy(clean);
        }

        private static byte[] ReadAsset(string name)
        {
            using (Stream stream = typeof(Pieces).Assembly.GetManifestResourceStream(name))
            {
                var data = new MemoryStream();
                stream.CopyTo(data);
                return data.ToArray();
            }
        }

        internal static Texture2D Texture(string name)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            AssetUtils.LoadImage(texture, ReadAsset(name));
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.filterMode = FilterMode.Trilinear;
            texture.anisoLevel = 8;
            return texture;
        }

        private static Texture2D Solid(Color32 color)
        {
            var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            texture.SetPixels32(Enumerable.Repeat(color, 16).ToArray());
            texture.Apply();
            return texture;
        }

        internal static Sprite Icon(string name)
        {
            Texture2D texture = Texture(name);
            texture.wrapMode = TextureWrapMode.Clamp;
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
        }

        private static void AddTexts()
        {
            string key = Settings.RatioKey.Value.ToString();
            string ratio = " Press " + key + " to change the ratio before you place it.";
            LocalizationManager.Instance.GetLocalization().AddTranslation("English", new Dictionary<string, string>
            {
                { "artgallery_pine", "Pine Picture Frame" },
                { "artgallery_pine_desc", "A plain wooden frame for an image of your choice." + ratio },
                { "artgallery_slim", "Slim Picture Frame" },
                { "artgallery_slim_desc", "A narrow dark frame for an image of your choice, with a matte." + ratio },
                { "artgallery_rustic", "Rustic Picture Frame" },
                { "artgallery_rustic_desc", "Weathered boards between strips of pine, for an image of your choice." + ratio },
                { "artgallery_carved", "Carved Picture Frame" },
                { "artgallery_carved_desc", "Rows of carved leaves under old gold paint, for an image of your choice." + ratio },
                { "artgallery_gilded", "Gilded Picture Frame" },
                { "artgallery_gilded_desc", "Scrolls and leaves covered in gold, for an image worthy of a jarl." + ratio },
                { "artgallery_baroque", "Baroque Picture Frame" },
                { "artgallery_baroque_desc", "Black with golden ornaments, for an image of your choice." + ratio },
                { "artgallery_oval", "Oval Rose Frame" },
                { "artgallery_oval_desc", "Golden roses around an oval opening, for an image of your choice." + ratio },
                { "artgallery_marquee", "Theatre Marquee" },
                { "artgallery_marquee_desc", "A sign with lights that run around it, for an image of your choice." + ratio },
                { "artgallery_light", "Light color" },
                { "artgallery_light_topic", "Light color as a hex code, such as FFC86E. Empty for the first color." },
                { "artgallery_pine_desk", "Pine Desktop Frame" },
                { "artgallery_pine_desk_desc", "The plain wooden frame, small and on a stand." + ratio },
                { "artgallery_slim_desk", "Slim Desktop Frame" },
                { "artgallery_slim_desk_desc", "The narrow dark frame, small and on a stand." + ratio },
                { "artgallery_rustic_desk", "Rustic Desktop Frame" },
                { "artgallery_rustic_desk_desc", "The frame of weathered boards, small and on a stand." + ratio },
                { "artgallery_carved_desk", "Carved Desktop Frame" },
                { "artgallery_carved_desk_desc", "The frame with carved leaves, small and on a stand." + ratio },
                { "artgallery_gilded_desk", "Gilded Desktop Frame" },
                { "artgallery_gilded_desk_desc", "The frame with golden scrolls, small and on a stand." + ratio },
                { "artgallery_baroque_desk", "Baroque Desktop Frame" },
                { "artgallery_baroque_desk_desc", "The black frame with golden ornaments, small and on a stand." + ratio },
                { "artgallery_oval_desk", "Oval Rose Desktop Frame" },
                { "artgallery_oval_desk_desc", "The oval frame with golden roses, small and on a stand." + ratio },
                { "artgallery_panel", "Frameless Picture" },
                { "artgallery_panel_desc", "Shows an image of your choice. Build your own frame around it. Press " + key + " to change the size before you place it." },
                { "artgallery_vertical", "vertical" },
                { "artgallery_horizontal", "horizontal" },
                { "artgallery_change_ratio", "Next size" },
                { "artgallery_choose", "Choose image" },
                { "artgallery_topic", "Path or web address of a PNG or JPG image" },
                { "artgallery_fit", "Fit" },
                { "artgallery_fit_crop", "Scale and crop" },
                { "artgallery_fit_stretch", "Stretch" },
                { "artgallery_fit_matte", "Matte" },
                { "artgallery_fit_clearmatte", "Transparent matte" },
                { "artgallery_color", "Matte color" },
                { "artgallery_color_topic", "Matte color as a hex code, such as F4EFE4. Empty for the default." },
                { "artgallery_bad_color", "This is not a hex color. Use six digits, such as F4EFE4" },
                { "artgallery_loading", "Loading..." },
                { "artgallery_bad_path", "Enter a full path, a network path or a web address" },
                { "artgallery_no_file", "The file does not exist" },
                { "artgallery_unreadable", "The file could not be read" },
                { "artgallery_too_large", "The image is too large" },
                { "artgallery_not_image", "This is not a PNG or JPG image" },
                { "artgallery_no_download", "The image could not be downloaded" },
                { "artgallery_not_shared", "The server does not have this image" },
                { "artgallery_no_space", "The image could not be saved" }
            });
        }
    }
}
