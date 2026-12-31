using ArtGallery.Core;
using UnityEngine;

namespace ArtGallery
{
    /// <summary>A frame or panel that shows an image.</summary>
    public class PictureFrame : MonoBehaviour, Hoverable, Interactable, TextReceiver, IPlaced
    {
        public const string BodyName = "Body", PictureName = "Picture", MatteName = "Matte", BevelName = "Bevel", StandName = "Stand";
        private const int MaxPathLength = 1000;

        private static readonly int ShapeKey = "ArtGallery_shape".GetStableHashCode();
        /// <summary>A web address, or only the name of a file.</summary>
        private static readonly int SourceKey = "ArtGallery_source".GetStableHashCode();
        /// <summary>For files: the shared copy.</summary>
        private static readonly int HashKey = "ArtGallery_hash".GetStableHashCode();

        private static readonly int FitKey = "ArtGallery_fit".GetStableHashCode();
        private static readonly int ColorKey = "ArtGallery_matte".GetStableHashCode();

        /// <summary>Set on the prefab.</summary>
        public string StyleId;
        /// <summary>
        /// -1 on the prefab. The game copies this with the object, so a preview made from a placed frame has the right
        /// ratio.
        /// </summary>
        public int ShapeIndex = -1;

        private ZNetView _view;
        private protected MeshRenderer _picture;
        private protected Material _material;
        /// <summary>For images with see-through parts.</summary>
        private Material _clear;
        private protected SharedImage _image;
        private string _shown = "";
        protected string _look = "";
        /// <summary>Models that only this frame uses.</summary>
        private readonly System.Collections.Generic.List<Mesh> _meshes = new System.Collections.Generic.List<Mesh>();
        protected bool _drawn;
        private bool _preparing;

        internal FrameStyle Style => FrameStyle.Find(StyleId);
        // What is different for banners.
        internal virtual System.Collections.Generic.IReadOnlyList<Shape> Shapes => Style.Shapes;
        internal virtual string ChoiceHint => "$artgallery_change_ratio";
        protected virtual FitMode FirstFit => Style.Fit;
        protected virtual string FirstColor => HexColor.Parse(Settings.MatteColor.Value) ?? "F4EFE4";
        protected virtual bool HasColor => Fit == FitMode.Matte;
        /// <summary>How many ways there are to fit an image, from the first.</summary>
        protected virtual int Modes => Style.Mouldings == null ? ImageFit.PanelModes : ImageFit.Modes;
        /// <summary>What an empty frame shows.</summary>
        protected virtual Material Blank => Pieces.Canvas;
        /// <summary>More lines for the text that players see when they look at it.</summary>
        protected virtual string MoreHints => "";
        /// <summary>Whether the Use key was pressed together with a key that only this kind of frame has.</summary>
        protected virtual bool InteractMore() => false;
        protected virtual string ColorName => "$artgallery_color";
        protected virtual string ColorTopic => "$artgallery_color_topic";
        protected virtual string Name(FitMode fit) => "$artgallery_fit_" + fit.ToString().ToLowerInvariant();

        protected bool Placed => _view != null && _view.IsValid();
        protected string ReadText(int key) => Placed ? _view.GetZDO().GetString(key) : "";
        private string Source => Placed ? _view.GetZDO().GetString(SourceKey) : "";
        private string Hash => Placed ? _view.GetZDO().GetString(HashKey) : "";

        protected FitMode Fit => Placed ? (FitMode)Shape.Next(_view.GetZDO().GetInt(FitKey, (int)FirstFit), 0, Modes) : FitMode.Crop;
        /// <summary>The color that is saved with this frame, or an empty text.</summary>
        private string OwnColor => Placed ? HexColor.Parse(_view.GetZDO().GetString(ColorKey)) ?? "" : "";
        protected string MatteColor => OwnColor.Length > 0 ? OwnColor : FirstColor;
        /// <summary>Everything besides the image that changes how it is drawn.</summary>
        protected virtual string Look => Fit + "/" + MatteColor + "/" + Settings.MatteMargin.Value + "/" + Settings.SoftEdges.Value + "/" + transform.localScale.ToString("F3");

