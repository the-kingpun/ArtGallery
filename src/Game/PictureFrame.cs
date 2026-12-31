using ArtGallery.Core;
using UnityEngine;

namespace ArtGallery
{
    /// <summary>A frame or panel that shows an image.</summary>
    public class PictureFrame : MonoBehaviour, Hoverable, Interactable, TextReceiver, IPlaced
    {
        public const string BodyName = "Body", PictureName = "Picture";
        private const int MaxPathLength = 1000;

        private static readonly int ShapeKey = "ArtGallery_shape".GetStableHashCode();
        /// <summary>A web address, or only the name of a file.</summary>
        private static readonly int SourceKey = "ArtGallery_source".GetStableHashCode();
        /// <summary>For files: the shared copy.</summary>
        private static readonly int HashKey = "ArtGallery_hash".GetStableHashCode();

        /// <summary>Set on the prefab.</summary>
        public string StyleId;
        /// <summary>
        /// -1 on the prefab. The game copies this with the object, so a preview made from a placed frame has the right
        /// ratio.
        /// </summary>
        public int ShapeIndex = -1;

        private ZNetView _view;
        private MeshRenderer _picture;
        private Material _material;
        private SharedImage _image;
        private string _shown = "";
        private bool _drawn, _preparing;

        internal FrameStyle Style => FrameStyle.Find(StyleId);
        private bool Placed => _view != null && _view.IsValid();
        private string Source => Placed ? _view.GetZDO().GetString(SourceKey) : "";
        private string Hash => Placed ? _view.GetZDO().GetString(HashKey) : "";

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
            ApplyShape();
        }

        private void ApplyShape()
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
            if (!_drawn && (_image == null || !_image.Loading)) Draw();
        }

        private void Draw()
        {
            _drawn = true;
            Texture2D texture = _image != null ? _image.Texture : null;
            if (texture == null)
            {
                _picture.sharedMaterial = Pieces.Canvas;
                return;
            }
            if (_material == null) _material = new Material(Pieces.Canvas);
            Shape shape = Style.Shapes[Mathf.Clamp(ShapeIndex, 0, Style.Shapes.Count - 1)];
            // Infinity Hammer can stretch a frame in one direction.
            Vector3 scale = transform.localScale;
            ImagePart part = ImageFit.Crop(texture.width, texture.height, shape.Width * Mathf.Abs(scale.x), shape.Height * Mathf.Abs(scale.y));
            _material.mainTexture = texture;
            _material.mainTextureOffset = new Vector2(part.X, part.Y);
            _material.mainTextureScale = new Vector2(part.Width, part.Height);
            _picture.sharedMaterial = _material;
        }

        private void OnDestroy()
        {
            ImageLoader.Release(_image);
            _image = null;
            if (_material != null) Destroy(_material);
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
                text += "\n[<color=yellow><b>$KEY_Use</b></color>] $artgallery_choose";
            return Localization.instance.Localize(text);
        }

        public bool Interact(Humanoid user, bool hold, bool alt)
        {
            if (hold || alt || !Placed || _preparing || !PrivateArea.CheckAccess(transform.position)) return false;
            TextInput.instance.RequestText(this, "$artgallery_topic", MaxPathLength);
            return true;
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
