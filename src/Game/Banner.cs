using System.Collections;
using System.Collections.Generic;
using ArtGallery.Core;
using UnityEngine;

namespace ArtGallery
{
    /// <summary>A banner that shows an image. Everything about choosing the image works as for frames.</summary>
    public class Banner : PictureFrame
    {
        private ClothImage _cloth;

        internal BannerStyle BannerStyle => BannerStyle.Find(StyleId);
        internal override IReadOnlyList<Shape> Shapes => Shape.Stands;
        internal override string ChoiceHint => "$artgallery_change_stand";
        protected override FitMode FirstFit => FitMode.Crop;
        protected override string FirstColor => BannerStyle.Color;
        protected override bool HasColor => true;
        protected override int Modes => ImageFit.Modes;
        protected override string ColorName => "$artgallery_cloth_color";
        protected override string ColorTopic => "$artgallery_cloth_color_topic";
        protected override string Name(FitMode fit) => fit == FitMode.Matte ? "$artgallery_fit_whole" : base.Name(fit);

        protected override void ApplyShape()
        {
            Banners.SetUp(gameObject, BannerStyle, ShapeIndex == 1, Placed);
            // The game measures a piece once. Let it do that again.
            var wear = GetComponent<WearNTear>();
            if (wear != null) wear.m_colliders = null;
            // The game's list of the parts to color when the piece is damaged or aimed at stays right: the parts do not change.
            _drawn = false;
        }

        protected override void Draw()
        {
            _drawn = true;
            _look = Look;
            Vector3 scale = transform.localScale;
            var size = new Vector2(Mathf.Max(Mathf.Abs(scale.x), 0.01f), Mathf.Max(Mathf.Abs(scale.y), 0.01f));
            SharedImage image = _image != null && _image.Texture != null ? _image : null;
            ClothImage next = ClothImage.Take(BannerStyle, image, Fit, MatteColor, size);
            StopAllCoroutines();
            ClothImage.Release(_waiting);
            _waiting = next;
            StartCoroutine(Show());
        }

        private ClothImage _waiting;

        /// <summary>Keeps the old picture until the new one is ready.</summary>
        private IEnumerator Show()
        {
            while (_waiting.Texture == null) yield return null;
            ClothImage old = _cloth;
            _cloth = _waiting;
            _waiting = null;
            var cloth = Pieces.Child(gameObject, Banners.ClothName).GetComponent<MeshRenderer>();
            if (_material == null) _material = new Material(Banners.Cloth(BannerStyle));
            _material.mainTexture = _cloth.Texture;
            cloth.sharedMaterial = _material;
            ClothImage.Release(old);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            ClothImage.Release(_waiting);
            ClothImage.Release(_cloth);
            _waiting = _cloth = null;
        }
    }
}
