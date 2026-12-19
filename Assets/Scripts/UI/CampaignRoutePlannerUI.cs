using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ConquerorOfDimension.Managers;
using ConquerorOfDimension.Simulation;
using ConquerorOfDimension.Visuals;

namespace ConquerorOfDimension.UI
{
    /// <summary>
    /// Ordu göndermek isteyen oyuncunun yalnızca kendi ekranında gördüğü,
    /// mevcut haritanın anlık piksel kopyası üzerinde en kısa rotayı hesaplayıp onayladığı sefer planlayıcısı.
    /// </summary>
    public class CampaignRoutePlannerUI : MonoBehaviour
    {
        public static CampaignRoutePlannerUI Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance.modalPanel != null && Instance.modalPanel.gameObject.activeSelf;

        private const int Scale = 4;
        private const int TexW = NotebookMapBuilder.GridWidth * Scale;
        private const int TexH = NotebookMapBuilder.GridHeight * Scale;

        private Canvas overlayCanvas;
        private RectTransform modalPanel;
        private TextMeshProUGUI headerText;
        private RawImage copyMapImage;
        private RectTransform copyMapRect;
        private TextMeshProUGUI routeInfoText;

        private Button ratio25Btn;
        private Button ratio50Btn;
        private Button ratio100Btn;
        private Button modeLandBridgeBtn;
        private Button modeSeaBtn;
        private Button requestPermBtn;
        private TextMeshProUGUI requestPermLabel;
        private Button confirmBtn;
        private TextMeshProUGUI confirmLabel;

        private Texture2D snapshotTex;
        private Color32[] buffer;

        private SettlementInstance sourceSettlement;
        private Region selectedTargetRegion;
        private ExpeditionRoutePlan currentPlan;
        private float sendRatio = 1.0f;
        private bool preferSeaRoute = false;

        public static CampaignRoutePlannerUI EnsureExists()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("CampaignRoutePlannerUI");
            return go.AddComponent<CampaignRoutePlannerUI>();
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

        private void OnDestroy()
        {
            if (snapshotTex != null) Destroy(snapshotTex);
            if (Instance == this) Instance = null;
        }

