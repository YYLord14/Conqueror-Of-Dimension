using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using ConquerorOfDimension.Data;
using ConquerorOfDimension.Managers;
using ConquerorOfDimension.Networking;
using ConquerorOfDimension.Simulation;
using ConquerorOfDimension.Visuals;

namespace ConquerorOfDimension.UI
{
    public class RegionGridUIManager : MonoBehaviour
    {
        public static RegionGridUIManager Instance;

        private enum MainHubCategory
        {
            None,
            Economy,
            Social,
            Political,
            Military,
            Diplomacy
        }

        private enum EconomySubTab
        {
            Wood,
            Stone,
            Iron,
            Food,
            Gold
        }

        private enum SocialSubTab
        {
            Population,
            Exchange
        }

        private enum MilitarySubTab
        {
            Units,
            Barracks,
            Navy,
            Defense,
            March
        }

        private Canvas overlayCanvas;

        // Sol Kenar Paneli (Bölge, Yerleşke Sürükle/Tıkla, Kurulu Binalar Listesi)
        private RectTransform leftSidebar;
        private TextMeshProUGUI leftRegionInfoText;
        private RectTransform leftPlacementRow;
        private RectTransform leftContent;
        private TextMeshProUGUI leftFeedbackText;

        // Sağ Kenar Paneli (5 Büyük Ana Kategori Butonu: Ekonomi, Sosyal, Siyasi, Askeri, Diplomasi)
        private RectTransform rightSidebar;
        private TextMeshProUGUI rightHeaderText;
        private Button[] mainCategoryButtons = new Button[5];
        private TextMeshProUGUI[] mainCategoryLabels = new TextMeshProUGUI[5];

        // Ortadaki Dallanan Yönetim Penceresi (5 Ana Butondan Birine Basınca Açılır)
        private RectTransform centerHubModal;
        private TextMeshProUGUI hubTitleText;
        private TextMeshProUGUI hubCloseLabel;
        private RectTransform hubSubTabBar;
        private RectTransform hubContent;
        private TextMeshProUGUI hubFeedbackText;

        private Region currentRegion;
        private Region hoveredRegion;
        private SettlementInstance selectedSettlement;
        private SettlementType? pendingPlacementType;
        private bool isDraggingPlacement = false;

        private MainHubCategory activeCategory = MainHubCategory.None;
        private EconomySubTab activeEconomySub = EconomySubTab.Wood;
        private SocialSubTab activeSocialSub = SocialSubTab.Population;
        private MilitarySubTab activeMilitarySub = MilitarySubTab.Units;
        private float selectedMarchRatio = 1.0f;

        private int diplomacyTargetPlayerId = -1;
        private bool tributeOfferIPay = true;
        private ResourceType tributeOfferResource = ResourceType.Wood;
        private int tributeOfferDailyAmount = 100;
        private int tributeOfferDays = 15;

        private SettlementInstance lastClickedSettlement;
        private float lastSettlementClickTime = -10f;
        private MapBridgeInstance lastClickedBridge;
        private float lastBridgeClickTime = -10f;
        private const float DoubleClickInterval = 0.42f;

        private bool pendingBridgePlacement = false;
        private bool bridgeHorizontal = true;
        private bool settlementRotated = false;
        private WallDefinitionSO pendingMapWallDef;

        public bool IsPlacingOnMap => pendingPlacementType.HasValue || pendingBridgePlacement || pendingMapWallDef != null;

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
            BuildAllPanels();

            if (GamePhaseManager.Instance != null)
            {
                GamePhaseManager.Instance.OnPhaseChanged += HandlePhaseChanged;
                GamePhaseManager.Instance.OnInitialPlacementTurnChanged += HandleInitialPlacementTurnChanged;
                GamePhaseManager.Instance.OnWorldStateChanged += RefreshAllUI;
            }
            L.OnLanguageChanged += OnLanguageChanged;

            RefreshAllUI();
        }

        private void OnDestroy()
        {
            if (GamePhaseManager.Instance != null)
            {
                GamePhaseManager.Instance.OnPhaseChanged -= HandlePhaseChanged;
                GamePhaseManager.Instance.OnInitialPlacementTurnChanged -= HandleInitialPlacementTurnChanged;
                GamePhaseManager.Instance.OnWorldStateChanged -= RefreshAllUI;
            }
            L.OnLanguageChanged -= OnLanguageChanged;
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            RefreshAllUI();
        }

        private void Update()
        {
            HandleMapHoverAndInput();
        }

        private void HandleMapHoverAndInput()
        {
            if (SettlementInteriorViewUI.IsOpen || CampaignRoutePlannerUI.IsOpen) return;
            if (NotebookMapBuilder.Instance == null || NotebookMapBuilder.Instance.GridMap == null || Camera.main == null) return;
            GamePhaseManager gpm = GamePhaseManager.Instance;
            if (gpm == null) return;

            // Escape ile açık merkez menüyü kapat (sohbet açık değilse)
            if (Input.GetKeyDown(KeyCode.Escape) && !InGameChatManager.IsTyping)
            {
                if (activeCategory != MainHubCategory.None)
                {
                    CloseCenterHub();
                    return;
                }
            }

            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (isDraggingPlacement) return;

            if (!overUI)
            {
                Vector3 wp = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                Vector2Int cell = NotebookMapBuilder.Instance.GridMap.WorldToGrid(wp);
                Region newHover = NotebookMapBuilder.Instance.GridMap.GetRegionAt(cell.x, cell.y);
                if (newHover != hoveredRegion)
                {
                    if (hoveredRegion != null) hoveredRegion.SetHovered(false);
                    hoveredRegion = newHover;
                    if (hoveredRegion != null) hoveredRegion.SetHovered(true);
                }
            }
            else if (hoveredRegion != null)
            {
                hoveredRegion.SetHovered(false);
                hoveredRegion = null;
            }

            if (pendingBridgePlacement)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
                {
                    CancelPlacement();
                    return;
                }
                if (Input.GetKeyDown(KeyCode.R))
                {
                    bridgeHorizontal = !bridgeHorizontal;
                }
                if (overUI)
                {
                    NotebookMapBuilder.Instance.HidePlacementGhost();
                    return;
                }

                Vector3 wpB = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                Vector2Int cellB = NotebookMapBuilder.Instance.GridMap.WorldToGrid(wpB);
                int bw = bridgeHorizontal ? 4 : 1;
                int bh = bridgeHorizontal ? 1 : 4;
                bool validB = NotebookMapBuilder.Instance.GridMap.CanPlaceBridge(cellB.x, cellB.y, bridgeHorizontal, gpm.LocalPlayerId, out _, out _, out string bReason);
                NotebookMapBuilder.Instance.ShowPlacementGhost(cellB.x, cellB.y, bw, bh, validB);
                SetFeedback(validB
                    ? L.T($"Bridge ({bw}x{bh}) [R: Rotate | Click: Place | Esc: Cancel]", $"Köprü ({bw}x{bh}) [R: Döndür | Tıkla: Kur | Esc: İptal]")
                    : bReason);

                if (Input.GetMouseButtonUp(0) && !CameraController.WasLeftDragged && !IsScreenPosOverSidebarOrTopBar(Input.mousePosition))
                {
                    if (gpm.TryBuildBridge(cellB.x, cellB.y, bridgeHorizontal, out string r))
                    {
                        pendingBridgePlacement = false;
                        NotebookMapBuilder.Instance.HidePlacementGhost();
                        SetFeedback(L.T("Bridge built!", "Köprü inşa edildi!"));
                        RefreshAllUI();
                    }
                    else SetFeedback(r);
                }
                return;
            }

            if (pendingMapWallDef != null)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
                {
                    CancelPlacement();
                    return;
                }
                if (overUI)
                {
                    NotebookMapBuilder.Instance.HidePlacementGhost();
                    return;
                }

                Vector3 wpW = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                WorldGridMap gridW = NotebookMapBuilder.Instance.GridMap;
                gridW.WorldPosToNearestUnitEdge(wpW, out int ux, out int uy, out EdgeOrientation edgeDir);
                bool validW = gridW.CanPlaceMapWall(pendingMapWallDef, ux, uy, edgeDir, gpm.LocalPlayerId, out string wReason);
                NotebookMapBuilder.Instance.ShowWallEdgeGhost(ux, uy, edgeDir, pendingMapWallDef.gridLengthUnits, pendingMapWallDef.isGate, validW);

                string wName = L.Name(pendingMapWallDef.wallType.ToString(), pendingMapWallDef.displayName);
                SetFeedback(validW
                    ? L.T($"{wName} (Len:{pendingMapWallDef.gridLengthUnits}) [Click: Place | RightClick/Esc: Done]",
                        $"{wName} (Uzunluk:{pendingMapWallDef.gridLengthUnits}) [Tıkla: Koy | SağTık/Esc: Bitir]")
                    : wReason);

