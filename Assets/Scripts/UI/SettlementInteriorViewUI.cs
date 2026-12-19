using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ConquerorOfDimension.Managers;
using ConquerorOfDimension.Simulation;
using ConquerorOfDimension.Visuals;

namespace ConquerorOfDimension.UI
{
    public class SettlementInteriorViewUI : MonoBehaviour
    {
        public static SettlementInteriorViewUI Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance.modalPanel != null && Instance.modalPanel.gameObject.activeSelf;

        private Canvas overlayCanvas;
        private RectTransform modalPanel;
        private TextMeshProUGUI headerText;
        private TextMeshProUGUI statusText;
        private TextMeshProUGUI zoomLabelText;

        private RectTransform viewportRect;
        private RectTransform mapContentRect;
        private RawImage mapRawImage;

        private SettlementInstance activeSettlement;
        private MapBridgeInstance activeBridge;
        private SettlementInteriorCanvasData canvasData;

        private float zoom = 1.0f;
        private const float MinZoom = 0.85f;
        private const float MaxZoom = 5.0f;
        private Vector2 panOffset = Vector2.zero;

        private bool isDragging = false;
        private Vector2 lastMouseScreenPos;
        private float shimmerTimer = 0f;

        public static SettlementInteriorViewUI EnsureExists()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("SettlementInteriorViewUI");
            return go.AddComponent<SettlementInteriorViewUI>();
        }

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else
            {
                Destroy(gameObject);
                return;
            }
        }

        private void Start()
        {
            BuildPanel();

            if (GamePhaseManager.Instance != null)
            {
                GamePhaseManager.Instance.OnWorldStateChanged += HandleWorldChanged;
            }
            L.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDestroy()
        {
            if (GamePhaseManager.Instance != null)
            {
                GamePhaseManager.Instance.OnWorldStateChanged -= HandleWorldChanged;
            }
            L.OnLanguageChanged -= HandleLanguageChanged;

            DisposeCanvasData();
            if (Instance == this) Instance = null;
        }

        private void BuildPanel()
        {
            if (modalPanel != null) return;
            overlayCanvas = NotebookUITheme.EnsureOverlayCanvas("NotebookOverlayCanvas", 30);

            // Arka plan karartması (alt haritaya tıklamayı engeller)
            modalPanel = NotebookUITheme.CreatePanel("SettlementInteriorModal", overlayCanvas.transform, new Color(0.10f, 0.11f, 0.12f, 0.65f), false, true);
            modalPanel.anchorMin = Vector2.zero;
            modalPanel.anchorMax = Vector2.one;
            modalPanel.offsetMin = Vector2.zero;
            modalPanel.offsetMax = Vector2.zero;

            // Ana defter penceresi
            RectTransform frame = NotebookUITheme.CreatePanel("InteriorFrame", modalPanel, NotebookUITheme.PaperWhite, true, true);
            frame.anchorMin = new Vector2(0.12f, 0.07f);
            frame.anchorMax = new Vector2(0.88f, 0.91f);
            frame.offsetMin = Vector2.zero;
            frame.offsetMax = Vector2.zero;

            // Üst Başlık & Kontrol Çubuğu
            RectTransform hdr = NotebookUITheme.CreatePanel("InteriorHeader", frame, NotebookUITheme.HeaderDark, false);
            hdr.anchorMin = new Vector2(0.01f, 0.91f);
            hdr.anchorMax = new Vector2(0.99f, 0.988f);
            hdr.offsetMin = Vector2.zero;
            hdr.offsetMax = Vector2.zero;

            headerText = NotebookUITheme.CreateText("InteriorHeaderTxt", hdr, "", 16.5f, TextAlignmentOptions.MidlineLeft, Color.white, FontStyles.Bold);
            headerText.rectTransform.anchorMin = new Vector2(0.015f, 0.05f);
            headerText.rectTransform.anchorMax = new Vector2(0.67f, 0.95f);
            headerText.rectTransform.offsetMin = Vector2.zero;
            headerText.rectTransform.offsetMax = Vector2.zero;

            Button zoomOutBtn = NotebookUITheme.CreateButton("ZoomOutBtn", hdr, "-", () => AdjustZoom(-0.45f), 17f, NotebookUITheme.PanelMuted, NotebookUITheme.InkBlack);
            RectTransform zoRt = zoomOutBtn.GetComponent<RectTransform>();
            zoRt.anchorMin = new Vector2(0.68f, 0.14f);
            zoRt.anchorMax = new Vector2(0.73f, 0.86f);
            zoRt.offsetMin = Vector2.zero;
            zoRt.offsetMax = Vector2.zero;

            Button resetViewBtn = NotebookUITheme.CreateButton("ResetViewBtn", hdr, "100%", ResetCameraView, 13.5f, NotebookUITheme.PanelMuted, NotebookUITheme.InkBlack);
            zoomLabelText = resetViewBtn.GetComponentInChildren<TextMeshProUGUI>();
            RectTransform rvRt = resetViewBtn.GetComponent<RectTransform>();
            rvRt.anchorMin = new Vector2(0.735f, 0.14f);
            rvRt.anchorMax = new Vector2(0.815f, 0.86f);
            rvRt.offsetMin = Vector2.zero;
            rvRt.offsetMax = Vector2.zero;

            Button zoomInBtn = NotebookUITheme.CreateButton("ZoomInBtn", hdr, "+", () => AdjustZoom(0.45f), 17f, NotebookUITheme.PanelMuted, NotebookUITheme.InkBlack);
            RectTransform ziRt = zoomInBtn.GetComponent<RectTransform>();
            ziRt.anchorMin = new Vector2(0.82f, 0.14f);
            ziRt.anchorMax = new Vector2(0.87f, 0.86f);
            ziRt.offsetMin = Vector2.zero;
            ziRt.offsetMax = Vector2.zero;

            Button closeBtn = NotebookUITheme.CreateButton("CloseInteriorBtn", hdr, "X", Close, 16f, new Color(0.64f, 0.20f, 0.20f, 1f), Color.white);
            RectTransform clRt = closeBtn.GetComponent<RectTransform>();
            clRt.anchorMin = new Vector2(0.885f, 0.14f);
            clRt.anchorMax = new Vector2(0.985f, 0.86f);
            clRt.offsetMin = Vector2.zero;
            clRt.offsetMax = Vector2.zero;

            // Kuş bakışı piksel harita alanı (maskeli + pan/zoom destekli)
            viewportRect = NotebookUITheme.CreatePanel("InteriorViewport", frame, new Color(0.16f, 0.20f, 0.18f, 1f), true);
            viewportRect.anchorMin = new Vector2(0.01f, 0.085f);
            viewportRect.anchorMax = new Vector2(0.99f, 0.90f);
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;
            viewportRect.gameObject.AddComponent<RectMask2D>();

            GameObject contentGo = new GameObject("PixelMapSurface", typeof(RectTransform), typeof(RawImage));
            contentGo.transform.SetParent(viewportRect, false);
            mapContentRect = contentGo.GetComponent<RectTransform>();
            mapContentRect.anchorMin = new Vector2(0.5f, 0.5f);
            mapContentRect.anchorMax = new Vector2(0.5f, 0.5f);
            mapContentRect.pivot = new Vector2(0.5f, 0.5f);
            mapContentRect.sizeDelta = new Vector2(1080f, 810f);

            mapRawImage = contentGo.GetComponent<RawImage>();
            mapRawImage.raycastTarget = true;

            // Alt bilgi çubuğu (fare ile bina inceleme & kontrol ipuçları)
            RectTransform footer = NotebookUITheme.CreatePanel("InteriorFooter", frame, NotebookUITheme.PanelMuted, true);
            footer.anchorMin = new Vector2(0.01f, 0.012f);
            footer.anchorMax = new Vector2(0.99f, 0.075f);
            footer.offsetMin = Vector2.zero;
            footer.offsetMax = Vector2.zero;

            statusText = NotebookUITheme.CreateText("InteriorStatusTxt", footer, "", 14f, TextAlignmentOptions.MidlineLeft, NotebookUITheme.InkBlack, FontStyles.Bold);
            NotebookUITheme.StretchFull(statusText.rectTransform, 8f);

            modalPanel.gameObject.SetActive(false);
        }

        public void Open(SettlementInstance settlement)
        {
            if (settlement == null || settlement.definition == null) return;
            BuildPanel();

            activeBridge = null;
            activeSettlement = settlement;
            modalPanel.gameObject.SetActive(true);
            modalPanel.SetAsLastSibling();

            RegenerateTexture();
            ResetCameraView();
        }

        public void OpenBridge(MapBridgeInstance bridge)
        {
            if (bridge == null) return;
            BuildPanel();

            activeSettlement = null;
            activeBridge = bridge;
            modalPanel.gameObject.SetActive(true);
            modalPanel.SetAsLastSibling();

            RegenerateTexture();
            ResetCameraView();
        }

        public void Close()
        {
            isDragging = false;
            if (modalPanel != null) modalPanel.gameObject.SetActive(false);
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            HandleWorldChanged();
        }

        private void HandleWorldChanged()
        {
            if (IsOpen && (activeSettlement != null || activeBridge != null))
            {
                RegenerateTexture();
            }
        }

        private void RegenerateTexture()
        {
            DisposeCanvasData();

            if (activeBridge != null)
            {
                Color bCol = DraftManager.Instance != null
                    ? DraftManager.Instance.GetPlayerColor(activeBridge.ownerPlayerId)
                    : new Color(0.55f, 0.36f, 0.18f, 1f);
                canvasData = SettlementInteriorRenderer.RenderBridge(activeBridge, bCol);
            }
            else if (activeSettlement != null && activeSettlement.definition != null)
            {
                Color ownerColor = DraftManager.Instance != null
                    ? DraftManager.Instance.GetPlayerColor(activeSettlement.ownerPlayerId)
                    : new Color(0.22f, 0.42f, 0.68f, 1f);
                canvasData = SettlementInteriorRenderer.Render(activeSettlement, ownerColor);
            }

            if (mapRawImage != null && canvasData != null)
            {
                mapRawImage.texture = canvasData.texture;
            }

            RefreshHeader();
            FitContentSizeToViewport();
        }

        private void RefreshHeader()
        {
            if (headerText == null) return;
            string pPrefix = L.T("P", "O");

            if (activeBridge != null)
            {
                headerText.text =
                    $"{L.T("River Bridge", "Nehir Köprüsü")} ({pPrefix}{activeBridge.ownerPlayerId + 1})  |  " +
                    $"{L.T("Size", "Boyut")}: {activeBridge.width}x{activeBridge.height}";
                return;
            }

            if (activeSettlement == null || activeSettlement.definition == null) return;

            string sName = L.Name(activeSettlement.definition.settlementType.ToString(), activeSettlement.definition.displayName);
            GamePhaseManager gpm = GamePhaseManager.Instance;
            Region reg = gpm != null ? gpm.GetRegionById(activeSettlement.regionId) : null;
            string regName = reg != null ? reg.regionName : activeSettlement.regionId;

            int living = activeSettlement.GetLocalPopulation();
            int working = activeSettlement.GetTotalRequiredWorkers();
            int idle = activeSettlement.GetAvailableLocalWorkers();

            headerText.text =
                $"{sName} ({regName} - {pPrefix}{activeSettlement.ownerPlayerId + 1})  |  " +
                $"{L.T("Capacity", "Kapasite")}: {activeSettlement.MaxBuildingSlots}/{activeSettlement.UsedBuildingSlots}  |  " +
                $"{L.T("Living", "Yaşayan")}: {living}  {L.T("Working", "Çalışan")}: {working}  {L.T("Idle", "Boşta")}: {idle}";
        }

        private void FitContentSizeToViewport()
        {
            if (viewportRect == null || mapContentRect == null) return;

            Canvas.ForceUpdateCanvases();
            float vw = Mathf.Max(400f, viewportRect.rect.width);
            float vh = Mathf.Max(300f, viewportRect.rect.height);

            float targetAspect = (float)SettlementInteriorCanvasData.Width / SettlementInteriorCanvasData.Height;
            float viewAspect = vw / vh;

            float baseW;
            float baseH;
            if (viewAspect > targetAspect)
            {
                baseH = vh * 0.96f;
                baseW = baseH * targetAspect;
            }
            else
            {
                baseW = vw * 0.96f;
                baseH = baseW / targetAspect;
            }

            mapContentRect.sizeDelta = new Vector2(baseW, baseH);
            ApplyTransform();
        }

        private void ResetCameraView()
        {
            zoom = 1.15f;
            panOffset = Vector2.zero;
            ApplyTransform();
        }

        private void AdjustZoom(float delta)
        {
            zoom = Mathf.Clamp(zoom + delta, MinZoom, MaxZoom);
            ClampPan();
            ApplyTransform();
        }

        private void Update()
        {
            if (!IsOpen) return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Close();
                return;
            }

            HandleViewportPanAndZoom();
            HandleHoverInspection();

            // Akan nehir, deniz, çeşme ve yürüyen/uyuyan NPC animasyonu
            shimmerTimer += Time.unscaledDeltaTime;
            if (shimmerTimer >= 0.11f)
            {
                shimmerTimer = 0f;
                SettlementInteriorRenderer.ApplyAnimatedWater(canvasData, Time.unscaledTime);
            }
        }

        private void HandleViewportPanAndZoom()
        {
            if (viewportRect == null || mapContentRect == null) return;

            bool pointerInViewport = RectTransformUtility.RectangleContainsScreenPoint(viewportRect, Input.mousePosition, null);

            if (pointerInViewport)
            {
                float scroll = Input.GetAxis("Mouse ScrollWheel");
                if (Mathf.Abs(scroll) > 0.0001f)
                {
                    float oldZoom = zoom;
                    zoom = Mathf.Clamp(zoom + scroll * 1.4f, MinZoom, MaxZoom);

                    if (!Mathf.Approximately(oldZoom, zoom) &&
                        RectTransformUtility.ScreenPointToLocalPointInRectangle(viewportRect, Input.mousePosition, null, out Vector2 localCursor))
                    {
                        float ratio = zoom / oldZoom;
                        panOffset = localCursor - (localCursor - panOffset) * ratio;
                    }
                    ClampPan();
                    ApplyTransform();
                }

                if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))
                {
                    isDragging = true;
                    lastMouseScreenPos = Input.mousePosition;
                }
            }

            if (isDragging)
            {
                if (Input.GetMouseButton(0) || Input.GetMouseButton(1))
                {
                    Vector2 cur = Input.mousePosition;
                    Vector2 screenDelta = cur - lastMouseScreenPos;
                    lastMouseScreenPos = cur;

                    float scaleFactor = overlayCanvas != null ? overlayCanvas.scaleFactor : 1f;
                    if (scaleFactor > 0.01f)
                    {
                        panOffset += screenDelta / scaleFactor;
                        ClampPan();
                        ApplyTransform();
                    }
                }
                else
                {
                    isDragging = false;
                }
            }

            // Klavye (WASD / Ok tuşları) ile de gezme
            if (!InGameChatManager.IsTyping)
            {
                float kx = Input.GetAxisRaw("Horizontal");
                float ky = Input.GetAxisRaw("Vertical");
                if (Mathf.Abs(kx) > 0.01f || Mathf.Abs(ky) > 0.01f)
                {
                    Vector2 dir = new Vector2(kx, ky).normalized;
                    panOffset -= dir * (380f * Time.unscaledDeltaTime);
                    ClampPan();
                    ApplyTransform();
                }
            }
        }

        private void ClampPan()
        {
            if (viewportRect == null || mapContentRect == null) return;
            float vw = viewportRect.rect.width;
            float vh = viewportRect.rect.height;
            float cw = mapContentRect.sizeDelta.x * zoom;
            float ch = mapContentRect.sizeDelta.y * zoom;

            float maxPanX = Mathf.Max(60f, cw * 0.5f - vw * 0.18f);
            float maxPanY = Mathf.Max(60f, ch * 0.5f - vh * 0.18f);

            panOffset.x = Mathf.Clamp(panOffset.x, -maxPanX, maxPanX);
            panOffset.y = Mathf.Clamp(panOffset.y, -maxPanY, maxPanY);
        }

        private void ApplyTransform()
        {
            if (mapContentRect != null)
            {
                mapContentRect.localScale = Vector3.one * zoom;
                mapContentRect.anchoredPosition = panOffset;
            }
            if (zoomLabelText != null)
            {
                zoomLabelText.text = $"{Mathf.RoundToInt(zoom * 100f)}%";
            }
        }

        private void HandleHoverInspection()
        {
            if (statusText == null || mapContentRect == null || canvasData == null) return;

            string defaultHint = L.T(
                "Drag: Pan  |  Scroll Wheel: Zoom  |  Hover buildings to inspect  |  ESC: Close",
                "Sürükle: Gez  |  Tekerlek: Yakınlaştır/Uzaklaştır  |  Binaların üzerine gel: İncele  |  ESC: Kapat");

            if (viewportRect == null || !RectTransformUtility.RectangleContainsScreenPoint(viewportRect, Input.mousePosition, null))
            {
                statusText.text = defaultHint;
                return;
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(mapContentRect, Input.mousePosition, null, out Vector2 localPt))
            {
                float nx = (localPt.x / mapContentRect.sizeDelta.x) + 0.5f;
                float ny = (localPt.y / mapContentRect.sizeDelta.y) + 0.5f;

                if (nx >= 0f && nx <= 1f && ny >= 0f && ny <= 1f)
                {
                    int px = Mathf.FloorToInt(nx * SettlementInteriorCanvasData.Width);
                    int py = Mathf.FloorToInt(ny * SettlementInteriorCanvasData.Height);

                    for (int i = canvasData.interactiveRects.Count - 1; i >= 0; i--)
                    {
                        InteriorInteractiveRect ir = canvasData.interactiveRects[i];
                        if (ir.pixelRect.Contains(new Vector2Int(px, py)))
                        {
                            statusText.text = $"<b>{ir.title}</b>  —  {ir.subtitle}";
                            return;
                        }
                    }
                }
            }

            statusText.text = defaultHint;
        }

        private void DisposeCanvasData()
        {
            if (canvasData != null && canvasData.texture != null)
            {
                Destroy(canvasData.texture);
                canvasData.texture = null;
            }
            canvasData = null;
        }
    }
}
