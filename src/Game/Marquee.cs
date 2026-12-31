using System.Collections.Generic;
using ArtGallery.Core;
using Jotunn.Managers;
using UnityEngine;

namespace ArtGallery
{
    /// <summary>
    /// A theatre sign with lights that run around it. The bulbs of all signs with the same color share one material, and
    /// the lights move because its texture does. Each sign has a single real light.
    /// </summary>
    public class Marquee : PictureFrame
    {
        public const string BulbsName = "Bulbs", LightName = "Light";
        /// <summary>Seconds between two steps of the lights.</summary>
        public const float Interval = 0.5f;
        private const string FirstLight = "FFC86E";
        /// <summary>Height of a row for letters on the empty board, in metres.</summary>
        private const float Row = 0.2f;

        private static readonly int LightKey = "ArtGallery_light".GetStableHashCode();
        private static readonly Dictionary<string, Material> Glowing = new Dictionary<string, Material>();
        private static readonly Dictionary<int, Material> Boards = new Dictionary<int, Material>();
        private static Texture2D _surface;
        private static int _step;

        private string LightColor => HexColor.Parse(ReadText(LightKey)) ?? FirstLight;
        protected override string Look => base.Look + "/" + LightColor;
        private Shape Shape => Style.Shapes[Mathf.Clamp(ShapeIndex, 0, Style.Shapes.Count - 1)];

        /// <summary>An empty board with rails for letters.</summary>
        protected override Material Blank
        {
            get
            {
                int rows = Mathf.RoundToInt(Shape.Height / Row);
                if (Boards.TryGetValue(rows, out Material board) && board) return board;
                return Boards[rows] = new Material(Pieces.Canvas)
                    { name = "ArtGallery_board", mainTexture = Pieces.Texture("marquee_board.png"), mainTextureScale = new Vector2(1f, rows) };
            }
        }

        /// <summary>Adds the parts that other frames do not have.</summary>
        internal static void Prepare(GameObject prefab, Transform looks)
        {
            Pieces.AddModel(looks, BulbsName, Pieces.Canvas);
            var child = new GameObject(LightName) { layer = prefab.layer };
            child.transform.SetParent(prefab.transform, false);
            var light = child.AddComponent<Light>();
            light.type = LightType.Point;
            light.intensity = 1.4f;
            // Without shadows it would shine through the wall behind the sign. The game's settings limit them, as for torches.
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.9f;
            child.AddComponent<LightLod>();
        }

        protected override void ApplyShape()
        {
            base.ApplyShape();
            if (GUIManager.IsHeadless()) return;
            Shape shape = Shape;
            Pieces.Child(gameObject, BulbsName).GetComponent<MeshFilter>().sharedMesh = FrameMesh.Bulbs(Style, shape);
            if (_image == null) _picture.sharedMaterial = Blank;
            Transform child = transform.Find(LightName);
            float longSide = Mathf.Max(shape.Width, shape.Height), range = 4f + longSide * 1.5f;
            child.localPosition = new Vector3(0f, 0f, -0.5f - longSide * 0.25f);
            // The preview has no light.
            var light = child.GetComponent<Light>();
            var lod = child.GetComponent<LightLod>();
            if (light != null) light.range = range;
            // It remembers the range to fade the light in and out, and may have done so already.
            if (lod != null) lod.m_baseRange = range;
            ShowColor();
        }

        protected override void Draw()
        {
            base.Draw();
            ShowColor();
        }

        private void ShowColor()
        {
            string hex = LightColor;
            Pieces.Child(gameObject, BulbsName).GetComponent<MeshRenderer>().sharedMaterial = Glow(hex);
            var light = transform.Find(LightName).GetComponent<Light>();
            if (light == null) return;
            HexColor.Split(hex, out byte r, out byte g, out byte b);
            light.color = new Color32(r, g, b, 255);
        }

        private static Material Glow(string hex)
        {
            if (Glowing.TryGetValue(hex, out Material material) && material) return material;
            if (_surface == null) _surface = ToTexture(BulbPainter.Surface());
            material = new Material(Pieces.Canvas) { name = "ArtGallery_bulbs_" + hex, mainTexture = _surface };
            material.SetTexture("_EmissionMap", ToTexture(BulbPainter.Light(hex)));
            // Brighter than white, so that the game's bloom effect makes it shine.
            material.SetColor("_EmissionColor", new Color(2.2f, 2.2f, 2.2f));
            // The game's own glowing things use the same version of the Standard shader.
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            Move(material);
            return Glowing[hex] = material;
        }

        private static Texture2D ToTexture(Color32[] pixels)
        {
            var texture = new Texture2D(BulbPainter.Width, BulbPainter.Height, TextureFormat.RGBA32, true)
                { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        /// <summary>Lights the next bulb on all signs. This is all the work that the running lights need.</summary>
        internal static void Step()
        {
            _step = (_step + 1) % MarqueeMesh.Every;
            foreach (Material material in Glowing.Values) if (material) Move(material);
        }

        // The Standard shader moves the light texture along with the main one.
        private static void Move(Material material) => material.mainTextureOffset = new Vector2(_step / (float)MarqueeMesh.Every, 0f);

        protected override string MoreHints =>
            "\n[<color=yellow><b>Ctrl + $KEY_Use</b></color>] $artgallery_light: #" + LightColor;

        protected override bool InteractMore()
        {
            if (!ZInput.GetKey(KeyCode.LeftControl) && !ZInput.GetKey(KeyCode.RightControl)) return false;
            AskColor("$artgallery_light_topic", LightKey, () => LightColor, FirstLight);
            return true;
        }
    }
}