        private void BuildUI()
        {
            if (modalPanel != null) return;
            overlayCanvas = NotebookUITheme.EnsureOverlayCanvas("NotebookOverlayCanvas", 32);

            modalPanel = NotebookUITheme.CreatePanel("CampaignRoutePlannerModal", overlayCanvas.transform, new Color(0.10f, 0.11f, 0.12f, 0.68f), false, true);
            modalPanel.anchorMin = Vector2.zero;
            modalPanel.anchorMax = Vector2.one;
            modalPanel.offsetMin = Vector2.zero;
            modalPanel.offsetMax = Vector2.zero;

            RectTransform frame = NotebookUITheme.CreatePanel("PlannerFrame", modalPanel, NotebookUITheme.PaperWhite, true, true);
            frame.anchorMin = new Vector2(0.12f, 0.06f);
            frame.anchorMax = new Vector2(0.88f, 0.92f);
            frame.offsetMin = Vector2.zero;
            frame.offsetMax = Vector2.zero;

            RectTransform hdr = NotebookUITheme.CreatePanel("PlannerHeader", frame, NotebookUITheme.HeaderDark, false);
            hdr.anchorMin = new Vector2(0.01f, 0.915f);
            hdr.anchorMax = new Vector2(0.99f, 0.988f);
            hdr.offsetMin = Vector2.zero;
            hdr.offsetMax = Vector2.zero;

            headerText = NotebookUITheme.CreateText("PlannerHdrTxt", hdr, "", 16.5f, TextAlignmentOptions.MidlineLeft, Color.white, FontStyles.Bold);
            headerText.rectTransform.anchorMin = new Vector2(0.02f, 0.05f);
            headerText.rectTransform.anchorMax = new Vector2(0.88f, 0.95f);
            headerText.rectTransform.offsetMin = Vector2.zero;
            headerText.rectTransform.offsetMax = Vector2.zero;

            Button closeBtn = NotebookUITheme.CreateButton("ClosePlannerBtn", hdr, "X", Close, 16f, new Color(0.64f, 0.20f, 0.20f, 1f), Color.white);
            RectTransform clRt = closeBtn.GetComponent<RectTransform>();
            clRt.anchorMin = new Vector2(0.90f, 0.14f);
            clRt.anchorMax = new Vector2(0.985f, 0.86f);
            clRt.offsetMin = Vector2.zero;
            clRt.offsetMax = Vector2.zero;

            // Kopya Harita Görüntüleme Alanı
            RectTransform mapBox = NotebookUITheme.CreatePanel("CopyMapBox", frame, new Color(0.17f, 0.25f, 0.34f, 1f), true);
            mapBox.anchorMin = new Vector2(0.015f, 0.23f);
            mapBox.anchorMax = new Vector2(0.985f, 0.90f);
            mapBox.offsetMin = Vector2.zero;
            mapBox.offsetMax = Vector2.zero;

            GameObject imgGo = new GameObject("CopyMapRaw", typeof(RectTransform), typeof(RawImage));
            imgGo.transform.SetParent(mapBox, false);
            copyMapRect = imgGo.GetComponent<RectTransform>();
            copyMapRect.anchorMin = new Vector2(0.02f, 0.02f);
            copyMapRect.anchorMax = new Vector2(0.98f, 0.98f);
            copyMapRect.offsetMin = Vector2.zero;
            copyMapRect.offsetMax = Vector2.zero;

            copyMapImage = imgGo.GetComponent<RawImage>();
            AspectRatioFitter arf = imgGo.AddComponent<AspectRatioFitter>();
            arf.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            arf.aspectRatio = (float)TexW / TexH;

            // Alt Bilgi & Rota Onay Paneli
            RectTransform infoBar = NotebookUITheme.CreatePanel("RouteInfoBar", frame, NotebookUITheme.PanelMuted, true);
            infoBar.anchorMin = new Vector2(0.015f, 0.105f);
            infoBar.anchorMax = new Vector2(0.985f, 0.215f);
            infoBar.offsetMin = Vector2.zero;
            infoBar.offsetMax = Vector2.zero;

            routeInfoText = NotebookUITheme.CreateText("RouteInfoTxt", infoBar, "", 14f, TextAlignmentOptions.MidlineLeft, NotebookUITheme.InkBlack, FontStyles.Bold);
            NotebookUITheme.StretchFull(routeInfoText.rectTransform, 8f);

            RectTransform btnRow = NotebookUITheme.CreatePanel("PlannerActionRow", frame, NotebookUITheme.CardSurface, true);
            btnRow.anchorMin = new Vector2(0.015f, 0.015f);
            btnRow.anchorMax = new Vector2(0.985f, 0.095f);
            btnRow.offsetMin = Vector2.zero;
            btnRow.offsetMax = Vector2.zero;

            HorizontalLayoutGroup hlg = btnRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.padding = new RectOffset(8, 8, 6, 6);
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;

            ratio25Btn = NotebookUITheme.CreateButton("R25", btnRow, "25%", () => SetRatio(0.25f), 13.5f);
            ratio50Btn = NotebookUITheme.CreateButton("R50", btnRow, "50%", () => SetRatio(0.50f), 13.5f);
            ratio100Btn = NotebookUITheme.CreateButton("R100", btnRow, "100%", () => SetRatio(1.00f), 13.5f);

            modeLandBridgeBtn = NotebookUITheme.CreateButton("ModeLand", btnRow, L.T("Land / Bridge", "Kara / Köprü"), () => SetRouteMode(false), 13.5f);
            modeSeaBtn = NotebookUITheme.CreateButton("ModeSea", btnRow, L.T("Via Sea", "Denizden"), () => SetRouteMode(true), 13.5f);

            requestPermBtn = NotebookUITheme.CreateButton("ReqPerm", btnRow, L.T("Request Passage", "Geçiş İzni İste"), OnRequestPassageClicked, 13.5f,
                new Color(0.75f, 0.56f, 0.18f, 1f), Color.white);
            requestPermLabel = requestPermBtn.GetComponentInChildren<TextMeshProUGUI>();

            confirmBtn = NotebookUITheme.CreateButton("ConfirmMarch", btnRow, L.T("Confirm & Send Army", "Onayla ve Orduyu Gönder"), OnConfirmClicked, 14f,
                NotebookUITheme.ButtonSelected, Color.white);
            confirmLabel = confirmBtn.GetComponentInChildren<TextMeshProUGUI>();

            modalPanel.gameObject.SetActive(false);
        }

