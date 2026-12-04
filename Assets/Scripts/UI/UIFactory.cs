using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace PCBuilder2D
{
    /// <summary>
    /// Фабрика стилизованных элементов интерфейса и палитра приложения.
    /// Использует системный шрифт с полной поддержкой кириллицы и символа рубля.
    /// </summary>
    public static class UIFactory
    {
        public static readonly Color BgDark = new Color(0.06f, 0.08f, 0.13f, 1f);
        public static readonly Color PanelDark = new Color(0.10f, 0.13f, 0.20f, 0.97f);
        public static readonly Color PanelLight = new Color(0.14f, 0.18f, 0.27f, 1f);
        public static readonly Color CardBg = new Color(0.13f, 0.17f, 0.25f, 1f);
        public static readonly Color CardSelected = new Color(0.16f, 0.27f, 0.39f, 1f);
        public static readonly Color BorderSubtle = new Color(0.24f, 0.31f, 0.44f, 0.9f);
        public static readonly Color AccentCyan = new Color(0.22f, 0.74f, 0.97f, 1f);
        public static readonly Color AccentGreen = new Color(0.13f, 0.77f, 0.37f, 1f);
        public static readonly Color AccentAmber = new Color(0.96f, 0.62f, 0.04f, 1f);
        public static readonly Color AccentRed = new Color(0.94f, 0.27f, 0.27f, 1f);
        public static readonly Color TextPrimary = new Color(0.95f, 0.97f, 1f, 1f);
        public static readonly Color TextSecondary = new Color(0.65f, 0.73f, 0.85f, 1f);

        private static Font cachedFont;
        private static Sprite whiteSprite;

        public static Font GetFont()
        {
            if (cachedFont != null) return cachedFont;

            try
            {
                cachedFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Segoe UI", "Arial", "Tahoma", "Liberation Sans" }, 16);
            }
            catch
            {
                cachedFont = null;
            }

            if (cachedFont == null)
            {
                cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            return cachedFont;
        }

        public static Sprite GetWhiteSprite()
        {
            if (whiteSprite != null) return whiteSprite;
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Color[] cols = { Color.white, Color.white, Color.white, Color.white };
            tex.SetPixels(cols);
            tex.Apply();
            whiteSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 100f);
            return whiteSprite;
        }

        public static Canvas CreateMainCanvas(string name = "MainCanvas")
        {
            EnsureEventSystem();

            GameObject canvasGo = new GameObject(name);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            EventSystem existing = Object.FindFirstObjectByType<EventSystem>();
            if (existing != null)
            {
                if (existing.GetComponent<InputSystemUIInputModule>() == null)
                {
                    StandaloneInputModule legacy = existing.GetComponent<StandaloneInputModule>();
                    if (legacy != null) Object.Destroy(legacy);
                    InputSystemUIInputModule module = existing.gameObject.AddComponent<InputSystemUIInputModule>();
                    module.AssignDefaultActions();
                }
                return;
            }

            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            InputSystemUIInputModule uiModule = esGo.AddComponent<InputSystemUIInputModule>();
            uiModule.AssignDefaultActions();
        }

        public static RectTransform CreatePanel(
            Transform parent,
            string name,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin = default,
            Vector2 offsetMax = default)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            Image img = go.AddComponent<Image>();
            img.sprite = GetWhiteSprite();
            img.color = color;
            return rt;
        }

        public static Outline AddBorder(GameObject go, Color color, float thickness = 1.5f)
        {
            Outline outline = go.GetComponent<Outline>();
            if (outline == null) outline = go.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(thickness, -thickness);
            return outline;
        }

        public static Text CreateText(
            Transform parent,
            string name,
            string content,
            int fontSize,
            Color color,
            TextAnchor alignment = TextAnchor.MiddleLeft,
            FontStyle style = FontStyle.Normal)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Text text = go.AddComponent<Text>();
            text.font = GetFont();
            text.text = content;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.fontStyle = style;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        public static void SetAnchors(
            RectTransform rt,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin = default,
            Vector2 offsetMax = default)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        public static Button CreateButton(
            Transform parent,
            string name,
            string label,
            Color bgColor,
            Color textColor,
            int fontSize = 15,
            FontStyle fontStyle = FontStyle.Bold)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = go.AddComponent<Image>();
            img.sprite = GetWhiteSprite();
            img.color = bgColor;

            Button btn = go.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            cb.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.7f);
            btn.colors = cb;

            Text txt = CreateText(go.transform, "Label", label, fontSize, textColor, TextAnchor.MiddleCenter, fontStyle);
            RectTransform txtRt = txt.rectTransform;
            txtRt.offsetMin = new Vector2(6, 2);
            txtRt.offsetMax = new Vector2(-6, -2);

            return btn;
        }

        public static InputField CreateInputField(
            Transform parent,
            string name,
            string placeholder,
            int fontSize = 13)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image bg = go.AddComponent<Image>();
            bg.sprite = GetWhiteSprite();
            bg.color = new Color(0.07f, 0.10f, 0.16f, 1f);
            AddBorder(go, BorderSubtle, 1.2f);
            go.AddComponent<RectMask2D>();

            InputField input = go.AddComponent<InputField>();

            Text phText = CreateText(go.transform, "Placeholder", placeholder, fontSize,
                new Color(0.50f, 0.58f, 0.70f, 0.85f), TextAnchor.MiddleLeft, FontStyle.Italic);
            phText.rectTransform.offsetMin = new Vector2(8f, 2f);
            phText.rectTransform.offsetMax = new Vector2(-26f, -2f);

            Text textComp = CreateText(go.transform, "Text", string.Empty, fontSize,
                TextPrimary, TextAnchor.MiddleLeft, FontStyle.Normal);
            textComp.supportRichText = false;
            textComp.horizontalOverflow = HorizontalWrapMode.Overflow;
            textComp.rectTransform.offsetMin = new Vector2(8f, 2f);
            textComp.rectTransform.offsetMax = new Vector2(-26f, -2f);

            input.textComponent = textComp;
            input.placeholder = phText;
            input.caretColor = AccentCyan;
            input.selectionColor = new Color(0.22f, 0.74f, 0.97f, 0.35f);

            return input;
        }

        public static Color ParseHexColor(string hex, Color fallback)
        {
            if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out Color parsed))
            {
                return parsed;
            }
            return fallback;
        }

        public static Sprite LoadSprite(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            return Resources.Load<Sprite>("Sprites/" + key);
        }
    }
}