        private void Awake()
        {
            _view = GetComponent<ZNetView>();
            if (_view != null && _view.GetZDO() == null) _view = null;
            if (_view != null) ShapeIndex = _view.GetZDO().GetInt(ShapeKey, -1);
            else if (ShapeIndex < 0) ShapeIndex = RatioChoice.Get(StyleId);
            ApplyShape();
            if (_view != null && !Jotunn.Managers.GUIManager.IsHeadless()) InvokeRepeating(nameof(Refresh), 0.1f, 1f);
        }

        /// <summary>The game calls this once, on the computer of the player who built it.</summary>
        public void OnPlaced()
        {
            // A copy made by another mod already has its data.
            if (!Placed || _view.GetZDO().GetInt(ShapeKey, -1) >= 0) return;
            ShapeIndex = RatioChoice.Get(StyleId);
            _view.GetZDO().Set(ShapeKey, ShapeIndex);
            // Saved now, so that a later change of the setting does not recolor this frame.
            _view.GetZDO().Set(ColorKey, FirstColor);
            ApplyShape();
        }

        protected virtual void ApplyShape()
        {
            FrameStyle style = Style;
            Shape shape = style.Shapes[ShapeIndex >= 0 && ShapeIndex < style.Shapes.Count ? ShapeIndex : 0];
            Pieces.SetSize(gameObject, style, shape);
            // The game measures a piece once. Let it do that again.
            var wear = GetComponent<WearNTear>();
            if (wear != null) wear.m_colliders = null;
            if (Jotunn.Managers.GUIManager.IsHeadless()) return;
            Pieces.SetModel(gameObject, style, shape);
            _picture = Pieces.Child(gameObject, PictureName).GetComponent<MeshRenderer>();
            _drawn = false;
        }

        /// <summary>Follows changes that this or another player made.</summary>
        private void Refresh()
        {
            if (!Placed) return;
            // Frames from before version 0.3.0 keep the color they have now.
            if (_view.IsOwner() && OwnColor.Length == 0) _view.GetZDO().Set(ColorKey, FirstColor);
            int shape = _view.GetZDO().GetInt(ShapeKey, 0);
            if (shape != ShapeIndex)
            {
                ShapeIndex = shape;
                ApplyShape();
            }
            string source = Source, wanted = Hash.Length > 0 ? Hash : ImagePath.IsWeb(source) ? source : "";
            if (wanted != _shown)
            {
                ImageLoader.Release(_image);
                _image = wanted.Length > 0 ? ImageLoader.Take(wanted) : null;
                _shown = wanted;
                _drawn = false;
            }
            if (_look != Look) _drawn = false;
            if (!_drawn && (_image == null || !_image.Loading)) Draw();
        }

