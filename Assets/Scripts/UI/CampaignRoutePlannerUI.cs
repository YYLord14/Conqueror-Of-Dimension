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
        public enum PlannerMode
        {
            Default = 0,
            SupportOnly = 1,
            AttackPlayer = 2,
            ViewArmies = 3,
            ViewGarrisons = 4,
            ViewFleets = 5,
            AttackHarbor = 6
        }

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
        private SettlementInstance selectedTargetSettlement;
        private ExpeditionRoutePlan currentPlan;
        private float sendRatio = 1.0f;
        private bool preferSeaRoute = false;
        private PlannerMode currentMode = PlannerMode.Default;
        private int attackTargetPlayerId = -1;
        private Fleet selectedAttackFleet;
        private readonly List<GameObject> mapMarkers = new List<GameObject>();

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

        public void Open(SettlementInstance source, Region initialTarget = null, float initialRatio = 1.0f, PlannerMode mode = PlannerMode.Default, int targetPlayerId = -1)
        {
            if (source == null) return;
            BuildUI();

            sourceSettlement = source;
            currentMode = mode;
            attackTargetPlayerId = targetPlayerId;
            selectedTargetRegion = initialTarget;
            selectedTargetSettlement = FindDefaultTargetSettlement(initialTarget, source != null ? source.ownerPlayerId : -1);
            sendRatio = initialRatio;
            preferSeaRoute = false;
            currentPlan = null;

            modalPanel.gameObject.SetActive(true);
            modalPanel.SetAsLastSibling();

            RecomputeRouteAndRender();
        }

        public void OpenOverview(PlannerMode mode)
        {
            BuildUI();
            sourceSettlement = null;
            selectedAttackFleet = null;
            selectedTargetRegion = null;
            selectedTargetSettlement = null;
            currentPlan = null;
            currentMode = mode;
            attackTargetPlayerId = -1;

            modalPanel.gameObject.SetActive(true);
            modalPanel.SetAsLastSibling();

            RecomputeRouteAndRender();
        }

        public void OpenFleetAttack(Fleet fleet)
        {
            if (fleet == null) return;
            BuildUI();
            selectedAttackFleet = fleet;
            sourceSettlement = GamePhaseManager.Instance != null ? GamePhaseManager.Instance.FindSettlementById(fleet.originHarborId) : null;
            selectedTargetRegion = null;
            selectedTargetSettlement = null;
            currentPlan = null;
            currentMode = PlannerMode.AttackHarbor;
            attackTargetPlayerId = -1;

            modalPanel.gameObject.SetActive(true);
            modalPanel.SetAsLastSibling();

            RecomputeRouteAndRender();
        }

        public void Close()
        {
            ClearMapMarkers();
            if (modalPanel != null) modalPanel.gameObject.SetActive(false);
        }

        private void ClearMapMarkers()
        {
            for (int i = 0; i < mapMarkers.Count; i++)
            {
                if (mapMarkers[i] != null) Destroy(mapMarkers[i]);
            }
            mapMarkers.Clear();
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

            if (currentMode != PlannerMode.ViewArmies && currentMode != PlannerMode.ViewGarrisons && currentMode != PlannerMode.ViewFleets &&
                (sourceSettlement != null || currentMode == PlannerMode.AttackHarbor) &&
                Input.GetMouseButtonUp(0) && copyMapRect != null &&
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
                    if (clicked != null)
                    {
                        SettlementInstance hitSet = FindSettlementAtCell(clicked, gx, gy);

                        if (currentMode == PlannerMode.AttackHarbor && selectedAttackFleet != null)
                        {
                            SettlementInstance targetHarbor = (hitSet != null && hitSet.definition != null && hitSet.definition.settlementType == SettlementType.Harbor && hitSet.ownerPlayerId != selectedAttackFleet.ownerPlayerId)
                                ? hitSet
                                : null;
                            if (targetHarbor == null)
                            {
                                for (int i = 0; i < clicked.Settlements.Count; i++)
                                {
                                    SettlementInstance s = clicked.Settlements[i];
                                    if (s != null && s.definition != null && s.definition.settlementType == SettlementType.Harbor && s.ownerPlayerId != selectedAttackFleet.ownerPlayerId)
                                    {
                                        targetHarbor = s;
                                        break;
                                    }
                                }
                            }
                            if (targetHarbor == null)
                            {
                                routeInfoText.text = L.T("Click a region/harbor with an enemy Harbor!", "Saldırmak için düşman Limanı bulunan bir yere tıklayın!");
                                return;
                            }
                            selectedTargetRegion = clicked;
                            selectedTargetSettlement = targetHarbor;
                            RecomputeRouteAndRender();
                            return;
                        }

                        bool sameRegion = sourceSettlement != null && clicked.regionId == sourceSettlement.regionId;
                        if (sameRegion && (hitSet == null || hitSet.ownerPlayerId == sourceSettlement.ownerPlayerId))
                        {
                            return;
                        }
                        if (currentMode == PlannerMode.SupportOnly)
                        {
                            GamePhaseManager gpm = GamePhaseManager.Instance;
                            PlayerState sender = gpm != null ? gpm.GetPlayer(sourceSettlement.ownerPlayerId) : null;
                            int ownerId = hitSet != null ? hitSet.ownerPlayerId : clicked.ownerPlayerID;
                            PlayerState owner = gpm != null && ownerId >= 0 ? gpm.GetPlayer(ownerId) : null;
                            if (owner == null || sender == null || (owner != sender && !sender.IsAlliedWith(owner)))
                            {
                                routeInfoText.text = $"<color=#C62828><b>{L.T("SUPPORT ONLY:", "SADECE DESTEK:")}</b></color> " +
                                    L.T("Pick one of your own or allied regions!", "Yalnızca kendi veya müttefik bölgenizi seçebilirsiniz!");
                                return;
                            }
                        }
                        else if (currentMode == PlannerMode.AttackPlayer && attackTargetPlayerId >= 0)
                        {
                            if (hitSet != null && hitSet.ownerPlayerId != attackTargetPlayerId)
                            {
                                hitSet = null;
                            }
                            if (hitSet == null)
                            {
                                // Bölgede hedef oyuncuya ait yerleşke var mı?
                                for (int i = 0; i < clicked.Settlements.Count; i++)
                                {
                                    if (clicked.Settlements[i] != null && clicked.Settlements[i].ownerPlayerId == attackTargetPlayerId)
                                    {
                                        hitSet = clicked.Settlements[i];
                                        break;
                                    }
                                }
                            }
                            if (hitSet == null && clicked.ownerPlayerID != attackTargetPlayerId)
                            {
                                string targetName = GamePhaseManager.Instance != null ? GamePhaseManager.Instance.GetColoredPlayerName(attackTargetPlayerId) : $"P{attackTargetPlayerId + 1}";
                                routeInfoText.text = L.T($"Select a settlement owned by {targetName}!", $"Lütfen {targetName} oyuncusuna ait bir yerleşke seçin!");
                                return;
                            }
                        }

                        selectedTargetRegion = clicked;
                        selectedTargetSettlement = hitSet ?? FindDefaultTargetSettlement(clicked, sourceSettlement.ownerPlayerId);
                        RecomputeRouteAndRender();
                    }
                }
            }
        }

        private void RecomputeRouteAndRender()
        {
            GamePhaseManager gpm = GamePhaseManager.Instance;
            WorldGridMap grid = NotebookMapBuilder.Instance?.GridMap;
            if (gpm == null || grid == null) return;

            ClearMapMarkers();

            if (currentMode == PlannerMode.ViewArmies || currentMode == PlannerMode.ViewGarrisons || currentMode == PlannerMode.ViewFleets)
            {
                PlayerState local = gpm.GetLocalPlayer();
                headerText.text = currentMode == PlannerMode.ViewArmies
                    ? L.T("ARMY POSITIONS ON MAP", "HARİTADA ORDU KONUMLARI")
                    : (currentMode == PlannerMode.ViewFleets
                        ? L.T("NAVAL FLEET POSITIONS ON MAP", "HARİTADA DONANMA KONUMLARI")
                        : L.T("GARRISON MILITIA ON MAP", "HARİTADA GARNİZON MİLİSLERİ"));

                RenderSnapshotMap(grid, gpm);
                RenderOverviewMarkers(grid, gpm, local);
                UpdateOverviewBottomControls(gpm, local);
                return;
            }

            if (currentMode == PlannerMode.AttackHarbor && selectedAttackFleet != null)
            {
                headerText.text = L.T(
                    $"NAVAL ATTACK — {selectedAttackFleet.captainName} ({selectedAttackFleet.GetTotalShipCount()} Warships)",
                    $"DONANMA SALDIRISI — {selectedAttackFleet.captainName} ({selectedAttackFleet.GetTotalShipCount()} Savaş Gemisi)");
                RenderSnapshotMap(grid, gpm);
                UpdateHarborAttackBottomControls(gpm);
                return;
            }

            PlayerState sender = sourceSettlement != null ? gpm.GetPlayer(sourceSettlement.ownerPlayerId) : null;
            if (sender == null) return;

            string sName = L.Name(sourceSettlement.definition.settlementType.ToString(), sourceSettlement.definition.displayName);
            Army regionArmy = sender.GetStationedArmyInRegion(sourceSettlement.regionId);
            int totalGar = (regionArmy != null && regionArmy.HasAliveUnits())
                ? regionArmy.GetTotalSoldierCount()
                : (sourceSettlement.garrison != null ? sourceSettlement.garrison.GetTotalSoldierCount() : 0);
            int sendCount = sendRatio >= 0.99f ? totalGar : Mathf.Min(totalGar, Mathf.CeilToInt(totalGar * sendRatio));

            string modeTag = currentMode == PlannerMode.SupportOnly
                ? L.T("SUPPORT ROUTE", "DESTEK ROTASI")
                : (currentMode == PlannerMode.AttackPlayer
                    ? L.T("ATTACK SETTLEMENT", "YERLEŞKE SALDIRISI")
                    : L.T("CAMPAIGN ROUTE PLANNER", "SEFER ROTA PLANLAYICI"));

            headerText.text = $"{modeTag}  —  {sName} ({sendCount}/{totalGar} {L.T("troops", "asker")})";

            if (selectedTargetRegion != null)
            {
                Region srcRegion = gpm.GetRegionById(sourceSettlement.regionId);
                if (selectedTargetRegion.regionId == sourceSettlement.regionId && selectedTargetSettlement != null && selectedTargetSettlement.ownerPlayerId != sourceSettlement.ownerPlayerId)
                {
                    currentPlan = new ExpeditionRoutePlan
                    {
                        isValid = true,
                        requiresSea = false,
                        travelDays = 1,
                        statusMessage = L.T("Same-region siege.", "Aynı bölge içi yerleşke kuşatması.")
                    };
                }
                else
                {
                    currentPlan = grid.FindExpeditionRoute(sourceSettlement, selectedTargetRegion, sender, gpm.GetPlayer, preferSeaRoute);
                    if (currentPlan != null && currentPlan.isValid)
                    {
                        currentPlan.travelDays = gpm.CalculateTravelDays(srcRegion, selectedTargetRegion);
                    }
                }
            }
            else
            {
                currentPlan = null;
            }

            RenderSnapshotMap(grid, gpm);
            UpdateBottomControls(gpm, sender, sendCount);
        }

        private void UpdateOverviewBottomControls(GamePhaseManager gpm, PlayerState local)
        {
            ratio25Btn.gameObject.SetActive(false);
            ratio50Btn.gameObject.SetActive(false);
            ratio100Btn.gameObject.SetActive(false);
            modeLandBridgeBtn.gameObject.SetActive(false);
            modeSeaBtn.gameObject.SetActive(false);
            requestPermBtn.gameObject.SetActive(false);
            confirmBtn.interactable = true;
            confirmLabel.text = L.T("Close", "Kapat");
            confirmBtn.onClick.RemoveAllListeners();
            confirmBtn.onClick.AddListener(Close);

            if (currentMode == PlannerMode.ViewArmies)
            {
                int armyCount = local != null ? local.armies.Count : 0;
                routeInfoText.text = L.T(
                    $"Showing {armyCount} active/marching army(s) with sword markers on the map.",
                    $"Haritada {armyCount} adet aktif/seferdeki ordunuz kılıç işareti ile gösteriliyor.");
            }
            else if (currentMode == PlannerMode.ViewFleets)
            {
                int fleetCount = local != null ? local.fleets.Count : 0;
                routeInfoText.text = L.T(
                    $"Showing {fleetCount} active/sailing naval fleet(s) with ship markers on the map.",
                    $"Haritada {fleetCount} adet aktif/seferdeki donanmanız gemi işareti ile gösteriliyor.");
            }
            else
            {
                routeInfoText.text = L.T(
                    "Showing current Garrison Militia counts in bubbles above your settlements.",
                    "Yerleşkelerinizin üzerindeki baloncuklarda mevcut Garnizon Milis sayıları gösteriliyor.");
            }
        }

        private void UpdateHarborAttackBottomControls(GamePhaseManager gpm)
        {
            ratio25Btn.gameObject.SetActive(false);
            ratio50Btn.gameObject.SetActive(false);
            ratio100Btn.gameObject.SetActive(false);
            modeLandBridgeBtn.gameObject.SetActive(false);
            modeSeaBtn.gameObject.SetActive(false);
            requestPermBtn.gameObject.SetActive(false);
            confirmBtn.onClick.RemoveAllListeners();
            confirmBtn.onClick.AddListener(OnConfirmClicked);

            if (selectedTargetSettlement == null || selectedTargetRegion == null)
            {
                routeInfoText.text = L.T("Click an enemy Harbor on the map to launch your naval fleet!",
                    "Donanmayı göndermek için haritadan düşman bir Liman'a tıklayın!");
                confirmBtn.interactable = false;
                confirmLabel.text = L.T("Pick Harbor", "Liman Seçin");
                return;
            }

            PlayerState sender = gpm.GetPlayer(selectedAttackFleet.ownerPlayerId);
            PlayerState targetOwner = gpm.GetPlayer(selectedTargetSettlement.ownerPlayerId);
            bool needsWar = sender != null && targetOwner != null && !sender.IsAlliedWith(targetOwner) && !sender.IsAtWarWith(targetOwner);
            string targetName = gpm.GetColoredPlayerName(selectedTargetSettlement.ownerPlayerId);

            if (needsWar)
            {
                routeInfoText.text = L.T($"Target Harbor in <b>{selectedTargetRegion.regionName}</b> ({targetName}) — Declare War first!",
                    $"Hedef Liman: <b>{selectedTargetRegion.regionName}</b> ({targetName}) — Önce Savaş Açmalısınız!");
                confirmBtn.interactable = true;
                confirmLabel.text = L.T("Declare War!", "Savaş Aç!");
            }
            else
            {
                routeInfoText.text = L.T($"Target Harbor in <b>{selectedTargetRegion.regionName}</b> ({targetName}) — Ready to sail!",
                    $"Hedef Liman: <b>{selectedTargetRegion.regionName}</b> ({targetName}) — Donanma saldırmaya hazır!");
                confirmBtn.interactable = true;
                confirmLabel.text = L.T("Launch Fleet", "Donanmayı Gönder");
            }
        }

        private void RenderOverviewMarkers(WorldGridMap grid, GamePhaseManager gpm, PlayerState local)
        {
            if (local == null || copyMapRect == null) return;

            if (currentMode == PlannerMode.ViewArmies)
            {
                for (int i = 0; i < local.armies.Count; i++)
                {
                    Army a = local.armies[i];
                    if (a == null || !a.HasAliveUnits()) continue;

                    Vector2Int cellPos;
                    string labelStr;
                    if (a.isMarching)
                    {
                        Region orgReg = gpm.GetRegionById(a.originRegionId);
                        Region dstReg = gpm.GetRegionById(a.targetRegionId);
                        Vector2Int c0 = orgReg != null ? grid.GetRegionAnchorCell(orgReg) : new Vector2Int(NotebookMapBuilder.GridWidth / 2, NotebookMapBuilder.GridHeight / 2);
                        Vector2Int c1 = dstReg != null ? grid.GetRegionAnchorCell(dstReg) : c0;
                        float t = Mathf.Clamp(1f - (float)a.remainingTravelDays / Mathf.Max(1, a.totalTravelDays), 0.15f, 0.90f);
                        cellPos = new Vector2Int(Mathf.RoundToInt(Mathf.Lerp(c0.x, c1.x, t)), Mathf.RoundToInt(Mathf.Lerp(c0.y, c1.y, t)));
                        int remD = GamePhaseManager.GetDisplayTravelDays(a.remainingTravelDays);
                        labelStr = $"{L.T("Army", "Ordu")} {a.GetTotalSoldierCount()} ({remD}g)";
                    }
                    else
                    {
                        Region curReg = gpm.GetRegionById(a.currentRegionId);
                        cellPos = curReg != null ? grid.GetRegionAnchorCell(curReg) : new Vector2Int(NotebookMapBuilder.GridWidth / 2, NotebookMapBuilder.GridHeight / 2);
                        labelStr = $"{L.T("Army", "Ordu")} {a.GetTotalSoldierCount()}";
                    }

                    SpawnMapMarker(cellPos.x, cellPos.y, labelStr, new Color(0.75f, 0.16f, 0.16f, 0.95f), Color.white, 118f, 30f);
                }
            }
            else if (currentMode == PlannerMode.ViewFleets)
            {
                for (int i = 0; i < local.fleets.Count; i++)
                {
                    Fleet f = local.fleets[i];
                    if (f == null || !f.HasAliveShips()) continue;

                    Vector2Int cellPos;
                    string labelStr;
                    if (f.isSailing)
                    {
                        Region orgReg = gpm.GetRegionById(f.originHarborId != null ? gpm.FindSettlementById(f.originHarborId)?.regionId : f.currentRegionId);
                        Region dstReg = gpm.GetRegionById(f.targetRegionId);
                        Vector2Int c0 = orgReg != null ? grid.GetRegionAnchorCell(orgReg) : new Vector2Int(NotebookMapBuilder.GridWidth / 2, NotebookMapBuilder.GridHeight / 2);
                        Vector2Int c1 = dstReg != null ? grid.GetRegionAnchorCell(dstReg) : c0;
                        float t = Mathf.Clamp(1f - (float)f.remainingTravelDays / Mathf.Max(1, f.totalTravelDays), 0.15f, 0.90f);
                        cellPos = new Vector2Int(Mathf.RoundToInt(Mathf.Lerp(c0.x, c1.x, t)), Mathf.RoundToInt(Mathf.Lerp(c0.y, c1.y, t)));
                        int remD = GamePhaseManager.GetDisplayTravelDays(f.remainingTravelDays);
                        labelStr = $"{L.T("Ship", "Gemi")} {f.GetTotalShipCount()} ({remD}g)";
                    }
                    else
                    {
                        SettlementInstance h = gpm.FindSettlementById(f.originHarborId);
                        if (h != null)
                        {
                            cellPos = new Vector2Int(h.originX + h.width / 2, h.originY + h.height / 2);
                        }
                        else
                        {
                            Region curReg = gpm.GetRegionById(f.currentRegionId);
                            cellPos = curReg != null ? grid.GetRegionAnchorCell(curReg) : new Vector2Int(NotebookMapBuilder.GridWidth / 2, NotebookMapBuilder.GridHeight / 2);
                        }
                        labelStr = $"{L.T("Ship", "Gemi")} {f.GetTotalShipCount()}";
                    }

                    SpawnMapMarker(cellPos.x, cellPos.y, labelStr, new Color(0.12f, 0.36f, 0.66f, 0.95f), Color.white, 118f, 30f);
                }
            }
            else if (currentMode == PlannerMode.ViewGarrisons)
            {
                for (int i = 0; i < local.settlements.Count; i++)
                {
                    SettlementInstance st = local.settlements[i];
                    if (st == null) continue;
                    int milCount = st.garrison != null ? st.garrison.GetTotalSoldierCount() : 0;
                    int cx = st.originX + st.width / 2;
                    int cy = st.originY + st.height;
                    string sTag = L.Name(st.definition.settlementType.ToString(), st.definition.displayName);
                    SpawnMapMarker(cx, cy, $"{sTag}: {milCount}", NotebookUITheme.PaperWhite, NotebookUITheme.InkBlack, 115f, 26f);
                }
            }
        }

        private void SpawnMapMarker(int gx, int gy, string text, Color bgCol, Color txtCol, float w, float h)
        {
            float nx = (gx + 0.5f) / NotebookMapBuilder.GridWidth;
            float ny = (gy + 0.5f) / NotebookMapBuilder.GridHeight;

            RectTransform badge = NotebookUITheme.CreatePanel("MapMarker", copyMapRect, bgCol, true);
            badge.anchorMin = new Vector2(nx, ny);
            badge.anchorMax = new Vector2(nx, ny);
            badge.pivot = new Vector2(0.5f, 0.5f);
            badge.sizeDelta = new Vector2(w, h);
            badge.anchoredPosition = Vector2.zero;

            TextMeshProUGUI tmp = NotebookUITheme.CreateText("MarkerTxt", badge, text, 12.5f, TextAlignmentOptions.Center, txtCol, FontStyles.Bold);
            NotebookUITheme.StretchFull(tmp.rectTransform, 2f);
            mapMarkers.Add(badge.gameObject);
        }

        private void UpdateBottomControls(GamePhaseManager gpm, PlayerState sender, int sendCount)
        {
            ratio25Btn.gameObject.SetActive(true);
            ratio50Btn.gameObject.SetActive(true);
            ratio100Btn.gameObject.SetActive(true);
            confirmBtn.onClick.RemoveAllListeners();
            confirmBtn.onClick.AddListener(OnConfirmClicked);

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
                    : $"<color=#C62828><b>{L.T("INSUFFICIENT SHIPS:", "GEMİ YETERSİZ:")}</b></color> {L.T("Insufficient ships, cannot send army!", "Gemi yetersiz, ordu gönderemiyoruz!")}{shipNote}";
            }
            else if (crossesForeign)
            {
                warningLine = $"<color=#B38200><b>{L.T("YELLOW WARNING (FOREIGN TERRITORY):", "SARI UYARI (YABANCI BÖLGE):")}</b></color> {L.T("Route passes through territory you do not own!", "Rota sizin olmayan bölgeden geçecek!")}";
            }
            else
            {
                warningLine = $"<color=#1B7A34><b>{L.T("GREEN (CLEAR):", "YEŞİL (SORUN YOK):")}</b></color> {L.T("Route is open through friendly land/bridge.", "Yol açık, kendi toprağınızdan/köprünüzden sorunsuz geçilebilir.")}";
            }

            int dispDays = GamePhaseManager.GetDisplayTravelDays(currentPlan.travelDays);
            PlayerState targetOwner = selectedTargetRegion.ownerPlayerID != -1 ? gpm.GetPlayer(selectedTargetRegion.ownerPlayerID) : null;
            bool needsWarDeclaration = targetOwner != null && targetOwner != sender &&
                                       !sender.IsAlliedWith(targetOwner) && !sender.IsAtWarWith(targetOwner);

            if (needsWarDeclaration)
            {
                warningLine = $"<color=#C62828><b>{L.T("NEUTRAL:", "TARAFSIZ:")}</b></color> {L.T("Declare War first to attack this region.", "Bu bölgeye saldırmak için önce Savaş Açmalısınız.")}  |  {warningLine}";
            }

            routeInfoText.text =
                $"{legend}\n" +
                $"<b>{selectedTargetRegion.regionName}</b> ({dispDays} {L.T("days", "gün")})  —  {warningLine}";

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
            if (needsWarDeclaration)
            {
                confirmBtn.interactable = true;
                confirmLabel.text = L.T("Declare War!", "Savaş Aç!");
            }
            else
            {
                confirmBtn.interactable = readyToSend;
                if (currentPlan.blockedByWallOrGate && !currentPlan.requiresSea)
                    confirmLabel.text = L.T("Confirm (Wall Siege!)", "Onayla (Duvar Kuşatması!)");
                else
                    confirmLabel.text = L.T("Confirm & Send Army", "Rotayı Onayla & Gönder");
            }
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
            if (currentMode == PlannerMode.AttackHarbor && selectedAttackFleet != null && selectedTargetSettlement != null)
            {
                GamePhaseManager g = GamePhaseManager.Instance;
                PlayerState s = g != null ? g.GetPlayer(selectedAttackFleet.ownerPlayerId) : null;
                PlayerState tOwner = g != null ? g.GetPlayer(selectedTargetSettlement.ownerPlayerId) : null;
                if (g != null && s != null && tOwner != null && tOwner != s && !s.IsAlliedWith(tOwner) && !s.IsAtWarWith(tOwner))
                {
                    if (g.TryDeclareWar(tOwner.playerId, out string wErr))
                        RecomputeRouteAndRender();
                    else
                        routeInfoText.text = wErr;
                    return;
                }
                string fErr = string.Empty;
                if (g != null && g.TryDispatchFleetAttack(selectedAttackFleet, selectedTargetSettlement, out fErr))
                {
                    Close();
                    g.NotifyWorldStateChanged();
                }
                else if (routeInfoText != null)
                {
                    routeInfoText.text = fErr;
                }
                return;
            }

            if (sourceSettlement == null || selectedTargetRegion == null || currentPlan == null || !currentPlan.isValid) return;

            GamePhaseManager gpm = GamePhaseManager.Instance;
            PlayerState sender = gpm != null ? gpm.GetPlayer(sourceSettlement.ownerPlayerId) : null;
            int ownerId = selectedTargetSettlement != null ? selectedTargetSettlement.ownerPlayerId : selectedTargetRegion.ownerPlayerID;
            PlayerState targetOwner = gpm != null && ownerId != -1 ? gpm.GetPlayer(ownerId) : null;
            if (gpm != null && sender != null && targetOwner != null && targetOwner != sender &&
                !sender.IsAlliedWith(targetOwner) && !sender.IsAtWarWith(targetOwner))
            {
                if (gpm.TryDeclareWar(targetOwner.playerId, out string warErr))
                    RecomputeRouteAndRender();
                else
                    routeInfoText.text = warErr;
                return;
            }

            bool forceAttackWall = currentPlan.blockedByWallOrGate && !currentPlan.requiresSea;
            if (GamePhaseManager.Instance.TryDispatchGarrisonRoute(
                sourceSettlement, selectedTargetRegion, sendRatio, currentPlan.requiresSea, forceAttackWall, out string reason, selectedTargetSettlement?.settlementId))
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

        private static SettlementInstance FindSettlementAtCell(Region reg, int gx, int gy)
        {
            if (reg == null) return null;
            for (int i = 0; i < reg.Settlements.Count; i++)
            {
                SettlementInstance s = reg.Settlements[i];
                if (s == null) continue;
                if (gx >= s.originX && gx < s.originX + s.width && gy >= s.originY && gy < s.originY + s.height)
                    return s;
            }
            return null;
        }

        private static SettlementInstance FindDefaultTargetSettlement(Region reg, int attackerPlayerId)
        {
            if (reg == null) return null;
            for (int i = 0; i < reg.Settlements.Count; i++)
            {
                SettlementInstance s = reg.Settlements[i];
                if (s != null && s.ownerPlayerId != attackerPlayerId)
                    return s;
            }
            return reg.Settlements.Count > 0 ? reg.Settlements[0] : null;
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
