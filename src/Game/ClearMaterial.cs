using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace ArtGallery
{
    /// <summary>
    /// Materials for images with see-through parts. The game's files only hold the versions of a shader that the game
    /// itself uses, and a missing one fails silently. So this draws two small test pictures with each candidate, and takes
    /// the first that works.
    /// </summary>
    internal static class ClearMaterial
    {
        private sealed class Way
        {
            public string Shader;
            /// <summary>Half see-through pixels stay so. Otherwise a pixel is either there or not, but shadows are right.</summary>
            public bool Soft;
            public override string ToString() => Shader + (Soft ? " (soft)" : "");
        }

        private static readonly Way[] Sharp = { new Way { Shader = "Standard" }, new Way { Shader = "Custom/Creature" }, new Way { Shader = "Custom/Piece" } };
        private static readonly Way[] Soft = new[] { new Way { Shader = "Standard", Soft = true } }.Concat(Sharp).ToArray();

        /// <summary>The material that works, by the setting for soft edges. Null when none does.</summary>
        private static readonly Dictionary<bool, Material> Found = new Dictionary<bool, Material>();

        /// <summary>A new material for an image, or null when the game has no fitting shader.</summary>
        public static Material Make(Texture texture)
        {
            // The test needs one. Without it the answer would be wrong for the rest of the game.
            if (Camera.main == null) return null;
            bool soft = Settings.SoftEdges.Value;
            if (!Found.TryGetValue(soft, out Material model)) Found[soft] = model = Find(soft ? Soft : Sharp);
            return model == null ? null : new Material(model) { mainTexture = texture };
        }

        private static Material Find(Way[] ways)
        {
            Shader[] shaders = Resources.FindObjectsOfTypeAll<Shader>();
            foreach (Way way in ways)
            {
                Shader shader = way.Shader == "Standard" && Pieces.Canvas.shader.name == "Standard" ? Pieces.Canvas.shader
                    : shaders.FirstOrDefault(s => s != null && s.name == way.Shader);
                if (shader == null || !shader.isSupported) continue;
                Material material = Create(shader, way.Soft);
                bool works = false;
                try
                {
                    works = Works(material);
                }
                catch (Exception e)
                {
                    Plugin.Log.LogWarning("Could not test the shader " + way + ". " + e.Message);
                }
                if (works)
                {
                    Plugin.Log.LogInfo("See-through images use the shader " + way + ".");
                    return material;
                }
                Plugin.Log.LogInfo("The shader " + way + " cannot show see-through images in this game version.");
                Object.Destroy(material);
            }
            Plugin.Log.LogWarning("No shader for see-through images found. They are shown on a canvas.");
            return null;
        }

        private static Material Create(Shader shader, bool soft)
        {
            var m = new Material(shader) { name = "ArtGallery_clear" };
            void Set(string property, float value)
            {
                if (m.HasProperty(property)) m.SetFloat(property, value);
            }
            Set("_Mode", soft ? 2f : 1f);
            Set("_Cutoff", 0.5f);
            Set("_SrcBlend", (float)(soft ? BlendMode.SrcAlpha : BlendMode.One));
            Set("_DstBlend", (float)(soft ? BlendMode.OneMinusSrcAlpha : BlendMode.Zero));
            Set("_ZWrite", soft ? 0f : 1f);
            Set("_Cull", (float)CullMode.Back);
            Set("_Glossiness", 0.08f);
            Set("_Metallic", 0f);
            // What the game's shaders for buildings and creatures do besides showing a texture
            foreach (string effect in new[] { "_TriplanarMap", "_ValueNoise", "_RippleDistance", "_AddRain", "_AddSnow", "_SnowCover", "_UseGlossmap", "_MetalGloss", "_MetallicAlphaGloss" })
                Set(effect, 0f);
            m.EnableKeyword(soft ? "_ALPHABLEND_ON" : "_ALPHATEST_ON");
            m.SetOverrideTag("RenderType", soft ? "Transparent" : "TransparentCutout");
            m.renderQueue = (int)(soft ? RenderQueue.Transparent : RenderQueue.AlphaTest);
            return m;
        }

        /// <summary>Draws a solid red square, which must be visible, and one that is see-through, which must not.</summary>
        private static bool Works(Material material)
        {
            const int size = 16, layer = 31;
            Camera main = Camera.main;
            bool fog = RenderSettings.fog;
            RenderTexture before = RenderTexture.active;
            RenderTexture target = RenderTexture.GetTemporary(size, size, 24, RenderTextureFormat.ARGB32);
            var read = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var red = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            var data = new MeshData();
            data.Rect(2f, 2f, 0f, Vector3.back, true);
            Mesh mesh = data.ToMesh("ArtGallery/test");
            var eye = new GameObject("ArtGallery_test_camera");
            var square = new GameObject("ArtGallery_test_square") { layer = layer };
            try
            {
                // High up, where nothing else is.
                eye.transform.position = main.transform.position + Vector3.up * 3000f;
                square.transform.position = eye.transform.position + Vector3.forward * 2f;
                square.AddComponent<MeshFilter>().sharedMesh = mesh;
                square.AddComponent<MeshRenderer>().sharedMaterial = material;
                material.mainTexture = red;
                var camera = eye.AddComponent<Camera>();
                camera.enabled = false;
                camera.renderingPath = main.actualRenderingPath;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.blue;
                camera.cullingMask = 1 << layer;
                camera.orthographic = false;
                camera.fieldOfView = 30f;
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 10f;
                camera.allowHDR = camera.allowMSAA = false;
                camera.targetTexture = target;
                RenderSettings.fog = false;

                bool BackgroundShows(byte alpha)
                {
                    red.SetPixels32(Enumerable.Repeat(new Color32(255, 0, 0, alpha), 4).ToArray());
                    red.Apply();
                    camera.Render();
                    RenderTexture.active = target;
                    read.ReadPixels(new Rect(0, 0, size, size), 0, 0, false);
                    Color32 seen = read.GetPixels32()[size * size / 2 + size / 2];
                    return seen.b > 200 && seen.r < 60;
                }
                return !BackgroundShows(255) && BackgroundShows(0);
            }
            finally
            {
                RenderSettings.fog = fog;
                RenderTexture.active = before;
                Object.DestroyImmediate(eye);
                Object.DestroyImmediate(square);
                RenderTexture.ReleaseTemporary(target);
                material.mainTexture = null;
                Object.Destroy(mesh);
                Object.Destroy(read);
                Object.Destroy(red);
            }
        }
    }
}