        protected virtual void Draw()
        {
            _drawn = true;
            _look = Look;
            Shape shape = Style.Shapes[Mathf.Clamp(ShapeIndex, 0, Style.Shapes.Count - 1)];
            Pieces.SetModel(gameObject, Style, shape);
            DestroyMeshes();
            Texture2D texture = _image != null ? _image.Texture : null;
            if (texture == null)
            {
                _picture.sharedMaterial = Blank;
                return;
            }
            // Infinity Hammer can stretch a frame in one direction.
            Vector3 scale = transform.localScale;
            scale = new Vector3(Mathf.Max(Mathf.Abs(scale.x), 0.01f), Mathf.Max(Mathf.Abs(scale.y), 0.01f), 1f);
            float width = shape.Width * scale.x, height = shape.Height * scale.y;
            var part = new ImagePart { Width = 1f, Height = 1f };
            FitMode fit = Fit;
            if (fit == FitMode.Crop) part = ImageFit.Crop(texture.width, texture.height, width, height);
            else if (fit == FitMode.Matte) DrawMatte(shape, texture, scale, width, height);
            // Without a frame, nothing is behind the see-through parts of an image. With a colored matte there is one.
            if (_clear != null) Destroy(_clear);
            _clear = Style.Mouldings == null && fit != FitMode.Matte && _image.Clear != null ? ClearMaterial.Make(_image.Clear) : null;
            Material material = _clear;
            if (material != null || fit == FitMode.ClearMatte)
            {
                Pieces.Child(gameObject, BodyName).GetComponent<MeshFilter>().sharedMesh = null;
                if (fit == FitMode.ClearMatte) DrawClearMatte(texture, scale, width, height);
                else _picture.GetComponent<MeshFilter>().sharedMesh = FrameMesh.ClearPicture(Style, shape);
            }
            if (material == null)
            {
                if (_material == null) _material = new Material(Pieces.Canvas);
                material = _material;
                material.mainTexture = texture;
            }
            material.mainTextureOffset = new Vector2(part.X, part.Y);
            material.mainTextureScale = new Vector2(part.Width, part.Height);
            _picture.sharedMaterial = material;
        }

        private void DrawMatte(Shape shape, Texture2D texture, Vector3 scale, float width, float height)
        {
            ImageFit.Matte(texture.width, texture.height, width, height, Settings.MatteMargin.Value, out float wide, out float tall);
            FrameMesh.MakeMatte(Style, shape, scale, new Vector2(wide / scale.x, tall / scale.y), out Mesh picture, out Mesh matte, out Mesh bevel);
            string color = MatteColor;
            Use(PictureName, picture, null);
            Use(MatteName, matte, Pieces.Plain(color));
            Use(BevelName, bevel, Pieces.Plain(HexColor.Edge(color)));
        }

        /// <summary>The image as large as with a matte, and nothing around it.</summary>
        private void DrawClearMatte(Texture2D texture, Vector3 scale, float width, float height)
        {
            ImageFit.Matte(texture.width, texture.height, width, height, Settings.MatteMargin.Value, out float wide, out float tall);
            Use(PictureName, FrameMesh.MakeClearPicture(wide / scale.x, tall / scale.y).ToMesh("ArtGallery/clear matte picture"), null);
        }

