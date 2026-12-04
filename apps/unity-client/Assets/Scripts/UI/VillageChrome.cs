using UnityEngine;
using UnityEngine.UI;

namespace Neuralis
{
    public static class VillageChrome
    {
        public static readonly Color Parchment = new(0.98f, 0.94f, 0.86f, 0.97f);
        public static readonly Color ParchmentDeep = new(0.90f, 0.82f, 0.68f, 1f);
        public static readonly Color Ink = new(0.24f, 0.16f, 0.12f, 1f);
        public static readonly Color Muted = new(0.46f, 0.36f, 0.28f, 1f);
        public static readonly Color Teal = new(0.30f, 0.62f, 0.55f, 1f);
        public static readonly Color Coral = new(0.86f, 0.42f, 0.48f, 1f);
        public static readonly Color Cream = new(1f, 0.98f, 0.94f, 1f);
        public static readonly Color JosefBubble = new(0.78f, 0.38f, 0.34f, 1f);
        public static readonly Color Dim = new(0.08f, 0.06f, 0.05f, 0.45f);
        public static readonly Color Online = new(0.32f, 0.70f, 0.46f, 1f);
        public static readonly Color Idle = new(0.90f, 0.70f, 0.26f, 1f);
        public static readonly Color Offline = new(0.62f, 0.56f, 0.52f, 1f);

        static Sprite _round;
        static Sprite _roundSoft;
        static Font _font;

        public static Font Font()
        {
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return _font;
        }

        public static Sprite Round(bool soft = false)
        {
            if (soft)
            {
                if (_roundSoft == null) _roundSoft = MakeRound(64, 18, 0);
                return _roundSoft;
            }
            if (_round == null) _round = MakeRound(64, 14, 2);
            return _round;
        }

        static Sprite MakeRound(int size, int radius, int border)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var fill = Color.white;
            var edge = new Color(0.55f, 0.42f, 0.30f, 0.55f);
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var d = DistToRoundRect(x + 0.5f, y + 0.5f, size, radius);
                Color c;
                if (d > 1f) c = Color.clear;
                else if (border > 0 && d > -border) c = Color.Lerp(fill, edge, 0.65f);
                else c = fill;
                tex.SetPixel(x, y, c);
            }
            tex.Apply();
            var borderPx = radius;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(borderPx, borderPx, borderPx, borderPx));
        }

        static float DistToRoundRect(float x, float y, int size, int radius)
        {
            var cx = Mathf.Clamp(x, radius, size - radius);
            var cy = Mathf.Clamp(y, radius, size - radius);
            var dx = x - cx;
            var dy = y - cy;
            return Mathf.Sqrt(dx * dx + dy * dy) - radius;
        }

        public static Image Panel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = Round();
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = true;
            return img;
        }

        public static Text Label(Transform parent, string name, string value, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = Font();
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.text = value;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.alignByGeometry = false;
            t.supportRichText = true;
            t.raycastTarget = false;
            return t;
        }

        public static Button Btn(Transform parent, string name, string caption, Color bg, Color fg)
        {
            var img = Panel(parent, name, bg);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.highlightedColor = Color.Lerp(bg, Color.white, 0.12f);
            colors.pressedColor = Color.Lerp(bg, Color.black, 0.12f);
            btn.colors = colors;
            var t = Label(img.transform, "Caption", caption, 16, fg, TextAnchor.MiddleCenter);
            Stretch(t.rectTransform);
            t.raycastTarget = false;
            return btn;
        }

        public static InputField Field(Transform parent, string name, string placeholder, bool multi)
        {
            var img = Panel(parent, name, Cream);
            var input = img.gameObject.AddComponent<InputField>();
            var text = Label(img.transform, "Text", "", 16, Ink);
            var ph = Label(img.transform, "Placeholder", placeholder, 16, new Color(Muted.r, Muted.g, Muted.b, 0.55f));
            Stretch(text.rectTransform, 10, 8, 10, 8);
            Stretch(ph.rectTransform, 10, 8, 10, 8);
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = true;
            ph.raycastTarget = false;
            input.textComponent = text;
            input.placeholder = ph;
            input.lineType = multi ? InputField.LineType.MultiLineNewline : InputField.LineType.SingleLine;
            input.customCaretColor = true;
            input.caretColor = Teal;
            return input;
        }

        public static void Stretch(RectTransform rt, float l = 0, float t = 0, float r = 0, float b = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(-r, -t);
        }

        public static void Anchor(RectTransform rt, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        public static Color PresenceColor(string presence, bool thinking = false)
        {
            var p = (presence ?? "").Trim().ToLowerInvariant();
            if (thinking || p == "thinking" || p == "typing") return Idle;
            if (p == "online" || p == "live" || p == "connected" || p == "active") return Online;
            if (p == "idle") return Idle;
            return Offline;
        }

        public static Image Dot(Transform parent, Color color, float size = 10f)
        {
            var img = Panel(parent, "Dot", color);
            img.sprite = Round(true);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = Vector2.zero;
            img.raycastTarget = false;
            return img;
        }
    }
}
