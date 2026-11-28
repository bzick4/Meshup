using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GenreMashup.Core
{
    public static class Ui
    {
        public static readonly Color Ink = new(.028f, .045f, .078f);
        public static readonly Color Panel = new(.064f, .095f, .145f);
        public static readonly Color Plate = new(.105f, .153f, .218f);
        public static readonly Color Gold = new(1f, .77f, .41f);
        public static readonly Color Paper = new(.91f, .95f, .99f);
        public static readonly Color Muted = new(.66f, .76f, .83f);
        public static readonly Color Line = new(.18f, .27f, .35f);
        private static TMP_FontAsset _font;

        public static RectTransform Rect(Transform parent, string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            Place(rect, 0, 0, 1, 1);
            return rect;
        }

        public static void Place(RectTransform rect, float x1, float y1, float x2, float y2, float inset = 0)
        {
            rect.anchorMin = new Vector2(x1, y1);
            rect.anchorMax = new Vector2(x2, y2);
            rect.offsetMin = Vector2.one * inset;
            rect.offsetMax = Vector2.one * -inset;
        }

        public static Image Fill(Transform parent, string name, Color color, bool raycast = false)
        {
            var image = Rect(parent, name).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        public static TextMeshProUGUI Text(Transform parent, string value, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            if (_font == null)
            {
                var source = Resources.Load<Font>("ArcadeFont");
                if (source == null) source = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                _font = TMP_FontAsset.CreateFontAsset(source);
                _font.TryAddCharacters("АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя★←↑→↓—·×");
            }
            var label = Rect(parent, "Текст").gameObject.AddComponent<TextMeshProUGUI>();
            label.font = _font;
            label.text = value;
            label.color = color;
            label.fontSize = size;
            label.enableAutoSizing = true;
            label.fontSizeMin = size * .50f;
            label.fontSizeMax = size;
            label.alignment = align;
            label.raycastTarget = false;
            label.richText = false;
            label.overflowMode = TextOverflowModes.Ellipsis;
            return label;
        }

        public static Button Button(Transform parent, string label, Action action, Color? tint = null, float size = 36)
        {
            var image = Fill(parent, label, tint ?? Plate, true);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(.87f, .83f, 1f);
            colors.pressedColor = new Color(.64f, .61f, .81f);
            button.colors = colors;
            var rim = Fill(image.transform, "Нижняя грань", new Color(0, 0, 0, .27f)).rectTransform;
            Place(rim, 0, 0, 1, 0);
            rim.offsetMax = new Vector2(0, 4);
            var text = Text(image.transform, label, size, tint.HasValue ? Ink : Paper);
            text.fontStyle = FontStyles.Bold;
            Place(text.rectTransform, 0, 0, 1, 1, 5);
            var screen = parent.GetComponentInParent<ScreenView>();
            button.onClick.AddListener(() =>
            {
                if (screen != null) screen.PlayClick();
                action();
            });
            return button;
        }

        public static Button ButtonAt(Transform parent, string label, Action action, float x1, float y1, float x2, float y2,
            Color? tint = null, float size = 36)
        {
            Button button = Button(parent, label, action, tint, size);
            Place((RectTransform)button.transform, x1, y1, x2, y2, 4);
            return button;
        }
    }
}
