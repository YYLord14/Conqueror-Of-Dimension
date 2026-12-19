using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ConquerorOfDimension;
using ConquerorOfDimension.Managers;
using ConquerorOfDimension.Networking;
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
        private Button battleHistoryButton;
        private TextMeshProUGUI battleHistoryLabel;
        private Button primaryPhaseButton;
        private TextMeshProUGUI primaryPhaseLabel;

        // Gelen Saldırı Uyarısı Şeridi
        private RectTransform warningBanner;
        private TextMeshProUGUI warningBannerText;

        // Savaşlar Tarihi Modalı
        private RectTransform battleHistoryPanel;
        private TextMeshProUGUI battleHistoryHeaderLabel;
        private RectTransform battleHistoryContent;

        // Savaş Sonu Ganimet & Kayıp Raporu Modalı
        private RectTransform postBattleReportPanel;
        private TextMeshProUGUI postBattleHeaderLabel;
        private TextMeshProUGUI postBattleBodyText;
        private TextMeshProUGUI postBattleCloseLabel;
        private readonly Queue<BattleHistoryEntry> pendingReportQueue = new Queue<BattleHistoryEntry>();

        // Geçiş İzni Reddi Sonrası Ültimatom Modalı
        private RectTransform passageUltimatumPanel;
        private TextMeshProUGUI passageUltimatumHeaderLabel;
        private TextMeshProUGUI passageUltimatumBodyText;
        private TextMeshProUGUI passageDeclareWarLabel;
        private TextMeshProUGUI passageWithdrawLabel;
        private int ultimatumTargetPlayerId = -1;

        // Ayrı Adım Adım Savaş Ekranı
        private RectTransform battlePanel;
        private TextMeshProUGUI battleHeaderText;
        private TextMeshProUGUI battleRangeText;
        private TextMeshProUGUI battleWallText;
        private TextMeshProUGUI battleAttackerText;
        private TextMeshProUGUI battleDefenderText;
        private TextMeshProUGUI battleLogText;
        private TextMeshProUGUI hideBattleLabel;
        private readonly List<string> battleLogLines = new List<string>();
        private bool hideBattleViewerByUser = false;

        private void Start()
        {
            BuildHUD();

            if (GamePhaseManager.Instance != null)
            {
                GamePhaseManager.Instance.OnPhaseChanged += HandlePhaseChanged;
                GamePhaseManager.Instance.OnBattleStepExecuted += HandleBattleStep;
                GamePhaseManager.Instance.OnBattleCompleted += HandleBattleCompleted;
                GamePhaseManager.Instance.OnPostBattleReportReady += HandlePostBattleReport;
                GamePhaseManager.Instance.OnMilitaryAccessDeniedPrompt += HandleMilitaryAccessDeniedPrompt;
            }
        }

        private void OnDestroy()
        {
            if (GamePhaseManager.Instance != null)
            {
                GamePhaseManager.Instance.OnPhaseChanged -= HandlePhaseChanged;
                GamePhaseManager.Instance.OnBattleStepExecuted -= HandleBattleStep;
                GamePhaseManager.Instance.OnBattleCompleted -= HandleBattleCompleted;
                GamePhaseManager.Instance.OnPostBattleReportReady -= HandlePostBattleReport;
                GamePhaseManager.Instance.OnMilitaryAccessDeniedPrompt -= HandleMilitaryAccessDeniedPrompt;
            }
        }

        private void Update()
        {
            RefreshTopBar();
        }

        private void BuildHUD()
        {
            overlayCanvas = NotebookUITheme.EnsureOverlayCanvas("NotebookOverlayCanvas", 25);

            RectTransform topBar = NotebookUITheme.CreatePanel("NotebookTopHUD", overlayCanvas.transform, NotebookUITheme.PaperWhite, true, true);
            topBar.anchorMin = new Vector2(0.005f, 0.900f);
            topBar.anchorMax = new Vector2(0.995f, 0.995f);
            topBar.offsetMin = Vector2.zero;
            topBar.offsetMax = Vector2.zero;

            resourcesLineText = NotebookUITheme.CreateText("ResourcesLine", topBar, "",
                15.5f, TextAlignmentOptions.MidlineLeft, NotebookUITheme.InkBlack, FontStyles.Bold);
            resourcesLineText.rectTransform.anchorMin = new Vector2(0.01f, 0.50f);
            resourcesLineText.rectTransform.anchorMax = new Vector2(0.45f, 0.96f);
            resourcesLineText.rectTransform.offsetMin = Vector2.zero;
            resourcesLineText.rectTransform.offsetMax = Vector2.zero;

            empireStatsLineText = NotebookUITheme.CreateText("EmpireStats", topBar, "",
                13.5f, TextAlignmentOptions.MidlineLeft, NotebookUITheme.SlateGray, FontStyles.Bold);
            empireStatsLineText.rectTransform.anchorMin = new Vector2(0.01f, 0.04f);
            empireStatsLineText.rectTransform.anchorMax = new Vector2(0.45f, 0.50f);
            empireStatsLineText.rectTransform.offsetMin = Vector2.zero;
            empireStatsLineText.rectTransform.offsetMax = Vector2.zero;

            phaseText = NotebookUITheme.CreateText("PhaseText", topBar, "",
                15f, TextAlignmentOptions.Center, NotebookUITheme.InkBlack, FontStyles.Bold);
            phaseText.rectTransform.anchorMin = new Vector2(0.455f, 0.48f);
            phaseText.rectTransform.anchorMax = new Vector2(0.680f, 0.96f);
            phaseText.rectTransform.offsetMin = Vector2.zero;
            phaseText.rectTransform.offsetMax = Vector2.zero;

            hintText = NotebookUITheme.CreateText("HintText", topBar, "",
                12.5f, TextAlignmentOptions.Center, NotebookUITheme.SlateGray);
            hintText.rectTransform.anchorMin = new Vector2(0.455f, 0.04f);
            hintText.rectTransform.anchorMax = new Vector2(0.680f, 0.48f);
            hintText.rectTransform.offsetMin = Vector2.zero;
            hintText.rectTransform.offsetMax = Vector2.zero;

            battleHistoryButton = NotebookUITheme.CreateButton("BattleHistoryBtn", topBar, "Battles (0)", ShowBattleHistory, 13.5f);
            battleHistoryLabel = battleHistoryButton.GetComponentInChildren<TextMeshProUGUI>();
            RectTransform bhRt = battleHistoryButton.GetComponent<RectTransform>();
            bhRt.anchorMin = new Vector2(0.685f, 0.14f);
            bhRt.anchorMax = new Vector2(0.768f, 0.86f);
            bhRt.offsetMin = Vector2.zero;
            bhRt.offsetMax = Vector2.zero;

            switchPlayerButton = NotebookUITheme.CreateButton("SwitchPlayerBtn", topBar, "Player: P1", OnSwitchPlayerClicked, 13.5f);
            switchPlayerLabel = switchPlayerButton.GetComponentInChildren<TextMeshProUGUI>();
            RectTransform swRt = switchPlayerButton.GetComponent<RectTransform>();
            swRt.anchorMin = new Vector2(0.773f, 0.14f);
            swRt.anchorMax = new Vector2(0.868f, 0.86f);
            swRt.offsetMin = Vector2.zero;
            swRt.offsetMax = Vector2.zero;

            primaryPhaseButton = NotebookUITheme.CreateButton("PrimaryPhaseBtn", topBar, "Auto Draft", OnPrimaryPhaseButtonClicked, 14.5f,
                NotebookUITheme.ButtonSelected, Color.white);
            primaryPhaseLabel = primaryPhaseButton.GetComponentInChildren<TextMeshProUGUI>();
            RectTransform prRt = primaryPhaseButton.GetComponent<RectTransform>();
            prRt.anchorMin = new Vector2(0.873f, 0.14f);
            prRt.anchorMax = new Vector2(0.990f, 0.86f);
            prRt.offsetMin = Vector2.zero;
            prRt.offsetMax = Vector2.zero;

            BuildBattleScreen();
            BuildExtraPanels();
        }

        private void BuildBattleScreen()
        {
            battlePanel = NotebookUITheme.CreatePanel("BattleViewerPanel", overlayCanvas.transform, NotebookUITheme.PaperWhite, true, true);
            battlePanel.anchorMin = new Vector2(0.24f, 0.08f);
            battlePanel.anchorMax = new Vector2(0.80f, 0.88f);
            battlePanel.offsetMin = Vector2.zero;
            battlePanel.offsetMax = Vector2.zero;

            RectTransform hdr = NotebookUITheme.CreatePanel("BattleHeaderBar", battlePanel, NotebookUITheme.HeaderDark, false);
            hdr.anchorMin = new Vector2(0.02f, 0.89f);
            hdr.anchorMax = new Vector2(0.98f, 0.98f);
            hdr.offsetMin = Vector2.zero;
            hdr.offsetMax = Vector2.zero;

            battleHeaderText = NotebookUITheme.CreateText("BattleHeader", hdr, "BATTLE", 20f, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
            NotebookUITheme.StretchFull(battleHeaderText.rectTransform, 6f);

            RectTransform statusRow = NotebookUITheme.CreatePanel("BattleStatusBar", battlePanel, NotebookUITheme.PanelMuted, true);
            statusRow.anchorMin = new Vector2(0.02f, 0.79f);
            statusRow.anchorMax = new Vector2(0.98f, 0.88f);
            statusRow.offsetMin = Vector2.zero;
            statusRow.offsetMax = Vector2.zero;

            battleRangeText = NotebookUITheme.CreateText("RangeTxt", statusRow, "", 15f, TextAlignmentOptions.MidlineLeft, style: FontStyles.Bold);
            battleRangeText.rectTransform.anchorMin = new Vector2(0.03f, 0.05f);
            battleRangeText.rectTransform.anchorMax = new Vector2(0.55f, 0.95f);
            battleRangeText.rectTransform.offsetMin = Vector2.zero;
            battleRangeText.rectTransform.offsetMax = Vector2.zero;

            battleWallText = NotebookUITheme.CreateText("WallTxt", statusRow, "", 15f, TextAlignmentOptions.MidlineRight, style: FontStyles.Bold);
            battleWallText.rectTransform.anchorMin = new Vector2(0.55f, 0.05f);
            battleWallText.rectTransform.anchorMax = new Vector2(0.97f, 0.95f);
            battleWallText.rectTransform.offsetMin = Vector2.zero;
            battleWallText.rectTransform.offsetMax = Vector2.zero;

            RectTransform atkBox = NotebookUITheme.CreatePanel("AttackerBox", battlePanel, NotebookUITheme.CardSurface, true);
            atkBox.anchorMin = new Vector2(0.02f, 0.34f);
            atkBox.anchorMax = new Vector2(0.485f, 0.775f);
            atkBox.offsetMin = Vector2.zero;
            atkBox.offsetMax = Vector2.zero;

            battleAttackerText = NotebookUITheme.CreateText("AtkUnits", atkBox, "", 14.5f, TextAlignmentOptions.TopLeft);
            NotebookUITheme.StretchFull(battleAttackerText.rectTransform, 10f);

            RectTransform defBox = NotebookUITheme.CreatePanel("DefenderBox", battlePanel, NotebookUITheme.CardSurface, true);
            defBox.anchorMin = new Vector2(0.515f, 0.34f);
            defBox.anchorMax = new Vector2(0.98f, 0.775f);
            defBox.offsetMin = Vector2.zero;
            defBox.offsetMax = Vector2.zero;

            battleDefenderText = NotebookUITheme.CreateText("DefUnits", defBox, "", 14.5f, TextAlignmentOptions.TopLeft);
            NotebookUITheme.StretchFull(battleDefenderText.rectTransform, 10f);

            RectTransform logBox = NotebookUITheme.CreatePanel("BattleLogBox", battlePanel, NotebookUITheme.PanelMuted, true);
            logBox.anchorMin = new Vector2(0.02f, 0.11f);
            logBox.anchorMax = new Vector2(0.98f, 0.325f);
            logBox.offsetMin = Vector2.zero;
            logBox.offsetMax = Vector2.zero;

            battleLogText = NotebookUITheme.CreateText("LogTxt", logBox, "", 13.5f, TextAlignmentOptions.TopLeft);
            NotebookUITheme.StretchFull(battleLogText.rectTransform, 8f);

            Button hideBattleBtn = NotebookUITheme.CreateButton("HideBattleBtn", battlePanel, "Hide Viewer (View Map / Plan)", () =>
            {
                hideBattleViewerByUser = true;
                battlePanel.gameObject.SetActive(false);
            }, 14.5f);
            hideBattleLabel = hideBattleBtn.GetComponentInChildren<TextMeshProUGUI>();
            RectTransform hbRt = hideBattleBtn.GetComponent<RectTransform>();
            hbRt.anchorMin = new Vector2(0.24f, 0.02f);
            hbRt.anchorMax = new Vector2(0.76f, 0.095f);
            hbRt.offsetMin = Vector2.zero;
            hbRt.offsetMax = Vector2.zero;

            battlePanel.gameObject.SetActive(false);
        }

        private void OnSwitchPlayerClicked()
        {
            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline) return;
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
                    if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
                    {
                        if (NetworkGameBridge.Instance.IsHost) DraftManager.Instance?.AutoCompleteDraft();
                    }
                    else
                    {
                        DraftManager.Instance?.AutoCompleteDraft();
                    }
                    break;
                case GamePhase.InitialPlacement:
                    if (NetworkGameBridge.Instance == null || !NetworkGameBridge.Instance.IsOnline)
                    {
                        gpm.AutoPlaceRemainingInitialSettlements();
                    }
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

            bool isOnline = NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline;
            switchPlayerButton.interactable = !isOnline;

            int elapsedMin = Mathf.FloorToInt(gpm.MatchElapsedSeconds / 60f);
            int elapsedSec = Mathf.FloorToInt(gpm.MatchElapsedSeconds % 60f);
            string matchClock = $"{elapsedMin:00}:{elapsedSec:00}";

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
                int shipUsed = local.GetUsedShipSlots(gpm.catalog);
                int shipCap = local.GetTotalShipCapacity();
                string pPrefix = L.T("P", "O");
                empireStatsLineText.text =
                    $"{L.T("Time", "Oyun Süresi")}: <b>{matchClock}</b> | " +
                    $"{L.T("You", "Sen")}: {pPrefix}{local.playerId + 1} | " +
                    $"{L.T("Pop", "Nüfus")}: {local.GetAvailableWorkers()}/{local.GetTotalPopulation()} | " +
                    $"{L.T("Ships", "Gemi")}: {shipUsed}/{shipCap} | " +
                    $"{L.T("Regions", "Bölge")}: {ownedRegions}";

                switchPlayerLabel.text = isOnline
                    ? $"{L.T("Online", "Çevrimiçi")}: {pPrefix}{local.playerId + 1}"
                    : $"{L.T("Player", "Oyuncu")}: {pPrefix}{local.playerId + 1}";
            }

            string turnTag = $"{L.T("P", "O")}";
            switch (gpm.CurrentPhase)
            {
                case GamePhase.Draft:
                    int draftTurn = DraftManager.Instance != null ? DraftManager.Instance.CurrentTurnPlayerID + 1 : 1;
                    phaseText.text = L.T($"REGION DRAFT  |  Turn: {turnTag}{draftTurn}  |  {matchClock}",
                        $"BÖLGE SEÇİMİ  |  Sıra: {turnTag}{draftTurn}  |  {matchClock}");
                    hintText.text = L.T("Pick adjacent regions. Press Enter to chat (Tab: Team/All).",
                        "Bitişik bölgeler seçin. Sohbet için Enter (Tab: Takım/Genel).");
                    primaryPhaseButton.interactable = !isOnline || (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsHost);
                    primaryPhaseLabel.text = L.T("Auto Draft", "Oto Draft");
                    break;

                case GamePhase.InitialPlacement:
                    string reqName = gpm.CurrentRequiredInitialSettlement == SettlementType.Capital
                        ? L.T("Capital (2x2)", "Başkent (2x2)")
                        : L.T("Village (2x2)", "Köy (2x2)");
                    phaseText.text = L.T($"INITIAL PLACEMENT  |  Turn: {turnTag}{gpm.InitialPlacementPlayerId + 1}  |  {matchClock}",
                        $"İLK YERLEŞİM  |  Sıra: {turnTag}{gpm.InitialPlacementPlayerId + 1}  |  {matchClock}");
                    hintText.text = L.T($"Place {reqName} onto your territory. (Enter: Chat)",
                        $"{reqName} yerleşkesini toprağınıza koyun. (Enter: Sohbet)");
                    primaryPhaseButton.interactable = !isOnline;
                    primaryPhaseLabel.text = isOnline ? L.T("Place on Map", "Haritaya Kur") : L.T("Auto Place", "Oto Yerleştir");
                    break;

                case GamePhase.Planning:
                    int mins = Mathf.FloorToInt(gpm.DayRemainingSeconds / 60f);
                    int secs = Mathf.FloorToInt(gpm.DayRemainingSeconds % 60f);
                    int readyCount = 0;
                    for (int i = 0; i < gpm.Players.Count; i++)
                    {
                        if (gpm.Players[i].isReady) readyCount++;
                    }
                    phaseText.text = L.T($"DAY {gpm.CurrentDay} ({mins:00}:{secs:00})  |  Ready: {readyCount}/{gpm.Players.Count}",
                        $"GÜN {gpm.CurrentDay} ({mins:00}:{secs:00})  |  Hazır: {readyCount}/{gpm.Players.Count}");
                    hintText.text = L.T("Select settlement on left, open menu on right. (Enter: Chat)",
                        "Soldan yerleşke seçin, sağdaki 5 menüyü açın. (Enter: Sohbet)");
                    primaryPhaseButton.interactable = local != null && !local.isReady;
                    primaryPhaseLabel.text = (local != null && local.isReady)
                        ? L.T("Ready!", "Hazır!")
                        : L.T("Ready / End Day", "Hazır / Günü Bitir");
                    break;

                case GamePhase.BattleResolution:
                    phaseText.text = L.T($"DAY {gpm.CurrentDay} END — BATTLES  |  {matchClock}",
                        $"GÜN {gpm.CurrentDay} SONU — SAVAŞLAR  |  {matchClock}");
                    hintText.text = L.T("Management locked until battles finish.", "Savaşlar bitene kadar yönetim kilitlidir.");
                    primaryPhaseButton.interactable = true;
                    primaryPhaseLabel.text = L.T("Battle Screen", "Savaş Ekranı");
                    break;
            }

            if (battleHistoryLabel != null)
            {
                int count = gpm.BattleHistory != null ? gpm.BattleHistory.Count : 0;
                battleHistoryLabel.text = L.T($"Battles ({count})", $"Savaşlar ({count})");
            }

            if (warningBanner != null && local != null)
            {
                List<IncomingAttackWarning> warnings = gpm.GetIncomingAttackWarningsForPlayer(local.playerId);
                if (warnings.Count > 0)
                {
                    StringBuilder wb = new StringBuilder();
                    wb.Append(L.T("INCOMING ATTACK: ", "SALDIRI UYARISI: "));
                    string prefix = L.T("P", "O");
                    for (int i = 0; i < warnings.Count; i++)
                    {
                        if (i > 0) wb.Append("  |  ");
                        IncomingAttackWarning w = warnings[i];
                        wb.Append(L.T(
                            $"{prefix}{w.attackerPlayerId + 1} -> {w.targetRegionName} (~{w.estimatedTroops} troops, {w.remainingDays}d)",
                            $"{prefix}{w.attackerPlayerId + 1} -> {w.targetRegionName} (~{w.estimatedTroops} asker, {w.remainingDays} gün)"));
                    }
                    warningBannerText.text = wb.ToString();
                    warningBanner.gameObject.SetActive(true);
                }
                else
                {
                    warningBanner.gameObject.SetActive(false);
                }
            }

            if (hideBattleLabel != null)
            {
                hideBattleLabel.text = L.T("Hide Viewer (View Map / Plan)", "İzlemeyi Gizle (Haritaya Bak)");
            }
        }

        private static string FormatDelta(int delta) => delta >= 0 ? $"+{delta}" : delta.ToString();

        private void HandlePhaseChanged(GamePhase phase)
        {
            if (phase == GamePhase.BattleResolution)
            {
                hideBattleViewerByUser = false;
                battleLogLines.Clear();
                battlePanel.gameObject.SetActive(true);
                battleHeaderText.text = L.T("BATTLE IN PROGRESS", "SAVAŞ BAŞLIYOR");
                battleRangeText.text = L.T("Preparing lines...", "Saflar diziliyor...");
                battleWallText.text = "";
                battleAttackerText.text = "";
                battleDefenderText.text = "";
                battleLogText.text = L.T("Waiting for first combat step (2s)...", "İlk savaş adımı bekleniyor (2 sn)...");
            }
            else
            {
                battlePanel.gameObject.SetActive(false);
            }
        }

        private void HandleBattleStep(BattleState battle, BattleStepReport report)
        {
            if (battle == null || report == null) return;

            battleHeaderText.text = L.T(
                $"BATTLE AT {battle.regionId}  —  STEP {report.stepNumber}",
                $"{battle.regionId} SAVAŞI  —  ADIM {report.stepNumber}");

            battleRangeText.text = L.T(
                $"Engagement Range: {report.currentDistance}  (Melee hits at 1)",
                $"Çatışma Mesafesi: {report.currentDistance}  (Yakın dövüş 1'de vurur)");

            battleWallText.text = L.T(
                $"Defense Wall HP: {report.remainingWallHealth}",
                $"Savunma Sur Canı: {report.remainingWallHealth}");

            battleAttackerText.text = FormatFormationPanel(
                L.T($"ATTACKER (P{battle.attackerPlayerId + 1})", $"SALDIRAN (O{battle.attackerPlayerId + 1})"),
                battle.attackerArmy);

            battleDefenderText.text = battle.isWallSiegeOnly
                ? $"<b>{L.T("FORTIFICATION WALL / GATE", "SAVUNMA SURU / KAPISI")}</b>\n{L.T("Remaining Wall HP", "Kalan Sur Canı")}: {report.remainingWallHealth}\n({L.T("Only Siege Machines can damage walls!", "Sadece Kuşatma Makineleri duvarı kırabilir!")})"
                : FormatFormationPanel(
                    L.T($"DEFENDER (P{battle.defenderPlayerId + 1})", $"SAVUNAN (O{battle.defenderPlayerId + 1})"),
                    battle.defenderArmy);

            if (!string.IsNullOrEmpty(report.summaryLine))
            {
                battleLogLines.Add(report.summaryLine);
                if (battleLogLines.Count > 5) battleLogLines.RemoveAt(0);
                battleLogText.text = string.Join("\n", battleLogLines);
            }

            if (!hideBattleViewerByUser)
            {
                battlePanel.gameObject.SetActive(true);
            }
        }

        private void HandleBattleCompleted(BattleState battle)
        {
            if (battle == null) return;
            string resultStr;
            if (battle.isWallSiegeOnly)
            {
                resultStr = battle.outcome == BattleOutcome.AttackerWon
                    ? L.T("WALL BREACHED — Passage Opened!", "SUR YIKILDI — Geçiş Açıldı!")
                    : L.T("WALL HELD — Siege Machines Needed!", "SUR DAYANDI — Kuşatma Makinesi Gerekli!");
            }
            else
            {
                resultStr = battle.outcome == BattleOutcome.AttackerWon
                    ? L.T("ATTACKER VICTORY — Settlement & Buildings Captured!", "SALDIRAN KAZANDI — Yerleşke ve Binalar Ele Geçirildi!")
                    : L.T("DEFENSE HELD — Attacker Repelled!", "SAVUNMA KAZANDI — Saldırı Püskürtüldü!");
            }

            battleHeaderText.text = resultStr;
            battleLogLines.Add($"<b>{resultStr}</b>");
            if (battleLogLines.Count > 5) battleLogLines.RemoveAt(0);
            battleLogText.text = string.Join("\n", battleLogLines);
        }

        private static string FormatFormationPanel(string title, Army army)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"<b>{title}</b>");
            sb.AppendLine($"{L.T("Total Soldiers", "Toplam Asker")}: {(army != null ? army.GetTotalSoldierCount() : 0)}");
            sb.AppendLine("--------------------");

            if (army == null || army.formation.Count == 0)
            {
                sb.AppendLine(L.T("(No troops remaining)", "(Asker kalmadı)"));
                return sb.ToString();
            }

            int idx = 1;
            for (int i = 0; i < army.formation.Count; i++)
            {
                UnitStack st = army.formation[i];
                if (!st.IsAlive) continue;
                string uName = L.Name(st.definition.unitId, st.definition.displayName);
                sb.AppendLine($"{idx}. {uName} x{st.count}  [HP:{st.frontUnitRemainingHp}/{st.definition.maxHealth} DMG:{st.definition.baseDamage} RNG:{st.definition.range}]");
                idx++;
            }

            if (idx == 1) sb.AppendLine(L.T("(All troops defeated)", "(Tüm birlikler yenildi)"));
            return sb.ToString();
        }

        private void BuildExtraPanels()
        {
            // 1) Gelen Saldırı Uyarı Şeridi (üst barın hemen altında, haritayı kapatmaz)
            warningBanner = NotebookUITheme.CreatePanel("IncomingAttackWarning", overlayCanvas.transform, new Color(0.32f, 0.08f, 0.08f, 0.94f), true, true);
            warningBanner.anchorMin = new Vector2(0.24f, 0.850f);
            warningBanner.anchorMax = new Vector2(0.80f, 0.894f);
            warningBanner.offsetMin = Vector2.zero;
            warningBanner.offsetMax = Vector2.zero;
            warningBannerText = NotebookUITheme.CreateText("WarningBannerTxt", warningBanner, "", 13.5f, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
            NotebookUITheme.StretchFull(warningBannerText.rectTransform, 6f);
            warningBanner.gameObject.SetActive(false);

            // 2) Savaşlar Tarihi Modalı
            battleHistoryPanel = NotebookUITheme.CreatePanel("BattleHistoryPanel", overlayCanvas.transform, NotebookUITheme.PaperWhite, true, true);
            battleHistoryPanel.anchorMin = new Vector2(0.25f, 0.14f);
            battleHistoryPanel.anchorMax = new Vector2(0.79f, 0.86f);
            battleHistoryPanel.offsetMin = Vector2.zero;
            battleHistoryPanel.offsetMax = Vector2.zero;

            RectTransform bhHdr = NotebookUITheme.CreatePanel("HistoryHeaderBar", battleHistoryPanel, NotebookUITheme.HeaderDark, false);
            bhHdr.anchorMin = new Vector2(0.02f, 0.89f);
            bhHdr.anchorMax = new Vector2(0.98f, 0.98f);
            bhHdr.offsetMin = Vector2.zero;
            bhHdr.offsetMax = Vector2.zero;

            battleHistoryHeaderLabel = NotebookUITheme.CreateText("HistoryHeaderTxt", bhHdr, "BATTLE HISTORY", 19f, TextAlignmentOptions.MidlineLeft, Color.white, FontStyles.Bold);
            battleHistoryHeaderLabel.rectTransform.anchorMin = new Vector2(0.03f, 0.05f);
            battleHistoryHeaderLabel.rectTransform.anchorMax = new Vector2(0.78f, 0.95f);
            battleHistoryHeaderLabel.rectTransform.offsetMin = Vector2.zero;
            battleHistoryHeaderLabel.rectTransform.offsetMax = Vector2.zero;

            Button closeBhBtn = NotebookUITheme.CreateButton("CloseHistoryBtn", bhHdr, "X", () => battleHistoryPanel.gameObject.SetActive(false), 16f, NotebookUITheme.PanelMuted, NotebookUITheme.InkBlack);
            RectTransform cbhRt = closeBhBtn.GetComponent<RectTransform>();
            cbhRt.anchorMin = new Vector2(0.86f, 0.12f);
            cbhRt.anchorMax = new Vector2(0.98f, 0.88f);
            cbhRt.offsetMin = Vector2.zero;
            cbhRt.offsetMax = Vector2.zero;

            battleHistoryContent = CreateScrollList(battleHistoryPanel, new Vector2(0.02f, 0.03f), new Vector2(0.98f, 0.875f));
            battleHistoryPanel.gameObject.SetActive(false);

            // 3) Savaş Sonu Ganimet & Kayıp Bildirimi Modalı
            postBattleReportPanel = NotebookUITheme.CreatePanel("PostBattleReportPanel", overlayCanvas.transform, NotebookUITheme.PaperWhite, true, true);
            postBattleReportPanel.anchorMin = new Vector2(0.28f, 0.20f);
            postBattleReportPanel.anchorMax = new Vector2(0.76f, 0.80f);
            postBattleReportPanel.offsetMin = Vector2.zero;
            postBattleReportPanel.offsetMax = Vector2.zero;

            RectTransform pbrHdr = NotebookUITheme.CreatePanel("PostBattleHeaderBar", postBattleReportPanel, NotebookUITheme.HeaderDark, false);
            pbrHdr.anchorMin = new Vector2(0.02f, 0.87f);
            pbrHdr.anchorMax = new Vector2(0.98f, 0.97f);
            pbrHdr.offsetMin = Vector2.zero;
            pbrHdr.offsetMax = Vector2.zero;

            postBattleHeaderLabel = NotebookUITheme.CreateText("PostBattleHeaderTxt", pbrHdr, "BATTLE REPORT", 18f, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
            NotebookUITheme.StretchFull(postBattleHeaderLabel.rectTransform, 6f);

            RectTransform pbrBox = NotebookUITheme.CreatePanel("PostBattleBodyBox", postBattleReportPanel, NotebookUITheme.CardSurface, true);
            pbrBox.anchorMin = new Vector2(0.03f, 0.16f);
            pbrBox.anchorMax = new Vector2(0.97f, 0.84f);
            pbrBox.offsetMin = Vector2.zero;
            pbrBox.offsetMax = Vector2.zero;

            postBattleBodyText = NotebookUITheme.CreateText("PostBattleBodyTxt", pbrBox, "", 15f, TextAlignmentOptions.TopLeft);
            NotebookUITheme.StretchFull(postBattleBodyText.rectTransform, 12f);

            Button pbrOkBtn = NotebookUITheme.CreateButton("PostBattleOkBtn", postBattleReportPanel, "OK", ShowNextPostBattleReport, 15f, NotebookUITheme.ButtonSelected, Color.white);
            postBattleCloseLabel = pbrOkBtn.GetComponentInChildren<TextMeshProUGUI>();
            RectTransform pokRt = pbrOkBtn.GetComponent<RectTransform>();
            pokRt.anchorMin = new Vector2(0.32f, 0.03f);
            pokRt.anchorMax = new Vector2(0.68f, 0.13f);
            pokRt.offsetMin = Vector2.zero;
            pokRt.offsetMax = Vector2.zero;
            postBattleReportPanel.gameObject.SetActive(false);

            // 4) Geçiş İzni Reddi -> Savaş Aç / Vazgeç Modalı
            passageUltimatumPanel = NotebookUITheme.CreatePanel("PassageUltimatumPanel", overlayCanvas.transform, NotebookUITheme.PaperWhite, true, true);
            passageUltimatumPanel.anchorMin = new Vector2(0.30f, 0.32f);
            passageUltimatumPanel.anchorMax = new Vector2(0.74f, 0.68f);
            passageUltimatumPanel.offsetMin = Vector2.zero;
            passageUltimatumPanel.offsetMax = Vector2.zero;

            RectTransform puHdr = NotebookUITheme.CreatePanel("PassageUltimatumHdr", passageUltimatumPanel, NotebookUITheme.HeaderDark, false);
            puHdr.anchorMin = new Vector2(0.02f, 0.80f);
            puHdr.anchorMax = new Vector2(0.98f, 0.96f);
            puHdr.offsetMin = Vector2.zero;
            puHdr.offsetMax = Vector2.zero;

            passageUltimatumHeaderLabel = NotebookUITheme.CreateText("PassageUltHdrTxt", puHdr, "MILITARY ACCESS DENIED", 17f, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
            NotebookUITheme.StretchFull(passageUltimatumHeaderLabel.rectTransform, 4f);

            passageUltimatumBodyText = NotebookUITheme.CreateText("PassageUltBodyTxt", passageUltimatumPanel, "", 15f, TextAlignmentOptions.Center);
            passageUltimatumBodyText.rectTransform.anchorMin = new Vector2(0.05f, 0.28f);
            passageUltimatumBodyText.rectTransform.anchorMax = new Vector2(0.95f, 0.76f);
            passageUltimatumBodyText.rectTransform.offsetMin = Vector2.zero;
            passageUltimatumBodyText.rectTransform.offsetMax = Vector2.zero;

            Button warBtn = NotebookUITheme.CreateButton("PassageWarBtn", passageUltimatumPanel, "Declare War", () =>
            {
                if (GamePhaseManager.Instance != null && ultimatumTargetPlayerId >= 0)
                {
                    GamePhaseManager.Instance.TryDeclareWarForDeniedPassage(ultimatumTargetPlayerId);
                }
                passageUltimatumPanel.gameObject.SetActive(false);
            }, 15f, new Color(0.55f, 0.14f, 0.14f, 1f), Color.white);
            passageDeclareWarLabel = warBtn.GetComponentInChildren<TextMeshProUGUI>();
            RectTransform wRt = warBtn.GetComponent<RectTransform>();
            wRt.anchorMin = new Vector2(0.08f, 0.06f);
            wRt.anchorMax = new Vector2(0.47f, 0.23f);
            wRt.offsetMin = Vector2.zero;
            wRt.offsetMax = Vector2.zero;

            Button cancelBtn = NotebookUITheme.CreateButton("PassageCancelBtn", passageUltimatumPanel, "Cancel", () =>
            {
                passageUltimatumPanel.gameObject.SetActive(false);
            }, 15f);
            passageWithdrawLabel = cancelBtn.GetComponentInChildren<TextMeshProUGUI>();
            RectTransform cRt = cancelBtn.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.53f, 0.06f);
            cRt.anchorMax = new Vector2(0.92f, 0.23f);
            cRt.offsetMin = Vector2.zero;
            cRt.offsetMax = Vector2.zero;

            passageUltimatumPanel.gameObject.SetActive(false);
        }

        private static RectTransform CreateScrollList(Transform parent, Vector2 anchorMin, Vector2 anchorMax)
        {
            RectTransform viewport = NotebookUITheme.CreatePanel("ScrollViewport", parent, NotebookUITheme.PanelMuted, true);
            viewport.anchorMin = anchorMin;
            viewport.anchorMax = anchorMax;
            viewport.offsetMin = Vector2.zero;
            viewport.offsetMax = Vector2.zero;
            viewport.gameObject.AddComponent<RectMask2D>();

            ScrollRect sr = viewport.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 28f;

            GameObject contentObj = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentObj.transform.SetParent(viewport, false);
            RectTransform contentRt = contentObj.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.offsetMin = Vector2.zero;
            contentRt.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = contentObj.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(8, 8, 8, 8);
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = contentObj.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.viewport = viewport;
            sr.content = contentRt;
            return contentRt;
        }

        private void ShowBattleHistory()
        {
            if (battleHistoryPanel == null) return;
            bool nextOpen = !battleHistoryPanel.gameObject.activeSelf;
            battleHistoryPanel.gameObject.SetActive(nextOpen);
            if (!nextOpen) return;

            battleHistoryHeaderLabel.text = L.T("BATTLE HISTORY", "SAVAŞLAR TARİHİ");

            for (int i = battleHistoryContent.childCount - 1; i >= 0; i--)
            {
                Destroy(battleHistoryContent.GetChild(i).gameObject);
            }

            GamePhaseManager gpm = GamePhaseManager.Instance;
            if (gpm == null || gpm.BattleHistory.Count == 0)
            {
                RectTransform emptyRow = NotebookUITheme.CreatePanel("EmptyHistory", battleHistoryContent, NotebookUITheme.CardSurface, true);
                LayoutElement le = emptyRow.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = 60f;
                TextMeshProUGUI txt = NotebookUITheme.CreateText("EmptyTxt", emptyRow,
                    L.T("No battles have occurred yet.", "Henüz hiç savaş yapılmadı."), 15f, TextAlignmentOptions.Center);
                NotebookUITheme.StretchFull(txt.rectTransform, 8f);
                return;
            }

            string pPrefix = L.T("P", "O");
            for (int i = gpm.BattleHistory.Count - 1; i >= 0; i--)
            {
                BattleHistoryEntry e = gpm.BattleHistory[i];
                RectTransform card = NotebookUITheme.CreatePanel($"Hist_{i}", battleHistoryContent, NotebookUITheme.CardSurface, true);
                LayoutElement le = card.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = 98f;

                string atkTag = $"{pPrefix}{e.attackerPlayerId + 1}";
                string defTag = $"{pPrefix}{e.defenderPlayerId + 1}";
                string winTag = $"{pPrefix}{e.winnerPlayerId + 1}";
                string capturedStr = (e.capturedBuildingNames != null && e.capturedBuildingNames.Count > 0)
                    ? string.Join(", ", e.capturedBuildingNames)
                    : L.T("None", "Yok");

                string line =
                    $"<b>{L.T("Day", "Gün")} {e.dayNumber} — {e.regionName} ({e.settlementName})</b>\n" +
                    $"{L.T("Forces", "Güçler")}: {atkTag} ({e.initialAttackerTroops} {L.T("lost", "kayıp")}: {e.attackerLost})  vs  {defTag} ({e.initialDefenderTroops} {L.T("lost", "kayıp")}: {e.defenderLost})\n" +
                    $"{L.T("Winner", "Kazanan")}: <b>{winTag}</b>  |  " +
                    $"{L.T("Loot", "Ganimet")}: {e.lootedResources.wood}W {e.lootedResources.food}F {e.lootedResources.stone}S {e.lootedResources.iron}I {e.lootedResources.gold}G  |  " +
                    $"{L.T("Buildings", "Binalar")}: {capturedStr}";

                TextMeshProUGUI txt = NotebookUITheme.CreateText("HistTxt", card, line, 13.5f, TextAlignmentOptions.MidlineLeft);
                NotebookUITheme.StretchFull(txt.rectTransform, 8f);
            }
        }

        private void HandlePostBattleReport(BattleHistoryEntry entry)
        {
            if (entry == null) return;
            GamePhaseManager gpm = GamePhaseManager.Instance;
            PlayerState local = gpm != null ? gpm.GetLocalPlayer() : null;
            bool isOnline = NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline;

            // Çevrimiçi oyunda yalnızca savaşın taraflarına doğrudan modal aç
            if (isOnline && local != null && local.playerId != entry.attackerPlayerId && local.playerId != entry.defenderPlayerId)
            {
                return;
            }

            pendingReportQueue.Enqueue(entry);
            if (postBattleReportPanel != null && !postBattleReportPanel.gameObject.activeSelf)
            {
                ShowNextPostBattleReport();
            }
        }

        private void ShowNextPostBattleReport()
        {
            if (postBattleReportPanel == null) return;
            if (pendingReportQueue.Count == 0)
            {
                postBattleReportPanel.gameObject.SetActive(false);
                return;
            }

            BattleHistoryEntry e = pendingReportQueue.Dequeue();
            GamePhaseManager gpm = GamePhaseManager.Instance;
            PlayerState local = gpm != null ? gpm.GetLocalPlayer() : null;
            string pPrefix = L.T("Player", "Oyuncu");

            bool localWon = local != null && local.playerId == e.winnerPlayerId;
            bool localLost = local != null && (local.playerId == e.attackerPlayerId || local.playerId == e.defenderPlayerId) && !localWon;

            string bldList = (e.capturedBuildingNames != null && e.capturedBuildingNames.Count > 0)
                ? string.Join(", ", e.capturedBuildingNames)
                : L.T("None", "Yok");

            string lootText =
                $"{L.T("Wood", "Odun")}: {e.lootedResources.wood}, {L.T("Food", "Yemek")}: {e.lootedResources.food}, " +
                $"{L.T("Stone", "Taş")}: {e.lootedResources.stone}, {L.T("Iron", "Demir")}: {e.lootedResources.iron}, {L.T("Gold", "Altın")}: {e.lootedResources.gold}";

            StringBuilder sb = new StringBuilder();
            if (localWon)
            {
                postBattleHeaderLabel.text = L.T("VICTORY — SPOILS & LOSSES", "ZAFER — KAZANILAN GANİMETLER VE KAYIPLAR");
                int myLost = local.playerId == e.attackerPlayerId ? e.attackerLost : e.defenderLost;
                int enemyLost = local.playerId == e.attackerPlayerId ? e.defenderLost : e.attackerLost;
                sb.AppendLine($"<b>{L.T("Location", "Bölge")}:</b> {e.regionName} ({e.settlementName}) — {L.T("Day", "Gün")} {e.dayNumber}");
                sb.AppendLine($"<b>{L.T("Soldiers Lost", "Kaybedilen Askerler")}:</b> {myLost}  ({L.T("Enemy Lost", "Düşman Kaybı")}: {enemyLost})");
                sb.AppendLine();
                if (e.winnerPlayerId == e.attackerPlayerId)
                {
                    sb.AppendLine($"<b>{L.T("Looted Resources", "Kazanılan Ganimetler")}:</b>\n{lootText}");
                    sb.AppendLine();
                    sb.AppendLine($"<b>{L.T("Captured Settlement & Productions", "Devralınan Yerleşke ve Üretimler")}:</b>\n{e.settlementName} [{bldList}]");
                }
                else
                {
                    sb.AppendLine(L.T("You successfully defended your settlement and kept all buildings and income.", "Yerleşkenizi başarıyla savundunuz; tüm binalar ve üretimler sizde kaldı."));
                }
            }
            else if (localLost)
            {
                postBattleHeaderLabel.text = L.T("DEFEAT — LOSSES REPORT", "YENİLGİ — KAYIP BİLDİRİMİ");
                int myLost = local.playerId == e.attackerPlayerId ? e.attackerLost : e.defenderLost;
                int enemyLost = local.playerId == e.attackerPlayerId ? e.defenderLost : e.attackerLost;
                sb.AppendLine($"<b>{L.T("Location", "Bölge")}:</b> {e.regionName} ({e.settlementName}) — {L.T("Day", "Gün")} {e.dayNumber}");
                sb.AppendLine($"<b>{L.T("Soldiers Lost", "Kaybedilen Askerler")}:</b> {myLost}  ({L.T("Enemy Lost", "Düşman Kaybı")}: {enemyLost})");
                sb.AppendLine();
                if (e.winnerPlayerId == e.attackerPlayerId)
                {
                    sb.AppendLine($"<b>{L.T("Plundered Resources", "Kaybedilen Ganimetler")}:</b>\n{lootText}");
                    sb.AppendLine();
                    sb.AppendLine($"<b>{L.T("Lost Settlement & Buildings", "Kaybedilen Yerleşke ve Binalar")}:</b>\n{e.settlementName} [{bldList}]");
                }
                else
                {
                    sb.AppendLine(L.T("Your assault was repelled. You may propose a ceasefire/tribute in Diplomacy.", "Saldırınız püskürtüldü. Diplomasi sekmesinden ateşkes/haraç teklifi gönderebilirsiniz."));
                }
            }
            else
            {
                postBattleHeaderLabel.text = L.T("BATTLE SUMMARY", "SAVAŞ RAPORU");
                sb.AppendLine($"<b>{e.regionName} ({e.settlementName})</b> — {L.T("Day", "Gün")} {e.dayNumber}");
                sb.AppendLine($"{pPrefix} {e.attackerPlayerId + 1} ({e.initialAttackerTroops}, -{e.attackerLost}) vs {pPrefix} {e.defenderPlayerId + 1} ({e.initialDefenderTroops}, -{e.defenderLost})");
                sb.AppendLine($"<b>{L.T("Winner", "Kazanan")}:</b> {pPrefix} {e.winnerPlayerId + 1}");
                sb.AppendLine($"<b>{L.T("Loot", "Ganimet")}:</b> {lootText}");
            }

            postBattleBodyText.text = sb.ToString();
            postBattleCloseLabel.text = L.T("Continue", "Tamam");
            postBattleReportPanel.gameObject.SetActive(true);
        }

        private void HandleMilitaryAccessDeniedPrompt(int requesterId, int targetPlayerId)
        {
            if (passageUltimatumPanel == null) return;
            GamePhaseManager gpm = GamePhaseManager.Instance;
            PlayerState local = gpm != null ? gpm.GetLocalPlayer() : null;
            bool isOnline = NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline;
            if (isOnline && (local == null || local.playerId != requesterId)) return;

            ultimatumTargetPlayerId = targetPlayerId;
            string targetName = $"{L.T("Player", "Oyuncu")} {targetPlayerId + 1}";
            passageUltimatumHeaderLabel.text = L.T("MILITARY ACCESS DENIED", "GEÇİŞ İZNİ REDDEDİLDİ");
            passageUltimatumBodyText.text = L.T(
                $"{targetName} rejected your request for troop passage.\nDeclare war on {targetName} or withdraw?",
                $"{targetName} ordu geçiş izni talebinizi reddetti.\n{targetName} ile savaşa mı girmek istersiniz yoksa vazgeçmek mi?");
            passageDeclareWarLabel.text = L.T("Declare War", "Savaş Aç");
            passageWithdrawLabel.text = L.T("Cancel", "Vazgeç");
            passageUltimatumPanel.gameObject.SetActive(true);
        }
    }
}
