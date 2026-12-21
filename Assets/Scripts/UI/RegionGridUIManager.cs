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
            Diplomacy,
            Army
        }

        private enum ArmySubTab
        {
            War,
            Armies,
            Navy,
            Garrison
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

        private enum DiplomacySubTab
        {
            Treaties,
            Trade
        }

        private enum TreatyComposerKind
        {
            None,
            Ceasefire,
            Alliance,
            MilitaryAccess,
            Trade
        }

        private Canvas overlayCanvas;

        // Sol Kenar Paneli (Bölge, Yerleşke Sürükle/Tıkla, Kurulu Binalar Listesi)
        private RectTransform leftSidebar;
        private TextMeshProUGUI leftRegionInfoText;
        private RectTransform leftPlacementRow;
        private RectTransform leftScrollRt;
        private RectTransform leftFbBoxRt;
        private RectTransform leftContent;
        private TextMeshProUGUI leftFeedbackText;
        private Button leftMinimizeBtn;
        private TextMeshProUGUI leftMinimizeLabel;
        private bool leftMinimized = false;

        // Sağ Kenar Paneli (6 Ana Kategori Butonu: Ekonomi, Sosyal, Siyasi, Askeri, Diplomasi, Ordu)
        private RectTransform rightSidebar;
        private TextMeshProUGUI rightHeaderText;
        private Button[] mainCategoryButtons = new Button[6];
        private TextMeshProUGUI[] mainCategoryLabels = new TextMeshProUGUI[6];
        private Button rightMinimizeBtn;
        private TextMeshProUGUI rightMinimizeLabel;
        private bool rightMinimized = false;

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
        private DiplomacySubTab activeDiplomacySub = DiplomacySubTab.Treaties;
        private ArmySubTab activeArmySub = ArmySubTab.Armies;
        private string selectedAttackArmyId;
        private string selectedAttackFleetId;
        private TreatyComposerKind composerKind = TreatyComposerKind.None;
        private bool compIncCeasefire = true;
        private bool compIncAlliance = false;
        private bool compIncAccess = false;
        private bool compIncTrade = false;
        private float selectedMarchRatio = 1.0f;

        private int diplomacyTargetPlayerId = -1;
        private bool tributeOfferIPay = true;
        private ResourceType tributeOfferResource = ResourceType.Wood;
        private int tributeOfferDailyAmount = 0;
        private int tributeOfferDays = 15;

        private SettlementInstance lastClickedSettlement;
        private float lastSettlementClickTime = -10f;
        private MapBridgeInstance lastClickedBridge;
        private float lastBridgeClickTime = -10f;
        private string lastClickedWallId;
        private float lastWallClickTime = -10f;
        private const float DoubleClickInterval = 0.42f;

        private RectTransform confirmDialogPanel;
        private TextMeshProUGUI confirmDialogText;
        private System.Action confirmDialogCallback;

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

                // Önce harita duvarına tıklanıp tıklanmadığını kontrol et (çift tıkla -> yıkma onayı)
                if (hitSettlement == null && hitBridge == null && gpm.CurrentPhase == GamePhase.Planning)
                {
                    WorldGridMap gMap = NotebookMapBuilder.Instance.GridMap;
                    gMap.WorldPosToNearestUnitEdge(wp, out int ux, out int uy, out EdgeOrientation uDir);
                    MapWallEdgeSegment hitWall = gMap.GetUnitEdgeSegment(ux, uy, uDir);
                    if (hitWall != null && hitWall.IsStanding && hitWall.ownerPlayerId == gpm.LocalPlayerId)
                    {
                        float edgeWorldX = gMap.origin.x + ux * NotebookMapBuilder.TileSize;
                        float edgeWorldY = gMap.origin.y + uy * NotebookMapBuilder.TileSize;
                        float distToEdge = uDir == EdgeOrientation.Horizontal
                            ? Mathf.Abs(wp.y - edgeWorldY)
                            : Mathf.Abs(wp.x - edgeWorldX);
                        if (distToEdge <= NotebookMapBuilder.TileSize * 0.28f)
                        {
                            bool isDoubleWall = hitWall.wallId == lastClickedWallId &&
                                                (Time.unscaledTime - lastWallClickTime) <= DoubleClickInterval;
                            if (isDoubleWall)
                            {
                                lastClickedWallId = null;
                                lastWallClickTime = -10f;
                                ResourceBundle refBundle = hitWall.definition != null
                                    ? hitWall.definition.buildCost.GetHalfRefundRoundedDownTo5()
                                    : default;
                                string wName = hitWall.definition != null ? L.Name(hitWall.definition.wallType.ToString(), hitWall.definition.displayName) : L.T("Wall", "Sur");
                                ShowConfirmDialog(
                                    L.T($"Demolish {wName}?\nRefund: {FormatCost(refBundle)}", $"{wName} yıkılsın mı?\nİade: {FormatCost(refBundle)}"),
                                    () =>
                                    {
                                        if (gpm.TryDestroyMapWall(hitWall.wallId, out ResourceBundle refRes, out string err))
                                        {
                                            SetFeedback(L.T($"Wall demolished. Refunded: {FormatCost(refRes)}", $"Duvar yıkıldı. İade: {FormatCost(refRes)}"));
                                            RefreshAllUI();
                                        }
                                        else SetFeedback(err);
                                    });
                            }
                            else
                            {
                                lastClickedWallId = hitWall.wallId;
                                lastWallClickTime = Time.unscaledTime;
                                SetFeedback(L.T("Wall selected. Double-click to demolish.", "Duvar seçildi. Yıkmak için 2 kez tıklayın."));
                            }
                            return;
                        }
                    }
                }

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
                    if (isDoubleClick && hitSettlement.ownerPlayerId == gpm.LocalPlayerId)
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
                        if (hitSettlement.ownerPlayerId == gpm.LocalPlayerId)
                            SetFeedback(L.T($"Selected {sName}. Double-click to open view.", $"{sName} seçildi. İç görünüm için 2 kez tıklayın."));
                        else
                            SetFeedback(L.T($"Enemy settlement: {sName}", $"Düşman yerleşkesi: {sName}"));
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
                SetFeedback($"{L.Name(def.settlementType.ToString(), def.displayName)} ({pw}x{ph}, {L.T("Cap", "Kap")}: {def.buildingSlotCapacity}){geo}");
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

        private bool IsScreenPosOverSidebarOrTopBar(Vector2 screenPos)
        {
            float ny = screenPos.y / Mathf.Max(1f, Screen.height);
            if (ny >= 0.895f) return true;
            if (leftSidebar != null && leftSidebar.gameObject.activeInHierarchy &&
                RectTransformUtility.RectangleContainsScreenPoint(leftSidebar, screenPos, null))
                return true;
            if (rightSidebar != null && rightSidebar.gameObject.activeInHierarchy &&
                RectTransformUtility.RectangleContainsScreenPoint(rightSidebar, screenPos, null))
                return true;
            return false;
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
            leftRegionInfoText.rectTransform.anchorMin = new Vector2(0.02f, 0.04f);
            leftRegionInfoText.rectTransform.anchorMax = new Vector2(0.84f, 0.96f);
            leftRegionInfoText.rectTransform.offsetMin = Vector2.zero;
            leftRegionInfoText.rectTransform.offsetMax = Vector2.zero;

            leftMinimizeBtn = NotebookUITheme.CreateButton("LeftMinBtn", headerBox, "—", ToggleLeftMinimize, 15f, NotebookUITheme.PanelMuted, NotebookUITheme.InkBlack);
            leftMinimizeLabel = leftMinimizeBtn.GetComponentInChildren<TextMeshProUGUI>();
            RectTransform lmbRt = leftMinimizeBtn.GetComponent<RectTransform>();
            lmbRt.anchorMin = new Vector2(0.855f, 0.14f);
            lmbRt.anchorMax = new Vector2(0.98f, 0.86f);
            lmbRt.offsetMin = Vector2.zero;
            lmbRt.offsetMax = Vector2.zero;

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

            leftScrollRt = NotebookUITheme.CreateScrollArea("LeftScroll", leftSidebar, out leftContent);
            leftScrollRt.anchorMin = new Vector2(0.02f, 0.075f);
            leftScrollRt.anchorMax = new Vector2(0.98f, 0.765f);
            leftScrollRt.offsetMin = Vector2.zero;
            leftScrollRt.offsetMax = Vector2.zero;

            leftFbBoxRt = NotebookUITheme.CreatePanel("LeftFeedback", leftSidebar, NotebookUITheme.PanelMuted, true);
            leftFbBoxRt.anchorMin = new Vector2(0.02f, 0.01f);
            leftFbBoxRt.anchorMax = new Vector2(0.98f, 0.068f);
            leftFbBoxRt.offsetMin = Vector2.zero;
            leftFbBoxRt.offsetMax = Vector2.zero;

            leftFeedbackText = NotebookUITheme.CreateText("LeftFbTxt", leftFbBoxRt, "", 13f, TextAlignmentOptions.MidlineLeft, NotebookUITheme.InkBlack, FontStyles.Bold);
            NotebookUITheme.StretchFull(leftFeedbackText.rectTransform, 6f);
        }

        private void ToggleLeftMinimize()
        {
            leftMinimized = !leftMinimized;
            if (leftSidebar == null) return;
            leftSidebar.anchorMin = leftMinimized ? new Vector2(0.005f, 0.775f) : new Vector2(0.005f, 0.01f);
            leftSidebar.anchorMax = leftMinimized ? new Vector2(0.165f, 0.892f) : new Vector2(0.235f, 0.892f);
            if (leftPlacementRow != null) leftPlacementRow.gameObject.SetActive(!leftMinimized);
            if (leftScrollRt != null) leftScrollRt.gameObject.SetActive(!leftMinimized);
            if (leftFbBoxRt != null) leftFbBoxRt.gameObject.SetActive(!leftMinimized);
            RectTransform hdr = leftRegionInfoText != null ? leftRegionInfoText.transform.parent as RectTransform : null;
            if (hdr != null)
            {
                hdr.anchorMin = leftMinimized ? new Vector2(0.03f, 0.08f) : new Vector2(0.02f, 0.885f);
                hdr.anchorMax = leftMinimized ? new Vector2(0.97f, 0.92f) : new Vector2(0.98f, 0.99f);
            }
            if (leftMinimizeLabel != null) leftMinimizeLabel.text = leftMinimized ? "+" : "—";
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

            rightHeaderText = NotebookUITheme.CreateText("RightHeader", hdr, "", 15.5f, TextAlignmentOptions.MidlineLeft, Color.white, FontStyles.Bold);
            rightHeaderText.rectTransform.anchorMin = new Vector2(0.04f, 0.04f);
            rightHeaderText.rectTransform.anchorMax = new Vector2(0.80f, 0.96f);
            rightHeaderText.rectTransform.offsetMin = Vector2.zero;
            rightHeaderText.rectTransform.offsetMax = Vector2.zero;

            rightMinimizeBtn = NotebookUITheme.CreateButton("RightMinBtn", hdr, "—", ToggleRightMinimize, 15f, NotebookUITheme.PanelMuted, NotebookUITheme.InkBlack);
            rightMinimizeLabel = rightMinimizeBtn.GetComponentInChildren<TextMeshProUGUI>();
            RectTransform rmbRt = rightMinimizeBtn.GetComponent<RectTransform>();
            rmbRt.anchorMin = new Vector2(0.82f, 0.14f);
            rmbRt.anchorMax = new Vector2(0.97f, 0.86f);
            rmbRt.offsetMin = Vector2.zero;
            rmbRt.offsetMax = Vector2.zero;

            MainHubCategory[] cats =
            {
                MainHubCategory.Economy,
                MainHubCategory.Social,
                MainHubCategory.Political,
                MainHubCategory.Military,
                MainHubCategory.Diplomacy,
                MainHubCategory.Army
            };

            for (int i = 0; i < 6; i++)
            {
                MainHubCategory c = cats[i];
                float yTop = 0.88f - i * 0.144f;
                float yBot = yTop - 0.125f;

                Button btn = NotebookUITheme.CreateButton($"MainCat_{c}", rightSidebar, "", () => ToggleCategoryHub(c), 17f);
                RectTransform rt = btn.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.05f, yBot);
                rt.anchorMax = new Vector2(0.95f, yTop);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                mainCategoryButtons[i] = btn;
                mainCategoryLabels[i] = btn.GetComponentInChildren<TextMeshProUGUI>();
            }
        }

        private void ToggleRightMinimize()
        {
            rightMinimized = !rightMinimized;
            if (rightSidebar == null) return;
            rightSidebar.anchorMin = rightMinimized ? new Vector2(0.845f, 0.775f) : new Vector2(0.815f, 0.01f);
            rightSidebar.anchorMax = rightMinimized ? new Vector2(0.995f, 0.892f) : new Vector2(0.995f, 0.892f);
            for (int i = 0; i < mainCategoryButtons.Length; i++)
            {
                if (mainCategoryButtons[i] != null) mainCategoryButtons[i].gameObject.SetActive(!rightMinimized);
            }
            RectTransform hdr = rightHeaderText != null ? rightHeaderText.transform.parent as RectTransform : null;
            if (hdr != null)
            {
                hdr.anchorMin = rightMinimized ? new Vector2(0.04f, 0.08f) : new Vector2(0.04f, 0.90f);
                hdr.anchorMax = rightMinimized ? new Vector2(0.96f, 0.92f) : new Vector2(0.96f, 0.985f);
            }
            if (rightMinimizeLabel != null) rightMinimizeLabel.text = rightMinimized ? "+" : "—";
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
            NotebookSoundFX.PlayPageTurn();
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
                L.T("Diplomacy", "Diplomasi"),
                L.T("Army", "Ordu")
            };

            MainHubCategory[] cats =
            {
                MainHubCategory.Economy,
                MainHubCategory.Social,
                MainHubCategory.Political,
                MainHubCategory.Military,
                MainHubCategory.Diplomacy,
                MainHubCategory.Army
            };

            for (int i = 0; i < 6; i++)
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
                string ownerText = currentRegion.ownerPlayerID >= 0 && gpm != null
                    ? gpm.GetColoredPlayerName(currentRegion.ownerPlayerID)
                    : L.T("Unowned", "Boş");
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
                    string lbl = $"{L.Name(st.ToString(), def.displayName)}\n{def.gridWidth}x{def.gridHeight} | {def.buildingSlotCapacity} {L.T("Cap", "Kap.")}";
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
                bool isOwnSettlement = gpm != null && selectedSettlement.ownerPlayerId == gpm.LocalPlayerId;
                string sName = L.Name(selectedSettlement.definition.settlementType.ToString(), selectedSettlement.definition.displayName);

                if (!isOwnSettlement)
                {
                    string enemyName = gpm != null ? gpm.GetColoredPlayerName(selectedSettlement.ownerPlayerId) : $"P{selectedSettlement.ownerPlayerId + 1}";
                    AddLeftSectionHeader(L.T($"Enemy: {sName}", $"Düşman: {sName}"));
                    AddLeftInfoCard(
                        L.T($"Owner: {enemyName}\nEnemy income, buildings and garrison details are hidden.",
                            $"Sahip: {enemyName}\nDüşman gelirleri, binaları ve garnizon detayları gizlidir."),
                        76f);
                }
                else
                {
                    ResourceBundle inc = selectedSettlement.GetDailyIncome();
                    int workers = selectedSettlement.GetTotalRequiredWorkers();
                    int localPop = selectedSettlement.GetLocalPopulation();
                    int idleWorkers = selectedSettlement.GetAvailableLocalWorkers();
                    int shipCap = selectedSettlement.GetShipCapacityBonus();
                    int wallHp = selectedSettlement.GetTotalStandingWallHealth();
                    int garrison = selectedSettlement.garrison != null ? selectedSettlement.garrison.GetTotalSoldierCount() : 0;

                    AddLeftSectionHeader(L.T($"Selected: {sName}", $"Seçili: {sName}"));

                    Button inspectBtn = NotebookUITheme.CreateButton("OpenInteriorViewBtn", leftContent,
                        L.T("Open Top-Down View (Double-Click)", "Kuş Bakışı Görünümü Aç (Çift Tıkla)"),
                        () => SettlementInteriorViewUI.EnsureExists().Open(selectedSettlement),
                        13.5f, NotebookUITheme.ButtonSelected, Color.white);
                    inspectBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;

                    string militiaLine = selectedSettlement.CanProduceMilitia()
                        ? $"\n{L.T("Daily Militia Prod.", "Günlük Milis Üretimi")}: {selectedSettlement.dailyMilitiaProduction}"
                        : string.Empty;

                    AddLeftInfoCard(
                        $"{L.T("Capacity", "Kapasite")}: {selectedSettlement.UsedBuildingSlots} / {selectedSettlement.MaxBuildingSlots} {L.T("Slots", "Slot")}\n" +
                        $"{L.T("Local Pop", "Yerel Nüfus")}: {localPop} ({L.T("Work", "Çalışan")}: {workers} | {L.T("Idle", "Boş")}: {idleWorkers})\n" +
                        $"{L.T("Coast", "Kıyı")}: {(selectedSettlement.hasCoastAccess ? L.T("Yes", "Var") : L.T("No", "Yok"))}  |  " +
                        $"{L.T("River", "Nehir")}: {(selectedSettlement.hasRiverAccess ? L.T("Yes", "Var") : L.T("No", "Yok"))}\n" +
                        $"{L.T("Daily", "Günlük")}: {FormatIncomeLine(inc)}\n" +
                        $"+{L.T("Ship", "Gemi")}: {shipCap} | {L.T("Wall", "Sur")}: {wallHp} | {L.T("Garrison", "Garnizon")}: {garrison}{militiaLine}",
                        selectedSettlement.CanProduceMilitia() ? 148f : 128f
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

                            AddLeftRemovableBuildingCard(line, b);
                        }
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
                    if (def != null) SetFeedback($"{L.Name(type.ToString(), def.displayName)} ({L.T("Capacity", "Kapasite")}: {def.buildingSlotCapacity}): {FormatCost(def.buildCost)}");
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
                case MainHubCategory.Army:
                    hubTitleText.text = L.T("ARMY & GARRISON", "ORDU & GARNİZON");
                    PopulateArmyHub(gpm, local, isPlanning);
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
                    int infPct = local.GetInflationPercent();
                    AddHubInfoBox(L.T(
                        $"Domestic Trade Inflation: +{infPct}% (reduces by 20% each day)",
                        $"İç Ticaret Enflasyonu: +%{infPct} (her gün %20 azalır)"));

                    AddConversionShortcutIfOwned(gpm, local, "wood_guild", ResourceType.Wood, ResourceType.Gold, 10, 2);
                    AddConversionShortcutIfOwned(gpm, local, "stone_guild", ResourceType.Stone, ResourceType.Gold, 10, 2);
                    AddConversionShortcutIfOwned(gpm, local, "food_guild", ResourceType.Food, ResourceType.Gold, 10, 2);
                    AddConversionShortcutIfOwned(gpm, local, "iron_guild", ResourceType.Iron, ResourceType.Gold, 5, 3);
                    if (local.HasBuildingAnywhere("gold_guild"))
                    {
                        AddConversionShortcutIfOwned(gpm, local, "gold_guild", ResourceType.Gold, ResourceType.Wood, 10, 25);
                        AddConversionShortcutIfOwned(gpm, local, "gold_guild", ResourceType.Gold, ResourceType.Food, 10, 25);
                        AddConversionShortcutIfOwned(gpm, local, "gold_guild", ResourceType.Gold, ResourceType.Stone, 10, 20);
                        AddConversionShortcutIfOwned(gpm, local, "gold_guild", ResourceType.Gold, ResourceType.Iron, 10, 12);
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

                AddHubActionRow(
                    $"{L.T("Active Captain Slots", "Aktif Kaptan Limiti")}: {local.unlockedCaptainSlots}\n{L.T("Hire an additional Captain for 50 Gold (Requires Captain Guild)", "50 Altına ek Kaptan alın (Kaptan Locası gerekir)")}",
                    L.T("Hire (50G)", "Al (50A)"),
                    isPlanning,
                    () =>
                    {
                        if (gpm.TryRecruitCaptain(out string r))
                        {
                            SetFeedback(L.T("Hired a new Captain!", "Yeni Kaptan alındı!"));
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

                AddHubInfoBox(L.T("Recruited units join your Region Army (view & manage in the Army tab on the right).",
                    "Üretilen birlikler Bölge Ordunuza katılır (sağdaki Ordu sekmesinden yönetebilirsiniz)."));

                Army regArmy = local != null ? local.GetStationedArmyInRegion(selectedSettlement.regionId) : null;
                if (regArmy != null && regArmy.formation.Count > 0)
                {
                    AddHubInfoBox(L.T($"Region Army in {selectedSettlement.regionId} ({regArmy.GetTotalSoldierCount()} Troops):",
                        $"{selectedSettlement.regionId} Bölge Ordusu ({regArmy.GetTotalSoldierCount()} Asker):"));
                    for (int i = 0; i < regArmy.formation.Count; i++)
                    {
                        UnitStack st = regArmy.formation[i];
                        if (!st.IsAlive) continue;
                        int idx = i;
                        string uName = L.Name(st.definition.unitId, st.definition.displayName);
                        AddHubDoubleActionRow($"{i + 1}. <b>{uName}</b> x{st.count}  ({L.T("HP", "Can")}: {st.frontUnitRemainingHp})",
                            "▲", "▼", canBuildInSettlement,
                            () => MoveArmyStack(regArmy, idx, -1),
                            () => MoveArmyStack(regArmy, idx, +1));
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
                            if (gpm.TryBuildShip(s, out string r, selectedSettlement))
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
                        int dispRem = GamePhaseManager.GetDisplayTravelDays(a.remainingTravelDays);
                        string txt = a.isMarching
                            ? $"<b>{a.commanderName}</b>: {a.GetTotalSoldierCount()} {L.T("Troops", "Asker")} -> {a.targetRegionId} ({dispRem}{L.T("d", "g")})"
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

                if (selectedSettlement != null && selectedSettlement.ownerPlayerId == gpm.LocalPlayerId && local != null)
                {
                    AddHubInfoBox(L.T(
                        "Support Expedition: Send troops from your region army to reinforce your own or allied regions.",
                        "Destek Seferi: Kendi veya müttefik bölgelerinize asker desteği göndermek için haritadan hedef seçin."));

                    AddHubActionRow(
                        $"<b>{L.T("Send Support (Pick on Map)", "Destek Gönder (Haritadan Seç)")}</b>\n" +
                        L.T("Opens the route map copy to select one of your regions and send reinforcements.",
                            "Kopya rota haritasını açarak kendi/müttefik bölgenizi seçip destek gönderin."),
                        L.T("Send Support", "Destek Gönder"), isPlanning, () =>
                        {
                            CloseCenterHub();
                            CampaignRoutePlannerUI.EnsureExists().Open(selectedSettlement, null, selectedMarchRatio, CampaignRoutePlannerUI.PlannerMode.SupportOnly);
                        });
                }
            }
        }

        private void PopulateArmyHub(GamePhaseManager gpm, PlayerState local, bool isPlanning)
        {
            AddSubTabButton(L.T("War", "Savaş"), activeArmySub == ArmySubTab.War, () => { activeArmySub = ArmySubTab.War; RefreshCenterHub(); });
            AddSubTabButton(L.T("Army", "Ordu"), activeArmySub == ArmySubTab.Armies, () => { activeArmySub = ArmySubTab.Armies; RefreshCenterHub(); });
            AddSubTabButton(L.T("Navy", "Donanma"), activeArmySub == ArmySubTab.Navy, () => { activeArmySub = ArmySubTab.Navy; RefreshCenterHub(); });
            AddSubTabButton(L.T("Garrison", "Garnizon"), activeArmySub == ArmySubTab.Garrison, () => { activeArmySub = ArmySubTab.Garrison; RefreshCenterHub(); });

            if (local == null) return;

            if (activeArmySub == ArmySubTab.War)
            {
                local.armies.RemoveAll(a => a == null || !a.HasAliveUnits());
                AddHubInfoBox(L.T("1. Select which Army will attack:", "1. Saldıracak Ordunu Seç:"));

                Army chosenArmy = null;
                for (int i = 0; i < local.armies.Count; i++)
                {
                    Army a = local.armies[i];
                    if (a.isMarching) continue;
                    if (a.armyId == selectedAttackArmyId) chosenArmy = a;
                }
                if (chosenArmy == null)
                {
                    for (int i = 0; i < local.armies.Count; i++)
                    {
                        if (!local.armies[i].isMarching) { chosenArmy = local.armies[i]; selectedAttackArmyId = chosenArmy.armyId; break; }
                    }
                }

                if (local.armies.Count == 0)
                {
                    AddHubInfoBox(L.T("No stationed armies available. Recruit units first.", "Saldırıya hazır ordunuz yok. Önce asker üretin."));
                }
                else
                {
                    for (int i = 0; i < local.armies.Count; i++)
                    {
                        Army a = local.armies[i];
                        if (a.isMarching) continue;
                        Region r = gpm.GetRegionById(a.currentRegionId);
                        string rName = r != null ? r.regionName : a.currentRegionId;
                        bool isSel = chosenArmy == a;
                        string aid = a.armyId;
                        AddHubActionRow(
                            $"<b>{a.commanderName}</b> ({a.GetTotalSoldierCount()} {L.T("Troops", "Asker")}) — {rName}",
                            isSel ? L.T("Selected", "Seçili ✓") : L.T("Select", "Seç"),
                            !isSel,
                            () => { selectedAttackArmyId = aid; RefreshCenterHub(); });
                    }
                }

                AddHubInfoBox(L.T("2. Select an opponent and pick target settlement on Map:", "2. Saldırılacak Oyuncuyu Seç (Haritadan Yerleşke Belirle):"));

                SettlementInstance dispatchSource = null;
                if (chosenArmy != null)
                {
                    for (int s = 0; s < local.settlements.Count; s++)
                    {
                        if (local.settlements[s] != null && local.settlements[s].regionId == chosenArmy.currentRegionId)
                        {
                            dispatchSource = local.settlements[s];
                            break;
                        }
                    }
                }

                for (int i = 0; i < gpm.Players.Count; i++)
                {
                    PlayerState other = gpm.Players[i];
                    if (other == null || other == local || !other.isAlive) continue;

                    string coloredName = gpm.GetColoredPlayerName(other.playerId);
                    bool atWar = local.IsAtWarWith(other);
                    bool allied = local.IsAlliedWith(other);
                    string statusTag = allied ? L.T("Ally", "Müttefik") : (atWar ? L.T("AT WAR", "SAVAŞTA") : L.T("Neutral", "Tarafsız"));
                    int targetPid = other.playerId;

                    AddHubActionRow(
                        $"{coloredName}  [{statusTag}]",
                        L.T("Attack", "Saldır"),
                        isPlanning && dispatchSource != null && !allied,
                        () =>
                        {
                            if (dispatchSource == null)
                            {
                                SetFeedback(L.T("Select a stationed army first.", "Önce saldıracak ordunu seç."));
                                return;
                            }
                            CloseCenterHub();
                            CampaignRoutePlannerUI.EnsureExists().Open(dispatchSource, null, selectedMarchRatio, CampaignRoutePlannerUI.PlannerMode.AttackPlayer, targetPid);
                        });
                }
            }
            else if (activeArmySub == ArmySubTab.Navy)
            {
                local.fleets.RemoveAll(f => f == null || !f.HasAliveShips());
                AddHubActionRow(
                    $"<b>{L.T("Captains", "Kaptanlar")}:</b> {local.fleets.Count} / {local.unlockedCaptainSlots}\n" +
                    L.T("View all your naval fleets with ship markers on the map.",
                        "Haritada tüm donanmalarınızın konumunu gemi işareti ile görün."),
                    L.T("View on Map", "Haritada Görüntüle"),
                    true,
                    () =>
                    {
                        CloseCenterHub();
                        CampaignRoutePlannerUI.EnsureExists().OpenOverview(CampaignRoutePlannerUI.PlannerMode.ViewFleets);
                    });

                if (local.fleets.Count == 0)
                {
                    AddHubInfoBox(L.T("No naval fleets yet. Build warships in a Harbor (Military > Navy).",
                        "Henüz donanmanız yok. Bir Liman seçip Askeri > Filo'dan savaş gemisi üretin."));
                    return;
                }

                AddHubInfoBox(L.T("1. Select your Fleet to Attack an Enemy Harbor:", "1. Saldıracak Donanmanı Seç (Sonra Düşman Limanı Seç):"));

                Fleet chosenFleet = null;
                for (int i = 0; i < local.fleets.Count; i++)
                {
                    if (!local.fleets[i].isSailing && local.fleets[i].fleetId == selectedAttackFleetId)
                        chosenFleet = local.fleets[i];
                }
                if (chosenFleet == null)
                {
                    for (int i = 0; i < local.fleets.Count; i++)
                    {
                        if (!local.fleets[i].isSailing) { chosenFleet = local.fleets[i]; selectedAttackFleetId = chosenFleet.fleetId; break; }
                    }
                }

                for (int i = 0; i < local.fleets.Count; i++)
                {
                    Fleet f = local.fleets[i];
                    Region curReg = gpm.GetRegionById(f.currentRegionId);
                    string regName = curReg != null ? curReg.regionName : f.currentRegionId;
                    if (f.isSailing)
                    {
                        int remD = GamePhaseManager.GetDisplayTravelDays(f.remainingTravelDays);
                        Region dstReg = gpm.GetRegionById(f.targetRegionId);
                        string dstName = dstReg != null ? dstReg.regionName : f.targetRegionId;
                        AddHubInfoBox($"<b>{f.captainName}</b> ({f.GetTotalShipCount()} {L.T("Ships", "Gemi")}) — {L.T("Sailing", "Seferde")} -> {dstName} ({remD}g)");
                    }
                    else
                    {
                        bool isSel = chosenFleet == f;
                        string fid = f.fleetId;
                        AddHubActionRow(
                            $"<b>{f.captainName}</b> ({f.GetTotalShipCount()} {L.T("Warships", "Savaş Gemisi")}, {L.T("DMG", "Hasar")}:{f.GetTotalDamage()}) — {regName}",
                            isSel ? L.T("Selected", "Seçili ✓") : L.T("Select", "Seç"),
                            !isSel,
                            () => { selectedAttackFleetId = fid; RefreshCenterHub(); });
                    }
                }

                AddHubActionRow(
                    $"<b>{L.T("2. Pick Enemy Harbor on Map", "2. Haritadan Saldırılacak Limanı Seç")}</b>",
                    L.T("Attack Harbor", "Limana Saldır"),
                    isPlanning && chosenFleet != null && !chosenFleet.isSailing,
                    () =>
                    {
                        CloseCenterHub();
                        CampaignRoutePlannerUI.EnsureExists().OpenFleetAttack(chosenFleet);
                    });
            }
            else if (activeArmySub == ArmySubTab.Armies)
            {
                AddHubActionRow(
                    $"<b>{L.T("Commanders", "Komutanlar")}:</b> {local.armies.Count} / {local.unlockedCommanderSlots}\n" +
                    L.T("View all your stationed and marching armies with sword icons on the map.",
                        "Haritada tüm ordularınızın ve seferdeki birliklerinizin konumunu kılıç işareti ile görün."),
                    L.T("View on Map", "Haritada Görüntüle"),
                    true,
                    () =>
                    {
                        CloseCenterHub();
                        CampaignRoutePlannerUI.EnsureExists().OpenOverview(CampaignRoutePlannerUI.PlannerMode.ViewArmies);
                    });

                local.armies.RemoveAll(a => a == null || !a.HasAliveUnits());
                if (local.armies.Count == 0)
                {
                    AddHubInfoBox(L.T("You have no active armies. Recruit units in Military > Units.", "Henüz aktif ordunuz yok. Askeri > Birlikler sekmesinden asker üretin."));
                    return;
                }

                for (int i = 0; i < local.armies.Count; i++)
                {
                    Army a = local.armies[i];
                    int dispRem = GamePhaseManager.GetDisplayTravelDays(a.remainingTravelDays);
                    Region curReg = gpm.GetRegionById(a.currentRegionId);
                    Region dstReg = gpm.GetRegionById(a.targetRegionId);
                    string curName = curReg != null ? curReg.regionName : a.currentRegionId;
                    string dstName = dstReg != null ? dstReg.regionName : a.targetRegionId;

                    string statusLine = a.isMarching
                        ? $"<b>{a.commanderName}</b> ({a.GetTotalSoldierCount()} {L.T("Troops", "Asker")}) — {L.T("Marching", "Seferde")}: {curName} -> {dstName} ({dispRem}{L.T("d", "g")})"
                        : $"<b>{a.commanderName}</b> ({a.GetTotalSoldierCount()} {L.T("Troops", "Asker")}) — {L.T("Stationed", "Konum")}: {curName}";

                    if (a.isMarching)
                    {
                        AddHubActionRow(statusLine, L.T("Recall", "Geri Çağır"), isPlanning, () =>
                        {
                            if (gpm.TryRecallArmy(a, out string r))
                            {
                                SetFeedback(L.T($"{a.commanderName} returning.", $"{a.commanderName} geri dönüyor."));
                                RefreshAllUI();
                            }
                            else SetFeedback(r);
                        });
                    }
                    else
                    {
                        AddHubInfoBox(statusLine);
                        for (int s = 0; s < a.formation.Count; s++)
                        {
                            UnitStack st = a.formation[s];
                            if (!st.IsAlive) continue;
                            int stackIdx = s;
                            string uName = L.Name(st.definition.unitId, st.definition.displayName);
                            AddHubDoubleActionRow($"   {s + 1}. {uName} x{st.count}  (HP:{st.frontUnitRemainingHp})",
                                "▲", "▼", isPlanning,
                                () => MoveArmyStack(a, stackIdx, -1),
                                () => MoveArmyStack(a, stackIdx, +1));
                        }
                    }
                }
            }
            else // Garrison
            {
                AddHubActionRow(
                    $"<b>{L.T("Garrison Barracks — Militia", "Garnizon Kışlası — Milis")}</b>\n" +
                    L.T("Militia: 50 HP | 10 DMG | 1 RNG  |  Cost: 20 Wood, 20 Stone, 30 Food / day (Capital, City, Fortress)",
                        "Milis: 50 Can | 10 Hasar | 1 Menzil  |  Maliyet: 20 Odun, 20 Taş, 30 Yemek / gün (Başkent, Şehir, Kale)"),
                    L.T("View on Map", "Haritada Görüntüle"),
                    true,
                    () =>
                    {
                        CloseCenterHub();
                        CampaignRoutePlannerUI.EnsureExists().OpenOverview(CampaignRoutePlannerUI.PlannerMode.ViewGarrisons);
                    });

                bool anyEligible = false;
                for (int i = 0; i < local.settlements.Count; i++)
                {
                    SettlementInstance st = local.settlements[i];
                    if (st == null || !st.CanProduceMilitia()) continue;
                    anyEligible = true;

                    Region reg = gpm.GetRegionById(st.regionId);
                    string rName = reg != null ? reg.regionName : st.regionId;
                    string sName = L.Name(st.definition.settlementType.ToString(), st.definition.displayName);
                    int curMil = st.garrison != null ? st.garrison.GetTotalSoldierCount() : 0;
                    int dailyProd = st.dailyMilitiaProduction;
                    int wCost = dailyProd * 20;
                    int sCost = dailyProd * 20;
                    int fCost = dailyProd * 30;

                    string rowTxt =
                        $"<b>{rName} — {sName}</b>  |  {L.T("Current", "Mevcut")}: {curMil}\n" +
                        $"{L.T("Daily Prod.", "Günlük Üretim")}: <b>{dailyProd}</b>  |  " +
                        $"{L.T("Daily Cost", "Günlük Maliyet")}: {wCost} {L.Res(ResourceType.Wood)}, {sCost} {L.Res(ResourceType.Stone)}, {fCost} {L.Res(ResourceType.Food)}";

                    AddHubDoubleActionRow(rowTxt, "-", "+", isPlanning,
                        () =>
                        {
                            if (gpm.TrySetDailyMilitiaProduction(st, st.dailyMilitiaProduction - 1, out string err))
                                RefreshAllUI();
                            else SetFeedback(err);
                        },
                        () =>
                        {
                            if (gpm.TrySetDailyMilitiaProduction(st, st.dailyMilitiaProduction + 1, out string err))
                                RefreshAllUI();
                            else SetFeedback(err);
                        });
                }

                if (!anyEligible)
                {
                    AddHubInfoBox(L.T("Build a Capital, City, or Fortress to train Garrison Militia.",
                        "Garnizon Milisi üretmek için Başkent, Şehir veya Kale inşa edin."));
                }
            }
        }

        private void MoveArmyStack(Army army, int idx, int delta)
        {
            if (army == null) return;
            army.MoveStack(idx, delta);
            RefreshAllUI();
        }

        private void PopulateDiplomacyHub(GamePhaseManager gpm, PlayerState local, bool isPlanning)
        {
            AddSubTabButton(L.T("Treaties", "Antlaşmalar"), activeDiplomacySub == DiplomacySubTab.Treaties, () =>
            {
                activeDiplomacySub = DiplomacySubTab.Treaties;
                RefreshCenterHub();
            });
            AddSubTabButton(L.T("Trade", "Ticaret"), activeDiplomacySub == DiplomacySubTab.Trade, () =>
            {
                activeDiplomacySub = DiplomacySubTab.Trade;
                RefreshCenterHub();
            });

            if (local == null) return;

            bool betrayal = RoomSettings.Instance != null && RoomSettings.Instance.allowBetrayal;
            string councilStr = local.HasBuildingAnywhere("council_hall") ? L.T("Yes", "Var") : L.T("No", "Yok");
            string tradeStr = local.HasBuildingAnywhere("trade_guild") ? L.T("Yes", "Var") : L.T("No", "Yok");
            string betrayalStr = betrayal ? L.T("ON", "Açık") : L.T("OFF", "Kapalı");
            AddHubInfoBox($"{L.T("Council Hall", "Meclis Binası")}: {councilStr}  |  {L.T("Trade Guild", "Ticaret Locası")}: {tradeStr}  |  {L.T("Betrayal", "İhanet")}: {betrayalStr}");

            string pPrefix = L.T("Player", "Oyuncu");
            string pShort = L.T("P", "O");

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

            if (activeDiplomacySub == DiplomacySubTab.Trade)
            {
                AddHubInfoBox(L.T("Trade requires a Trade Guild & active Trade Agreement. (10% Transfer Fee)",
                    "Kaynak göndermek için Ticaret Locası ve aktif Ticaret Antlaşması gerekir. (%10 Transfer Kesintisi)"));

                for (int i = 0; i < others.Count; i++)
                {
                    PlayerState other = others[i];
                    string otherName = $"{pPrefix} {other.playerId + 1}";
                    bool hasTrade = local.HasTradeAgreementWith(other);
                    bool canSend = isPlanning && hasTrade && local.HasBuildingAnywhere("trade_guild");

                    if (!hasTrade)
                    {
                        AddHubActionRow($"<b>{otherName}</b> — {L.T("No Trade Agreement", "Ticaret Antlaşması Yok")}",
                            L.T("Propose Trade", "Teklif Et"), isPlanning, () =>
                            {
                                activeDiplomacySub = DiplomacySubTab.Treaties;
                                diplomacyTargetPlayerId = other.playerId;
                                OpenTreatyComposer(TreatyComposerKind.Trade);
                            });
                        continue;
                    }

                    AddHubInfoBox($"<b>{otherName}</b> ({L.T("Trade Active — 100 sent = 90 received", "Ticaret Açık — 100 gönder = 90 ulaşır")})");
                    AddHubDoubleActionRow($"{L.T("Send Wood / Food to", "Odun / Yemek Gönder:")} {otherName}",
                        L.T("+100 Wood", "+100 Odun"), L.T("+100 Food", "+100 Yemek"), canSend,
                        () => { if (gpm.TrySendTradeGift(other.playerId, ResourceType.Wood, 100, out string r)) SetFeedback(L.T("Sent 100 Wood (90 delivered).", "100 Odun gönderildi (90 ulaştı).")); else SetFeedback(r); },
                        () => { if (gpm.TrySendTradeGift(other.playerId, ResourceType.Food, 100, out string r)) SetFeedback(L.T("Sent 100 Food (90 delivered).", "100 Yemek gönderildi (90 ulaştı).")); else SetFeedback(r); });

                    AddHubDoubleActionRow($"{L.T("Send Stone / Iron to", "Taş / Demir Gönder:")} {otherName}",
                        L.T("+100 Stone", "+100 Taş"), L.T("+50 Iron", "+50 Demir"), canSend,
                        () => { if (gpm.TrySendTradeGift(other.playerId, ResourceType.Stone, 100, out string r)) SetFeedback(L.T("Sent 100 Stone (90 delivered).", "100 Taş gönderildi (90 ulaştı).")); else SetFeedback(r); },
                        () => { if (gpm.TrySendTradeGift(other.playerId, ResourceType.Iron, 50, out string r)) SetFeedback(L.T("Sent 50 Iron (45 delivered).", "50 Demir gönderildi (45 ulaştı).")); else SetFeedback(r); });

                    AddHubActionRow($"{L.T("Send Gold to", "Altın Gönder:")} {otherName}",
                        L.T("+50 Gold", "+50 Altın"), canSend,
                        () => { if (gpm.TrySendTradeGift(other.playerId, ResourceType.Gold, 50, out string r)) SetFeedback(L.T("Sent 50 Gold (45 delivered).", "50 Altın gönderildi (45 ulaştı).")); else SetFeedback(r); });
                }
                return;
            }

            // === ANTLAŞMALAR SEKMESİ ===
            // 1) Aktif Haraç ve Ateşkes Antlaşmaları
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

            // 2) Gelen Teklifler
            for (int i = 0; i < gpm.PendingProposals.Count; i++)
            {
                DiplomaticProposal prop = gpm.PendingProposals[i];
                if (prop.toPlayerId != local.playerId) continue;

                string senderName = $"{pPrefix} {prop.fromPlayerId + 1}";
                if (prop.kind == DiplomaticProposalKind.TributeCeasefire)
                {
                    List<string> cList = new List<string>();
                    if (prop.includeCeasefire) cList.Add(L.T("Ceasefire", "Ateşkes"));
                    if (prop.includeAlliance) cList.Add(L.T("Alliance", "İttifak"));
                    if (prop.includeMilitaryAccess) cList.Add(L.T("Access", "Geçiş"));
                    if (prop.includeTrade) cList.Add(L.T("Trade", "Ticaret"));

                    string resName = GetResourceDisplayName(prop.resourceType);
                    string payerTag = $"{pShort}{prop.tributePayerId + 1}";
                    string recvTag = $"{pShort}{prop.tributeReceiverId + 1}";
                    string tribTxt = prop.dailyAmount > 0
                        ? $" | {payerTag}->{recvTag} {prop.dailyAmount} {resName}/{L.T("d", "g")} ({prop.durationDays}{L.T("d", "g")})"
                        : "";
                    string offerSummary =
                        $"<b>{L.T("Treaty Offer from", "Antlaşma Teklifi")}: {senderName}</b>\n" +
                        $"{string.Join(" + ", cList)}{tribTxt}";

                    string propId = prop.proposalId;
                    AddHubDoubleActionRow(offerSummary, L.T("Accept", "Kabul Et"), L.T("Reject", "Reddet"), isPlanning,
                        () =>
                        {
                            if (gpm.TryRespondTributeProposal(propId, true, out string r))
                            {
                                SetFeedback(L.T("Treaty accepted.", "Antlaşma kabul edildi."));
                                RefreshAllUI();
                            }
                            else SetFeedback(r);
                        },
                        () =>
                        {
                            if (gpm.TryRespondTributeProposal(propId, false, out string r))
                            {
                                SetFeedback(L.T("Treaty rejected.", "Antlaşma reddedildi."));
                                RefreshAllUI();
                            }
                            else SetFeedback(r);
                        });

                    AddHubActionRow(
                        L.T("Adjust terms and send a Counter-Offer.", "Şartları düzenleyip Karşı Teklif gönderin."),
                        L.T("Counter-Offer", "Karşı Teklif"), isPlanning,
                        () =>
                        {
                            diplomacyTargetPlayerId = prop.fromPlayerId;
                            tributeOfferIPay = (prop.tributePayerId == local.playerId);
                            tributeOfferResource = prop.resourceType;
                            tributeOfferDailyAmount = Mathf.Max(0, prop.dailyAmount - 20);
                            tributeOfferDays = Mathf.Max(1, prop.durationDays);
                            compIncCeasefire = prop.includeCeasefire;
                            compIncAlliance = prop.includeAlliance;
                            compIncAccess = prop.includeMilitaryAccess;
                            compIncTrade = prop.includeTrade;
                            composerKind = TreatyComposerKind.Ceasefire;
                            RefreshCenterHub();
                        });
                }
                else if (prop.kind == DiplomaticProposalKind.MilitaryAccess)
                {
                    string propId = prop.proposalId;
                    AddHubDoubleActionRow(
                        $"<b>{senderName}</b> {L.T("requests Military Access through your lands.", "topraklarınızdan Ordu Geçiş İzni istiyor.")}",
                        L.T("Allow", "İzin Ver"), L.T("Deny", "Reddet"), isPlanning,
                        () => { if (gpm.TryRespondMilitaryAccess(propId, true, out string r)) { SetFeedback(L.T("Military access granted.", "Geçiş izni verildi.")); RefreshAllUI(); } else SetFeedback(r); },
                        () => { if (gpm.TryRespondMilitaryAccess(propId, false, out string r)) { SetFeedback(L.T("Military access denied.", "Geçiş izni reddedildi.")); RefreshAllUI(); } else SetFeedback(r); });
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
                        () => { if (gpm.TryRespondEdgePassage(propId, true, out string r)) { SetFeedback(L.T("Passage approved.", "Geçiş izni onaylandı.")); RefreshAllUI(); } else SetFeedback(r); },
                        () => { if (gpm.TryRespondEdgePassage(propId, false, out string r)) { SetFeedback(L.T("Passage denied.", "Geçiş izni reddedildi.")); RefreshAllUI(); } else SetFeedback(r); });
                }
            }

            // 3) 4 Antlaşma Butonu + Açılan Antlaşma Hazırlayıcı
            AddHubInfoBox($"<b>{L.T("CREATE TREATY PROPOSAL", "ANTLAŞMA TEKLİFİ OLUŞTUR")}</b>");
            AddHubDoubleActionRow(
                L.T("Select a treaty type to open the Treaty Composer:", "Düzenlemek istediğiniz antlaşma türünü seçin:"),
                L.T("Ceasefire", "Ateşkes"), L.T("Alliance", "İttifak"), isPlanning,
                () => OpenTreatyComposer(TreatyComposerKind.Ceasefire),
                () => OpenTreatyComposer(TreatyComposerKind.Alliance));
            AddHubDoubleActionRow(
                L.T("Passage & Trade Treaties:", "Geçiş & Ticaret Antlaşmaları:"),
                L.T("Access", "Geçiş"), L.T("Trade", "Ticaret"), isPlanning,
                () => OpenTreatyComposer(TreatyComposerKind.MilitaryAccess),
                () => OpenTreatyComposer(TreatyComposerKind.Trade));

            if (composerKind != TreatyComposerKind.None && others.Count > 0)
            {
                string payerStr = tributeOfferIPay ? $"{pShort}{local.playerId + 1} ({L.T("You", "Sen")})" : $"{pShort}{diplomacyTargetPlayerId + 1}";
                string recvStr = tributeOfferIPay ? $"{pShort}{diplomacyTargetPlayerId + 1}" : $"{pShort}{local.playerId + 1} ({L.T("You", "Sen")})";
                string resLabel = GetResourceDisplayName(tributeOfferResource);

                AddHubDoubleActionRow(
                    $"<b>{L.T("Target", "Hedef")}:</b> {pPrefix} {diplomacyTargetPlayerId + 1}\n" +
                    $"<b>{L.T("Giver", "Veren Taraf")}:</b> {payerStr}  ->  <b>{L.T("Receiver", "Alan Taraf")}:</b> {recvStr}",
                    L.T("Next Target", "Oyuncu Seç"), L.T("Swap Roles", "Veren/Alan"), isPlanning,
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
                    $"<b>{L.T("Included Clauses", "Eklenen Maddeler")}:</b> {(compIncCeasefire ? "[X] " : "[ ] ")}{L.T("Ceasefire", "Ateşkes")}  |  {(compIncAlliance ? "[X] " : "[ ] ")}{L.T("Alliance", "İttifak")}",
                    L.T("Toggle Truce", "Ateşkes +/-"), L.T("Toggle Ally", "İttifak +/-"), isPlanning,
                    () => { compIncCeasefire = !compIncCeasefire; RefreshCenterHub(); },
                    () => { compIncAlliance = !compIncAlliance; RefreshCenterHub(); });

                AddHubDoubleActionRow(
                    $"<b>{L.T("Extra Clauses", "Ek Maddeler")}:</b> {(compIncAccess ? "[X] " : "[ ] ")}{L.T("Access", "Geçiş")}  |  {(compIncTrade ? "[X] " : "[ ] ")}{L.T("Trade", "Ticaret")}",
                    L.T("Toggle Access", "Geçiş +/-"), L.T("Toggle Trade", "Ticaret +/-"), isPlanning,
                    () => { compIncAccess = !compIncAccess; RefreshCenterHub(); },
                    () => { compIncTrade = !compIncTrade; RefreshCenterHub(); });

                AddHubDoubleActionRow(
                    $"<b>{L.T("Daily Tribute (Optional)", "Günlük Haraç (İsteğe Bağlı)")}:</b> {tributeOfferDailyAmount} {resLabel}/{L.T("day", "gün")} ({tributeOfferDays} {L.T("d", "g")})",
                    "-25", "+25", isPlanning,
                    () => { tributeOfferDailyAmount = Mathf.Max(0, tributeOfferDailyAmount - 25); RefreshCenterHub(); },
                    () => { tributeOfferDailyAmount += 25; RefreshCenterHub(); });

                AddHubDoubleActionRow(
                    $"<b>{L.T("Duration & Resource", "Süre ve Kaynak")}:</b> {tributeOfferDays} {L.T("days", "gün")} | {resLabel}",
                    L.T("+5 Days", "+5 Gün"), L.T("Resource", "Kaynak"), isPlanning,
                    () => { tributeOfferDays = tributeOfferDays >= 30 ? 5 : tributeOfferDays + 5; RefreshCenterHub(); },
                    () => { tributeOfferResource = (ResourceType)(((int)tributeOfferResource + 1) % 5); RefreshCenterHub(); });

                AddHubDoubleActionRow(
                    L.T("Send this treaty proposal to the selected player:", "Hazırlanan antlaşmayı seçili oyuncuya gönderin:"),
                    L.T("Send Offer", "Teklif Gönder"), L.T("Close", "Kapat"), isPlanning,
                    () =>
                    {
                        if (gpm.TrySendMultiTreatyProposal(
                            diplomacyTargetPlayerId, tributeOfferIPay, tributeOfferResource,
                            tributeOfferDailyAmount, tributeOfferDays,
                            compIncCeasefire, compIncAlliance, compIncAccess, compIncTrade, out string r))
                        {
                            SetFeedback(L.T("Treaty proposal sent!", "Antlaşma teklifi gönderildi!"));
                            composerKind = TreatyComposerKind.None;
                            RefreshAllUI();
                        }
                        else SetFeedback(r);
                    },
                    () => { composerKind = TreatyComposerKind.None; RefreshCenterHub(); });
            }

            // 4) Mevcut İlişki Durumları & İttifak Bozma / Savaş Açma
            AddHubInfoBox($"<b>{L.T("RELATIONS OVERVIEW", "İLİŞKİLER ÖZETİ")}</b>");
            for (int i = 0; i < others.Count; i++)
            {
                PlayerState other = others[i];
                bool allied = local.IsAlliedWith(other);
                bool atWar = local.IsAtWarWith(other);
                bool ceasefire = local.HasCeasefireWith(other);
                bool hasAccess = local.HasMilitaryAccessTo(other);
                bool hasTrade = local.HasTradeAgreementWith(other);

                string statusTxt = allied ? L.T("Allied", "Müttefik")
                    : (atWar ? L.T("AT WAR", "SAVAŞTA")
                    : (ceasefire ? L.T("Ceasefire", "Ateşkes") : L.T("Neutral", "Tarafsız")));
                string extras = $"{(hasAccess ? L.T("Access", "Geçiş") : "-")} | {(hasTrade ? L.T("Trade", "Ticaret") : "-")}";
                string otherName = $"{pPrefix} {other.playerId + 1}";

                if (allied && betrayal)
                {
                    AddHubActionRow($"<b>{otherName}</b> ({statusTxt} | {extras})", L.T("Break Alliance", "İttifakı Boz"), isPlanning, () =>
                    {
                        if (gpm.TryToggleAllianceTreaty(other.playerId, out string r))
                        {
                            SetFeedback(L.T($"Broke alliance with {otherName}.", $"{otherName} ile ittifak bozuldu."));
                            RefreshAllUI();
                        }
                        else SetFeedback(r);
                    });
                }
                else if (!atWar && !allied)
                {
                    AddHubActionRow($"<b>{otherName}</b> ({statusTxt} | {extras})", L.T("Declare War", "Savaş Aç"), isPlanning, () =>
                    {
                        if (gpm.TryDeclareWar(other.playerId, out string r))
                        {
                            SetFeedback(L.T($"War declared on {otherName}!", $"{otherName} ülkesine savaş açıldı!"));
                            RefreshAllUI();
                        }
                        else SetFeedback(r);
                    });
                }
                else
                {
                    AddHubInfoBox($"<b>{otherName}</b> — {statusTxt} ({extras})");
                }
            }
        }

        private void OpenTreatyComposer(TreatyComposerKind kind)
        {
            composerKind = kind;
            compIncCeasefire = (kind == TreatyComposerKind.Ceasefire);
            compIncAlliance = (kind == TreatyComposerKind.Alliance);
            compIncAccess = (kind == TreatyComposerKind.MilitaryAccess);
            compIncTrade = (kind == TreatyComposerKind.Trade);
            RefreshCenterHub();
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

            PlayerState local = gpm != null ? gpm.GetLocalPlayer() : null;
            bool alreadyOwnedUnique = local != null && PlayerState.IsUniqueEmpireBuilding(b.buildingId) && local.HasBuildingAnywhere(b.buildingId);
            string btnLabel = alreadyOwnedUnique ? L.T("Already Owned", "Zaten Sahipsin") : L.T("Build", "İnşa Et");

            AddHubActionRow(sb.ToString(), btnLabel, canBuild && !alreadyOwnedUnique, () =>
            {
                if (gpm.TryConstructBuilding(selectedSettlement, b, out string reason))
                {
                    SetFeedback(L.T($"Built {bName}.", $"{bName} inşa edildi."));
                    RefreshAllUI();
                }
                else SetFeedback(reason);
            });
        }

        private void AddConversionShortcutIfOwned(GamePhaseManager gpm, PlayerState local, string guildId,
            ResourceType src, ResourceType dst, int baseSrcAmt, int dstAmt)
        {
            if (!local.HasBuildingAnywhere(guildId)) return;
            int adjCost = local.GetAdjustedConversionCost(baseSrcAmt);
            string label = $"{GetResourceDisplayName(src)} -> {GetResourceDisplayName(dst)} ({adjCost} -> {dstAmt})";
            AddHubActionRow(label, L.T("Convert", "Çevir"), true, () =>
            {
                if (gpm.TryConvertResource(src, dst, baseSrcAmt, dstAmt, out string r))
                {
                    SetFeedback(label);
                    RefreshCenterHub();
                }
                else SetFeedback(r);
            }, dst);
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
            box.gameObject.AddComponent<LayoutElement>().preferredHeight = 46f;
            TextMeshProUGUI tmp = NotebookUITheme.CreateText("Txt", box, text, 15.5f, TextAlignmentOptions.MidlineLeft, NotebookUITheme.InkBlack, FontStyles.Bold);
            NotebookUITheme.StretchFull(tmp.rectTransform, 10f);
        }

        private void AddHubActionRow(string infoText, string btnLabel, bool interactable, UnityEngine.Events.UnityAction onClick, ResourceType? iconRes = null)
        {
            RectTransform row = NotebookUITheme.CreatePanel("HRow", hubContent, NotebookUITheme.PaperWhite, true);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 76f;

            float textLeft = 0.02f;
            if (iconRes.HasValue)
            {
                Image iconImg = NotebookUITheme.CreateResourceIcon(row, iconRes.Value, 26f);
                RectTransform iRt = iconImg.rectTransform;
                iRt.anchorMin = new Vector2(0.015f, 0.5f);
                iRt.anchorMax = new Vector2(0.015f, 0.5f);
                iRt.pivot = new Vector2(0f, 0.5f);
                iRt.anchoredPosition = Vector2.zero;
                textLeft = 0.075f;
            }

            TextMeshProUGUI tmp = NotebookUITheme.CreateText("Info", row, infoText, 15.5f, TextAlignmentOptions.MidlineLeft);
            tmp.rectTransform.anchorMin = new Vector2(textLeft, 0.05f);
            tmp.rectTransform.anchorMax = new Vector2(0.75f, 0.95f);
            tmp.rectTransform.offsetMin = Vector2.zero;
            tmp.rectTransform.offsetMax = Vector2.zero;

            Button btn = NotebookUITheme.CreateButton("ActBtn", row, btnLabel, onClick, 15f);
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
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 76f;

            TextMeshProUGUI tmp = NotebookUITheme.CreateText("Info", row, infoText, 15.5f, TextAlignmentOptions.MidlineLeft);
            tmp.rectTransform.anchorMin = new Vector2(0.02f, 0.05f);
            tmp.rectTransform.anchorMax = new Vector2(0.68f, 0.95f);
            tmp.rectTransform.offsetMin = Vector2.zero;
            tmp.rectTransform.offsetMax = Vector2.zero;

            Button b1 = NotebookUITheme.CreateButton("B1", row, btn1Label, onClick1, 14f);
            b1.interactable = interactable;
            RectTransform b1Rt = b1.GetComponent<RectTransform>();
            b1Rt.anchorMin = new Vector2(0.70f, 0.14f);
            b1Rt.anchorMax = new Vector2(0.83f, 0.86f);
            b1Rt.offsetMin = Vector2.zero;
            b1Rt.offsetMax = Vector2.zero;

            Button b2 = NotebookUITheme.CreateButton("B2", row, btn2Label, onClick2, 14f);
            b2.interactable = interactable;
            RectTransform b2Rt = b2.GetComponent<RectTransform>();
            b2Rt.anchorMin = new Vector2(0.85f, 0.14f);
            b2Rt.anchorMax = new Vector2(0.98f, 0.86f);
            b2Rt.offsetMin = Vector2.zero;
            b2Rt.offsetMax = Vector2.zero;
        }

        private void AddLeftRemovableBuildingCard(string body, BuildingDefinitionSO b)
        {
            RectTransform card = NotebookUITheme.CreatePanel("InfoCard", leftContent, NotebookUITheme.CardSurface, true);
            card.gameObject.AddComponent<LayoutElement>().preferredHeight = 54f;

            TextMeshProUGUI txt = NotebookUITheme.CreateText("Txt", card, body, 13.5f, TextAlignmentOptions.MidlineLeft);
            txt.rectTransform.anchorMin = new Vector2(0.03f, 0.05f);
            txt.rectTransform.anchorMax = new Vector2(0.82f, 0.95f);
            txt.rectTransform.offsetMin = Vector2.zero;
            txt.rectTransform.offsetMax = Vector2.zero;

            Button delBtn = NotebookUITheme.CreateButton("DelBldBtn", card, "X", () =>
            {
                if (b == null || selectedSettlement == null || GamePhaseManager.Instance == null) return;
                string bName = L.Name(b.buildingId, b.displayName);
                ResourceBundle refund = b.buildCost.GetHalfRefundRoundedDownTo5();
                ShowConfirmDialog(
                    L.T($"Demolish {bName}?\nRefund: {FormatCost(refund)}", $"{bName} silinsin mi?\nİade: {FormatCost(refund)}"),
                    () =>
                    {
                        if (GamePhaseManager.Instance.TryDestroyBuilding(selectedSettlement, b.buildingId, out ResourceBundle refRes, out string err))
                        {
                            SetFeedback(L.T($"Demolished {bName}. Refunded: {FormatCost(refRes)}", $"{bName} silindi. İade: {FormatCost(refRes)}"));
                            RefreshAllUI();
                        }
                        else SetFeedback(err);
                    });
            }, 13f, new Color(0.72f, 0.20f, 0.20f, 1f), Color.white);
            RectTransform dRt = delBtn.GetComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0.84f, 0.18f);
            dRt.anchorMax = new Vector2(0.97f, 0.82f);
            dRt.offsetMin = Vector2.zero;
            dRt.offsetMax = Vector2.zero;
        }

        private void ShowConfirmDialog(string message, System.Action onConfirm)
        {
            if (confirmDialogPanel == null)
            {
                confirmDialogPanel = NotebookUITheme.CreatePanel("ConfirmActionPanel", overlayCanvas.transform, NotebookUITheme.PaperWhite, true, true);
                confirmDialogPanel.anchorMin = new Vector2(0.35f, 0.38f);
                confirmDialogPanel.anchorMax = new Vector2(0.65f, 0.62f);
                confirmDialogPanel.offsetMin = Vector2.zero;
                confirmDialogPanel.offsetMax = Vector2.zero;

                confirmDialogText = NotebookUITheme.CreateText("ConfirmTxt", confirmDialogPanel, "", 16f, TextAlignmentOptions.Center, NotebookUITheme.InkBlack, FontStyles.Bold);
                confirmDialogText.rectTransform.anchorMin = new Vector2(0.06f, 0.34f);
                confirmDialogText.rectTransform.anchorMax = new Vector2(0.94f, 0.92f);
                confirmDialogText.rectTransform.offsetMin = Vector2.zero;
                confirmDialogText.rectTransform.offsetMax = Vector2.zero;

                Button yesBtn = NotebookUITheme.CreateButton("ConfirmYesBtn", confirmDialogPanel, L.T("Confirm", "Onayla"), () =>
                {
                    var cb = confirmDialogCallback;
                    confirmDialogPanel.gameObject.SetActive(false);
                    cb?.Invoke();
                }, 15f, NotebookUITheme.ButtonSelected, Color.white);
                RectTransform yRt = yesBtn.GetComponent<RectTransform>();
                yRt.anchorMin = new Vector2(0.08f, 0.08f);
                yRt.anchorMax = new Vector2(0.47f, 0.28f);
                yRt.offsetMin = Vector2.zero;
                yRt.offsetMax = Vector2.zero;

                Button noBtn = NotebookUITheme.CreateButton("ConfirmNoBtn", confirmDialogPanel, L.T("Cancel", "İptal"), () =>
                {
                    confirmDialogPanel.gameObject.SetActive(false);
                }, 15f);
                RectTransform nRt = noBtn.GetComponent<RectTransform>();
                nRt.anchorMin = new Vector2(0.53f, 0.08f);
                nRt.anchorMax = new Vector2(0.92f, 0.28f);
                nRt.offsetMin = Vector2.zero;
                nRt.offsetMax = Vector2.zero;
            }

            confirmDialogCallback = onConfirm;
            confirmDialogText.text = message;
            confirmDialogPanel.gameObject.SetActive(true);
            confirmDialogPanel.SetAsLastSibling();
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
