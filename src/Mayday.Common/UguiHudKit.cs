using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Mayday.Mods.Common
{
    public static class UguiHudKit
    {
        private static TMP_FontAsset _cachedFont;

        public static TMP_FontAsset ResolveGameFont()
        {
            if (_cachedFont != null)
                return _cachedFont;

            try
            {
                if (Mayday.UI.UIFonts.TmpReady && Mayday.UI.UIFonts.Body != null)
                {
                    _cachedFont = Mayday.UI.UIFonts.Body;
                    return _cachedFont;
                }

                if (Mayday.UI.UIFonts.Display != null)
                {
                    _cachedFont = Mayday.UI.UIFonts.Display;
                    return _cachedFont;
                }
            }
            catch
            {
                // Fallback if UIFonts is not initialized yet.
            }

            try
            {
                if (TMP_Settings.defaultFontAsset != null)
                {
                    _cachedFont = TMP_Settings.defaultFontAsset;
                    return _cachedFont;
                }
            }
            catch
            {
                // Fallback to scanning active TMP_Text in scene.
            }

            var anyTmp = Object.FindFirstObjectByType<TMP_Text>();
            if (anyTmp != null && anyTmp.font != null)
            {
                _cachedFont = anyTmp.font;
            }

            return _cachedFont;
        }

        public static Canvas CreateOverlayCanvas(string name, int sortingOrder = 500)
        {
            var go = new GameObject(name);
            go.layer = 5;
            Object.DontDestroyOnLoad(go);

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            return canvas;
        }

        public static Image CreatePanel(string name, Transform parent, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var rt = go.AddComponent<RectTransform>();
            rt.localScale = Vector3.one;

            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static TextMeshProUGUI CreateText(
            string name,
            Transform parent,
            float fontSize,
            Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft,
            FontStyles fontStyle = FontStyles.Normal)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var rt = go.AddComponent<RectTransform>();
            rt.localScale = Vector3.one;

            var tmp = go.AddComponent<TextMeshProUGUI>();
            var font = ResolveGameFont();
            if (font != null)
                tmp.font = font;

            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.fontStyle = fontStyle;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.raycastTarget = false;
            return tmp;
        }
    }
}
