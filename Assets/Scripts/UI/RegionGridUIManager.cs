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

        private enum RightTab
        {
            Buildings,
            Units,
            Navy,
            Walls,
            Expedition,
            Diplomacy
        }

        private Canvas overlayCanvas;

        // Sol Kenar Paneli
        private RectTransform leftSidebar;
        private TextMeshProUGUI leftRegionInfoText;
        private RectTransform leftPlacementRow;
        private RectTransform leftContent;
        private TextMeshProUGUI leftFeedbackText;

        // Sağ Kenar Paneli
        private RectTransform rightSidebar;
        private TextMeshProUGUI rightHeaderText;
        private RectTransform rightContent;
        private TextMeshProUGUI rightFeedbackText;
        private TextMeshProUGUI[] rightTabLabels = new TextMeshProUGUI[6];

        private Region currentRegion;
        private Region hoveredRegion;
        private SettlementInstance selectedSettlement;
        private SettlementType? pendingPlacementType;
        private bool isDraggingPlacement = false;
        private RightTab activeTab = RightTab.Buildings;
        private float selectedMarchRatio = 1.0f;

        public bool IsPlacingOnMap => pendingPlacementType.HasValue;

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
            BuildSidebars();

            if (GamePhaseManager.Instance != null)
            {
                GamePhaseManager.Instance.OnPhaseChanged += HandlePhaseChanged;
                GamePhaseManager.Instance.OnInitialPlacementTurnChanged += HandleInitialPlacementTurnChanged;
                GamePhaseManager.Instance.OnWorldStateChanged += RefreshSidebars;
            }
            L.OnLanguageChanged += OnLanguageChanged;

            RefreshSidebars();
        }

        private void OnDestroy()
        {
            if (GamePhaseManager.Instance != null)
            {
                GamePhaseManager.Instance.OnPhaseChanged -= HandlePhaseChanged;
                GamePhaseManager.Instance.OnInitialPlacementTurnChanged -= HandleInitialPlacementTurnChanged;
                GamePhaseManager.Instance.OnWorldStateChanged -= RefreshSidebars;
            }
            L.OnLanguageChanged -= OnLanguageChanged;
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            RefreshSidebars();
        }

        private void Update()
        {
            HandleMapHoverAndInput();
        }

        private void HandleMapHoverAndInput()
        {
            if (NotebookMapBuilder.Instance == null || NotebookMapBuilder.Instance.GridMap == null || Camera.main == null) return;
            GamePhaseManager gpm = GamePhaseManager.Instance;
            if (gpm == null) return;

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
                Region hitRegion = NotebookMapBuilder.Instance.GridMap.GetRegionAt(cell.x, cell.y);

                if (hitSettlement != null)
                {
                    if (hitRegion == null) hitRegion = gpm.GetRegionById(hitSettlement.regionId);
                    SelectRegionAndSettlement(hitRegion, hitSettlement);
                    string sName = L.Name(hitSettlement.definition.settlementType.ToString(), hitSettlement.definition.displayName);
                    SetFeedback(L.T($"Selected {sName}.", $"{sName} seçildi."));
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

            int ownerToCheck = gpm.CurrentPhase == GamePhase.InitialPlacement ? gpm.InitialPlacementPlayerId : gpm.LocalPlayerId;
            bool valid = grid.CanPlaceSettlement(def, cell.x, cell.y, ownerToCheck, out _, out bool hasCoast, out bool hasRiver, out string reason);

            if (valid && gpm.CurrentPhase == GamePhase.Planning)
            {
                PlayerState local = gpm.GetLocalPlayer();
                if (local == null || !local.resources.CanAfford(def.buildCost))
                {
                    valid = false;
                    reason = L.T("Insufficient resources.", "Kaynak yetersiz.");
                }
            }

            NotebookMapBuilder.Instance.ShowPlacementGhost(cell.x, cell.y, def.gridWidth, def.gridHeight, valid);

            if (!valid)
            {
                SetFeedback(reason);
            }
            else
            {
                string geo = "";
                if (hasCoast) geo += L.T(" [Coast]", " [Kıyı]");
                if (hasRiver) geo += L.T(" [River]", " [Nehir]");
                SetFeedback($"{L.Name(def.settlementType.ToString(), def.displayName)} ({def.gridWidth}x{def.gridHeight}){geo}");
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
                    RefreshSidebars();
                }
                else
                {
                    SetFeedback(reason);
                }
            }
            else if (gpm.CurrentPhase == GamePhase.Planning)
            {
                if (gpm.TryBuildSettlementOnWorld(type, cell.x, cell.y, out SettlementInstance created, out Region reg, out string reason))
                {
                    if (reg != null) currentRegion = reg;
                    if (created != null) selectedSettlement = created;
                    pendingPlacementType = null;
                    NotebookMapBuilder.Instance.HidePlacementGhost();
                    SetFeedback(L.T("Settlement constructed on map!", "Yerleşke haritaya kuruldu!"));
                    RefreshSidebars();
                }
                else
                {
                    SetFeedback(reason);
                }
            }
        }

        private static bool IsScreenPosOverSidebarOrTopBar(Vector2 screenPos)
        {
            float nx = screenPos.x / Mathf.Max(1f, Screen.width);
            float ny = screenPos.y / Mathf.Max(1f, Screen.height);
            return nx <= 0.228f || nx >= 0.772f || ny >= 0.90f;
        }

        private void CancelPlacement()
        {
            pendingPlacementType = null;
            isDraggingPlacement = false;
            NotebookMapBuilder.Instance?.HidePlacementGhost();
            RefreshSidebars();
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            if (phase == GamePhase.InitialPlacement && GamePhaseManager.Instance != null)
            {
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
                pendingPlacementType = null;
                NotebookMapBuilder.Instance?.HidePlacementGhost();
            }

            RefreshSidebars();
        }

        private void HandleInitialPlacementTurnChanged(int playerId, SettlementType neededType)
        {
            pendingPlacementType = neededType;
            if (GamePhaseManager.Instance != null)
            {
                List<Region> owned = GamePhaseManager.Instance.GetRegionsOwnedBy(playerId);
                if (owned.Count > 0) currentRegion = owned[0];
            }
            RefreshSidebars();
        }

        public void SelectRegionAndSettlement(Region region, SettlementInstance settlement)
        {
            currentRegion = region;
            selectedSettlement = settlement;
            RefreshSidebars();
        }

        private void BuildSidebars()
        {
            overlayCanvas = NotebookUITheme.EnsureOverlayCanvas("NotebookOverlayCanvas", 25);

            leftSidebar = NotebookUITheme.CreatePanel("LeftSettlementSidebar", overlayCanvas.transform, NotebookUITheme.PaperWhite, true);
            leftSidebar.anchorMin = new Vector2(0.005f, 0.01f);
            leftSidebar.anchorMax = new Vector2(0.225f, 0.895f);
            leftSidebar.offsetMin = Vector2.zero;
            leftSidebar.offsetMax = Vector2.zero;

            RectTransform headerBox = NotebookUITheme.CreatePanel("LeftHeader", leftSidebar, NotebookUITheme.PanelMuted, true);
            headerBox.anchorMin = new Vector2(0.02f, 0.89f);
            headerBox.anchorMax = new Vector2(0.98f, 0.99f);
            headerBox.offsetMin = Vector2.zero;
            headerBox.offsetMax = Vector2.zero;

            leftRegionInfoText = NotebookUITheme.CreateText("RegionInfo", headerBox, "", 12.5f, TextAlignmentOptions.MidlineLeft, style: FontStyles.Bold);
            NotebookUITheme.StretchFull(leftRegionInfoText.rectTransform, 6f);

            leftPlacementRow = NotebookUITheme.CreatePanel("DirectPlaceRow", leftSidebar, NotebookUITheme.PanelMuted, true);
            leftPlacementRow.anchorMin = new Vector2(0.02f, 0.78f);
            leftPlacementRow.anchorMax = new Vector2(0.98f, 0.88f);
            leftPlacementRow.offsetMin = Vector2.zero;
            leftPlacementRow.offsetMax = Vector2.zero;

            HorizontalLayoutGroup hlg = leftPlacementRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 3f;
            hlg.padding = new RectOffset(3, 3, 3, 3);
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;

            RectTransform leftScroll = NotebookUITheme.CreateScrollArea("LeftScroll", leftSidebar, out leftContent);
            leftScroll.anchorMin = new Vector2(0.02f, 0.08f);
            leftScroll.anchorMax = new Vector2(0.98f, 0.77f);
            leftScroll.offsetMin = Vector2.zero;
            leftScroll.offsetMax = Vector2.zero;

            RectTransform leftFbBox = NotebookUITheme.CreatePanel("LeftFeedback", leftSidebar, NotebookUITheme.PanelMuted, true);
            leftFbBox.anchorMin = new Vector2(0.02f, 0.01f);
            leftFbBox.anchorMax = new Vector2(0.98f, 0.07f);
            leftFbBox.offsetMin = Vector2.zero;
            leftFbBox.offsetMax = Vector2.zero;

            leftFeedbackText = NotebookUITheme.CreateText("LeftFbTxt", leftFbBox, "", 11.5f, TextAlignmentOptions.MidlineLeft, NotebookUITheme.InkBlack, FontStyles.Bold);
            NotebookUITheme.StretchFull(leftFeedbackText.rectTransform, 6f);

            rightSidebar = NotebookUITheme.CreatePanel("RightActionSidebar", overlayCanvas.transform, NotebookUITheme.PaperWhite, true);
            rightSidebar.anchorMin = new Vector2(0.775f, 0.01f);
            rightSidebar.anchorMax = new Vector2(0.995f, 0.895f);
            rightSidebar.offsetMin = Vector2.zero;
            rightSidebar.offsetMax = Vector2.zero;

            rightHeaderText = NotebookUITheme.CreateText("RightHeader", rightSidebar, "", 13.5f, TextAlignmentOptions.Center, style: FontStyles.Bold);
            rightHeaderText.rectTransform.anchorMin = new Vector2(0.02f, 0.92f);
            rightHeaderText.rectTransform.anchorMax = new Vector2(0.98f, 0.99f);
            rightHeaderText.rectTransform.offsetMin = Vector2.zero;
            rightHeaderText.rectTransform.offsetMax = Vector2.zero;

            RectTransform tabBar = NotebookUITheme.CreatePanel("RightTabs", rightSidebar, NotebookUITheme.PanelMuted, false);
            tabBar.anchorMin = new Vector2(0.02f, 0.85f);
            tabBar.anchorMax = new Vector2(0.98f, 0.915f);
            tabBar.offsetMin = Vector2.zero;
            tabBar.offsetMax = Vector2.zero;

            HorizontalLayoutGroup tabHlg = tabBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            tabHlg.spacing = 2f;
            tabHlg.padding = new RectOffset(2, 2, 3, 3);
            tabHlg.childControlWidth = true;
            tabHlg.childControlHeight = true;

            rightTabLabels[0] = NotebookUITheme.CreateButton("TabB", tabBar, "Build", () => SwitchTab(RightTab.Buildings), 10.5f).GetComponentInChildren<TextMeshProUGUI>();
            rightTabLabels[1] = NotebookUITheme.CreateButton("TabU", tabBar, "Army", () => SwitchTab(RightTab.Units), 10.5f).GetComponentInChildren<TextMeshProUGUI>();
            rightTabLabels[2] = NotebookUITheme.CreateButton("TabN", tabBar, "Navy", () => SwitchTab(RightTab.Navy), 10.5f).GetComponentInChildren<TextMeshProUGUI>();
            rightTabLabels[3] = NotebookUITheme.CreateButton("TabW", tabBar, "Walls", () => SwitchTab(RightTab.Walls), 10.5f).GetComponentInChildren<TextMeshProUGUI>();
            rightTabLabels[4] = NotebookUITheme.CreateButton("TabE", tabBar, "March", () => SwitchTab(RightTab.Expedition), 10.5f).GetComponentInChildren<TextMeshProUGUI>();
            rightTabLabels[5] = NotebookUITheme.CreateButton("TabD", tabBar, "Diplo", () => SwitchTab(RightTab.Diplomacy), 10.5f).GetComponentInChildren<TextMeshProUGUI>();

            RectTransform rightScroll = NotebookUITheme.CreateScrollArea("RightScroll", rightSidebar, out rightContent);
            rightScroll.anchorMin = new Vector2(0.02f, 0.08f);
            rightScroll.anchorMax = new Vector2(0.98f, 0.84f);
            rightScroll.offsetMin = Vector2.zero;
            rightScroll.offsetMax = Vector2.zero;

            RectTransform rightFbBox = NotebookUITheme.CreatePanel("RightFeedback", rightSidebar, NotebookUITheme.PanelMuted, true);
            rightFbBox.anchorMin = new Vector2(0.02f, 0.01f);
            rightFbBox.anchorMax = new Vector2(0.98f, 0.07f);
            rightFbBox.offsetMin = Vector2.zero;
            rightFbBox.offsetMax = Vector2.zero;

            rightFeedbackText = NotebookUITheme.CreateText("FeedbackTxt", rightFbBox, "", 11.5f, TextAlignmentOptions.MidlineLeft, NotebookUITheme.InkBlack, FontStyles.Bold);
            NotebookUITheme.StretchFull(rightFeedbackText.rectTransform, 6f);
        }

        private void SwitchTab(RightTab tab)
        {
            activeTab = tab;
            RefreshRightSidebar();
        }

        private void RefreshSidebars()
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
            RefreshRightSidebar();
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
                string ownerText = currentRegion.ownerPlayerID >= 0 ? $"P{currentRegion.ownerPlayerID + 1}" : L.T("Unowned", "Boş");
                leftRegionInfoText.text = $"{currentRegion.regionName}  |  {L.T("Owner", "Sahip")}: {ownerText}\n" +
                    L.T("Drag or click settlements onto the map.", "Yerleşkeleri haritaya sürükleyin veya tıklayın.");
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
                    L.T("Complete Draft to place Capital & Village.", "Yerleşim için önce Draft'ı tamamlayın."),
                    11.5f, TextAlignmentOptions.Center, NotebookUITheme.SlateGray);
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
                        selectedSettlement = s;
                        RefreshSidebars();
                    }, 12.5f, isSel ? NotebookUITheme.ButtonSelected : NotebookUITheme.ButtonNormal, isSel ? Color.white : NotebookUITheme.InkBlack);
                    btn.gameObject.AddComponent<LayoutElement>().preferredHeight = 34f;
                }
            }

            if (selectedSettlement != null)
            {
                ResourceBundle inc = selectedSettlement.GetDailyIncome();
                int workers = selectedSettlement.GetTotalRequiredWorkers();
                int popBonus = selectedSettlement.GetPopulationBonus();
                int shipCap = selectedSettlement.GetShipCapacityBonus();
                int wallHp = selectedSettlement.GetTotalStandingWallHealth();
                int garrison = selectedSettlement.garrison != null ? selectedSettlement.garrison.GetTotalSoldierCount() : 0;
                string sName = L.Name(selectedSettlement.definition.settlementType.ToString(), selectedSettlement.definition.displayName);

                AddLeftSectionHeader(L.T($"Selected: {sName}", $"Seçili: {sName}"));
                AddLeftInfoCard(
                    $"{L.T("Capacity", "Kapasite")}: {selectedSettlement.UsedBuildingSlots} / {selectedSettlement.MaxBuildingSlots} {L.T("Slots", "Slot")}\n" +
                    $"{L.T("Coast", "Kıyı")}: {(selectedSettlement.hasCoastAccess ? L.T("Yes", "Var") : L.T("No", "Yok"))}  |  " +
                    $"{L.T("River", "Nehir")}: {(selectedSettlement.hasRiverAccess ? L.T("Yes", "Var") : L.T("No", "Yok"))}\n" +
                    $"{L.T("Daily Output", "Günlük Üretim")}: +{inc.wood}W, +{inc.food}F, +{inc.stone}S, +{inc.iron}I, +{inc.gold}G\n" +
                    $"{L.T("Workers", "İşçi")}: {workers} | +{L.T("Pop", "Nüfus")}: {popBonus} | +{L.T("Ship", "Gemi")}: {shipCap}\n" +
                    $"{L.T("Wall HP", "Sur Canı")}: {wallHp} | {L.T("Garrison", "Garnizon")}: {garrison}",
                    96f
                );

                AddLeftSectionHeader(L.T($"Buildings Inside ({selectedSettlement.buildings.Count})", $"Yerleşke İçi Binalar ({selectedSettlement.buildings.Count})"));
                if (selectedSettlement.buildings.Count == 0)
                {
                    AddLeftInfoCard(L.T("No buildings yet. Construct from right menu.", "Henüz bina yok. Sağ menüden inşa edin."), 38f);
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
                        string line = $"{bName} x{n}";
                        ResourceBundle bInc = default;
                        bInc.Add(b.dailyIncome, n);
                        if (bInc.wood > 0 || bInc.food > 0 || bInc.stone > 0 || bInc.iron > 0 || bInc.gold > 0)
                            line += $"\n  +{bInc.wood}W +{bInc.food}F +{bInc.stone}S +{bInc.iron}I +{bInc.gold}G";
                        else if (b.populationBonus > 0)
                            line += $" (+{b.populationBonus * n} {L.T("Pop", "Nüfus")})";
                        else if (b.shipCapacityBonus > 0)
                            line += $" (+{b.shipCapacityBonus * n} {L.T("Ships", "Gemi")})";

                        AddLeftInfoCard(line, 44f);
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
                    pendingPlacementType = type;
                    SettlementDefinitionSO def = GamePhaseManager.Instance?.catalog?.GetSettlement(type);
                    if (def != null) SetFeedback($"{L.Name(type.ToString(), def.displayName)}: {FormatCost(def.buildCost)}");
                    RefreshLeftSidebar();
                }
            }, 10.5f, selected ? NotebookUITheme.ButtonSelected : NotebookUITheme.ButtonNormal, selected ? Color.white : NotebookUITheme.InkBlack);

            SettlementDragButton drag = btn.gameObject.AddComponent<SettlementDragButton>();
            drag.Initialize(
                type,
                onBeginDrag: t =>
                {
                    pendingPlacementType = t;
                    isDraggingPlacement = true;
                },
                onDrag: pos =>
                {
                    if (!IsScreenPosOverSidebarOrTopBar(pos))
                        PreviewPlacementAtScreenPos(pos);
                    else
                        NotebookMapBuilder.Instance?.HidePlacementGhost();
                },
                onEndDrag: (t, pos) =>
                {
                    isDraggingPlacement = false;
                    TryCommitPlacementAtScreenPos(t, pos);
                }
            );
        }

        private void RefreshRightSidebar()
        {
            ClearChildren(rightContent);

            if (rightTabLabels[0] != null) rightTabLabels[0].text = L.T("Build", "Bina");
            if (rightTabLabels[1] != null) rightTabLabels[1].text = L.T("Army", "Asker");
            if (rightTabLabels[2] != null) rightTabLabels[2].text = L.T("Navy", "Filo");
            if (rightTabLabels[3] != null) rightTabLabels[3].text = L.T("Walls", "Sur");
            if (rightTabLabels[4] != null) rightTabLabels[4].text = L.T("March", "Sefer");
            if (rightTabLabels[5] != null) rightTabLabels[5].text = L.T("Diplo", "Diplo");

            GamePhaseManager gpm = GamePhaseManager.Instance;
            if (gpm == null || gpm.catalog == null) return;

            PlayerState local = gpm.GetLocalPlayer();
            bool isPlanning = gpm.CurrentPhase == GamePhase.Planning;
            bool ownsSelected = selectedSettlement != null && local != null && selectedSettlement.ownerPlayerId == local.playerId;

            if (selectedSettlement != null)
            {
                string sName = L.Name(selectedSettlement.definition.settlementType.ToString(), selectedSettlement.definition.displayName);
                rightHeaderText.text = $"{sName} ({selectedSettlement.UsedBuildingSlots}/{selectedSettlement.MaxBuildingSlots} {L.T("Slots", "Slot")})";
            }
            else
            {
                rightHeaderText.text = local != null ? $"{local.displayName} — {L.T("Management", "Yönetim")}" : L.T("Management", "Yönetim");
            }

            switch (activeTab)
            {
                case RightTab.Buildings:
                    PopulateBuildingsTab(gpm, local, isPlanning && ownsSelected);
                    break;
                case RightTab.Units:
                    PopulateUnitsTab(gpm, local, isPlanning && ownsSelected);
                    break;
                case RightTab.Navy:
                    PopulateNavyTab(gpm, local, isPlanning);
                    break;
                case RightTab.Walls:
                    PopulateWallsTab(gpm, isPlanning && ownsSelected);
                    break;
                case RightTab.Expedition:
                    PopulateExpeditionTab(gpm, local, isPlanning);
                    break;
                case RightTab.Diplomacy:
                    PopulateDiplomacyTab(gpm, local, isPlanning);
                    break;
            }
        }

        private void PopulateBuildingsTab(GamePhaseManager gpm, PlayerState local, bool canBuild)
        {
            if (selectedSettlement == null)
            {
                AddRightInfoBox(L.T("Click a settlement on the map or left list.", "Haritadan veya sol listeden bir yerleşke seçin."));
                return;
            }

            if (local != null && gpm.CurrentPhase == GamePhase.Planning)
            {
                AddConversionShortcutIfOwned(gpm, local, "wood_guild", L.T("Wood -> Gold (10W = 2G)", "Odun -> Altın (10O = 2A)"), ResourceType.Wood, ResourceType.Gold, 10, 2);
                AddConversionShortcutIfOwned(gpm, local, "stone_guild", L.T("Stone -> Gold (10S = 2G)", "Taş -> Altın (10T = 2A)"), ResourceType.Stone, ResourceType.Gold, 10, 2);
                AddConversionShortcutIfOwned(gpm, local, "food_guild", L.T("Food -> Gold (10F = 2G)", "Yemek -> Altın (10Y = 2A)"), ResourceType.Food, ResourceType.Gold, 10, 2);
                AddConversionShortcutIfOwned(gpm, local, "iron_guild", L.T("Iron -> Gold (5I = 3G)", "Demir -> Altın (5D = 3A)"), ResourceType.Iron, ResourceType.Gold, 5, 3);
                if (local.HasBuildingAnywhere("gold_guild"))
                {
                    AddRightActionRow(L.T("Gold Guild: 10G -> 25 Wood", "Altın Locası: 10A -> 25 Odun"), L.T("Convert", "Çevir"), true, () =>
                    {
                        if (gpm.TryConvertResource(ResourceType.Gold, ResourceType.Wood, 10, 25, out string r)) SetFeedback(L.T("Converted 10G -> 25W.", "10A -> 25O çevrildi."));
                        else SetFeedback(r);
                    });
                }
            }

            for (int i = 0; i < gpm.catalog.buildings.Count; i++)
            {
                BuildingDefinitionSO b = gpm.catalog.buildings[i];
                if (b == null) continue;

                string bName = L.Name(b.buildingId, b.displayName);
                string catLabel = TranslateCategory(b.category);
                StringBuilder sb = new StringBuilder();
                sb.Append($"[{catLabel}] {bName}\n{L.T("Cost", "Maliyet")}: {FormatCost(b.buildCost)} | {L.T("Workers", "İşçi")}: {b.requiredWorkers}");
                if (b.populationBonus > 0) sb.Append($" | +{b.populationBonus} {L.T("Pop", "Nüfus")}");
                if (b.shipCapacityBonus > 0) sb.Append($" | +{b.shipCapacityBonus} {L.T("Ships", "Gemi")}");
                if (b.requiresRiverAdjacent) sb.Append(L.T(" | *River", " | *Nehir"));
                if (b.requiresCoastAdjacent) sb.Append(L.T(" | *Coast", " | *Kıyı"));
                if (b.dailyIncome.wood > 0 || b.dailyIncome.food > 0 || b.dailyIncome.stone > 0 || b.dailyIncome.iron > 0 || b.dailyIncome.gold > 0)
                    sb.Append($"\n{L.T("Daily", "Günlük")}: {FormatCost(b.dailyIncome)}");

                AddRightActionRow(sb.ToString(), L.T("Build", "İnşa"), canBuild, () =>
                {
                    if (gpm.TryConstructBuilding(selectedSettlement, b, out string reason))
                    {
                        SetFeedback(L.T($"Built {bName}.", $"{bName} inşa edildi."));
                        RefreshSidebars();
                    }
                    else SetFeedback(reason);
                });
            }
        }

        private void AddConversionShortcutIfOwned(GamePhaseManager gpm, PlayerState local, string guildId, string label,
            ResourceType src, ResourceType dst, int srcAmt, int dstAmt)
        {
            if (!local.HasBuildingAnywhere(guildId)) return;
            AddRightActionRow(label, L.T("Convert", "Çevir"), true, () =>
            {
                if (gpm.TryConvertResource(src, dst, srcAmt, dstAmt, out string r)) SetFeedback(label);
                else SetFeedback(r);
            });
        }

        private void PopulateUnitsTab(GamePhaseManager gpm, PlayerState local, bool canRecruit)
        {
            if (local != null)
            {
                AddRightActionRow(
                    $"{L.T("Commanders", "Komutanlar")}: {local.unlockedCommanderSlots} ({L.T("50G via Commander Guild", "50A - Komutan Locası")})",
                    L.T("Hire", "Al"),
                    gpm.CurrentPhase == GamePhase.Planning,
                    () =>
                    {
                        if (gpm.TryRecruitCommander(out string r))
                        {
                            SetFeedback(L.T("Hired a new Commander!", "Yeni Komutan alındı!"));
                            RefreshSidebars();
                        }
                        else SetFeedback(r);
                    });
            }

            if (selectedSettlement == null)
            {
                AddRightInfoBox(L.T("Select a settlement first.", "Önce bir yerleşke seçin."));
                return;
            }

            if (selectedSettlement.garrison != null && selectedSettlement.garrison.formation.Count > 0)
            {
                AddRightInfoBox(L.T("Garrison Order (Top = Front Line):", "Garnizon Sırası (Üstteki = Ön Saf):"));
                for (int i = 0; i < selectedSettlement.garrison.formation.Count; i++)
                {
                    UnitStack st = selectedSettlement.garrison.formation[i];
                    if (!st.IsAlive) continue;
                    int idx = i;
                    string uName = L.Name(st.definition.unitId, st.definition.displayName);
                    AddRightDoubleActionRow($"{i + 1}. {uName} x{st.count} (HP:{st.frontUnitRemainingHp})",
                        "▲", "▼", canRecruit,
                        () => MoveStack(gpm, idx, -1),
                        () => MoveStack(gpm, idx, +1));
                }
            }

            for (int i = 0; i < gpm.catalog.units.Count; i++)
            {
                UnitDefinitionSO u = gpm.catalog.units[i];
                if (u == null) continue;

                string uName = L.Name(u.unitId, u.displayName);
                string info = $"{uName} ({TranslateUnitClass(u.unitClass)}) | HP:{u.maxHealth} DMG:{u.baseDamage} RNG:{u.range}\n{L.T("Cost", "Maliyet")}: {FormatCost(u.buildCost)}";
                AddRightDoubleActionRow(info, "+1", "+5", canRecruit,
                    () => RecruitUnit(gpm, u, 1),
                    () => RecruitUnit(gpm, u, 5));
            }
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
                RefreshRightSidebar();
            }
        }

        private void RecruitUnit(GamePhaseManager gpm, UnitDefinitionSO u, int count)
        {
            if (gpm.TryRecruitUnits(selectedSettlement, u, count, out string reason))
            {
                string uName = L.Name(u.unitId, u.displayName);
                SetFeedback(L.T($"Recruited {uName} x{count}.", $"{uName} x{count} eklendi."));
                RefreshSidebars();
            }
            else SetFeedback(reason);
        }

        private void PopulateNavyTab(GamePhaseManager gpm, PlayerState local, bool isPlanning)
        {
            if (local == null) return;

            int used = local.GetUsedShipSlots(gpm.catalog);
            int total = local.GetTotalShipCapacity();
            int transportCap = local.GetTotalTroopTransportCapacity(gpm.catalog);

            AddRightInfoBox($"{L.T("Ship Slots", "Gemi Slotu")}: {used}/{total} | {L.T("Troop Transport", "Asker Taşıma")}: {transportCap}");

            for (int i = 0; i < gpm.catalog.ships.Count; i++)
            {
                ShipDefinitionSO s = gpm.catalog.ships[i];
                if (s == null) continue;

                int owned = local.GetShipCount(s.shipType);
                string sName = L.Name(s.shipType.ToString(), s.displayName);
                string info = $"{sName} [x{owned}] | {L.T("Slots", "Slot")}:{s.shipSlotCost} | " +
                    (s.troopCapacity > 0 ? $"{L.T("Carry", "Taşıma")}:{s.troopCapacity}" : $"HP:{s.maxHealth} DMG:{s.damage}") +
                    $"\n{L.T("Cost", "Maliyet")}: {FormatCost(s.buildCost)}";

                AddRightActionRow(info, L.T("Build", "Üret"), isPlanning, () =>
                {
                    if (gpm.TryBuildShip(s, out string r))
                    {
                        SetFeedback(L.T($"Built {sName}.", $"{sName} üretildi."));
                        RefreshSidebars();
                    }
                    else SetFeedback(r);
                });
            }
        }

        private void PopulateWallsTab(GamePhaseManager gpm, bool canBuild)
        {
            if (selectedSettlement == null)
            {
                AddRightInfoBox(L.T("Select a settlement first.", "Önce yerleşke seçin."));
                return;
            }

            AddRightInfoBox($"{L.T("Wall Segments", "Sur Parçası")}: {selectedSettlement.walls.Count} | {L.T("Total HP", "Toplam Can")}: {selectedSettlement.GetTotalStandingWallHealth()}");
            for (int i = 0; i < gpm.catalog.walls.Count; i++)
            {
                WallDefinitionSO w = gpm.catalog.walls[i];
                if (w == null) continue;

                string wName = L.Name(w.wallType.ToString(), w.displayName);
                string info = $"{wName} | HP: {w.maxHealth} | {L.T("Length", "Boyut")}: {w.gridLengthUnits}\n{L.T("Cost", "Maliyet")}: {FormatCost(w.buildCost)}";
                AddRightActionRow(info, L.T("Add Wall", "Sur Ekle"), canBuild, () =>
                {
                    if (gpm.TryBuildWall(selectedSettlement, w, out string reason))
                    {
                        SetFeedback(L.T($"Added {wName}.", $"{wName} eklendi."));
                        RefreshSidebars();
                    }
                    else SetFeedback(reason);
                });
            }
        }

        private void PopulateExpeditionTab(GamePhaseManager gpm, PlayerState local, bool isPlanning)
        {
            // Ordu Gönderme Oranı Seçici (%25 / %50 / %100)
            RectTransform ratioRow = NotebookUITheme.CreatePanel("RatioRow", rightContent, NotebookUITheme.PanelMuted, true);
            ratioRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;
            HorizontalLayoutGroup rh = ratioRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            rh.spacing = 4f;
            rh.padding = new RectOffset(4, 4, 4, 4);
            rh.childControlWidth = true;
            rh.childControlHeight = true;

            NotebookUITheme.CreateText("RLbl", ratioRow, L.T("Send:", "Oran:"), 11.5f, TextAlignmentOptions.MidlineLeft, style: FontStyles.Bold);
            AddRatioButton(ratioRow, "25%", 0.25f);
            AddRatioButton(ratioRow, "50%", 0.50f);
            AddRatioButton(ratioRow, "100%", 1.00f);

            if (local != null && local.armies.Count > 0)
            {
                AddRightInfoBox(L.T("Marching / Active Armies:", "Seferdeki / Aktif Ordular:"));
                for (int i = 0; i < local.armies.Count; i++)
                {
                    Army a = local.armies[i];
                    if (!a.HasAliveUnits()) continue;
                    string txt = a.isMarching
                        ? $"{a.commanderName}: {a.GetTotalSoldierCount()} -> {a.targetRegionId} ({a.remainingTravelDays}d)"
                        : $"{a.commanderName}: {a.GetTotalSoldierCount()} ({a.currentRegionId})";
                    AddRightActionRow(txt, L.T("Recall", "Geri Çağır"), isPlanning && a.isMarching, () =>
                    {
                        if (gpm.TryRecallArmy(a, out string r))
                        {
                            SetFeedback(L.T($"{a.commanderName} returning.", $"{a.commanderName} geri dönüyor."));
                            RefreshSidebars();
                        }
                        else SetFeedback(r);
                    });
                }
            }

            if (selectedSettlement == null || selectedSettlement.ownerPlayerId != gpm.LocalPlayerId)
            {
                AddRightInfoBox(L.T("Select your own settlement to send troops.", "Sefer için kendi yerleşkenizi seçin."));
                return;
            }

            string sName = L.Name(selectedSettlement.definition.settlementType.ToString(), selectedSettlement.definition.displayName);
            AddRightInfoBox(L.T($"Launch March from {sName}:", $"{sName} Garnizonundan Sefer:"));
            WorldGridMap grid = NotebookMapBuilder.Instance?.GridMap;

            for (int i = 0; i < gpm.allRegions.Count; i++)
            {
                Region target = gpm.allRegions[i];
                if (target == null || target == currentRegion) continue;

                int days = gpm.CalculateTravelDays(currentRegion, target);
                bool sea = grid != null && currentRegion != null && grid.RequiresSeaCrossing(currentRegion.regionIndex, target.regionIndex);
                string ownerStr = target.ownerPlayerID >= 0 ? $"P{target.ownerPlayerID + 1}" : L.T("Neutral", "Tarafsız");
                string seaTag = sea ? L.T(" [Sea]", " [Deniz]") : "";

                bool isAllyTarget = local != null && target.ownerPlayerID >= 0 && local.IsAlliedWith(gpm.GetPlayer(target.ownerPlayerID));
                string btnLabel = isAllyTarget ? L.T("Reinforce", "Destek") : L.T("Attack", "Saldır");

                AddRightActionRow($"{target.regionName} ({ownerStr}){seaTag} | {days}{L.T("d", "g")}", btnLabel, isPlanning, () =>
                {
                    if (gpm.TryDispatchGarrisonAttack(selectedSettlement, target, selectedMarchRatio, out string r))
                    {
                        SetFeedback(L.T($"Army marching to {target.regionName} ({days}d).", $"{target.regionName} hedefine ordu çıktı ({days}g)."));
                        RefreshSidebars();
                    }
                    else SetFeedback(r);
                });
            }
        }

        private void AddRatioButton(Transform parent, string label, float ratio)
        {
            bool sel = Mathf.Approximately(selectedMarchRatio, ratio);
            NotebookUITheme.CreateButton($"Ratio_{label}", parent, label, () =>
            {
                selectedMarchRatio = ratio;
                RefreshRightSidebar();
            }, 11f, sel ? NotebookUITheme.ButtonSelected : NotebookUITheme.ButtonNormal, sel ? Color.white : NotebookUITheme.InkBlack);
        }

        private void PopulateDiplomacyTab(GamePhaseManager gpm, PlayerState local, bool isPlanning)
        {
            if (local == null) return;

            bool betrayal = RoomSettings.Instance != null && RoomSettings.Instance.allowBetrayal;
            string councilStr = local.HasBuildingAnywhere("council_hall") ? L.T("Yes", "Var") : L.T("No", "Yok");
            string tradeStr = local.HasBuildingAnywhere("trade_guild") ? L.T("Yes", "Var") : L.T("No", "Yok");
            string betrayalStr = betrayal ? L.T("ON", "Açık") : L.T("OFF", "Kapalı");
            AddRightInfoBox($"{L.T("Council", "Meclis")}: {councilStr} | {L.T("Trade", "Ticaret")}: {tradeStr} | {L.T("Betrayal", "İhanet")}: {betrayalStr}");

            for (int i = 0; i < gpm.Players.Count; i++)
            {
                PlayerState other = gpm.Players[i];
                if (other == local) continue;

                bool allied = local.IsAlliedWith(other);
                bool ceasefire = local.HasCeasefireWith(other);
                string allyBtn = allied ? L.T("Betray", "İhanet") : L.T("Ally", "İttifak");
                string truceBtn = ceasefire ? L.T("End Truce", "Boz") : L.T("Truce", "Ateşkes");
                string statusTxt = allied ? L.T("Allied", "Müttefik") : (ceasefire ? L.T("Ceasefire", "Ateşkes") : L.T("Hostile", "Düşman"));

                AddRightDoubleActionRow($"{other.displayName} ({statusTxt})", allyBtn, truceBtn, isPlanning,
                    () =>
                    {
                        if (gpm.TryToggleAllianceTreaty(other.playerId, out string r))
                        {
                            SetFeedback(L.T($"Diplomacy updated with {other.displayName}.", $"{other.displayName} ile diplomasi güncellendi."));
                            RefreshSidebars();
                        }
                        else SetFeedback(r);
                    },
                    () =>
                    {
                        if (gpm.TryToggleCeasefire(other.playerId, out string r))
                        {
                            SetFeedback(L.T($"Ceasefire updated with {other.displayName}.", $"{other.displayName} ile ateşkes güncellendi."));
                            RefreshSidebars();
                        }
                        else SetFeedback(r);
                    });

                // Ticaret Locası varsa kaynak gönderimi
                if (local.HasBuildingAnywhere("trade_guild"))
                {
                    AddRightDoubleActionRow($"{L.T("Trade to", "Ticaret")} P{other.playerId + 1}", "+50W", "+25G", isPlanning,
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

        private static string TranslateCategory(BuildingCategory c)
        {
            switch (c)
            {
                case BuildingCategory.Economy: return L.T("Economy", "Ekonomi");
                case BuildingCategory.Social: return L.T("Social", "Sosyal");
                case BuildingCategory.Naval: return L.T("Naval", "Deniz");
                case BuildingCategory.Military: return L.T("Military", "Askeri");
                case BuildingCategory.Political: return L.T("Political", "Siyasi");
                case BuildingCategory.ResourceConversion: return L.T("Convert", "Dönüşüm");
                default: return c.ToString();
            }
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
            if (b.wood > 0) sb.Append($"{b.wood}W ");
            if (b.food > 0) sb.Append($"{b.food}F ");
            if (b.stone > 0) sb.Append($"{b.stone}S ");
            if (b.iron > 0) sb.Append($"{b.iron}I ");
            if (b.gold > 0) sb.Append($"{b.gold}G");
            return sb.Length > 0 ? sb.ToString().Trim() : L.T("Free", "Ücretsiz");
        }

        private void AddLeftSectionHeader(string title)
        {
            RectTransform bar = NotebookUITheme.CreatePanel("SecHdr", leftContent, NotebookUITheme.InkBlack, false);
            bar.gameObject.AddComponent<LayoutElement>().preferredHeight = 25f;
            TextMeshProUGUI txt = NotebookUITheme.CreateText("Txt", bar, title, 12f, TextAlignmentOptions.MidlineLeft, Color.white, FontStyles.Bold);
            NotebookUITheme.StretchFull(txt.rectTransform, 6f);
        }

        private void AddLeftInfoCard(string body, float height)
        {
            RectTransform card = NotebookUITheme.CreatePanel("InfoCard", leftContent, NotebookUITheme.PanelMuted, true);
            card.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            TextMeshProUGUI txt = NotebookUITheme.CreateText("Txt", card, body, 11.2f, TextAlignmentOptions.MidlineLeft);
            NotebookUITheme.StretchFull(txt.rectTransform, 6f);
        }

        private void AddRightInfoBox(string text)
        {
            RectTransform box = NotebookUITheme.CreatePanel("RInfoBox", rightContent, NotebookUITheme.PanelMuted, true);
            box.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;
            TextMeshProUGUI tmp = NotebookUITheme.CreateText("Txt", box, text, 11.5f, TextAlignmentOptions.MidlineLeft, NotebookUITheme.InkBlack, FontStyles.Bold);
            NotebookUITheme.StretchFull(tmp.rectTransform, 6f);
        }

        private void AddRightActionRow(string infoText, string btnLabel, bool interactable, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform row = NotebookUITheme.CreatePanel("RRow", rightContent, NotebookUITheme.PaperWhite, true);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 56f;

            TextMeshProUGUI tmp = NotebookUITheme.CreateText("Info", row, infoText, 11f, TextAlignmentOptions.MidlineLeft);
            tmp.rectTransform.anchorMin = new Vector2(0.02f, 0.05f);
            tmp.rectTransform.anchorMax = new Vector2(0.73f, 0.95f);
            tmp.rectTransform.offsetMin = Vector2.zero;
            tmp.rectTransform.offsetMax = Vector2.zero;

            Button btn = NotebookUITheme.CreateButton("ActBtn", row, btnLabel, onClick, 11.5f);
            btn.interactable = interactable;
            RectTransform btnRt = btn.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(0.75f, 0.14f);
            btnRt.anchorMax = new Vector2(0.98f, 0.86f);
            btnRt.offsetMin = Vector2.zero;
            btnRt.offsetMax = Vector2.zero;
        }

        private void AddRightDoubleActionRow(string infoText, string btn1Label, string btn2Label, bool interactable,
            UnityEngine.Events.UnityAction onClick1, UnityEngine.Events.UnityAction onClick2)
        {
            RectTransform row = NotebookUITheme.CreatePanel("RDRow", rightContent, NotebookUITheme.PaperWhite, true);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 56f;

            TextMeshProUGUI tmp = NotebookUITheme.CreateText("Info", row, infoText, 11f, TextAlignmentOptions.MidlineLeft);
            tmp.rectTransform.anchorMin = new Vector2(0.02f, 0.05f);
            tmp.rectTransform.anchorMax = new Vector2(0.67f, 0.95f);
            tmp.rectTransform.offsetMin = Vector2.zero;
            tmp.rectTransform.offsetMax = Vector2.zero;

            Button b1 = NotebookUITheme.CreateButton("B1", row, btn1Label, onClick1, 11f);
            b1.interactable = interactable;
            RectTransform b1Rt = b1.GetComponent<RectTransform>();
            b1Rt.anchorMin = new Vector2(0.69f, 0.14f);
            b1Rt.anchorMax = new Vector2(0.83f, 0.86f);
            b1Rt.offsetMin = Vector2.zero;
            b1Rt.offsetMax = Vector2.zero;

            Button b2 = NotebookUITheme.CreateButton("B2", row, btn2Label, onClick2, 11f);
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
            if (rightFeedbackText != null && !string.IsNullOrEmpty(message)) rightFeedbackText.text = message;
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