                if (Input.GetMouseButtonUp(0) && !CameraController.WasLeftDragged && !IsScreenPosOverSidebarOrTopBar(Input.mousePosition))
                {
                    if (gpm.TryBuildMapWall(pendingMapWallDef, ux, uy, edgeDir, out string r))
                    {
                        SetFeedback(L.T($"Placed {wName}. Keep clicking or Esc to finish.", $"{wName} yerleştirildi. Devam edebilir veya Esc ile çıkabilirsiniz."));
                        RefreshAllUI();
                    }
                    else SetFeedback(r);
                }
                return;
            }

            if (pendingPlacementType.HasValue)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
                {
                    if (gpm.CurrentPhase == GamePhase.Planning)
                    {
                        CancelPlacement();
                        return;
                    }
                }

                if (pendingPlacementType.Value == SettlementType.Harbor && Input.GetKeyDown(KeyCode.R))
                {
                    settlementRotated = !settlementRotated;
                }

                if (overUI)
                {
                    NotebookMapBuilder.Instance.HidePlacementGhost();
                    return;
                }

                PreviewPlacementAtScreenPos(Input.mousePosition);

                if (Input.GetMouseButtonUp(0) && !CameraController.WasLeftDragged)
                {
                    TryCommitPlacementAtScreenPos(pendingPlacementType.Value, Input.mousePosition);
                }
                return;
            }

            NotebookMapBuilder.Instance.HidePlacementGhost();

            if (!overUI && Input.GetMouseButtonUp(0) && !CameraController.WasLeftDragged)
            {
                Vector3 wp = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                Vector2Int cell = NotebookMapBuilder.Instance.GridMap.WorldToGrid(wp);

                if (gpm.CurrentPhase == GamePhase.Draft && DraftManager.Instance != null)
                {
                    Region clicked = NotebookMapBuilder.Instance.GridMap.GetRegionAt(cell.x, cell.y);
                    if (clicked != null)
                    {
                        DraftManager.Instance.TrySelectRegion(clicked, out string reason);
                        if (!string.IsNullOrEmpty(reason)) SetFeedback(reason);
                        SelectRegionAndSettlement(clicked, null);
                    }
                    return;
                }

                SettlementInstance hitSettlement = NotebookMapBuilder.Instance.GridMap.GetSettlementAt(cell.x, cell.y);
                MapBridgeInstance hitBridge = NotebookMapBuilder.Instance.GridMap.GetBridgeAt(cell.x, cell.y);
                Region hitRegion = NotebookMapBuilder.Instance.GridMap.GetRegionAt(cell.x, cell.y);

                if (hitBridge != null && hitSettlement == null)
                {
                    bool isDoubleBridge = hitBridge == lastClickedBridge &&
                                          (Time.unscaledTime - lastBridgeClickTime) <= DoubleClickInterval;
                    if (isDoubleBridge)
                    {
                        lastClickedBridge = null;
                        lastBridgeClickTime = -10f;
                        SettlementInteriorViewUI.EnsureExists().OpenBridge(hitBridge);
                    }
                    else
                    {
                        lastClickedBridge = hitBridge;
                        lastBridgeClickTime = Time.unscaledTime;
                        SetFeedback(L.T("Bridge selected. Double-click to inspect.", "Köprü seçildi. Görünüm için 2 kez tıklayın."));
                    }
                    return;
                }

                if (hitSettlement != null)
                {
                    if (hitRegion == null) hitRegion = gpm.GetRegionById(hitSettlement.regionId);
                    SelectRegionAndSettlement(hitRegion, hitSettlement);

                    bool isDoubleClick = hitSettlement == lastClickedSettlement &&
                                         (Time.unscaledTime - lastSettlementClickTime) <= DoubleClickInterval;
                    if (isDoubleClick)
                    {
                        lastClickedSettlement = null;
                        lastSettlementClickTime = -10f;
                        SettlementInteriorViewUI.EnsureExists().Open(hitSettlement);
                    }
                    else
                    {
                        lastClickedSettlement = hitSettlement;
                        lastSettlementClickTime = Time.unscaledTime;
                        string sName = L.Name(hitSettlement.definition.settlementType.ToString(), hitSettlement.definition.displayName);
                        SetFeedback(L.T($"Selected {sName}. Double-click to open view.", $"{sName} seçildi. İç görünüm için 2 kez tıklayın."));
                    }
                }
                else if (hitRegion != null)
                {
                    SelectRegionAndSettlement(hitRegion, hitRegion.Settlements.Count > 0 ? hitRegion.Settlements[0] : null);
                    SetFeedback(L.T($"Selected {hitRegion.regionName}.", $"{hitRegion.regionName} seçildi."));
                }
            }
        }

        private void PreviewPlacementAtScreenPos(Vector2 screenPos)
        {
            if (!pendingPlacementType.HasValue || NotebookMapBuilder.Instance == null || Camera.main == null) return;
            GamePhaseManager gpm = GamePhaseManager.Instance;
            if (gpm == null || gpm.catalog == null) return;

            SettlementDefinitionSO def = gpm.catalog.GetSettlement(pendingPlacementType.Value);
            if (def == null) return;

            WorldGridMap grid = NotebookMapBuilder.Instance.GridMap;
            Vector3 world = Camera.main.ScreenToWorldPoint(screenPos);
            Vector2Int cell = grid.WorldToGrid(world);

            bool isHarbor = def.settlementType == SettlementType.Harbor;
            bool rotated = isHarbor && settlementRotated;
            int pw = rotated ? def.gridHeight : def.gridWidth;
            int ph = rotated ? def.gridWidth : def.gridHeight;

            int ownerToCheck = gpm.CurrentPhase == GamePhase.InitialPlacement ? gpm.InitialPlacementPlayerId : gpm.LocalPlayerId;
            bool valid = grid.CanPlaceSettlement(def, cell.x, cell.y, ownerToCheck, rotated, out _, out bool hasCoast, out bool hasRiver, out string reason);

            if (valid && gpm.CurrentPhase == GamePhase.Planning)
            {
                PlayerState local = gpm.GetLocalPlayer();
                if (local == null || !local.resources.CanAfford(def.buildCost))
                {
                    valid = false;
                    reason = L.T("Insufficient resources.", "Kaynak yetersiz.");
                }
            }

            NotebookMapBuilder.Instance.ShowPlacementGhost(cell.x, cell.y, pw, ph, valid);

            if (!valid) SetFeedback(isHarbor ? $"{reason} [R: {L.T("Rotate", "Döndür")}]" : reason);
            else
            {
                string geo = "";
                if (hasCoast) geo += L.T(" [Coast]", " [Kıyı]");
                if (hasRiver) geo += L.T(" [River]", " [Nehir]");
                if (isHarbor) geo += $" [R: {L.T("Rotate", "Döndür")}]";
                SetFeedback($"{L.Name(def.settlementType.ToString(), def.displayName)} ({pw}x{ph}){geo}");
            }
        }

        private void TryCommitPlacementAtScreenPos(SettlementType type, Vector2 screenPos)
        {
            if (NotebookMapBuilder.Instance == null || Camera.main == null || GamePhaseManager.Instance == null) return;
            if (IsScreenPosOverSidebarOrTopBar(screenPos))
            {
                NotebookMapBuilder.Instance.HidePlacementGhost();
                return;
            }

            Vector3 world = Camera.main.ScreenToWorldPoint(screenPos);
            Vector2Int cell = NotebookMapBuilder.Instance.GridMap.WorldToGrid(world);
            GamePhaseManager gpm = GamePhaseManager.Instance;

            if (gpm.CurrentPhase == GamePhase.InitialPlacement)
            {
                if (gpm.TryPlaceInitialSettlementOnWorld(cell.x, cell.y, out SettlementInstance created, out Region reg, out string reason))
                {
                    if (reg != null) currentRegion = reg;
                    if (created != null) selectedSettlement = created;
                    SetFeedback(L.T("Placed on map!", "Haritaya yerleştirildi!"));
                    RefreshAllUI();
                }
                else SetFeedback(reason);
            }
            else if (gpm.CurrentPhase == GamePhase.Planning)
            {
                bool rotated = type == SettlementType.Harbor && settlementRotated;
                if (gpm.TryBuildSettlementOnWorld(type, cell.x, cell.y, rotated, out SettlementInstance created, out Region reg, out string reason))
                {
                    if (reg != null) currentRegion = reg;
                    if (created != null) selectedSettlement = created;
                    pendingPlacementType = null;
                    NotebookMapBuilder.Instance.HidePlacementGhost();
                    SetFeedback(L.T("Settlement constructed on map!", "Yerleşke haritaya kuruldu!"));
                    RefreshAllUI();
                }
                else SetFeedback(reason);
            }
        }

        private static bool IsScreenPosOverSidebarOrTopBar(Vector2 screenPos)
        {
            float nx = screenPos.x / Mathf.Max(1f, Screen.width);
            float ny = screenPos.y / Mathf.Max(1f, Screen.height);
            return nx <= 0.238f || nx >= 0.810f || ny >= 0.895f;
        }

        private void CancelPlacement()
        {
            pendingPlacementType = null;
            pendingBridgePlacement = false;
            pendingMapWallDef = null;
            isDraggingPlacement = false;
            NotebookMapBuilder.Instance?.HidePlacementGhost();
            RefreshAllUI();
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            if (phase == GamePhase.InitialPlacement && GamePhaseManager.Instance != null)
            {
                CloseCenterHub();
                pendingPlacementType = GamePhaseManager.Instance.CurrentRequiredInitialSettlement;
                List<Region> owned = GamePhaseManager.Instance.GetRegionsOwnedBy(GamePhaseManager.Instance.InitialPlacementPlayerId);
                if (owned.Count > 0) currentRegion = owned[0];
            }
            else if (phase == GamePhase.Planning)
            {
                pendingPlacementType = null;
                NotebookMapBuilder.Instance?.HidePlacementGhost();
                if (GamePhaseManager.Instance != null)
                {
                    List<Region> owned = GamePhaseManager.Instance.GetRegionsOwnedBy(GamePhaseManager.Instance.LocalPlayerId);
                    if (owned.Count > 0) SelectRegionAndSettlement(owned[0], owned[0].Settlements.Count > 0 ? owned[0].Settlements[0] : null);
                }
            }
            else
            {
                CloseCenterHub();
                pendingPlacementType = null;
                NotebookMapBuilder.Instance?.HidePlacementGhost();
            }

            RefreshAllUI();
        }

        private void HandleInitialPlacementTurnChanged(int playerId, SettlementType neededType)
        {
            pendingPlacementType = neededType;
            if (GamePhaseManager.Instance != null)
            {
                List<Region> owned = GamePhaseManager.Instance.GetRegionsOwnedBy(playerId);
                if (owned.Count > 0) currentRegion = owned[0];
            }
            RefreshAllUI();
        }

        public void SelectRegionAndSettlement(Region region, SettlementInstance settlement)
        {
            currentRegion = region;
            selectedSettlement = settlement;
            RefreshAllUI();
        }

        private void BuildAllPanels()
        {
            overlayCanvas = NotebookUITheme.EnsureOverlayCanvas("NotebookOverlayCanvas", 25);

            BuildLeftSidebar();
            BuildRightHubButtons();
            BuildCenterHubModal();
        }

        private void BuildLeftSidebar()
        {
            SettlementInteriorViewUI.EnsureExists();
            CampaignRoutePlannerUI.EnsureExists();

            leftSidebar = NotebookUITheme.CreatePanel("LeftSettlementSidebar", overlayCanvas.transform, NotebookUITheme.PaperWhite, true, true);
            leftSidebar.anchorMin = new Vector2(0.005f, 0.01f);
            leftSidebar.anchorMax = new Vector2(0.235f, 0.892f);
            leftSidebar.offsetMin = Vector2.zero;
            leftSidebar.offsetMax = Vector2.zero;

            RectTransform headerBox = NotebookUITheme.CreatePanel("LeftHeader", leftSidebar, NotebookUITheme.HeaderDark, false);
            headerBox.anchorMin = new Vector2(0.02f, 0.885f);
            headerBox.anchorMax = new Vector2(0.98f, 0.99f);
            headerBox.offsetMin = Vector2.zero;
            headerBox.offsetMax = Vector2.zero;

            leftRegionInfoText = NotebookUITheme.CreateText("RegionInfo", headerBox, "", 14f, TextAlignmentOptions.MidlineLeft, Color.white, FontStyles.Bold);
            NotebookUITheme.StretchFull(leftRegionInfoText.rectTransform, 8f);

            leftPlacementRow = NotebookUITheme.CreatePanel("DirectPlaceRow", leftSidebar, NotebookUITheme.PanelMuted, true);
            leftPlacementRow.anchorMin = new Vector2(0.02f, 0.775f);
            leftPlacementRow.anchorMax = new Vector2(0.98f, 0.875f);
            leftPlacementRow.offsetMin = Vector2.zero;
            leftPlacementRow.offsetMax = Vector2.zero;

            HorizontalLayoutGroup hlg = leftPlacementRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 4f;
            hlg.padding = new RectOffset(4, 4, 4, 4);
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;

            RectTransform leftScroll = NotebookUITheme.CreateScrollArea("LeftScroll", leftSidebar, out leftContent);
            leftScroll.anchorMin = new Vector2(0.02f, 0.075f);
            leftScroll.anchorMax = new Vector2(0.98f, 0.765f);
            leftScroll.offsetMin = Vector2.zero;
            leftScroll.offsetMax = Vector2.zero;

            RectTransform leftFbBox = NotebookUITheme.CreatePanel("LeftFeedback", leftSidebar, NotebookUITheme.PanelMuted, true);
            leftFbBox.anchorMin = new Vector2(0.02f, 0.01f);
            leftFbBox.anchorMax = new Vector2(0.98f, 0.068f);
            leftFbBox.offsetMin = Vector2.zero;
            leftFbBox.offsetMax = Vector2.zero;

            leftFeedbackText = NotebookUITheme.CreateText("LeftFbTxt", leftFbBox, "", 13f, TextAlignmentOptions.MidlineLeft, NotebookUITheme.InkBlack, FontStyles.Bold);
            NotebookUITheme.StretchFull(leftFeedbackText.rectTransform, 6f);
        }

        private void BuildRightHubButtons()
        {
            rightSidebar = NotebookUITheme.CreatePanel("RightCategoryMenu", overlayCanvas.transform, NotebookUITheme.PaperWhite, true, true);
            rightSidebar.anchorMin = new Vector2(0.815f, 0.01f);
            rightSidebar.anchorMax = new Vector2(0.995f, 0.892f);
            rightSidebar.offsetMin = Vector2.zero;
            rightSidebar.offsetMax = Vector2.zero;

            RectTransform hdr = NotebookUITheme.CreatePanel("RightHdrBar", rightSidebar, NotebookUITheme.HeaderDark, false);
            hdr.anchorMin = new Vector2(0.04f, 0.90f);
            hdr.anchorMax = new Vector2(0.96f, 0.985f);
            hdr.offsetMin = Vector2.zero;
            hdr.offsetMax = Vector2.zero;

            rightHeaderText = NotebookUITheme.CreateText("RightHeader", hdr, "", 15.5f, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
            NotebookUITheme.StretchFull(rightHeaderText.rectTransform, 4f);

            MainHubCategory[] cats =
            {
                MainHubCategory.Economy,
                MainHubCategory.Social,
                MainHubCategory.Political,
                MainHubCategory.Military,
                MainHubCategory.Diplomacy
            };

            for (int i = 0; i < 5; i++)
            {
                MainHubCategory c = cats[i];
                float yTop = 0.875f - i * 0.172f;
                float yBot = yTop - 0.145f;

                Button btn = NotebookUITheme.CreateButton($"MainCat_{c}", rightSidebar, "", () => ToggleCategoryHub(c), 18f);
                RectTransform rt = btn.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.05f, yBot);
                rt.anchorMax = new Vector2(0.95f, yTop);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                mainCategoryButtons[i] = btn;
                mainCategoryLabels[i] = btn.GetComponentInChildren<TextMeshProUGUI>();
            }
        }

        private void BuildCenterHubModal()
        {
            centerHubModal = NotebookUITheme.CreatePanel("CenterBranchingHub", overlayCanvas.transform, NotebookUITheme.PaperWhite, true, true);
            centerHubModal.anchorMin = new Vector2(0.245f, 0.09f);
            centerHubModal.anchorMax = new Vector2(0.805f, 0.885f);
            centerHubModal.offsetMin = Vector2.zero;
            centerHubModal.offsetMax = Vector2.zero;

            RectTransform hdr = NotebookUITheme.CreatePanel("HubHdr", centerHubModal, NotebookUITheme.HeaderDark, false);
            hdr.anchorMin = new Vector2(0.015f, 0.89f);
            hdr.anchorMax = new Vector2(0.985f, 0.985f);
            hdr.offsetMin = Vector2.zero;
            hdr.offsetMax = Vector2.zero;

            hubTitleText = NotebookUITheme.CreateText("HubTitle", hdr, "", 20f, TextAlignmentOptions.MidlineLeft, Color.white, FontStyles.Bold);
            hubTitleText.rectTransform.anchorMin = new Vector2(0.02f, 0.05f);
            hubTitleText.rectTransform.anchorMax = new Vector2(0.78f, 0.95f);
            hubTitleText.rectTransform.offsetMin = Vector2.zero;
            hubTitleText.rectTransform.offsetMax = Vector2.zero;

            Button closeBtn = NotebookUITheme.CreateButton("HubCloseBtn", hdr, "Close (X)", CloseCenterHub, 15f);
            hubCloseLabel = closeBtn.GetComponentInChildren<TextMeshProUGUI>();
            RectTransform clRt = closeBtn.GetComponent<RectTransform>();
            clRt.anchorMin = new Vector2(0.80f, 0.14f);
            clRt.anchorMax = new Vector2(0.985f, 0.86f);
            clRt.offsetMin = Vector2.zero;
            clRt.offsetMax = Vector2.zero;

            hubSubTabBar = NotebookUITheme.CreatePanel("HubSubTabs", centerHubModal, NotebookUITheme.PanelMuted, true);
            hubSubTabBar.anchorMin = new Vector2(0.015f, 0.785f);
            hubSubTabBar.anchorMax = new Vector2(0.985f, 0.878f);
            hubSubTabBar.offsetMin = Vector2.zero;
            hubSubTabBar.offsetMax = Vector2.zero;

            HorizontalLayoutGroup subHlg = hubSubTabBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            subHlg.spacing = 6f;
            subHlg.padding = new RectOffset(6, 6, 5, 5);
            subHlg.childControlWidth = true;
            subHlg.childControlHeight = true;

            RectTransform scroll = NotebookUITheme.CreateScrollArea("HubScroll", centerHubModal, out hubContent);
            scroll.anchorMin = new Vector2(0.015f, 0.09f);
            scroll.anchorMax = new Vector2(0.985f, 0.775f);
            scroll.offsetMin = Vector2.zero;
            scroll.offsetMax = Vector2.zero;

            RectTransform fb = NotebookUITheme.CreatePanel("HubFeedback", centerHubModal, NotebookUITheme.PanelMuted, true);
            fb.anchorMin = new Vector2(0.015f, 0.015f);
            fb.anchorMax = new Vector2(0.985f, 0.08f);
            fb.offsetMin = Vector2.zero;
            fb.offsetMax = Vector2.zero;

            hubFeedbackText = NotebookUITheme.CreateText("HubFbTxt", fb, "", 14.5f, TextAlignmentOptions.MidlineLeft, NotebookUITheme.InkBlack, FontStyles.Bold);
            NotebookUITheme.StretchFull(hubFeedbackText.rectTransform, 8f);

            centerHubModal.gameObject.SetActive(false);
        }

        private void ToggleCategoryHub(MainHubCategory category)
        {
            if (activeCategory == category && centerHubModal.gameObject.activeSelf)
            {
                CloseCenterHub();
                return;
            }

            activeCategory = category;
            pendingPlacementType = null;
            pendingBridgePlacement = false;
            pendingMapWallDef = null;
            NotebookMapBuilder.Instance?.HidePlacementGhost();
            centerHubModal.gameObject.SetActive(true);
            RefreshAllUI();
        }

        public void CloseCenterHub()
        {
            activeCategory = MainHubCategory.None;
            if (centerHubModal != null) centerHubModal.gameObject.SetActive(false);
            RefreshRightButtonsHighlight();
        }

        private void RefreshAllUI()
        {
            if (leftSidebar == null) return;

            GamePhaseManager gpm = GamePhaseManager.Instance;
            if (gpm != null && currentRegion == null)
            {
                List<Region> owned = gpm.GetRegionsOwnedBy(gpm.LocalPlayerId);
                if (owned.Count > 0) SelectRegionAndSettlement(owned[0], owned[0].Settlements.Count > 0 ? owned[0].Settlements[0] : null);
                else if (gpm.allRegions.Count > 0) SelectRegionAndSettlement(gpm.allRegions[0], null);
            }

            if (gpm != null && gpm.CurrentPhase == GamePhase.InitialPlacement)
            {
                pendingPlacementType = gpm.CurrentRequiredInitialSettlement;
            }

            RefreshLeftSidebar();
            RefreshRightButtonsHighlight();

            if (centerHubModal != null && centerHubModal.gameObject.activeSelf && activeCategory != MainHubCategory.None)
            {
                RefreshCenterHub();
            }
        }

        private void RefreshRightButtonsHighlight()
        {
            if (rightHeaderText == null) return;

            if (selectedSettlement != null)
            {
                string sName = L.Name(selectedSettlement.definition.settlementType.ToString(), selectedSettlement.definition.displayName);
                rightHeaderText.text = $"{sName}\n({selectedSettlement.UsedBuildingSlots}/{selectedSettlement.MaxBuildingSlots} {L.T("Slots", "Slot")})";
            }
            else
            {
                rightHeaderText.text = L.T("COMMAND MENU", "YÖNETİM MENÜSÜ");
            }

            string[] titles =
            {
                L.T("Economy", "Ekonomi"),
                L.T("Social", "Sosyal"),
                L.T("Political", "Siyasi"),
                L.T("Military", "Askeri"),
                L.T("Diplomacy", "Diplomasi")
            };

            MainHubCategory[] cats =
            {
                MainHubCategory.Economy,
                MainHubCategory.Social,
                MainHubCategory.Political,
                MainHubCategory.Military,
                MainHubCategory.Diplomacy
            };

            for (int i = 0; i < 5; i++)
            {
                if (mainCategoryLabels[i] != null) mainCategoryLabels[i].text = titles[i];
                bool isSel = activeCategory == cats[i];
                if (mainCategoryButtons[i] != null)
                {
                    Image img = mainCategoryButtons[i].GetComponent<Image>();
                    if (img != null) img.color = isSel ? NotebookUITheme.ButtonSelected : NotebookUITheme.ButtonNormal;
                    if (mainCategoryLabels[i] != null) mainCategoryLabels[i].color = isSel ? Color.white : NotebookUITheme.InkBlack;
                }
            }
        }

        private void RefreshLeftSidebar()
        {
            ClearChildren(leftPlacementRow);
            ClearChildren(leftContent);

            GamePhaseManager gpm = GamePhaseManager.Instance;
            if (currentRegion == null)
            {
                leftRegionInfoText.text = L.T("Select a region on the map.", "Haritadan bir bölge seçin.");
            }
            else
            {
                string pPrefix = L.T("P", "O");
                string ownerText = currentRegion.ownerPlayerID >= 0 ? $"{pPrefix}{currentRegion.ownerPlayerID + 1}" : L.T("Unowned", "Boş");
                leftRegionInfoText.text = $"{currentRegion.regionName}  |  {L.T("Owner", "Sahip")}: {ownerText}\n" +
                    L.T("Drag/click settlements onto map.", "Yerleşkeleri haritaya sürükle/tıkla.");
            }

            if (gpm != null && gpm.CurrentPhase == GamePhase.InitialPlacement)
            {
                SettlementType req = gpm.CurrentRequiredInitialSettlement;
                CreateDragSettlementButton(req, L.T(req == SettlementType.Capital ? "Drag Capital\n(2x2)" : "Drag Village\n(2x2)",
                    req == SettlementType.Capital ? "Başkent Sürükle\n(2x2)" : "Köy Sürükle\n(2x2)"), true);
            }
            else if (gpm != null && gpm.CurrentPhase == GamePhase.Planning)
            {
                SettlementType[] types = { SettlementType.Village, SettlementType.Town, SettlementType.City, SettlementType.Fortress, SettlementType.Harbor };
                for (int i = 0; i < types.Length; i++)
                {
                    SettlementType st = types[i];
                    SettlementDefinitionSO def = gpm.catalog != null ? gpm.catalog.GetSettlement(st) : null;
                    if (def == null) continue;
                    string lbl = $"{L.Name(st.ToString(), def.displayName)}\n{def.gridWidth}x{def.gridHeight}";
                    CreateDragSettlementButton(st, lbl, pendingPlacementType.HasValue && pendingPlacementType.Value == st);
                }
            }
            else
            {
                NotebookUITheme.CreateText("DraftHint", leftPlacementRow,
                    L.T("Finish Draft to place Capital & Village.", "Yerleşim için önce Draft'ı bitirin."),
                    13f, TextAlignmentOptions.Center, NotebookUITheme.SlateGray);
            }

            if (currentRegion != null)
            {
                AddLeftSectionHeader(L.T($"Settlements in {currentRegion.regionName} ({currentRegion.Settlements.Count})",
                    $"{currentRegion.regionName} Yerleşkeleri ({currentRegion.Settlements.Count})"));

                for (int i = 0; i < currentRegion.Settlements.Count; i++)
                {
                    SettlementInstance s = currentRegion.Settlements[i];
                    bool isSel = s == selectedSettlement;
                    string sName = L.Name(s.definition.settlementType.ToString(), s.definition.displayName);
                    string label = $"{sName}  [{s.UsedBuildingSlots}/{s.MaxBuildingSlots}]";
                    Button btn = NotebookUITheme.CreateButton($"SelSet_{i}", leftContent, label, () =>
                    {
                        bool isDouble = s == lastClickedSettlement && (Time.unscaledTime - lastSettlementClickTime) <= DoubleClickInterval;
                        selectedSettlement = s;
                        if (isDouble)
                        {
                            lastClickedSettlement = null;
                            lastSettlementClickTime = -10f;
                            SettlementInteriorViewUI.EnsureExists().Open(s);
                        }
                        else
                        {
                            lastClickedSettlement = s;
                            lastSettlementClickTime = Time.unscaledTime;
                        }
                        RefreshAllUI();
                    }, 14.5f, isSel ? NotebookUITheme.ButtonSelected : NotebookUITheme.ButtonNormal, isSel ? Color.white : NotebookUITheme.InkBlack);
                    btn.gameObject.AddComponent<LayoutElement>().preferredHeight = 42f;
                }
            }

            if (selectedSettlement != null)
            {
                ResourceBundle inc = selectedSettlement.GetDailyIncome();
                int workers = selectedSettlement.GetTotalRequiredWorkers();
                int localPop = selectedSettlement.GetLocalPopulation();
                int idleWorkers = selectedSettlement.GetAvailableLocalWorkers();
                int shipCap = selectedSettlement.GetShipCapacityBonus();
                int wallHp = selectedSettlement.GetTotalStandingWallHealth();
                int garrison = selectedSettlement.garrison != null ? selectedSettlement.garrison.GetTotalSoldierCount() : 0;
                string sName = L.Name(selectedSettlement.definition.settlementType.ToString(), selectedSettlement.definition.displayName);

                AddLeftSectionHeader(L.T($"Selected: {sName}", $"Seçili: {sName}"));

                Button inspectBtn = NotebookUITheme.CreateButton("OpenInteriorViewBtn", leftContent,
                    L.T("Open Top-Down View (Double-Click)", "Kuş Bakışı Görünümü Aç (Çift Tıkla)"),
                    () => SettlementInteriorViewUI.EnsureExists().Open(selectedSettlement),
                    13.5f, NotebookUITheme.ButtonSelected, Color.white);
                inspectBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;
                AddLeftInfoCard(
                    $"{L.T("Capacity", "Kapasite")}: {selectedSettlement.UsedBuildingSlots} / {selectedSettlement.MaxBuildingSlots} {L.T("Slots", "Slot")}\n" +
                    $"{L.T("Local Pop", "Yerel Nüfus")}: {localPop} ({L.T("Work", "Çalışan")}: {workers} | {L.T("Idle", "Boş")}: {idleWorkers})\n" +
                    $"{L.T("Coast", "Kıyı")}: {(selectedSettlement.hasCoastAccess ? L.T("Yes", "Var") : L.T("No", "Yok"))}  |  " +
                    $"{L.T("River", "Nehir")}: {(selectedSettlement.hasRiverAccess ? L.T("Yes", "Var") : L.T("No", "Yok"))}\n" +
                    $"{L.T("Daily", "Günlük")}: {FormatIncomeLine(inc)}\n" +
                    $"+{L.T("Ship", "Gemi")}: {shipCap} | {L.T("Wall", "Sur")}: {wallHp} | {L.T("Garrison", "Garnizon")}: {garrison}",
                    128f
                );

                AddLeftSectionHeader(L.T($"Buildings Inside ({selectedSettlement.buildings.Count})", $"Yerleşke İçi Binalar ({selectedSettlement.buildings.Count})"));
                if (selectedSettlement.buildings.Count == 0)
                {
                    AddLeftInfoCard(L.T("No buildings yet. Use right menu.", "Henüz bina yok. Sağ menüyü kullanın."), 44f);
                }
                else
                {
                    Dictionary<string, int> counts = new Dictionary<string, int>();
                    Dictionary<string, BuildingDefinitionSO> defs = new Dictionary<string, BuildingDefinitionSO>();
                    for (int i = 0; i < selectedSettlement.buildings.Count; i++)
                    {
                        BuildingDefinitionSO b = selectedSettlement.buildings[i];
                        if (b == null) continue;
                        if (!counts.ContainsKey(b.buildingId))
                        {
                            counts[b.buildingId] = 0;
                            defs[b.buildingId] = b;
                        }
                        counts[b.buildingId]++;
                    }

                    foreach (var kvp in counts)
                    {
                        BuildingDefinitionSO b = defs[kvp.Key];
                        int n = kvp.Value;
                        string bName = L.Name(b.buildingId, b.displayName);
                        string line = $"<b>{bName} x{n}</b>";
                        ResourceBundle bInc = default;
                        bInc.Add(b.dailyIncome, n);
                        if (bInc.wood > 0 || bInc.food > 0 || bInc.stone > 0 || bInc.iron > 0 || bInc.gold > 0)
                            line += $"\n  {FormatIncomeLine(bInc)}";
                        else if (b.populationBonus > 0)
                            line += $" (+{b.populationBonus * n} {L.T("Pop", "Nüfus")})";
                        else if (b.shipCapacityBonus > 0)
                            line += $" (+{b.shipCapacityBonus * n} {L.T("Ships", "Gemi")})";

                        AddLeftInfoCard(line, 52f);
                    }
                }
            }
        }

        private void CreateDragSettlementButton(SettlementType type, string label, bool selected)
        {
            Button btn = NotebookUITheme.CreateButton($"Drag_{type}", leftPlacementRow, label, () =>
            {
                if (pendingPlacementType.HasValue && pendingPlacementType.Value == type && GamePhaseManager.Instance?.CurrentPhase == GamePhase.Planning)
                {
                    CancelPlacement();
                }
                else
                {
                    CloseCenterHub();
                    pendingPlacementType = type;
                    SettlementDefinitionSO def = GamePhaseManager.Instance?.catalog?.GetSettlement(type);
                    if (def != null) SetFeedback($"{L.Name(type.ToString(), def.displayName)}: {FormatCost(def.buildCost)}");
                    RefreshLeftSidebar();
                }
            }, 12f, selected ? NotebookUITheme.ButtonSelected : NotebookUITheme.ButtonNormal, selected ? Color.white : NotebookUITheme.InkBlack);

            SettlementDragButton drag = btn.gameObject.AddComponent<SettlementDragButton>();
            drag.Initialize(
                type,
                onBeginDrag: t =>
                {
                    CloseCenterHub();
                    pendingPlacementType = t;
                    isDraggingPlacement = true;
                },
                onDrag: pos =>
                {
                    if (!IsScreenPosOverSidebarOrTopBar(pos)) PreviewPlacementAtScreenPos(pos);
                    else NotebookMapBuilder.Instance?.HidePlacementGhost();
                },
                onEndDrag: (t, pos) =>
                {
                    isDraggingPlacement = false;
                    TryCommitPlacementAtScreenPos(t, pos);
                }
            );
        }

        private void RefreshCenterHub()
        {
            ClearChildren(hubSubTabBar);
            ClearChildren(hubContent);

            hubCloseLabel.text = L.T("Close (X)", "Kapat (X)");

            GamePhaseManager gpm = GamePhaseManager.Instance;
            if (gpm == null || gpm.catalog == null) return;

            PlayerState local = gpm.GetLocalPlayer();
            bool isPlanning = gpm.CurrentPhase == GamePhase.Planning;
            bool ownsSelected = selectedSettlement != null && local != null && selectedSettlement.ownerPlayerId == local.playerId;

            string settlementTag = selectedSettlement != null
                ? $" — {L.Name(selectedSettlement.definition.settlementType.ToString(), selectedSettlement.definition.displayName)} ({selectedSettlement.UsedBuildingSlots}/{selectedSettlement.MaxBuildingSlots})"
                : "";

            switch (activeCategory)
            {
                case MainHubCategory.Economy:
                    hubTitleText.text = L.T("ECONOMY", "EKONOMİ") + settlementTag;
                    PopulateEconomyHub(gpm, local, isPlanning && ownsSelected);
                    break;
                case MainHubCategory.Social:
                    hubTitleText.text = L.T("SOCIAL & EXCHANGE", "SOSYAL & DÖNÜŞÜM") + settlementTag;
                    PopulateSocialHub(gpm, local, isPlanning && ownsSelected);
                    break;
                case MainHubCategory.Political:
                    hubTitleText.text = L.T("POLITICAL & GOVERNANCE", "SİYASİ & YÖNETİM") + settlementTag;
                    PopulatePoliticalHub(gpm, local, isPlanning, isPlanning && ownsSelected);
                    break;
                case MainHubCategory.Military:
                    hubTitleText.text = L.T("MILITARY", "ASKERİ") + settlementTag;
                    PopulateMilitaryHub(gpm, local, isPlanning, isPlanning && ownsSelected);
                    break;
                case MainHubCategory.Diplomacy:
                    hubTitleText.text = L.T("DIPLOMACY & TRADE", "DİPLOMASİ & TİCARET");
                    PopulateDiplomacyHub(gpm, local, isPlanning);
                    break;
            }
        }

        private void PopulateEconomyHub(GamePhaseManager gpm, PlayerState local, bool canBuild)
        {
            AddSubTabButton(L.T("Wood", "Odun Üretimi"), activeEconomySub == EconomySubTab.Wood, () => { activeEconomySub = EconomySubTab.Wood; RefreshCenterHub(); });
            AddSubTabButton(L.T("Stone", "Taş Üretimi"), activeEconomySub == EconomySubTab.Stone, () => { activeEconomySub = EconomySubTab.Stone; RefreshCenterHub(); });
            AddSubTabButton(L.T("Iron", "Demir Üretimi"), activeEconomySub == EconomySubTab.Iron, () => { activeEconomySub = EconomySubTab.Iron; RefreshCenterHub(); });
            AddSubTabButton(L.T("Food", "Yemek Üretimi"), activeEconomySub == EconomySubTab.Food, () => { activeEconomySub = EconomySubTab.Food; RefreshCenterHub(); });
            AddSubTabButton(L.T("Gold", "Altın Üretimi"), activeEconomySub == EconomySubTab.Gold, () => { activeEconomySub = EconomySubTab.Gold; RefreshCenterHub(); });

            if (selectedSettlement == null)
            {
                AddHubInfoBox(L.T("Select a settlement from the left list or map first.", "Önce sol listeden veya haritadan yerleşke seçin."));
                return;
            }

            ResourceType targetType = ResourceType.Wood;
            switch (activeEconomySub)
            {
                case EconomySubTab.Wood: targetType = ResourceType.Wood; break;
                case EconomySubTab.Stone: targetType = ResourceType.Stone; break;
                case EconomySubTab.Iron: targetType = ResourceType.Iron; break;
                case EconomySubTab.Food: targetType = ResourceType.Food; break;
                case EconomySubTab.Gold: targetType = ResourceType.Gold; break;
            }

            for (int i = 0; i < gpm.catalog.buildings.Count; i++)
            {
                BuildingDefinitionSO b = gpm.catalog.buildings[i];
                if (b == null || b.category != BuildingCategory.Economy) continue;
                if (b.dailyIncome.Get(targetType) <= 0) continue;

                AddBuildingHubCard(gpm, b, canBuild);
            }
        }

        private void PopulateSocialHub(GamePhaseManager gpm, PlayerState local, bool canBuild)
        {
            AddSubTabButton(L.T("Housing & Population", "Konut & Nüfus"), activeSocialSub == SocialSubTab.Population, () => { activeSocialSub = SocialSubTab.Population; RefreshCenterHub(); });
            AddSubTabButton(L.T("Resource Guilds", "Kaynak Dönüşüm Locaları"), activeSocialSub == SocialSubTab.Exchange, () => { activeSocialSub = SocialSubTab.Exchange; RefreshCenterHub(); });

            if (selectedSettlement != null)
            {
                AddHubInfoBox(
                    $"{L.T("Selected Settlement Pop", "Seçili Yerleşke Nüfusu")}: {selectedSettlement.GetLocalPopulation()}  |  " +
                    $"{L.T("Working", "Çalışan")}: {selectedSettlement.GetTotalRequiredWorkers()}  |  " +
                    $"{L.T("Idle", "Boş")}: {selectedSettlement.GetAvailableLocalWorkers()}");
            }
            if (local != null)
            {
                AddHubInfoBox($"{L.T("Empire Total", "Ülke Toplamı")}: {local.GetTotalPopulation()}  |  {L.T("Employed", "Çalışan")}: {local.GetUsedWorkers()}  |  {L.T("Idle", "Boş")}: {local.GetAvailableWorkers()}");
            }

            if (selectedSettlement == null)
            {
                AddHubInfoBox(L.T("Select a settlement first.", "Önce bir yerleşke seçin."));
                return;
            }

            if (activeSocialSub == SocialSubTab.Population)
            {
                for (int i = 0; i < gpm.catalog.buildings.Count; i++)
                {
                    BuildingDefinitionSO b = gpm.catalog.buildings[i];
                    if (b != null && b.category == BuildingCategory.Social)
                        AddBuildingHubCard(gpm, b, canBuild);
                }
            }
            else
            {
                if (local != null && gpm.CurrentPhase == GamePhase.Planning)
                {
                    AddConversionShortcutIfOwned(gpm, local, "wood_guild", L.T("Wood -> Gold (10 Wood = 2 Gold)", "Odun -> Altın (10 Odun = 2 Altın)"), ResourceType.Wood, ResourceType.Gold, 10, 2);
                    AddConversionShortcutIfOwned(gpm, local, "stone_guild", L.T("Stone -> Gold (10 Stone = 2 Gold)", "Taş -> Altın (10 Taş = 2 Altın)"), ResourceType.Stone, ResourceType.Gold, 10, 2);
                    AddConversionShortcutIfOwned(gpm, local, "food_guild", L.T("Food -> Gold (10 Food = 2 Gold)", "Yemek -> Altın (10 Yemek = 2 Altın)"), ResourceType.Food, ResourceType.Gold, 10, 2);
                    AddConversionShortcutIfOwned(gpm, local, "iron_guild", L.T("Iron -> Gold (5 Iron = 3 Gold)", "Demir -> Altın (5 Demir = 3 Altın)"), ResourceType.Iron, ResourceType.Gold, 5, 3);
                    if (local.HasBuildingAnywhere("gold_guild"))
                    {
                        AddHubActionRow(L.T("Gold Guild: Convert 10 Gold -> 25 Wood", "Altın Locası: 10 Altın -> 25 Odun"), L.T("Convert", "Çevir"), true, () =>
                        {
                            if (gpm.TryConvertResource(ResourceType.Gold, ResourceType.Wood, 10, 25, out string r)) SetFeedback(L.T("Converted 10 Gold -> 25 Wood.", "10 Altın -> 25 Odun çevrildi."));
                            else SetFeedback(r);
                        });
                    }
                }

                for (int i = 0; i < gpm.catalog.buildings.Count; i++)
                {
                    BuildingDefinitionSO b = gpm.catalog.buildings[i];
                    if (b != null && b.category == BuildingCategory.ResourceConversion)
                        AddBuildingHubCard(gpm, b, canBuild);
                }
            }
        }

        private void PopulatePoliticalHub(GamePhaseManager gpm, PlayerState local, bool isPlanning, bool canBuildInSettlement)
        {
            NotebookUITheme.CreateText("PolSubHdr", hubSubTabBar, L.T("Guilds, Diplomacy Halls & Commanders", "Localar, Meclis ve Komutan Yönetimi"), 15f, TextAlignmentOptions.Center, NotebookUITheme.InkBlack, FontStyles.Bold);

            if (local != null)
            {
                AddHubActionRow(
                    $"{L.T("Active Commander Slots", "Aktif Komutan Limiti")}: {local.unlockedCommanderSlots}\n{L.T("Hire an additional Commander for 50 Gold (Requires Commander Guild)", "50 Altına ek Komutan alın (Komutan Locası gerekir)")}",
                    L.T("Hire (50G)", "Al (50A)"),
                    isPlanning,
                    () =>
                    {
                        if (gpm.TryRecruitCommander(out string r))
                        {
                            SetFeedback(L.T("Hired a new Commander!", "Yeni Komutan alındı!"));
                            RefreshAllUI();
                        }
                        else SetFeedback(r);
                    });
            }

            if (selectedSettlement == null)
            {
                AddHubInfoBox(L.T("Select a settlement to build political structures.", "Siyasi bina dikmek için yerleşke seçin."));
                return;
            }

            for (int i = 0; i < gpm.catalog.buildings.Count; i++)
            {
                BuildingDefinitionSO b = gpm.catalog.buildings[i];
                if (b != null && b.category == BuildingCategory.Political)
                    AddBuildingHubCard(gpm, b, canBuildInSettlement);
            }
        }

        private void PopulateMilitaryHub(GamePhaseManager gpm, PlayerState local, bool isPlanning, bool canBuildInSettlement)
        {
            AddSubTabButton(L.T("Units", "Birlikler"), activeMilitarySub == MilitarySubTab.Units, () => { activeMilitarySub = MilitarySubTab.Units; RefreshCenterHub(); });
            AddSubTabButton(L.T("Barracks", "Kışlalar"), activeMilitarySub == MilitarySubTab.Barracks, () => { activeMilitarySub = MilitarySubTab.Barracks; RefreshCenterHub(); });
            AddSubTabButton(L.T("Navy", "Filo"), activeMilitarySub == MilitarySubTab.Navy, () => { activeMilitarySub = MilitarySubTab.Navy; RefreshCenterHub(); });
            AddSubTabButton(L.T("Defense", "Savunma"), activeMilitarySub == MilitarySubTab.Defense, () => { activeMilitarySub = MilitarySubTab.Defense; RefreshCenterHub(); });
            AddSubTabButton(L.T("March", "Sefer"), activeMilitarySub == MilitarySubTab.March, () => { activeMilitarySub = MilitarySubTab.March; RefreshCenterHub(); });

            if (activeMilitarySub == MilitarySubTab.Barracks)
            {
                if (selectedSettlement == null)
                {
                    AddHubInfoBox(L.T("Select a settlement first.", "Önce bir yerleşke seçin."));
                    return;
                }

                AddHubInfoBox(L.T("Military Barracks (Unlock Unit Classes):", "Askeri Kışlalar (Birim Kilitlerini Açar):"));
                for (int i = 0; i < gpm.catalog.buildings.Count; i++)
                {
                    BuildingDefinitionSO b = gpm.catalog.buildings[i];
                    if (b != null && b.category == BuildingCategory.Military)
                        AddBuildingHubCard(gpm, b, canBuildInSettlement);
                }
            }
            else if (activeMilitarySub == MilitarySubTab.Units)
            {
                if (selectedSettlement == null)
                {
                    AddHubInfoBox(L.T("Select a settlement first.", "Önce bir yerleşke seçin."));
                    return;
                }

                if (selectedSettlement.garrison != null && selectedSettlement.garrison.formation.Count > 0)
                {
                    AddHubInfoBox(L.T("Garrison Battle Order (Top = Front Line):", "Garnizon Savaş Dizilimi (Üstteki = En Ön Saf):"));
                    for (int i = 0; i < selectedSettlement.garrison.formation.Count; i++)
                    {
                        UnitStack st = selectedSettlement.garrison.formation[i];
                        if (!st.IsAlive) continue;
                        int idx = i;
                        string uName = L.Name(st.definition.unitId, st.definition.displayName);
                        AddHubDoubleActionRow($"{i + 1}. <b>{uName}</b> x{st.count}  ({L.T("HP", "Can")}: {st.frontUnitRemainingHp})",
                            "▲", "▼", canBuildInSettlement,
                            () => MoveStack(gpm, idx, -1),
                            () => MoveStack(gpm, idx, +1));
                    }
                }

                AddHubInfoBox(L.T("Recruit Land & Siege Units (Build Barracks in Barracks tab):", "Kara ve Kuşatma Birlikleri Üret (Kışlalar sekmesinden kışla kurun):"));
                for (int i = 0; i < gpm.catalog.units.Count; i++)
                {
                    UnitDefinitionSO u = gpm.catalog.units[i];
                    if (u == null) continue;

                    string uName = L.Name(u.unitId, u.displayName);
                    string info = $"<b>{uName}</b> ({TranslateUnitClass(u.unitClass)})  |  {L.T("HP", "Can")}:{u.maxHealth}  {L.T("DMG", "Hasar")}:{u.baseDamage}  {L.T("RNG", "Mnz")}:{u.range}\n{L.T("Cost", "Maliyet")}: {FormatCost(u.buildCost)}";
                    AddHubDoubleActionRow(info, "+1", "+5", canBuildInSettlement,
                        () => RecruitUnit(gpm, u, 1),
                        () => RecruitUnit(gpm, u, 5));
                }
            }
            else if (activeMilitarySub == MilitarySubTab.Navy)
            {
                if (selectedSettlement != null)
                {
                    AddHubInfoBox(L.T("Coastal Naval Buildings:", "Kıyı Denizcilik Binaları:"));
                    for (int i = 0; i < gpm.catalog.buildings.Count; i++)
                    {
                        BuildingDefinitionSO b = gpm.catalog.buildings[i];
                        if (b != null && b.category == BuildingCategory.Naval)
                            AddBuildingHubCard(gpm, b, canBuildInSettlement);
                    }
                }

                if (local != null)
                {
                    int used = local.GetUsedShipSlots(gpm.catalog);
                    int total = local.GetTotalShipCapacity();
                    int transportCap = local.GetTotalTroopTransportCapacity(gpm.catalog);
                    AddHubInfoBox($"{L.T("Ship Slots", "Gemi Slotu")}: {used}/{total}  |  {L.T("Troop Transport Capacity", "Asker Taşıma Kapasitesi")}: {transportCap}");

                    for (int i = 0; i < gpm.catalog.ships.Count; i++)
                    {
                        ShipDefinitionSO s = gpm.catalog.ships[i];
                        if (s == null) continue;

                        int owned = local.GetShipCount(s.shipType);
                        string sName = L.Name(s.shipType.ToString(), s.displayName);
                        string info = $"<b>{sName}</b> [x{owned}]  |  {L.T("Slots", "Slot")}:{s.shipSlotCost}  |  " +
                            (s.troopCapacity > 0 ? $"{L.T("Carry", "Taşıma")}:{s.troopCapacity}" : $"{L.T("HP", "Can")}:{s.maxHealth} {L.T("DMG", "Hasar")}:{s.damage}") +
                            $"\n{L.T("Cost", "Maliyet")}: {FormatCost(s.buildCost)}";

                        AddHubActionRow(info, L.T("Build", "Üret"), isPlanning, () =>
                        {
                            if (gpm.TryBuildShip(s, out string r))
                            {
                                SetFeedback(L.T($"Built {sName}.", $"{sName} üretildi."));
                                RefreshAllUI();
                            }
                            else SetFeedback(r);
                        });
                    }
                }
            }
            else if (activeMilitarySub == MilitarySubTab.Defense)
            {
                // Savunma Sekmesi: Harita Üzerine Köprü (1x4) & Çizgi Sur / Kapı
                AddHubInfoBox(L.T("Bridges (1x4) & Map Edge Walls / Gates:", "Köprü (1x4) ve Harita Üstü Sur / Kapılar:"));

                AddHubActionRow(
                    $"<b>{L.T("Bridge (1x4 / 4x1)", "Köprü (1x4 / 4x1)")}</b>\n" +
                    $"{L.T("Cost", "Maliyet")}: {FormatCost(GamePhaseManager.BridgeCost)}  |  {L.T("Both ends must be your land", "Her 2 tarafı da kendi toprağınız olmalı")}",
                    L.T("Place Bridge", "Köprü Kur"), isPlanning, () =>
                    {
                        CloseCenterHub();
                        pendingBridgePlacement = true;
                        pendingMapWallDef = null;
                        pendingPlacementType = null;
                        SetFeedback(L.T("Place bridge across river/channel (R: Rotate).", "Köprüyü nehir veya ada geçidine koyun (R: Döndür)."));
                    });

                for (int i = 0; i < gpm.catalog.walls.Count; i++)
                {
                    WallDefinitionSO w = gpm.catalog.walls[i];
                    if (w == null) continue;

                    string wName = L.Name(w.wallType.ToString(), w.displayName);
                    string info = $"<b>{wName}</b>  |  {L.T("HP", "Can")}: {w.maxHealth}  |  {L.T("Len", "Uzunluk")}: {w.gridLengthUnits}\n{L.T("Cost", "Maliyet")}: {FormatCost(w.buildCost)}";
                    AddHubActionRow(info, L.T("Place on Map", "Haritaya Koy"), isPlanning, () =>
                    {
                        CloseCenterHub();
                        pendingMapWallDef = w;
                        pendingBridgePlacement = false;
                        pendingPlacementType = null;
                        SetFeedback(L.T($"Click grid edges to place {wName} (RightClick/Esc: Stop).", $"{wName} yerleştirmek için çizgilere tıklayın (SağTık/Esc: Bitir)."));
                    });
                }
            }
            else
            {
                // Sefer Sekmesi: Ordu Gönderme Oranı, Aktif Ordular, Gizli Kopya Rota Planlayıcı
                RectTransform ratioRow = NotebookUITheme.CreatePanel("RatioRow", hubContent, NotebookUITheme.PanelMuted, true);
                ratioRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 46f;
                HorizontalLayoutGroup rh = ratioRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                rh.spacing = 6f;
                rh.padding = new RectOffset(8, 8, 5, 5);
                rh.childControlWidth = true;
                rh.childControlHeight = true;

                NotebookUITheme.CreateText("RLbl", ratioRow, L.T("Army Send Ratio:", "Gönderilecek Oran:"), 14f, TextAlignmentOptions.MidlineLeft, style: FontStyles.Bold);
                AddRatioButton(ratioRow, "25%", 0.25f);
                AddRatioButton(ratioRow, "50%", 0.50f);
                AddRatioButton(ratioRow, "100%", 1.00f);

                if (selectedSettlement != null && selectedSettlement.ownerPlayerId == gpm.LocalPlayerId)
                {
                    AddHubActionRow(
                        $"<b>{L.T("Campaign Route Map (Private Copy)", "Sefer Rota Haritası (Gizli Kopya)")}</b>\n" +
                        L.T("Pick target on copy map to preview pixel route, bridges, gates & walls before sending.",
                            "Hedef seçip piksel rotayı, köprü, kapı ve sur engellerini görerek onaylayın."),
                        L.T("Plan Route", "Rota Planla"), isPlanning, () =>
                        {
                            CloseCenterHub();
                            CampaignRoutePlannerUI.EnsureExists().Open(selectedSettlement, null, selectedMarchRatio);
                        });
                }
                else
                {
                    AddHubInfoBox(L.T("Select one of your settlements first to plan a march.", "Sefer planlamak için önce kendi yerleşkenizden birini seçin."));
                }

                if (local != null && local.armies.Count > 0)
                {
                    AddHubInfoBox(L.T("Marching / Active Armies:", "Seferdeki / Aktif Ordular:"));
                    for (int i = 0; i < local.armies.Count; i++)
                    {
                        Army a = local.armies[i];
                        if (!a.HasAliveUnits()) continue;
                        string txt = a.isMarching
                            ? $"<b>{a.commanderName}</b>: {a.GetTotalSoldierCount()} {L.T("Troops", "Asker")} -> {a.targetRegionId} ({a.remainingTravelDays}{L.T("d", "g")})"
                            : $"<b>{a.commanderName}</b>: {a.GetTotalSoldierCount()} ({a.currentRegionId})";
                        AddHubActionRow(txt, L.T("Recall", "Geri Çağır"), isPlanning && a.isMarching, () =>
                        {
                            if (gpm.TryRecallArmy(a, out string r))
                            {
                                SetFeedback(L.T($"{a.commanderName} returning.", $"{a.commanderName} geri dönüyor."));
                                RefreshAllUI();
                            }
                            else SetFeedback(r);
                        });
                    }
                }

                if (selectedSettlement != null && selectedSettlement.ownerPlayerId == gpm.LocalPlayerId)
                {
                    WorldGridMap grid = NotebookMapBuilder.Instance?.GridMap;
                    AddHubInfoBox(L.T("Quick Target Preview (Opens Route Map):", "Hızlı Hedef Seçimi (Rota Haritasını Açar):"));
                    for (int i = 0; i < gpm.allRegions.Count; i++)
                    {
                        Region target = gpm.allRegions[i];
                        if (target == null || target == currentRegion) continue;

                        int days = gpm.CalculateTravelDays(currentRegion, target);
                        bool sea = grid != null && currentRegion != null && grid.RequiresSeaCrossing(currentRegion.regionIndex, target.regionIndex);
                        string pPrefix = L.T("P", "O");
                        string ownerStr = target.ownerPlayerID >= 0 ? $"{pPrefix}{target.ownerPlayerID + 1}" : L.T("Neutral", "Tarafsız");
                        string seaTag = sea ? L.T(" [Sea]", " [Deniz]") : "";

                        AddHubActionRow($"<b>{target.regionName}</b> ({ownerStr}){seaTag}  |  {L.T("Travel", "Süre")}: {days} {L.T("Days", "Gün")}",
                            L.T("Route", "Rota Gör"), isPlanning, () =>
                            {
                                CloseCenterHub();
                                CampaignRoutePlannerUI.EnsureExists().Open(selectedSettlement, target, selectedMarchRatio);
                            });
                    }
                }
            }
        }

        private void PopulateDiplomacyHub(GamePhaseManager gpm, PlayerState local, bool isPlanning)
        {
            NotebookUITheme.CreateText("DipSubHdr", hubSubTabBar, L.T("Alliances, Tribute Ceasefires & Military Access", "İttifaklar, Haraçlı Ateşkes ve Geçiş İzni"), 15f, TextAlignmentOptions.Center, NotebookUITheme.InkBlack, FontStyles.Bold);
            if (local == null) return;

            bool betrayal = RoomSettings.Instance != null && RoomSettings.Instance.allowBetrayal;
            string councilStr = local.HasBuildingAnywhere("council_hall") ? L.T("Yes", "Var") : L.T("No", "Yok");
            string tradeStr = local.HasBuildingAnywhere("trade_guild") ? L.T("Yes", "Var") : L.T("No", "Yok");
            string betrayalStr = betrayal ? L.T("ON", "Açık") : L.T("OFF", "Kapalı");
            AddHubInfoBox($"{L.T("Council Hall", "Meclis Binası")}: {councilStr}  |  {L.T("Trade Guild", "Ticaret Locası")}: {tradeStr}  |  {L.T("Betrayal", "İhanet")}: {betrayalStr}");

            string pPrefix = L.T("Player", "Oyuncu");
            string pShort = L.T("P", "O");

            // Varsayılan hedef oyuncu seçimi
            List<PlayerState> others = new List<PlayerState>();
            for (int i = 0; i < gpm.Players.Count; i++)
            {
                if (gpm.Players[i] != local) others.Add(gpm.Players[i]);
            }
            if (others.Count > 0)
            {
                bool found = false;
                for (int i = 0; i < others.Count; i++)
                {
                    if (others[i].playerId == diplomacyTargetPlayerId) { found = true; break; }
                }
                if (!found) diplomacyTargetPlayerId = others[0].playerId;
            }

            // 1) Aktif Haraç ve Ateşkes Antlaşmaları (Haraç Veren / Haraç Alan net görünüm)
            for (int i = 0; i < gpm.ActiveTributeTreaties.Count; i++)
            {
                ActiveTributeTreaty tr = gpm.ActiveTributeTreaties[i];
                if (tr.payerPlayerId != local.playerId && tr.receiverPlayerId != local.playerId) continue;
                string resName = GetResourceDisplayName(tr.resourceType);
                AddHubInfoBox(
                    $"<b>{L.T("Tribute Payer", "Haraç Veren")}: {pShort}{tr.payerPlayerId + 1}</b>  ->  " +
                    $"<b>{L.T("Tribute Receiver", "Haraç Alan")}: {pShort}{tr.receiverPlayerId + 1}</b>  |  " +
                    $"{tr.dailyAmount} {resName}/{L.T("day", "gün")}  |  {tr.remainingDays} {L.T("days left", "gün kaldı")}");
            }

            // 2) Gelen Teklifler (Haraçlı Ateşkes + Geçiş İzni)
            for (int i = 0; i < gpm.PendingProposals.Count; i++)
            {
                DiplomaticProposal prop = gpm.PendingProposals[i];
                if (prop.toPlayerId != local.playerId) continue;

                string senderName = $"{pPrefix} {prop.fromPlayerId + 1}";
                if (prop.kind == DiplomaticProposalKind.TributeCeasefire)
                {
                    string resName = GetResourceDisplayName(prop.resourceType);
                    string payerTag = $"{pShort}{prop.tributePayerId + 1}";
                    string recvTag = $"{pShort}{prop.tributeReceiverId + 1}";
                    string offerSummary =
                        $"<b>{L.T("Offer from", "Teklif Eden")}: {senderName}</b>\n" +
                        $"{L.T("Tribute Payer", "Haraç Veren")}: {payerTag}  ->  {L.T("Tribute Receiver", "Haraç Alan")}: {recvTag}  |  " +
                        $"{prop.dailyAmount} {resName}/{L.T("day", "gün")} ({prop.durationDays} {L.T("days", "gün")})";

                    string propId = prop.proposalId;
                    AddHubDoubleActionRow(offerSummary, L.T("Accept", "Kabul Et"), L.T("Reject", "Reddet"), isPlanning,
                        () =>
                        {
                            if (gpm.TryRespondTributeProposal(propId, true, out string r))
                            {
                                SetFeedback(L.T("Tribute ceasefire accepted.", "Haraçlı ateşkes kabul edildi."));
                                RefreshAllUI();
                            }
                            else SetFeedback(r);
                        },
                        () =>
                        {
                            if (gpm.TryRespondTributeProposal(propId, false, out string r))
                            {
                                SetFeedback(L.T("Tribute ceasefire rejected.", "Haraçlı ateşkes reddedildi."));
                                RefreshAllUI();
                            }
                            else SetFeedback(r);
                        });

                    AddHubActionRow(
                        L.T("Disagree with amount? Load this offer below as a Counter-Offer.", "Miktarı beğenmediniz mi? Aşağıya Karşı Teklif olarak yükleyin."),
                        L.T("Counter-Offer", "Karşı Teklif"), isPlanning,
                        () =>
                        {
                            diplomacyTargetPlayerId = prop.fromPlayerId;
                            tributeOfferIPay = (prop.tributePayerId == local.playerId);
                            tributeOfferResource = prop.resourceType;
                            tributeOfferDailyAmount = Mathf.Max(10, prop.dailyAmount - 20);
                            tributeOfferDays = Mathf.Max(1, prop.durationDays);
                            SetFeedback(L.T("Counter-offer loaded below. Adjust amount & send!", "Karşı teklif aşağıya yüklendi. Miktarı düzenleyip gönderin!"));
                            RefreshCenterHub();
                        });
                }
                else if (prop.kind == DiplomaticProposalKind.MilitaryAccess)
                {
                    string propId = prop.proposalId;
                    AddHubDoubleActionRow(
                        $"<b>{senderName}</b> {L.T("requests Military Access through your lands.", "topraklarınızdan Ordu Geçiş İzni istiyor.")}",
                        L.T("Allow", "İzin Ver"), L.T("Deny", "Reddet"), isPlanning,
                        () =>
                        {
                            if (gpm.TryRespondMilitaryAccess(propId, true, out string r))
                            {
                                SetFeedback(L.T("Military access granted.", "Geçiş izni verildi."));
                                RefreshAllUI();
                            }
                            else SetFeedback(r);
                        },
                        () =>
                        {
                            if (gpm.TryRespondMilitaryAccess(propId, false, out string r))
                            {
                                SetFeedback(L.T("Military access denied.", "Geçiş izni reddedildi."));
                                RefreshAllUI();
                            }
                            else SetFeedback(r);
                        });
                }
                else if (prop.kind == DiplomaticProposalKind.BridgePassage || prop.kind == DiplomaticProposalKind.GatePassage)
                {
                    string propId = prop.proposalId;
                    string kindTxt = prop.kind == DiplomaticProposalKind.BridgePassage
                        ? L.T("requests passage across your Bridge.", "köprünüzden ordu geçiş izni istiyor.")
                        : L.T("requests passage through your Gate.", "kapınızdan ordu geçiş izni istiyor.");
                    AddHubDoubleActionRow(
                        $"<b>{senderName}</b> {kindTxt}",
                        L.T("Allow", "İzin Ver"), L.T("Deny", "Reddet"), isPlanning,
                        () =>
                        {
                            if (gpm.TryRespondEdgePassage(propId, true, out string r))
                            {
                                SetFeedback(L.T("Passage approved.", "Geçiş izni onaylandı."));
                                RefreshAllUI();
                            }
                            else SetFeedback(r);
                        },
                        () =>
                        {
                            if (gpm.TryRespondEdgePassage(propId, false, out string r))
                            {
                                SetFeedback(L.T("Passage denied.", "Geçiş izni reddedildi."));
                                RefreshAllUI();
                            }
                            else SetFeedback(r);
                        });
                }
            }

            // 3) Haraçlı Ateşkes / Barış Teklifi Hazırlama (Kazanan da kaybeden de gönderebilir)
            if (others.Count > 0)
            {
                string payerStr = tributeOfferIPay ? $"{pShort}{local.playerId + 1} ({L.T("You", "Sen")})" : $"{pShort}{diplomacyTargetPlayerId + 1}";
                string recvStr = tributeOfferIPay ? $"{pShort}{diplomacyTargetPlayerId + 1}" : $"{pShort}{local.playerId + 1} ({L.T("You", "Sen")})";
                string resLabel = GetResourceDisplayName(tributeOfferResource);

                AddHubInfoBox($"<b>{L.T("PROPOSE PEACE / TRIBUTE CEASEFIRE", "BARIŞ / HARAÇLI ATEŞKES TEKLİFİ HAZIRLA")}</b>");

                AddHubDoubleActionRow(
                    $"<b>{L.T("Target", "Hedef")}:</b> {pPrefix} {diplomacyTargetPlayerId + 1}\n" +
                    $"<b>{L.T("Tribute Payer", "Haraç Veren")}:</b> {payerStr}  ->  <b>{L.T("Tribute Receiver", "Haraç Alan")}:</b> {recvStr}",
                    L.T("Next Target", "Oyuncu Seç"), L.T("Swap Payer", "Veren/Alan"), isPlanning,
                    () =>
                    {
                        int curIdx = 0;
                        for (int k = 0; k < others.Count; k++)
                        {
                            if (others[k].playerId == diplomacyTargetPlayerId) { curIdx = k; break; }
                        }
                        diplomacyTargetPlayerId = others[(curIdx + 1) % others.Count].playerId;
                        RefreshCenterHub();
                    },
                    () =>
                    {
                        tributeOfferIPay = !tributeOfferIPay;
                        RefreshCenterHub();
                    });

                AddHubDoubleActionRow(
                    $"<b>{L.T("Daily Tribute", "Günlük Haraç")}:</b> {tributeOfferDailyAmount} {resLabel}/{L.T("day", "gün")}",
                    "-20", "+20", isPlanning,
                    () =>
                    {
                        tributeOfferDailyAmount = Mathf.Max(10, tributeOfferDailyAmount - 20);
                        RefreshCenterHub();
                    },
                    () =>
                    {
                        tributeOfferDailyAmount += 20;
                        RefreshCenterHub();
                    });

                AddHubDoubleActionRow(
                    $"<b>{L.T("Ceasefire Duration", "Ateşkes Süresi")}:</b> {tributeOfferDays} {L.T("days", "gün")}",
                    L.T("-5 Days", "-5 Gün"), L.T("+5 Days", "+5 Gün"), isPlanning,
                    () =>
                    {
                        tributeOfferDays = Mathf.Max(1, tributeOfferDays - 5);
                        RefreshCenterHub();
                    },
                    () =>
                    {
                        tributeOfferDays += 5;
                        RefreshCenterHub();
                    });

                AddHubDoubleActionRow(
                    $"<b>{L.T("Tribute Resource", "Haraç Kaynağı")}:</b> {resLabel}",
                    L.T("Next Resource", "Kaynak Değiş"), L.T("Send Offer", "Teklif Gönder"), isPlanning,
                    () =>
                    {
                        tributeOfferResource = (ResourceType)(((int)tributeOfferResource + 1) % 5);
                        RefreshCenterHub();
                    },
                    () =>
                    {
                        if (gpm.TrySendTributeProposal(diplomacyTargetPlayerId, tributeOfferIPay, tributeOfferResource, tributeOfferDailyAmount, tributeOfferDays, out string r))
                        {
                            SetFeedback(L.T("Tribute ceasefire offer sent!", "Haraçlı ateşkes teklifi gönderildi!"));
                            RefreshAllUI();
                        }
                        else SetFeedback(r);
                    });
            }

            // 4) Oyuncu İlişkileri, Geçiş İzni ve Ticaret
            for (int i = 0; i < gpm.Players.Count; i++)
            {
                PlayerState other = gpm.Players[i];
                if (other == local) continue;

                bool allied = local.IsAlliedWith(other);
                bool ceasefire = local.HasCeasefireWith(other);
                bool hasAccess = local.HasMilitaryAccessTo(other);
                string allyBtn = allied ? L.T("Betray", "İhanet") : L.T("Ally", "İttifak");
                string truceBtn = ceasefire ? L.T("End Truce", "Boz") : L.T("Truce", "Ateşkes");
                string statusTxt = allied ? L.T("Allied", "Müttefik") : (ceasefire ? L.T("Ceasefire", "Ateşkes") : L.T("Hostile", "Düşman"));
                string accessStr = hasAccess ? L.T("Passage: YES", "Geçiş: VAR") : L.T("Passage: NO", "Geçiş: YOK");
                string otherName = $"{pPrefix} {other.playerId + 1}";

                AddHubDoubleActionRow($"<b>{otherName}</b> ({statusTxt} | {accessStr})", allyBtn, truceBtn, isPlanning,
                    () =>
                    {
                        if (gpm.TryToggleAllianceTreaty(other.playerId, out string r))
                        {
                            SetFeedback(L.T($"Diplomacy updated with {otherName}.", $"{otherName} ile diplomasi güncellendi."));
                            RefreshAllUI();
                        }
                        else SetFeedback(r);
                    },
                    () =>
                    {
                        if (gpm.TryToggleCeasefire(other.playerId, out string r))
                        {
                            SetFeedback(L.T($"Ceasefire updated with {otherName}.", $"{otherName} ile ateşkes güncellendi."));
                            RefreshAllUI();
                        }
                        else SetFeedback(r);
                    });

                if (!hasAccess && !allied)
                {
                    AddHubActionRow($"{L.T("Request Troop Passage from", "Ordu Geçiş İzni İste:")} {otherName}",
                        L.T("Request Access", "Geçiş İste"), isPlanning,
                        () =>
                        {
                            if (gpm.TryRequestMilitaryAccess(other.playerId, out string r))
                            {
                                SetFeedback(L.T($"Military access request sent to {otherName}.", $"{otherName} oyuncusuna geçiş izni talebi gönderildi."));
                                RefreshAllUI();
                            }
                            else SetFeedback(r);
                        });
                }

                if (local.HasBuildingAnywhere("trade_guild"))
                {
                    AddHubDoubleActionRow($"{L.T("Send Trade to", "Kaynak Gönder:")} {otherName}",
                        L.T("+50 Wood", "+50 Odun"), L.T("+25 Gold", "+25 Altın"), isPlanning,
                        () =>
                        {
                            if (gpm.TrySendTradeGift(other.playerId, ResourceType.Wood, 50, out string r)) SetFeedback(L.T("Sent 50 Wood.", "50 Odun gönderildi."));
                            else SetFeedback(r);
                        },
                        () =>
                        {
                            if (gpm.TrySendTradeGift(other.playerId, ResourceType.Gold, 25, out string r)) SetFeedback(L.T("Sent 25 Gold.", "25 Altın gönderildi."));
                            else SetFeedback(r);
                        });
                }
            }
        }

        private static string GetResourceDisplayName(ResourceType res)
        {
            switch (res)
            {
                case ResourceType.Wood: return L.T("Wood", "Odun");
                case ResourceType.Food: return L.T("Food", "Yemek");
                case ResourceType.Stone: return L.T("Stone", "Taş");
                case ResourceType.Iron: return L.T("Iron", "Demir");
                case ResourceType.Gold: return L.T("Gold", "Altın");
                default: return res.ToString();
            }
        }

        private void AddBuildingHubCard(GamePhaseManager gpm, BuildingDefinitionSO b, bool canBuild)
        {
            string bName = L.Name(b.buildingId, b.displayName);
            StringBuilder sb = new StringBuilder();
            sb.Append($"<b>{bName}</b>  |  {L.T("Cost", "Maliyet")}: {FormatCost(b.buildCost)}  |  {L.T("Workers", "İşçi")}: {b.requiredWorkers}");
            if (b.populationBonus > 0) sb.Append($"  |  +{b.populationBonus} {L.T("Pop", "Nüfus")}");
            if (b.shipCapacityBonus > 0) sb.Append($"  |  +{b.shipCapacityBonus} {L.T("Ships", "Gemi")}");
            if (b.requiresRiverAdjacent) sb.Append(L.T("  |  *River", "  |  *Nehir"));
            if (b.requiresCoastAdjacent) sb.Append(L.T("  |  *Coast", "  |  *Kıyı"));
            if (b.dailyIncome.wood > 0 || b.dailyIncome.food > 0 || b.dailyIncome.stone > 0 || b.dailyIncome.iron > 0 || b.dailyIncome.gold > 0)
                sb.Append($"\n{L.T("Daily Output", "Günlük Getiri")}: {FormatIncomeLine(b.dailyIncome)}");

            AddHubActionRow(sb.ToString(), L.T("Build", "İnşa Et"), canBuild, () =>
            {
                if (gpm.TryConstructBuilding(selectedSettlement, b, out string reason))
                {
                    SetFeedback(L.T($"Built {bName}.", $"{bName} inşa edildi."));
                    RefreshAllUI();
                }
                else SetFeedback(reason);
            });
        }

        private void AddConversionShortcutIfOwned(GamePhaseManager gpm, PlayerState local, string guildId, string label,
            ResourceType src, ResourceType dst, int srcAmt, int dstAmt)
        {
            if (!local.HasBuildingAnywhere(guildId)) return;
            AddHubActionRow(label, L.T("Convert", "Çevir"), true, () =>
            {
                if (gpm.TryConvertResource(src, dst, srcAmt, dstAmt, out string r)) SetFeedback(label);
                else SetFeedback(r);
            });
        }

        private void MoveStack(GamePhaseManager gpm, int idx, int delta)
        {
            if (selectedSettlement == null) return;
            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
            {
                NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
                {
                    type = (int)NetActionType.MoveGarrisonStack,
                    playerId = gpm.LocalPlayerId,
                    settlementId = selectedSettlement.settlementId,
                    intArg1 = idx,
                    intArg2 = delta
                });
            }
            else
            {
                selectedSettlement.garrison.MoveStack(idx, delta);
                RefreshAllUI();
            }
        }

        private void RecruitUnit(GamePhaseManager gpm, UnitDefinitionSO u, int count)
        {
            if (gpm.TryRecruitUnits(selectedSettlement, u, count, out string reason))
            {
                string uName = L.Name(u.unitId, u.displayName);
                SetFeedback(L.T($"Recruited {uName} x{count}.", $"{uName} x{count} üretildi."));
                RefreshAllUI();
            }
            else SetFeedback(reason);
        }

        private void AddSubTabButton(string label, bool selected, UnityEngine.Events.UnityAction onClick)
        {
            NotebookUITheme.CreateButton($"Sub_{label}", hubSubTabBar, label, onClick, 14f,
                selected ? NotebookUITheme.ButtonSelected : NotebookUITheme.ButtonNormal,
                selected ? Color.white : NotebookUITheme.InkBlack);
        }

        private void AddRatioButton(Transform parent, string label, float ratio)
        {
            bool sel = Mathf.Approximately(selectedMarchRatio, ratio);
            NotebookUITheme.CreateButton($"Ratio_{label}", parent, label, () =>
            {
                selectedMarchRatio = ratio;
                RefreshCenterHub();
            }, 13f, sel ? NotebookUITheme.ButtonSelected : NotebookUITheme.ButtonNormal, sel ? Color.white : NotebookUITheme.InkBlack);
        }

        private static string TranslateUnitClass(UnitClass c)
        {
            switch (c)
            {
                case UnitClass.Infantry: return L.T("Infantry", "Yaya");
                case UnitClass.Cavalry: return L.T("Cavalry", "Atlı");
                case UnitClass.Ranged: return L.T("Ranged", "Menzilli");
                case UnitClass.Machine: return L.T("Siege", "Makine");
                default: return c.ToString();
            }
        }

        private string FormatCost(ResourceBundle b)
        {
            StringBuilder sb = new StringBuilder();
            if (b.wood > 0) sb.Append($"{b.wood} {L.T("Wood", "Odun")}, ");
            if (b.food > 0) sb.Append($"{b.food} {L.T("Food", "Yemek")}, ");
            if (b.stone > 0) sb.Append($"{b.stone} {L.T("Stone", "Taş")}, ");
            if (b.iron > 0) sb.Append($"{b.iron} {L.T("Iron", "Demir")}, ");
            if (b.gold > 0) sb.Append($"{b.gold} {L.T("Gold", "Altın")}");
            string res = sb.ToString().Trim().TrimEnd(',');
            return string.IsNullOrEmpty(res) ? L.T("Free", "Ücretsiz") : res;
        }

        private string FormatIncomeLine(ResourceBundle b)
        {
            StringBuilder sb = new StringBuilder();
            if (b.wood > 0) sb.Append($"+{b.wood} {L.T("Wood", "Odun")} ");
            if (b.food > 0) sb.Append($"+{b.food} {L.T("Food", "Yemek")} ");
            if (b.stone > 0) sb.Append($"+{b.stone} {L.T("Stone", "Taş")} ");
            if (b.iron > 0) sb.Append($"+{b.iron} {L.T("Iron", "Demir")} ");
            if (b.gold > 0) sb.Append($"+{b.gold} {L.T("Gold", "Altın")}");
            return sb.Length > 0 ? sb.ToString().Trim() : "-";
        }

        private void AddLeftSectionHeader(string title)
        {
            RectTransform bar = NotebookUITheme.CreatePanel("SecHdr", leftContent, NotebookUITheme.HeaderDark, false);
            bar.gameObject.AddComponent<LayoutElement>().preferredHeight = 32f;
            TextMeshProUGUI txt = NotebookUITheme.CreateText("Txt", bar, title, 14f, TextAlignmentOptions.MidlineLeft, Color.white, FontStyles.Bold);
            NotebookUITheme.StretchFull(txt.rectTransform, 8f);
        }

        private void AddLeftInfoCard(string body, float height)
        {
            RectTransform card = NotebookUITheme.CreatePanel("InfoCard", leftContent, NotebookUITheme.PanelMuted, true);
            card.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            TextMeshProUGUI txt = NotebookUITheme.CreateText("Txt", card, body, 13.5f, TextAlignmentOptions.MidlineLeft);
            NotebookUITheme.StretchFull(txt.rectTransform, 8f);
        }

        private void AddHubInfoBox(string text)
        {
            RectTransform box = NotebookUITheme.CreatePanel("HInfoBox", hubContent, NotebookUITheme.PanelMuted, true);
            box.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
            TextMeshProUGUI tmp = NotebookUITheme.CreateText("Txt", box, text, 14.5f, TextAlignmentOptions.MidlineLeft, NotebookUITheme.InkBlack, FontStyles.Bold);
            NotebookUITheme.StretchFull(tmp.rectTransform, 10f);
        }

        private void AddHubActionRow(string infoText, string btnLabel, bool interactable, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform row = NotebookUITheme.CreatePanel("HRow", hubContent, NotebookUITheme.PaperWhite, true);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 68f;

            TextMeshProUGUI tmp = NotebookUITheme.CreateText("Info", row, infoText, 14f, TextAlignmentOptions.MidlineLeft);
            tmp.rectTransform.anchorMin = new Vector2(0.02f, 0.05f);
            tmp.rectTransform.anchorMax = new Vector2(0.75f, 0.95f);
            tmp.rectTransform.offsetMin = Vector2.zero;
            tmp.rectTransform.offsetMax = Vector2.zero;

            Button btn = NotebookUITheme.CreateButton("ActBtn", row, btnLabel, onClick, 14.5f);
            btn.interactable = interactable;
            RectTransform btnRt = btn.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(0.77f, 0.14f);
            btnRt.anchorMax = new Vector2(0.98f, 0.86f);
            btnRt.offsetMin = Vector2.zero;
            btnRt.offsetMax = Vector2.zero;
        }

        private void AddHubDoubleActionRow(string infoText, string btn1Label, string btn2Label, bool interactable,
            UnityEngine.Events.UnityAction onClick1, UnityEngine.Events.UnityAction onClick2)
        {
            RectTransform row = NotebookUITheme.CreatePanel("HDRow", hubContent, NotebookUITheme.PaperWhite, true);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 68f;

            TextMeshProUGUI tmp = NotebookUITheme.CreateText("Info", row, infoText, 14f, TextAlignmentOptions.MidlineLeft);
            tmp.rectTransform.anchorMin = new Vector2(0.02f, 0.05f);
            tmp.rectTransform.anchorMax = new Vector2(0.68f, 0.95f);
            tmp.rectTransform.offsetMin = Vector2.zero;
            tmp.rectTransform.offsetMax = Vector2.zero;

            Button b1 = NotebookUITheme.CreateButton("B1", row, btn1Label, onClick1, 13.5f);
            b1.interactable = interactable;
            RectTransform b1Rt = b1.GetComponent<RectTransform>();
            b1Rt.anchorMin = new Vector2(0.70f, 0.14f);
            b1Rt.anchorMax = new Vector2(0.83f, 0.86f);
            b1Rt.offsetMin = Vector2.zero;
            b1Rt.offsetMax = Vector2.zero;

            Button b2 = NotebookUITheme.CreateButton("B2", row, btn2Label, onClick2, 13.5f);
            b2.interactable = interactable;
            RectTransform b2Rt = b2.GetComponent<RectTransform>();
            b2Rt.anchorMin = new Vector2(0.85f, 0.14f);
            b2Rt.anchorMax = new Vector2(0.98f, 0.86f);
            b2Rt.offsetMin = Vector2.zero;
            b2Rt.offsetMax = Vector2.zero;
        }

        private void SetFeedback(string message)
        {
            if (leftFeedbackText != null) leftFeedbackText.text = message;
            if (hubFeedbackText != null && !string.IsNullOrEmpty(message)) hubFeedbackText.text = message;
        }

        private static void ClearChildren(Transform parent)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Destroy(parent.GetChild(i).gameObject);
            }
        }
    }
}
