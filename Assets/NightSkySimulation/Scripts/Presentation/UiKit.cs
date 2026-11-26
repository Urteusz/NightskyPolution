using UnityEngine;
using UnityEngine.UI;

namespace NightSkySimulation.Presentation
{
    /// <summary>Paleta i proste fabryki uGUI, wspólne dla mapy w czasie gry i kreatora interfejsu w edytorze.</summary>
    public static class UiKit
    {
        public static readonly Color PanelColor = new Color32(15, 15, 15, 255);
        public static readonly Color TextColor = new Color32(237, 235, 231, 255);
        public static readonly Color MutedTextColor = new Color32(161, 158, 153, 255);
        public static readonly Color BorderColor = new Color32(42, 42, 42, 255);
        public static readonly Color ButtonColor = new Color32(38, 38, 38, 255);
        public static readonly Color ButtonHoverColor = new Color32(54, 54, 53, 255);
        public static readonly Color ButtonPressedColor = new Color32(28, 28, 28, 255);
        public static readonly Color DisabledFillColor = new Color32(24, 24, 24, 255);
        public static readonly Color DisabledTextColor = new Color32(96, 94, 90, 255);
        public static readonly Color FieldColor = new Color32(9, 9, 9, 255);
        public static readonly Color FieldHoverColor = new Color32(20, 20, 20, 255);
        public static readonly Color FieldBorderColor = new Color32(64, 62, 59, 255);
        public static readonly Color SliderFillColor = new Color32(143, 139, 133, 255);
        // Jedyny akcent interfejsu: aktywny scenariusz i zaznaczone źródło (kolor ze skali poświaty).
        public static readonly Color AccentColor = new Color32(235, 174, 90, 255);
        public static readonly Color AccentHoverColor = new Color32(245, 192, 118, 255);
        public static readonly Color AccentTextColor = new Color32(20, 18, 15, 255);
        public static readonly Color DangerColor = new Color32(92, 48, 45, 255);
        public static readonly Color DangerHoverColor = new Color32(118, 61, 56, 255);
        public static readonly Color DangerPressedColor = new Color32(74, 38, 36, 255);
        public static readonly Color ErrorTextColor = new Color32(255, 174, 145, 255);

        public static Font DefaultFont => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Obraz ma kolor biały, więc ColorBlock wyznacza wypełnienie w każdym stanie, także przy fokusie z klawiatury.
        public static ColorBlock Fills(Color normal, Color hover, Color pressed, Color? disabled = null) => new ColorBlock
        {
            normalColor = normal,
            highlightedColor = hover,
            pressedColor = pressed,
            selectedColor = hover,
            disabledColor = disabled ?? DisabledFillColor,
            colorMultiplier = 1f,
            fadeDuration = 0.08f
        };

        public static RectTransform CreatePanel(string label, Transform parent, Color color)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return go.GetComponent<RectTransform>();
        }

        public static Text CreateText(string label, Transform parent, string content, Color color, int size, Font font)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = font;
            text.text = content;
            text.color = color;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        public static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min; rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        public static void Place(RectTransform rect, Vector2 center, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = center;
            rect.sizeDelta = size;
        }

        /// <summary>Pas o stałej wysokości, liczony od górnej krawędzi rodzica; szerokość w ułamkach rodzica.</summary>
        public static void TopRow(RectTransform rect, float left, float right, float top, float height)
        {
            rect.anchorMin = new Vector2(left, 1f);
            rect.anchorMax = new Vector2(right, 1f);
            rect.offsetMin = new Vector2(0f, -top - height);
            rect.offsetMax = new Vector2(0f, -top);
        }
    }
}
