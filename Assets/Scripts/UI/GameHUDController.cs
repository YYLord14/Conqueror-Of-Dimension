using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ConquerorOfDimension;
using ConquerorOfDimension.Managers;
using ConquerorOfDimension.Simulation;

namespace ConquerorOfDimension.UI
{
    public class GameHUDController : MonoBehaviour
    {
        private Canvas overlayCanvas;
        private TextMeshProUGUI resourcesLineText;
        private TextMeshProUGUI empireStatsLineText;
        private TextMeshProUGUI phaseText;
        private TextMeshProUGUI hintText;

        private Button switchPlayerButton;
        private TextMeshProUGUI switchPlayerLabel;
        private Button primaryPhaseButton;
        private TextMeshProUGUI primaryPhaseLabel;

        private RectTransform battlePanel;
        private TextMeshProUGUI battleHeaderText;
        private TextMeshProUGUI battleBodyText;
        private TextMeshProUGUI hideBattleLabel;
        private bool hideBattleViewerByUser = false;

        private void Start()
        {
            BuildHUD();

            if (GamePhaseManager.Instance != null)
            {
                GamePhaseManager.Instance.OnPhaseChanged += HandlePhaseChanged;
                GamePhaseManager.Instance.OnBattleStepExecuted += HandleBattleStep;
                GamePhaseManager.Instance.OnBattleCompleted += HandleBattleCompleted;
            }
        }

        private void OnDestroy()
        {
            if (GamePhaseManager.Instance != null)
            {
                GamePhaseManager.Instance.OnPhaseChanged -= HandlePhaseChanged;
                GamePhaseManager.Instance.OnBattleStepExecuted -= HandleBattleStep;
                GamePhaseManager.Instance.OnBattleCompleted -= HandleBattleCompleted;
            }
        }

        private void Update()
        {
            RefreshTopBar();
        }