        public void Open(SettlementInstance source, Region initialTarget = null, float initialRatio = 1.0f)
        {
            if (source == null) return;
            BuildUI();

            sourceSettlement = source;
            selectedTargetRegion = initialTarget;
            sendRatio = initialRatio;
            preferSeaRoute = false;
            currentPlan = null;

            modalPanel.gameObject.SetActive(true);
            modalPanel.SetAsLastSibling();

            RecomputeRouteAndRender();
        }

        public void Close()
        {
            if (modalPanel != null) modalPanel.gameObject.SetActive(false);
        }

        private void SetRatio(float r)
        {
            sendRatio = r;
            RecomputeRouteAndRender();
        }

        private void SetRouteMode(bool sea)
        {
            preferSeaRoute = sea;
            RecomputeRouteAndRender();
        }

        private void Update()
        {
            if (!IsOpen) return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Close();
                return;
            }

            if (Input.GetMouseButtonUp(0) && copyMapRect != null &&
                RectTransformUtility.RectangleContainsScreenPoint(copyMapRect, Input.mousePosition, null))
            {
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(copyMapRect, Input.mousePosition, null, out Vector2 localPt))
                {
                    Rect r = copyMapRect.rect;
                    float nx = (localPt.x - r.xMin) / Mathf.Max(1f, r.width);
                    float ny = (localPt.y - r.yMin) / Mathf.Max(1f, r.height);
                    int gx = Mathf.Clamp(Mathf.FloorToInt(nx * NotebookMapBuilder.GridWidth), 0, NotebookMapBuilder.GridWidth - 1);
                    int gy = Mathf.Clamp(Mathf.FloorToInt(ny * NotebookMapBuilder.GridHeight), 0, NotebookMapBuilder.GridHeight - 1);

                    WorldGridMap grid = NotebookMapBuilder.Instance?.GridMap;
                    Region clicked = grid != null ? grid.GetRegionAt(gx, gy) : null;
                    if (clicked != null && clicked.regionId != sourceSettlement.regionId)
                    {
                        selectedTargetRegion = clicked;
                        RecomputeRouteAndRender();
                    }
                }
            }
        }

        private void RecomputeRouteAndRender()
        {
            GamePhaseManager gpm = GamePhaseManager.Instance;
            WorldGridMap grid = NotebookMapBuilder.Instance?.GridMap;
            PlayerState sender = sourceSettlement != null && gpm != null ? gpm.GetPlayer(sourceSettlement.ownerPlayerId) : null;
            if (gpm == null || grid == null || sender == null) return;

            string sName = L.Name(sourceSettlement.definition.settlementType.ToString(), sourceSettlement.definition.displayName);
            int totalGar = sourceSettlement.garrison != null ? sourceSettlement.garrison.GetTotalSoldierCount() : 0;
            int sendCount = sendRatio >= 0.99f ? totalGar : Mathf.Min(totalGar, Mathf.CeilToInt(totalGar * sendRatio));

            headerText.text = L.T(
                $"CAMPAIGN ROUTE PLANNER (PRIVATE)  —  From: {sName} ({sendCount}/{totalGar} troops)",
                $"SEFER ROTA PLANLAYICI (GİZLİ KOPYA HARİTA)  —  Çıkış: {sName} ({sendCount}/{totalGar} asker)");

            if (selectedTargetRegion != null)
            {
                Region srcRegion = gpm.GetRegionById(sourceSettlement.regionId);
                currentPlan = grid.FindExpeditionRoute(sourceSettlement, selectedTargetRegion, sender, gpm.GetPlayer, preferSeaRoute);
                if (currentPlan != null && currentPlan.isValid)
                {
                    currentPlan.travelDays = gpm.CalculateTravelDays(srcRegion, selectedTargetRegion);
                }
            }
            else
            {
                currentPlan = null;
            }

            RenderSnapshotMap(grid, gpm);
            UpdateBottomControls(gpm, sender, sendCount);
        }

        private void UpdateBottomControls(GamePhaseManager gpm, PlayerState sender, int sendCount)
        {
            HighlightButton(ratio25Btn, Mathf.Abs(sendRatio - 0.25f) < 0.05f);
            HighlightButton(ratio50Btn, Mathf.Abs(sendRatio - 0.50f) < 0.05f);
            HighlightButton(ratio100Btn, sendRatio >= 0.95f);

            modeLandBridgeBtn.gameObject.SetActive(selectedTargetRegion != null);
            modeSeaBtn.gameObject.SetActive(selectedTargetRegion != null);
            HighlightButton(modeLandBridgeBtn, !preferSeaRoute);
            HighlightButton(modeSeaBtn, preferSeaRoute);

            string legend =
                "<color=#1B7A34>■ " + L.T("Green: Clear", "Yeşil: Sorun Yok") + "</color>  |  " +
                "<color=#1E6EC8>■ " + L.T("Blue: Ship Req.", "Mavi: Gemi Gerek") + "</color>  |  " +
                "<color=#B38200>■ " + L.T("Yellow: Foreign Land", "Sarı: Yabancı Bölge") + "</color>  |  " +
                "<color=#C62828>■ " + L.T("Red: Blocked/Obstacle", "Kırmızı: Engel/Geçiş Yok") + "</color>";

            if (selectedTargetRegion == null)
            {
                routeInfoText.text = $"{legend}\n" + L.T(
                    "Click any target region on this map copy to compute the shortest route.",
                    "En kısa rotayı hesaplamak için bu harita kopyasından hedef bir bölgeye tıklayın.");
                requestPermBtn.gameObject.SetActive(false);
                confirmBtn.interactable = false;
                confirmLabel.text = L.T("Pick Target", "Hedef Seçin");
                return;
            }

            if (currentPlan == null || !currentPlan.isValid)
            {
                routeInfoText.text = $"{legend}\n" +
                    $"<color=#C62828><b>{L.T("RED WARNING (BLOCKED):", "KIRMIZI UYARI (ENGEL / GİDİŞ YOK):")}</b></color> {selectedTargetRegion.regionName} — " +
                    $"{(currentPlan != null ? currentPlan.statusMessage : L.T("No reachable path!", "Ulaşılabilir yol yok!"))}";
                requestPermBtn.gameObject.SetActive(false);
                confirmBtn.interactable = false;
                confirmLabel.text = L.T("Blocked", "Gidiş Yok");
                return;
            }

            bool crossesForeign = false;
            WorldGridMap grid = NotebookMapBuilder.Instance?.GridMap;
            if (grid != null && currentPlan.pathTiles != null)
            {
                for (int i = 0; i < currentPlan.pathTiles.Count; i++)
                {
                    Vector2Int pt = currentPlan.pathTiles[i];
                    if (grid.GetTerrain(pt.x, pt.y) != TileTerrain.Land) continue;
                    Region pr = grid.GetRegionAt(pt.x, pt.y);
                    if (pr != null && pr.ownerPlayerID != sender.playerId)
                    {
                        PlayerState ro = pr.ownerPlayerID >= 0 ? gpm.GetPlayer(pr.ownerPlayerID) : null;
                        if (ro == null || !sender.IsAlliedWith(ro))
                        {
                            crossesForeign = true;
                            break;
                        }
                    }
                }
            }

            bool enoughShips = true;
            string shipNote = "";
            if (currentPlan.requiresSea)
            {
                int cap = sender.GetTotalTroopTransportCapacity(gpm.catalog);
                enoughShips = cap >= sendCount;
                shipNote = $" ({cap}/{sendCount})";
            }

            string warningLine;
            if (currentPlan.blockedByWallOrGate || currentPlan.blockedByEnemyBridge)
            {
                warningLine = $"<color=#C62828><b>{L.T("RED WARNING (OBSTACLE):", "KIRMIZI UYARI (ENGEL VAR):")}</b></color> {currentPlan.statusMessage}";
            }
            else if (currentPlan.requiresSea)
            {
                warningLine = enoughShips
                    ? $"<color=#1E6EC8><b>{L.T("BLUE (SHIP REQUIRED):", "MAVİ UYARI (GEMİ GEREKİYOR):")}</b></color> {L.T("Ships ready", "Gemiler hazır")}{shipNote}."
                    : $"<color=#C62828><b>{L.T("BLUE/RED WARNING (NO SHIPS):", "MAVİ UYARI (GEMİ YETERSİZ):")}</b></color> {L.T("Cannot cross sea without enough Transport Ships", "Yeterli taşıma gemisi olmadan denizden gidemezsiniz")}{shipNote}!";
            }
            else if (crossesForeign)
            {
                warningLine = $"<color=#B38200><b>{L.T("YELLOW WARNING (FOREIGN TERRITORY):", "SARI UYARI (YABANCI BÖLGE):")}</b></color> {L.T("Route passes through territory you do not own!", "Rota sizin olmayan bölgeden geçecek!")}";
            }
            else
            {
                warningLine = $"<color=#1B7A34><b>{L.T("GREEN (CLEAR):", "YEŞİL (SORUN YOK):")}</b></color> {L.T("Route is open through friendly land/bridge.", "Yol açık, kendi toprağınızdan/köprünüzden sorunsuz geçilebilir.")}";
            }

            routeInfoText.text =
                $"{legend}\n" +
                $"<b>{selectedTargetRegion.regionName}</b> ({currentPlan.travelDays} {L.T("days", "gün")})  —  {warningLine}";

            bool canReqPerm = (currentPlan.blockedByEnemyBridge && !currentPlan.requiresSea) ||
                              (currentPlan.blockedByWallOrGate && currentPlan.blockingIsGate && !currentPlan.requiresSea);
            requestPermBtn.gameObject.SetActive(canReqPerm);
            if (canReqPerm)
            {
                requestPermLabel.text = currentPlan.blockedByEnemyBridge
                    ? L.T("Request Bridge Pass", "Köprü İzni İste")
                    : L.T("Request Gate Pass", "Kapı İzni İste");
            }

            bool readyToSend = sendCount > 0 && enoughShips && !(currentPlan.blockedByEnemyBridge && !currentPlan.requiresSea);
            confirmBtn.interactable = readyToSend;

            if (currentPlan.blockedByWallOrGate && !currentPlan.requiresSea)
                confirmLabel.text = L.T("Confirm (Wall Siege!)", "Onayla (Duvar Kuşatması!)");
            else
                confirmLabel.text = L.T("Confirm & Send Army", "Rotayı Onayla & Gönder");
        }

        private void OnRequestPassageClicked()
        {
            if (currentPlan == null || GamePhaseManager.Instance == null) return;

            DiplomaticProposalKind kind;
            string objId;
            if (currentPlan.blockedByEnemyBridge)
            {
                kind = DiplomaticProposalKind.BridgePassage;
                objId = currentPlan.blockingBridgeId;
            }
            else if (currentPlan.blockedByWallOrGate && currentPlan.blockingIsGate)
            {
                kind = DiplomaticProposalKind.GatePassage;
                objId = currentPlan.blockingWallId;
            }
            else return;

            if (GamePhaseManager.Instance.TryRequestEdgePassage(currentPlan.blockingOwnerPlayerId, kind, objId, out string r))
            {
                routeInfoText.text = L.T("Passage request sent! Waiting for owner's response in Diplomacy.",
                    "Geçiş izni talebi gönderildi! Sahibinin Diplomasi'den onaylaması bekleniyor.");
            }
            else
            {
                routeInfoText.text = r;
            }
        }

        private void OnConfirmClicked()
        {
            if (sourceSettlement == null || selectedTargetRegion == null || currentPlan == null || !currentPlan.isValid) return;

            bool forceAttackWall = currentPlan.blockedByWallOrGate && !currentPlan.requiresSea;
            if (GamePhaseManager.Instance.TryDispatchGarrisonRoute(
                sourceSettlement, selectedTargetRegion, sendRatio, currentPlan.requiresSea, forceAttackWall, out string reason))
            {
                Close();
                GamePhaseManager.Instance.NotifyWorldStateChanged();
            }
            else
            {
                routeInfoText.text = reason;
            }
        }

        private void RenderSnapshotMap(WorldGridMap grid, GamePhaseManager gpm)
        {
            if (snapshotTex == null)
            {
                snapshotTex = new Texture2D(TexW, TexH, TextureFormat.RGBA32, false);
                snapshotTex.filterMode = FilterMode.Point;
                snapshotTex.wrapMode = TextureWrapMode.Clamp;
                buffer = new Color32[TexW * TexH];
                copyMapImage.texture = snapshotTex;
            }

            // 1) Arazi, bölgeler ve nehir/deniz kopyası
            for (int gy = 0; gy < NotebookMapBuilder.GridHeight; gy++)
            {
                for (int gx = 0; gx < NotebookMapBuilder.GridWidth; gx++)
                {
                    TileTerrain t = grid.GetTerrain(gx, gy);
                    Color32 col;
                    if (t == TileTerrain.Ocean)
                    {
                        col = new Color32(58, 102, 148, 255);
                    }
                    else if (t == TileTerrain.River)
                    {
                        col = new Color32(72, 146, 212, 255);
                    }
                    else
                    {
                        Region reg = grid.GetRegionAt(gx, gy);
                        col = new Color32(228, 224, 212, 255);
                        if (reg != null && reg.ownerPlayerID >= 0 && DraftManager.Instance != null)
                        {
                            Color pc = DraftManager.Instance.GetPlayerColor(reg.ownerPlayerID);
                            Color tint = Color.Lerp(new Color(0.92f, 0.91f, 0.87f, 1f), pc, reg == selectedTargetRegion ? 0.55f : 0.28f);
                            col = new Color32((byte)(tint.r * 255), (byte)(tint.g * 255), (byte)(tint.b * 255), 255);
                        }
                        else if (reg == selectedTargetRegion)
                        {
                            col = new Color32(240, 210, 140, 255);
                        }
                    }

                    FillTile(gx, gy, col);

                    // Bölge sınır çizgileri
                    int rIdx = grid.GetRegionIndex(gx, gy);
                    if (rIdx >= 0)
                    {
                        if (grid.GetRegionIndex(gx - 1, gy) != rIdx) DrawSubRect(gx * Scale, gy * Scale, 1, Scale, new Color32(62, 62, 66, 255));
                        if (grid.GetRegionIndex(gx, gy - 1) != rIdx) DrawSubRect(gx * Scale, gy * Scale, Scale, 1, new Color32(62, 62, 66, 255));
                    }

                    // Yerleşke simgeleri
                    SettlementInstance s = grid.GetSettlementAt(gx, gy);
                    if (s != null)
                    {
                        DrawSubRect(gx * Scale + 1, gy * Scale + 1, Scale - 2, Scale - 2, new Color32(36, 36, 40, 255));
                    }

                    // Köprüler
                    MapBridgeInstance br = grid.GetBridgeAt(gx, gy);
                    if (br != null)
                    {
                        DrawSubRect(gx * Scale, gy * Scale, Scale, Scale, new Color32(186, 130, 68, 255));
                    }
                }
            }

            // 2) Haritadaki tüm dikili sur & kapılar (1-2 px çizgi)
            for (int i = 0; i < grid.mapWallEdges.Count; i++)
            {
                MapWallEdgeSegment seg = grid.mapWallEdges[i];
                if (seg == null || !seg.IsStanding) continue;

                Color32 wCol = seg.IsGate ? new Color32(242, 178, 48, 255) : new Color32(92, 54, 28, 255);
                if (seg.definition != null && seg.definition.wallType == WallType.StoneWall) wCol = new Color32(72, 76, 84, 255);
                else if (seg.definition != null && seg.definition.wallType == WallType.IronPortcullisGate) wCol = new Color32(36, 42, 52, 255);

                if (seg.orientation == EdgeOrientation.Horizontal)
                {
                    DrawSubRect(seg.startX * Scale, Mathf.Clamp(seg.startY * Scale - 1, 0, TexH - 2), seg.length * Scale, 2, wCol);
                }
                else
                {
                    DrawSubRect(Mathf.Clamp(seg.startX * Scale - 1, 0, TexW - 2), seg.startY * Scale, 2, seg.length * Scale, wCol);
                }
            }

            // 3) Hesaplanan En Kısa Piksel Rota Çizgisi (4 Renk: Yeşil / Mavi / Sarı / Kırmızı)
            PlayerState sender = sourceSettlement != null ? gpm.GetPlayer(sourceSettlement.ownerPlayerId) : null;
            if (currentPlan != null && currentPlan.isValid && currentPlan.pathTiles != null)
            {
                bool blocked = currentPlan.blockedByWallOrGate || currentPlan.blockedByEnemyBridge;
                for (int i = 0; i < currentPlan.pathTiles.Count; i++)
                {
                    Vector2Int pt = currentPlan.pathTiles[i];
                    Color32 stepCol = GetRouteTileColor(grid, gpm, sender, pt, blocked);
                    DrawSubRect(pt.x * Scale + 1, pt.y * Scale + 1, 2, 2, stepCol);

                    if (i > 0)
                    {
                        Vector2Int prev = currentPlan.pathTiles[i - 1];
                        int mx = (prev.x * Scale + 1 + pt.x * Scale + 1) / 2;
                        int my = (prev.y * Scale + 1 + pt.y * Scale + 1) / 2;
                        DrawSubRect(mx, my, 2, 2, stepCol);
                    }
                }
            }
            else if (selectedTargetRegion != null && sourceSettlement != null)
            {
                // Ulaşılamaz rota -> kırmızı uyarı çizgisi
                Vector2Int a = new Vector2Int(sourceSettlement.originX, sourceSettlement.originY);
                Vector2Int b = grid.GetRegionAnchorCell(selectedTargetRegion);
                int steps = Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y), 1);
                Color32 redCol = new Color32(226, 44, 44, 255);
                for (int s = 0; s <= steps; s++)
                {
                    float t = (float)s / steps;
                    int px = Mathf.RoundToInt(Mathf.Lerp(a.x, b.x, t) * Scale + 1);
                    int py = Mathf.RoundToInt(Mathf.Lerp(a.y, b.y, t) * Scale + 1);
                    if (s % 2 == 0) DrawSubRect(px, py, 2, 2, redCol);
                }
            }

            snapshotTex.SetPixels32(buffer);
            snapshotTex.Apply(false);
        }

        private static Color32 GetRouteTileColor(WorldGridMap grid, GamePhaseManager gpm, PlayerState sender, Vector2Int pt, bool blocked)
        {
            if (blocked) return new Color32(226, 44, 44, 255); // Kırmızı: Engel var

            TileTerrain t = grid.GetTerrain(pt.x, pt.y);
            if (t == TileTerrain.Ocean && grid.GetBridgeAt(pt.x, pt.y) == null)
                return new Color32(42, 148, 248, 255); // Mavi: Gemi gerekiyor

            if (t == TileTerrain.Land && sender != null)
            {
                Region reg = grid.GetRegionAt(pt.x, pt.y);
                if (reg != null && reg.ownerPlayerID != sender.playerId)
                {
                    PlayerState owner = reg.ownerPlayerID >= 0 ? gpm.GetPlayer(reg.ownerPlayerID) : null;
                    if (owner == null || !sender.IsAlliedWith(owner))
                        return new Color32(246, 200, 38, 255); // Sarı: Senin olmayan bölgeden geçilecek
                }
            }

            return new Color32(42, 204, 86, 255); // Yeşil: Gidilebilir, sorun yok
        }

        private void FillTile(int gx, int gy, Color32 col)
        {
            DrawSubRect(gx * Scale, gy * Scale, Scale, Scale, col);
        }

        private void DrawSubRect(int x0, int y0, int w, int h, Color32 col)
        {
            for (int y = Mathf.Max(0, y0); y < Mathf.Min(TexH, y0 + h); y++)
            {
                for (int x = Mathf.Max(0, x0); x < Mathf.Min(TexW, x0 + w); x++)
                {
                    buffer[y * TexW + x] = col;
                }
            }
        }

        private static void HighlightButton(Button btn, bool active)
        {
            if (btn == null) return;
            Image img = btn.GetComponent<Image>();
            TextMeshProUGUI lbl = btn.GetComponentInChildren<TextMeshProUGUI>();
            if (img != null) img.color = active ? NotebookUITheme.ButtonSelected : NotebookUITheme.ButtonNormal;
            if (lbl != null) lbl.color = active ? Color.white : NotebookUITheme.InkBlack;
        }
    }
}
