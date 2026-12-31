using System.Collections.Generic;
using ArtGallery.Core;
using HarmonyLib;
using UnityEngine;

namespace ArtGallery
{
    /// <summary>
    /// Each frame is a single entry in the build menu. A key changes the ratio of the preview, and the placed frame keeps it.
    /// </summary>
    [HarmonyPatch]
    internal static class RatioChoice
    {
        private static readonly Dictionary<string, int> Chosen = new Dictionary<string, int>();
        private static string _announced;

        public static int Get(string style) => Chosen.TryGetValue(style, out int shape) ? shape : 0;

        // This runs only while the player can place something and no menu is open.
        [HarmonyPatch(typeof(Player), "UpdatePlacement"), HarmonyPostfix]
        private static void Cycle(Player __instance, bool takeInput)
        {
            if (!takeInput || __instance != Player.m_localPlayer || !__instance.InPlaceMode() || Hud.IsPieceSelectionVisible()) return;
            if (!ZInput.GetKeyDown(Settings.RatioKey.Value)) return;
            GameObject ghost = __instance.m_placementGhost;
            PictureFrame frame = ghost != null ? ghost.GetComponent<PictureFrame>() : null;
            if (frame == null) return;
            bool back = ZInput.GetKey(KeyCode.LeftShift) || ZInput.GetKey(KeyCode.RightShift);
            Chosen[frame.StyleId] = Shape.Next(frame.ShapeIndex, back ? -1 : 1, frame.Style.Shapes.Count);
            // Makes a new preview, which reads the new choice.
            __instance.SetupPlacementGhost();
            __instance.Message(MessageHud.MessageType.Center, frame.Style.Shapes[Get(frame.StyleId)].Label);
        }

        [HarmonyPatch(typeof(Player), "SetupPlacementGhost"), HarmonyPostfix]
        private static void Announce(Player __instance)
        {
            if (__instance != Player.m_localPlayer) return;
            GameObject ghost = __instance.m_placementGhost;
            PictureFrame frame = ghost != null ? ghost.GetComponent<PictureFrame>() : null;
            string style = frame != null ? frame.StyleId : null;
            if (style == _announced) return;
            _announced = style;
            if (style != null)
                __instance.Message(MessageHud.MessageType.Center,
                    frame.Style.Shapes[frame.ShapeIndex].Label + "\n[<color=yellow><b>" + Settings.RatioKey.Value + "</b></color>] $artgallery_change_ratio");
        }

        // Copying a placed frame with the hammer copies its ratio too.
        [HarmonyPatch(typeof(Player), "SetSelectedPiece", typeof(Piece)), HarmonyPrefix]
        private static void Copy(Piece p)
        {
            PictureFrame frame = p != null ? p.GetComponent<PictureFrame>() : null;
            if (frame != null && frame.ShapeIndex >= 0) Chosen[frame.StyleId] = frame.ShapeIndex;
        }
    }
}