        private void BuildHUD()
        {
            overlayCanvas = NotebookUITheme.EnsureOverlayCanvas("NotebookOverlayCanvas", 25);

            RectTransform topBar = NotebookUITheme.CreatePanel("NotebookTopHUD", overlayCanvas.transform, NotebookUITheme.PaperWhite, true);
            topBar.anchorMin = new Vector2(0.005f, 0.905f);
            topBar.anchorMax = new Vector2(0.995f, 0.995f);
            topBar.offsetMin = Vector2.zero;
            topBar.offsetMax = Vector2.zero;

            resourcesLineText = NotebookUITheme.CreateText("ResourcesLine", topBar, "",
                13.5f, TextAlignmentOptions.MidlineLeft, NotebookUITheme.InkBlack, FontStyles.Bold);
            resourcesLineText.rectTransform.anchorMin = new Vector2(0.01f, 0.50f);
            resourcesLineText.rectTransform.anchorMax = new Vector2(0.45f, 0.95f);
            resourcesLineText.rectTransform.offsetMin = Vector2.zero;
            resourcesLineText.rectTransform.offsetMax = Vector2.zero;

            empireStatsLineText = NotebookUITheme.CreateText("EmpireStats", topBar, "",
                12.5f, TextAlignmentOptions.MidlineLeft, NotebookUITheme.SlateGray);
            empireStatsLineText.rectTransform.anchorMin = new Vector2(0.01f, 0.05f);
            empireStatsLineText.rectTransform.anchorMax = new Vector2(0.45f, 0.50f);
            empireStatsLineText.rectTransform.offsetMin = Vector2.zero;
            empireStatsLineText.rectTransform.offsetMax = Vector2.zero;

            phaseText = NotebookUITheme.CreateText("PhaseText", topBar, "",
                14.5f, TextAlignmentOptions.Center, NotebookUITheme.InkBlack, FontStyles.Bold);
            phaseText.rectTransform.anchorMin = new Vector2(0.46f, 0.48f);
            phaseText.rectTransform.anchorMax = new Vector2(0.75f, 0.95f);
            phaseText.rectTransform.offsetMin = Vector2.zero;
            phaseText.rectTransform.offsetMax = Vector2.zero;

            hintText = NotebookUITheme.CreateText("HintText", topBar, "",
                12f, TextAlignmentOptions.Center, NotebookUITheme.SlateGray);
            hintText.rectTransform.anchorMin = new Vector2(0.46f, 0.05f);
            hintText.rectTransform.anchorMax = new Vector2(0.75f, 0.48f);
            hintText.rectTransform.offsetMin = Vector2.zero;
            hintText.rectTransform.offsetMax = Vector2.zero;

            switchPlayerButton = NotebookUITheme.CreateButton("SwitchPlayerBtn", topBar, "Player: P1", OnSwitchPlayerClicked, 12.5f);
            switchPlayerLabel = switchPlayerButton.GetComponentInChildren<TextMeshProUGUI>();
            RectTransform swRt = switchPlayerButton.GetComponent<RectTransform>();
            swRt.anchorMin = new Vector2(0.76f, 0.14f);
            swRt.anchorMax = new Vector2(0.865f, 0.86f);
            swRt.offsetMin = Vector2.zero;
            swRt.offsetMax = Vector2.zero;

            primaryPhaseButton = NotebookUITheme.CreateButton("PrimaryPhaseBtn", topBar, "Auto Draft", OnPrimaryPhaseButtonClicked, 12.5f,
                NotebookUITheme.ButtonSelected, Color.white);
            primaryPhaseLabel = primaryPhaseButton.GetComponentInChildren<TextMeshProUGUI>();
            RectTransform prRt = primaryPhaseButton.GetComponent<RectTransform>();
            prRt.anchorMin = new Vector2(0.875f, 0.14f);
            prRt.anchorMax = new Vector2(0.99f, 0.86f);
            prRt.offsetMin = Vector2.zero;
            prRt.offsetMax = Vector2.zero;

            // Savaş İzleme Paneli (İsteyen izleyip isteyen gizleyebilir)
            battlePanel = NotebookUITheme.CreatePanel("BattleViewerPanel", overlayCanvas.transform, NotebookUITheme.PaperWhite, true);
            battlePanel.anchorMin = new Vector2(0.28f, 0.25f);
            battlePanel.anchorMax = new Vector2(0.72f, 0.73f);
            battlePanel.offsetMin = Vector2.zero;
            battlePanel.offsetMax = Vector2.zero;

            battleHeaderText = NotebookUITheme.CreateText("BattleHeader", battlePanel, "BATTLE", 19f, TextAlignmentOptions.Center, style: FontStyles.Bold);
            battleHeaderText.rectTransform.anchorMin = new Vector2(0.04f, 0.82f);
            battleHeaderText.rectTransform.anchorMax = new Vector2(0.96f, 0.96f);
            battleHeaderText.rectTransform.offsetMin = Vector2.zero;
            battleHeaderText.rectTransform.offsetMax = Vector2.zero;

            battleBodyText = NotebookUITheme.CreateText("BattleBody", battlePanel, "", 15f, TextAlignmentOptions.Center);
            battleBodyText.rectTransform.anchorMin = new Vector2(0.05f, 0.18f);
            battleBodyText.rectTransform.anchorMax = new Vector2(0.95f, 0.80f);
            battleBodyText.rectTransform.offsetMin = Vector2.zero;
            battleBodyText.rectTransform.offsetMax = Vector2.zero;

            Button hideBattleBtn = NotebookUITheme.CreateButton("HideBattleBtn", battlePanel, "Hide Viewer (View Map)", () =>
            {
                hideBattleViewerByUser = true;
                battlePanel.gameObject.SetActive(false);
            }, 13f);
            hideBattleLabel = hideBattleBtn.GetComponentInChildren<TextMeshProUGUI>();
            RectTransform hbRt = hideBattleBtn.GetComponent<RectTransform>();
            hbRt.anchorMin = new Vector2(0.22f, 0.04f);
            hbRt.anchorMax = new Vector2(0.78f, 0.15f);
            hbRt.offsetMin = Vector2.zero;
            hbRt.offsetMax = Vector2.zero;

            battlePanel.gameObject.SetActive(false);
        }

        private void OnSwitchPlayerClicked()
        {
            GamePhaseManager gpm = GamePhaseManager.Instance;
            if (gpm == null || gpm.Players.Count == 0) return;

            int nextId = (gpm.LocalPlayerId + 1) % gpm.Players.Count;
            gpm.SetLocalPlayerId(nextId);
        }

