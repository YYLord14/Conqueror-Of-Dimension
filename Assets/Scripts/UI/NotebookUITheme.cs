using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using ConquerorOfDimension.Visuals;

namespace ConquerorOfDimension.UI
{
    public static class NotebookUITheme
    {
        public static readonly Color PaperWhite = new Color(0.93f, 0.88f, 0.78f, 0.98f);
        public static readonly Color CardSurface = new Color(0.88f, 0.82f, 0.70f, 1f);
        public static readonly Color PanelMuted = new Color(0.81f, 0.74f, 0.62f, 1f);
        public static readonly Color HeaderDark = new Color(0.20f, 0.14f, 0.10f, 1f);
        public static readonly Color GridLine = new Color(0.68f, 0.61f, 0.50f, 1f);
        public static readonly Color InkBlack = new Color(0.14f, 0.10f, 0.08f, 1f);
        public static readonly Color SlateGray = new Color(0.34f, 0.27f, 0.21f, 1f);
        public static readonly Color ButtonNormal = new Color(0.98f, 0.97f, 0.94f, 1f);
        public static readonly Color ButtonHover = new Color(1.00f, 0.99f, 0.96f, 1f);
        public static readonly Color ButtonSelected = new Color(0.38f, 0.27f, 0.18f, 1f);
        public static readonly Color AccentBlue = new Color(0.19f, 0.37f, 0.56f, 1f);
        public static readonly Color ValidGreen = new Color(0.22f, 0.54f, 0.32f, 0.88f);
        public static readonly Color InvalidRed = new Color(0.68f, 0.22f, 0.22f, 0.88f);
        public static readonly Color OccupiedDark = new Color(0.24f, 0.25f, 0.28f, 1f);

        private static bool cjkFallbackInitialized = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitCJKOnLoad()
        {
            L.OnLanguageChanged += _ =>
            {
                EnsureCJKFallbackFonts();
                RefreshAllActiveTMPTexts();
            };
            EnsureCJKFallbackFonts();
        }

        public static void EnsureCJKFallbackFonts()
        {
            if (cjkFallbackInitialized) return;
            cjkFallbackInitialized = true;

            try
            {
                if (TMP_Settings.instance == null) return;

                var added = new System.Collections.Generic.HashSet<string>(System.StringComparer.OrdinalIgnoreCase);

                // 1) Önce yalnızca doğrudan .ttf dosyalarını yükle (CreateDynamicFontFromOSFont .ttc fontlarda Unity uyarısı üretir)
                string[] paths = Font.GetPathsToOSFonts();
                if (paths != null && paths.Length > 0)
                {
                    string[] targets = { "malgun.ttf", "malgunbd.ttf" };
                    for (int t = 0; t < targets.Length; t++)
                    {
                        string match = null;
                        for (int p = 0; p < paths.Length; p++)
                        {
                            string file = System.IO.Path.GetFileName(paths[p]);
                            if (string.Equals(file, targets[t], System.StringComparison.OrdinalIgnoreCase))
                            {
                                match = paths[p];
                                break;
                            }
                        }
                        if (string.IsNullOrEmpty(match)) continue;
                        try
                        {
                            Font osFont = new Font(match);
                            if (RegisterFallbackFont(osFont, targets[t]))
                                added.Add(targets[t]);
                        }
                        catch { }
                    }
                }

                // 2) Projede Assets/Resources/Fonts altında CJK .ttf varsa otomatik ekle (ör. NotoSansJP / NotoSansKR)
                Font[] resFonts = Resources.LoadAll<Font>("Fonts");
                if (resFonts != null)
                {
                    for (int i = 0; i < resFonts.Length; i++)
                    {
                        if (resFonts[i] == null || added.Contains(resFonts[i].name)) continue;
                        if (RegisterFallbackFont(resFonts[i], resFonts[i].name))
                            added.Add(resFonts[i].name);
                    }
                }

                RefreshAllActiveTMPTexts();
            }
            catch
            {
                // OS font fallback desteklenmiyorsa sessizce geç
            }
        }

