using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ConquerorOfDimension.UI
{
    public static class NotebookUITheme
    {
        public static readonly Color PaperWhite = new Color(0.96f, 0.95f, 0.92f, 0.98f);
        public static readonly Color PanelMuted = new Color(0.89f, 0.88f, 0.84f, 1f);
        public static readonly Color GridLine = new Color(0.78f, 0.77f, 0.73f, 1f);
        public static readonly Color InkBlack = new Color(0.11f, 0.11f, 0.12f, 1f);
        public static readonly Color SlateGray = new Color(0.35f, 0.35f, 0.37f, 1f);
        public static readonly Color ButtonNormal = new Color(0.92f, 0.91f, 0.87f, 1f);
        public static readonly Color ButtonSelected = new Color(0.22f, 0.22f, 0.24f, 1f);
        public static readonly Color ValidGreen = new Color(0.25f, 0.55f, 0.34f, 0.85f);
        public static readonly Color InvalidRed = new Color(0.68f, 0.23f, 0.23f, 0.85f);
        public static readonly Color OccupiedDark = new Color(0.26f, 0.26f, 0.28f, 1f);

        public static Canvas EnsureOverlayCanvas(string name, int sortOrder = 20)
        {
            GameObject existing = GameObject.Find(name);
            if (existing != null)
            {
                Canvas existingCanvas = existing.GetComponent<Canvas>();
                if (existingCanvas != null) return existingCanvas;
            }

            GameObject go = new GameObject(name);
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;

            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static RectTransform CreatePanel(string name, Transform parent, Color bgColor, bool addOutline = true)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);

            Image img = go.GetComponent<Image>();
            img.color = bgColor;

            if (addOutline)
            {
                Outline outline = go.AddComponent<Outline>();
                outline.effectColor = InkBlack;
                outline.effectDistance = new Vector2(1.5f, -1.5f);
            }

            return rt;
        }

        public static TextMeshProUGUI CreateText(
            string name,
            Transform parent,
            string text,
            float fontSize = 16f,
            TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft,
            Color? color = null,
            FontStyles style = FontStyles.Normal)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);

            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.color = color ?? InkBlack;
            tmp.fontStyle = style;
            tmp.enableWordWrapping = true;
            return tmp;
        }

        public static Button CreateButton(
            string name,
            Transform parent,
            string label,
            UnityEngine.Events.UnityAction onClick,
            float fontSize = 15f,
            Color? bgColor = null,
            Color? textColor = null)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);

            Image img = go.GetComponent<Image>();
            img.color = bgColor ?? ButtonNormal;

            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = InkBlack;
            outline.effectDistance = new Vector2(1f, -1f);

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            colors.disabledColor = new Color(0.7f, 0.7f, 0.7f, 0.6f);
            btn.colors = colors;

            if (onClick != null)
            {
                btn.onClick.AddListener(onClick);
            }

            TextMeshProUGUI tmp = CreateText("Label", rt, label, fontSize, TextAlignmentOptions.Center, textColor ?? InkBlack, FontStyles.Bold);
            StretchFull(tmp.rectTransform, 6f);

            return btn;
        }

        public static RectTransform CreateScrollArea(string name, Transform parent, out RectTransform content)
        {
            RectTransform scrollRt = CreatePanel(name, parent, new Color(0.94f, 0.93f, 0.89f, 1f), true);
            ScrollRect scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 25f;

            GameObject viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
            RectTransform viewportRt = viewportGo.GetComponent<RectTransform>();
            viewportRt.SetParent(scrollRt, false);
            StretchFull(viewportRt, 4f);
            viewportGo.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.02f);
            viewportGo.GetComponent<Mask>().showMaskGraphic = false;

            GameObject contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content = contentGo.GetComponent<RectTransform>();
            content.SetParent(viewportRt, false);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = contentGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.padding = new RectOffset(6, 6, 6, 6);
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = contentGo.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewportRt;
            scroll.content = content;
            return scrollRt;
        }

        public static TMP_InputField CreateInputField(
            string name,
            Transform parent,
            string placeholderText,
            string initialValue = "",
            float fontSize = 15f,
            int charLimit = 0)
        {
            RectTransform rt = CreatePanel(name, parent, Color.white, true);
            TMP_InputField input = rt.gameObject.AddComponent<TMP_InputField>();

            GameObject textAreaGo = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
            RectTransform textArea = textAreaGo.GetComponent<RectTransform>();
            textArea.SetParent(rt, false);
            StretchFull(textArea, 6f);

            TextMeshProUGUI placeholder = CreateText("Placeholder", textArea, placeholderText, fontSize, TextAlignmentOptions.MidlineLeft, new Color(0.5f, 0.5f, 0.52f, 0.8f));
            StretchFull(placeholder.rectTransform, 0f);

            TextMeshProUGUI textComp = CreateText("Text", textArea, initialValue, fontSize, TextAlignmentOptions.MidlineLeft, InkBlack);
            StretchFull(textComp.rectTransform, 0f);

            input.textViewport = textArea;
            input.textComponent = textComp;
            input.placeholder = placeholder;
            input.text = initialValue;
            if (charLimit > 0) input.characterLimit = charLimit;

            return input;
        }

        public static Slider CreateSlider(string name, Transform parent, float minVal, float maxVal, float initialVal, UnityEngine.Events.UnityAction<float> onValueChanged)
        {
            RectTransform root = CreatePanel(name, parent, PanelMuted, true);
            Slider slider = root.gameObject.AddComponent<Slider>();
            slider.minValue = minVal;
            slider.maxValue = maxVal;
            slider.value = initialVal;

            RectTransform fillArea = new GameObject("FillArea", typeof(RectTransform)).GetComponent<RectTransform>();
            fillArea.SetParent(root, false);
            StretchFull(fillArea, 4f);

            RectTransform fill = CreatePanel("Fill", fillArea, InkBlack, false);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;

            RectTransform handleArea = new GameObject("HandleArea", typeof(RectTransform)).GetComponent<RectTransform>();
            handleArea.SetParent(root, false);
            StretchFull(handleArea, 4f);

            RectTransform handle = CreatePanel("Handle", handleArea, Color.white, true);
            handle.sizeDelta = new Vector2(18f, 0f);

            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handle.GetComponent<Image>();
            if (onValueChanged != null) slider.onValueChanged.AddListener(onValueChanged);

            return slider;
        }

        public static void StretchFull(RectTransform rt, float padding = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
        }
    }
}