        private void OnPrimaryPhaseButtonClicked()
        {
            GamePhaseManager gpm = GamePhaseManager.Instance;
            if (gpm == null) return;

            switch (gpm.CurrentPhase)
            {
                case GamePhase.Draft:
                    DraftManager.Instance?.AutoCompleteDraft();
                    break;
                case GamePhase.InitialPlacement:
                    gpm.AutoPlaceRemainingInitialSettlements();
                    break;
                case GamePhase.Planning:
                    gpm.SetLocalPlayerReady();
                    break;
                case GamePhase.BattleResolution:
                    hideBattleViewerByUser = false;
                    battlePanel.gameObject.SetActive(true);
                    break;
            }
        }

        private void RefreshTopBar()
        {
            GamePhaseManager gpm = GamePhaseManager.Instance;
            if (gpm == null || phaseText == null) return;

            PlayerState local = gpm.GetLocalPlayer();
            if (local != null)
            {
                int workerFood = RoomSettings.Instance != null ? RoomSettings.Instance.workerFoodPerDay : 5;
                int soldierFood = RoomSettings.Instance != null ? RoomSettings.Instance.soldierFoodPerDay : 3;
                ResourceBundle inc = local.CalculateDailyIncome();
                int foodCost = local.CalculateDailyFoodConsumption(workerFood, soldierFood);
                int netFood = inc.food - foodCost;

                resourcesLineText.text =
                    $"{L.T("Wood", "Odun")}: {local.resources.wood} ({FormatDelta(inc.wood)}) | " +
                    $"{L.T("Food", "Yemek")}: {local.resources.food} ({FormatDelta(netFood)}) | " +
                    $"{L.T("Stone", "Taş")}: {local.resources.stone} ({FormatDelta(inc.stone)}) | " +
                    $"{L.T("Iron", "Demir")}: {local.resources.iron} ({FormatDelta(inc.iron)}) | " +
                    $"{L.T("Gold", "Altın")}: {local.resources.gold} ({FormatDelta(inc.gold)})";

                int ownedRegions = gpm.GetRegionsOwnedBy(local.playerId).Count;
                empireStatsLineText.text =
                    $"{L.T("Active", "Aktif")}: P{local.playerId + 1} | " +
                    $"{L.T("Idle Pop", "Boş Nüfus")}: {local.GetAvailableWorkers()}/{local.GetTotalPopulation()} | " +
                    $"{L.T("Ships", "Gemi")}: {local.GetTotalShipCapacity()} | " +
                    $"{L.T("Settlements", "Yerleşke")}: {local.settlements.Count} | " +
                    $"{L.T("Regions", "Bölge")}: {ownedRegions}";

                switchPlayerLabel.text = $"{L.T("Player", "Oyuncu")}: P{local.playerId + 1}";
            }

            switch (gpm.CurrentPhase)
            {
                case GamePhase.Draft:
                    int draftTurn = DraftManager.Instance != null ? DraftManager.Instance.CurrentTurnPlayerID + 1 : 1;
                    phaseText.text = L.T($"PHASE: REGION DRAFT  |  Turn: P{draftTurn}", $"FAZ: BÖLGE SEÇİMİ  |  Sıra: P{draftTurn}");
                    hintText.text = L.T("Click unowned regions on map (Scroll: Zoom, Right-Drag: Pan).", "Haritadan boş bölge seçin (Tekerlek: Zoom, Sağ Tık: Kaydır).");
                    primaryPhaseButton.interactable = true;
                    primaryPhaseLabel.text = L.T("Auto Draft", "Oto Draft");
                    break;

                case GamePhase.InitialPlacement:
                    string reqName = gpm.CurrentRequiredInitialSettlement == SettlementType.Capital
                        ? L.T("Capital (2x2)", "Başkent (2x2)")
                        : L.T("Village (2x2)", "Köy (2x2)");
                    phaseText.text = L.T($"PHASE: PLACEMENT  |  Turn: P{gpm.InitialPlacementPlayerId + 1}", $"FAZ: İLK YERLEŞİM  |  Sıra: P{gpm.InitialPlacementPlayerId + 1}");
                    hintText.text = L.T($"Drag or click {reqName} directly onto your territory on the map.", $"{reqName} kartını haritadaki bölgenize sürükleyin veya tıklayın.");
                    primaryPhaseButton.interactable = true;
                    primaryPhaseLabel.text = L.T("Auto Place", "Oto Yerleştir");
                    break;

                case GamePhase.Planning:
                    int mins = Mathf.FloorToInt(gpm.DayRemainingSeconds / 60f);
                    int secs = Mathf.FloorToInt(gpm.DayRemainingSeconds % 60f);
                    int readyCount = 0;
                    for (int i = 0; i < gpm.Players.Count; i++)
                    {
                        if (gpm.Players[i].isReady) readyCount++;
                    }
                    phaseText.text = L.T($"DAY {gpm.CurrentDay} — PLANNING  |  {mins:00}:{secs:00}", $"GÜN {gpm.CurrentDay} — PLANLAMA  |  {mins:00}:{secs:00}");
                    hintText.text = L.T($"Place settlements on map; manage buildings/armies on sidebars. (Ready: {readyCount}/{gpm.Players.Count})",
                        $"Haritaya yerleşke kurun; kenar menülerden yönetin. (Hazır: {readyCount}/{gpm.Players.Count})");
                    primaryPhaseButton.interactable = local != null && !local.isReady;
                    primaryPhaseLabel.text = (local != null && local.isReady)
                        ? L.T("Ready!", "Hazır!")
                        : L.T("Ready / End Day", "Hazır / Günü Bitir");
                    break;

                case GamePhase.BattleResolution:
                    phaseText.text = L.T($"END OF DAY {gpm.CurrentDay} — BATTLES", $"GÜN {gpm.CurrentDay} SONU — SAVAŞLAR");
                    hintText.text = L.T("Management is locked until battles conclude.", "Savaşlar bitene kadar ülke yönetimi kilitlidir.");
                    primaryPhaseButton.interactable = true;
                    primaryPhaseLabel.text = L.T("Watch Battle", "Savaşı İzle");
                    break;
            }

            if (hideBattleLabel != null)
            {
                hideBattleLabel.text = L.T("Hide Viewer (View Map)", "İzlemeyi Gizle (Haritaya Bak)");
            }
        }