        private static bool RegisterFallbackFont(Font osFont, string label)
        {
            if (osFont == null) return false;
            TMP_FontAsset fallback = TMP_FontAsset.CreateFontAsset(
                osFont, 36, 4, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
            if (fallback == null) return false;

            fallback.isMultiAtlasTexturesEnabled = true;
            fallback.hideFlags = HideFlags.DontUnloadUnusedAsset;
            fallback.name = $"OSFallback_{label}";

            if (TMP_Settings.fallbackFontAssets != null && !TMP_Settings.fallbackFontAssets.Contains(fallback))
                TMP_Settings.fallbackFontAssets.Add(fallback);

            if (TMP_Settings.defaultFontAsset != null)
            {
                if (TMP_Settings.defaultFontAsset.fallbackFontAssetTable == null)
                    TMP_Settings.defaultFontAsset.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset>();
                if (!TMP_Settings.defaultFontAsset.fallbackFontAssetTable.Contains(fallback))
                    TMP_Settings.defaultFontAsset.fallbackFontAssetTable.Add(fallback);
            }
            return true;
        }

        public static void RefreshAllActiveTMPTexts()
        {
            TMP_Text[] texts = Resources.FindObjectsOfTypeAll<TMP_Text>();
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] == null || !texts[i].gameObject.scene.IsValid()) continue;
                texts[i].SetAllDirty();
                texts[i].ForceMeshUpdate(true);
            }
        }

        public static Image CreateResourceIcon(Transform parent, ResourceType res, float size = 20f)
        {
            GameObject go = new GameObject($"Icon_{res}", typeof(RectTransform), typeof(Image));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.sizeDelta = new Vector2(size, size);

            Image img = go.GetComponent<Image>();
            img.sprite = MapPixelSpriteFactory.GetResourceIconSprite(res);
            img.preserveAspect = true;
            img.raycastTarget = false;

            LayoutElement le = go.AddComponent<LayoutElement>();
            le.preferredWidth = size;
            le.preferredHeight = size;
            le.minWidth = size;
            le.minHeight = size;
            return img;
        }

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
            if (bgColor.a <= 0.02f)
            {
                img.raycastTarget = false;
            }
            if (addOutline && bgColor.a >= 0.85f)
            {
                img.sprite = NotebookTextureGenerator.GetParchmentPanelSprite();
                img.type = Image.Type.Sliced;
            }

            if (addShadow)
            {
                Shadow shadow = go.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.28f);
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
            EnsureCJKFallbackFonts();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.color = color ?? InkBlack;
            tmp.fontStyle = style;
            tmp.enableWordWrapping = true;
            tmp.raycastTarget = false;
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
            img.sprite = NotebookTextureGenerator.GetTornPaperButtonSprite();
            img.type = Image.Type.Simple;
            img.preserveAspect = false;
            img.color = normalCol;

            Shadow shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.28f);
            shadow.effectDistance = new Vector2(2.5f, -2.5f);

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            Navigation nav = btn.navigation;
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;

            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.95f, 0.92f, 0.85f, 1f);
            colors.pressedColor = new Color(0.72f, 0.66f, 0.58f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.50f);
            colors.fadeDuration = 0.08f;
            btn.colors = colors;

            btn.onClick.AddListener(NotebookSoundFX.PlayButtonClick);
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
        private Vector3 targetScale = Vector3.one;

        public void Initialize(Button btn, Image img, Color normalColor)
        {
            button = btn;
        }

        private void OnDisable()
        {
            targetScale = Vector3.one;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * 18f);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (button != null && !button.interactable) return;
            targetScale = new Vector3(1.03f, 1.03f, 1f);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            targetScale = Vector3.one;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (button != null && !button.interactable) return;
            targetScale = new Vector3(0.94f, 0.94f, 1f);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (button != null && !button.interactable) { targetScale = Vector3.one; return; }
            targetScale = new Vector3(1.03f, 1.03f, 1f);
        }
    }
}
