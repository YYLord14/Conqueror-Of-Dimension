using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace ConquerorOfDimension.UI
{
    public static class NotebookUITheme
    {
        public static readonly Color PaperWhite = new Color(0.97f, 0.96f, 0.92f, 0.99f);
        public static readonly Color CardSurface = new Color(0.94f, 0.925f, 0.885f, 1f);
        public static readonly Color PanelMuted = new Color(0.885f, 0.87f, 0.825f, 1f);
        public static readonly Color HeaderDark = new Color(0.14f, 0.15f, 0.17f, 1f);
        public static readonly Color GridLine = new Color(0.76f, 0.75f, 0.71f, 1f);
        public static readonly Color InkBlack = new Color(0.11f, 0.11f, 0.13f, 1f);
        public static readonly Color SlateGray = new Color(0.30f, 0.31f, 0.34f, 1f);
        public static readonly Color ButtonNormal = new Color(0.925f, 0.91f, 0.865f, 1f);
        public static readonly Color ButtonHover = new Color(0.85f, 0.84f, 0.79f, 1f);
        public static readonly Color ButtonSelected = new Color(0.16f, 0.21f, 0.28f, 1f);
        public static readonly Color AccentBlue = new Color(0.19f, 0.37f, 0.56f, 1f);
        public static readonly Color ValidGreen = new Color(0.22f, 0.54f, 0.32f, 0.88f);
        public static readonly Color InvalidRed = new Color(0.68f, 0.22f, 0.22f, 0.88f);
        public static readonly Color OccupiedDark = new Color(0.24f, 0.25f, 0.28f, 1f);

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

        public static RectTransform CreatePanel(string name, Transform parent, Color bgColor, bool addOutline = true, bool addShadow = false)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);

            Image img = go.GetComponent<Image>();
            img.color = bgColor;

            if (addOutline)
            {
                Outline outline = go.AddComponent<Outline>();
                outline.effectColor = new Color(0.12f, 0.12f, 0.14f, 0.85f);
                outline.effectDistance = new Vector2(1.6f, -1.6f);
            }

            if (addShadow)
            {
                Shadow shadow = go.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.18f);
                shadow.effectDistance = new Vector2(3f, -3f);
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
            float fontSize = 16f,
            Color? bgColor = null,
            Color? textColor = null)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);

            Color normalCol = bgColor ?? ButtonNormal;
            Image img = go.GetComponent<Image>();
            img.color = normalCol;

            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = InkBlack;
            outline.effectDistance = new Vector2(1.4f, -1.4f);

            Shadow shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.14f);
            shadow.effectDistance = new Vector2(2f, -2f);

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.95f, 0.94f, 0.91f, 1f);
            colors.pressedColor = new Color(0.80f, 0.79f, 0.75f, 1f);
            colors.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.55f);
            colors.fadeDuration = 0.08f;
            btn.colors = colors;

            if (onClick != null)
            {
                btn.onClick.AddListener(onClick);
            }

            go.AddComponent<NotebookButtonFeedback>().Initialize(btn, img, normalCol);

            TextMeshProUGUI tmp = CreateText("Label", rt, label, fontSize, TextAlignmentOptions.Center, textColor ?? InkBlack, FontStyles.Bold);
            StretchFull(tmp.rectTransform, 6f);

            return btn;
        }

        public static RectTransform CreateScrollArea(string name, Transform parent, out RectTransform content)
        {
            RectTransform scrollRt = CreatePanel(name, parent, CardSurface, true);
            ScrollRect scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 32f;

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
            vlg.spacing = 8f;
            vlg.padding = new RectOffset(8, 8, 8, 8);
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
            float fontSize = 16f,
            int charLimit = 0)
        {
            RectTransform rt = CreatePanel(name, parent, Color.white, true);
            TMP_InputField input = rt.gameObject.AddComponent<TMP_InputField>();

            GameObject textAreaGo = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
            RectTransform textArea = textAreaGo.GetComponent<RectTransform>();
            textArea.SetParent(rt, false);
            StretchFull(textArea, 8f);

            TextMeshProUGUI placeholder = CreateText("Placeholder", textArea, placeholderText, fontSize, TextAlignmentOptions.MidlineLeft, new Color(0.45f, 0.45f, 0.48f, 0.85f));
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

            RectTransform fill = CreatePanel("Fill", fillArea, AccentBlue, false);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;

            RectTransform handleArea = new GameObject("HandleArea", typeof(RectTransform)).GetComponent<RectTransform>();
            handleArea.SetParent(root, false);
            StretchFull(handleArea, 4f);

            RectTransform handle = CreatePanel("Handle", handleArea, Color.white, true, true);
            handle.sizeDelta = new Vector2(20f, 0f);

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

    public class NotebookButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private Button button;
        private Image targetImg;
        private Color baseColor;
        private Vector3 targetScale = Vector3.one;

        public void Initialize(Button btn, Image img, Color normalColor)
        {
            button = btn;
            targetImg = img;
            baseColor = normalColor;
        }

        private void Update()
        {
            transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * 18f);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (button != null && !button.interactable) return;
            targetScale = new Vector3(1.025f, 1.025f, 1f);
            if (targetImg != null && baseColor == NotebookUITheme.ButtonNormal)
                targetImg.color = NotebookUITheme.ButtonHover;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            targetScale = Vector3.one;
            if (targetImg != null && baseColor == NotebookUITheme.ButtonNormal)
                targetImg.color = baseColor;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (button != null && !button.interactable) return;
            targetScale = new Vector3(0.965f, 0.965f, 1f);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (button != null && !button.interactable) { targetScale = Vector3.one; return; }
            targetScale = new Vector3(1.025f, 1.025f, 1f);
        }
    }
}