        private static string FormatDelta(int delta) => delta >= 0 ? $"+{delta}" : delta.ToString();

        private void HandlePhaseChanged(GamePhase phase)
        {
            if (phase == GamePhase.BattleResolution)
            {
                hideBattleViewerByUser = false;
                battlePanel.gameObject.SetActive(true);
                battleHeaderText.text = L.T("BATTLE STARTING", "SAVAŞ BAŞLIYOR");
                battleBodyText.text = L.T("Armies engaging (2s per step)...", "Ordular karşı karşıya geliyor (2 sn adım)...");
            }
            else
            {
                battlePanel.gameObject.SetActive(false);
            }
        }

        private void HandleBattleStep(BattleState battle, BattleStepReport report)
        {
            if (battle == null || report == null) return;

            battleHeaderText.text = L.T($"BATTLE (Step {report.stepNumber}) — Range: {report.currentDistance}",
                $"SAVAŞ (Adım {report.stepNumber}) — Mesafe: {report.currentDistance}");

            battleBodyText.text = L.T(
                $"Attacker (P{battle.attackerPlayerId + 1}): {report.attackerRemainingSoldiers} Troops Left\n" +
                $"Defender (P{battle.defenderPlayerId + 1}): {report.defenderRemainingSoldiers} Troops Left\n\n" +
                $"Remaining Wall HP: {report.remainingWallHealth}\n" +
                $"Step Damage -> Troops: {report.attackerDamageDealt} / {report.defenderDamageDealt}  |  Walls: {report.wallDamageDealt}",
                $"Saldıran (P{battle.attackerPlayerId + 1}): {report.attackerRemainingSoldiers} Asker Kaldı\n" +
                $"Savunan (P{battle.defenderPlayerId + 1}): {report.defenderRemainingSoldiers} Asker Kaldı\n\n" +
                $"Kalan Sur Canı: {report.remainingWallHealth}\n" +
                $"Adım Hasarı -> Asker: {report.attackerDamageDealt} / {report.defenderDamageDealt}  |  Sur: {report.wallDamageDealt}");

            if (!hideBattleViewerByUser)
            {
                battlePanel.gameObject.SetActive(true);
            }
        }

        private void HandleBattleCompleted(BattleState battle)
        {
            if (battle == null) return;
            battleHeaderText.text = L.T("BATTLE RESULT", "SAVAŞ SONUCU");
            battleBodyText.text += $"\n\n{L.T("Outcome", "Sonuç")}: {battle.outcome}";
        }
    }
}