        private void Use(string part, Mesh mesh, Material material)
        {
            _meshes.Add(mesh);
            GameObject child = Pieces.Child(gameObject, part);
            child.GetComponent<MeshFilter>().sharedMesh = mesh;
            if (material != null) child.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private void DestroyMeshes()
        {
            foreach (Mesh mesh in _meshes) Destroy(mesh);
            _meshes.Clear();
        }

        protected virtual void OnDestroy()
        {
            DestroyMeshes();
            ImageLoader.Release(_image);
            _image = null;
            if (_material != null) Destroy(_material);
            if (_clear != null) Destroy(_clear);
        }

        public float GetHoverOffset() => 0f;

        public string GetHoverName() => GetComponent<Piece>().m_name;

        public string GetHoverText()
        {
            if (!Placed) return "";
            string text = GetHoverName();
            string source = Source;
            // Names of files and addresses come from other players. Without this they could change how the text looks.
            if (source.Length > 60) source = source.Substring(0, 57) + "...";
            if (source.Length > 0) text += "\n<noparse>" + source.Replace("<", "").Replace("$", "") + "</noparse>";
            if (_preparing || _image != null && _image.Loading) text += "\n$artgallery_loading";
            else if (_image != null && _image.Problem != null) text += "\n<color=orange>" + _image.Problem + "</color>";
            if (PrivateArea.CheckAccess(transform.position, 0f, false))
            {
                text += "\n[<color=yellow><b>$KEY_Use</b></color>] $artgallery_choose" +
                        "\n[<color=yellow><b>$KEY_AltPlace + $KEY_Use</b></color>] $artgallery_fit: " + Name(Fit);
                if (HasColor)
                    text += "\n[<color=yellow><b>Alt + $KEY_Use</b></color>] " + ColorName + ": #" + MatteColor;
                text += MoreHints;
            }
            return Localization.instance.Localize(text);
        }

        public bool Interact(Humanoid user, bool hold, bool alt)
        {
            if (hold || !Placed || _preparing || !PrivateArea.CheckAccess(transform.position)) return false;
            if (InteractMore()) return true;
            if (alt)
            {
                FitMode next = (FitMode)Shape.Next((int)Fit, 1, Modes);
                _view.ClaimOwnership();
                _view.GetZDO().Set(FitKey, (int)next);
                Refresh();
                Tell("$artgallery_fit: " + Name(next));
                return true;
            }
            if (HasColor && (ZInput.GetKey(KeyCode.LeftAlt) || ZInput.GetKey(KeyCode.RightAlt)))
            {
                AskColor(ColorTopic, ColorKey, () => MatteColor, FirstColor);
                return true;
            }
            TextInput.instance.RequestText(this, "$artgallery_topic", MaxPathLength);
            return true;
        }

        /// <param name="first">The color for an empty text.</param>
        protected void AskColor(string topic, int key, System.Func<string> now, string first) =>
            TextInput.instance.RequestText(new ColorInput(this, key, now, first), topic, 7);

        /// <summary>The text window for a color. The frame itself is the one for the image.</summary>
        private sealed class ColorInput : TextReceiver
        {
            private readonly PictureFrame _frame;
            private readonly int _key;
            private readonly System.Func<string> _now;
            private readonly string _first;

            public ColorInput(PictureFrame frame, int key, System.Func<string> now, string first)
            {
                _frame = frame;
                _key = key;
                _now = now;
                _first = first;
            }

            public string GetText() => _frame != null ? _now() : "";

            public void SetText(string text)
            {
                if (_frame == null || !_frame.Placed) return;
                string color = string.IsNullOrWhiteSpace(text) ? _first : HexColor.Parse(text);
                if (color == null)
                {
                    Tell("$artgallery_bad_color");
                    return;
                }
                _frame._view.ClaimOwnership();
                _frame._view.GetZDO().Set(_key, color);
                _frame.Refresh();
            }
        }

        public bool UseItem(Humanoid user, ItemDrop.ItemData item) => false;

        /// <summary>The full path is only known to the player who typed it.</summary>
        public string GetText() => ImageStore.PathOf(Hash) ?? Source;

        public void SetText(string text)
        {
            if (!Placed) return;
            string path = ImagePath.Clean(text);
            if (path == ImagePath.Clean(GetText()))
            {
                // The same web address again is another try after a problem. A file may have changed since.
                if (_image != null && _image.Problem != null) _shown = "";
                if (ImagePath.Kind(path) != PathKind.File)
                {
                    Refresh();
                    return;
                }
            }
            switch (ImagePath.Kind(path))
            {
                case PathKind.Empty:
                    Save("", "");
                    break;
                case PathKind.Web:
                    Save(path, "");
                    break;
                case PathKind.File:
                    _preparing = true;
                    ImageLoader.Share(path, (hash, problem) =>
                    {
                        if (problem != null) Tell(problem);
                        if (this == null) return;
                        _preparing = false;
                        if (problem == null && Placed) Save(ImagePath.FileName(path), hash);
                    });
                    break;
                default:
                    Tell("$artgallery_bad_path");
                    break;
            }
        }

        private void Save(string source, string hash)
        {
            _view.ClaimOwnership();
            ZDO zdo = _view.GetZDO();
            zdo.Set(SourceKey, source);
            zdo.Set(HashKey, hash);
            Refresh();
        }

        private static void Tell(string text) => Player.m_localPlayer?.Message(MessageHud.MessageType.Center, text);
    }
}
