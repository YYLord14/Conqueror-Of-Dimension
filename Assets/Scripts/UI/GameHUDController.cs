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
        private Button primaryPhaseButton;
        private TextMeshProUGUI primaryPhaseLabel;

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

            BuildBattleScreen();
        }

        private void BuildBattleScreen()
        {
            battlePanel = NotebookUITheme.CreatePanel("BattleViewerPanel", overlayCanvas.transform, NotebookUITheme.PaperWhite, true);
            battlePanel.anchorMin = new Vector2(0.23f, 0.08f);
            battlePanel.anchorMax = new Vector2(0.77f, 0.88f);
            battlePanel.offsetMin = Vector2.zero;
            battlePanel.offsetMax = Vector2.zero;

            RectTransform hdr = NotebookUITheme.CreatePanel("BattleHeaderBar", battlePanel, NotebookUITheme.InkBlack, false);
            hdr.anchorMin = new Vector2(0.02f, 0.89f);
            hdr.anchorMax = new Vector2(0.98f, 0.98f);
            hdr.offsetMin = Vector2.zero;
            hdr.offsetMax = Vector2.zero;

            battleHeaderText = NotebookUITheme.CreateText("BattleHeader", hdr, "BATTLE", 18f, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
            NotebookUITheme.StretchFull(battleHeaderText.rectTransform, 6f);

            RectTransform statusRow = NotebookUITheme.CreatePanel("BattleStatusBar", battlePanel, NotebookUITheme.PanelMuted, true);
            statusRow.anchorMin = new Vector2(0.02f, 0.79f);
            statusRow.anchorMax = new Vector2(0.98f, 0.88f);
            statusRow.offsetMin = Vector2.zero;
            statusRow.offsetMax = Vector2.zero;

            battleRangeText = NotebookUITheme.CreateText("RangeTxt", statusRow, "", 14f, TextAlignmentOptions.MidlineLeft, style: FontStyles.Bold);
            battleRangeText.rectTransform.anchorMin = new Vector2(0.03f, 0.05f);
            battleRangeText.rectTransform.anchorMax = new Vector2(0.55f, 0.95f);
            battleRangeText.rectTransform.offsetMin = Vector2.zero;
            battleRangeText.rectTransform.offsetMax = Vector2.zero;

            battleWallText = NotebookUITheme.CreateText("WallTxt", statusRow, "", 14f, TextAlignmentOptions.MidlineRight, style: FontStyles.Bold);
            battleWallText.rectTransform.anchorMin = new Vector2(0.55f, 0.05f);
            battleWallText.rectTransform.anchorMax = new Vector2(0.97f, 0.95f);
            battleWallText.rectTransform.offsetMin = Vector2.zero;
            battleWallText.rectTransform.offsetMax = Vector2.zero;

            // Sol: Saldıran Birlik Dizilimi
            RectTransform atkBox = NotebookUITheme.CreatePanel("AttackerBox", battlePanel, NotebookUITheme.PanelMuted, true);
            atkBox.anchorMin = new Vector2(0.02f, 0.34f);
            atkBox.anchorMax = new Vector2(0.485f, 0.775f);
            atkBox.offsetMin = Vector2.zero;
            atkBox.offsetMax = Vector2.zero;

            battleAttackerText = NotebookUITheme.CreateText("AtkUnits", atkBox, "", 13f, TextAlignmentOptions.TopLeft);
            NotebookUITheme.StretchFull(battleAttackerText.rectTransform, 10f);

            // Sağ: Savunan Birlik Dizilimi
            RectTransform defBox = NotebookUITheme.CreatePanel("DefenderBox", battlePanel, NotebookUITheme.PanelMuted, true);
            defBox.anchorMin = new Vector2(0.515f, 0.34f);
            defBox.anchorMax = new Vector2(0.98f, 0.775f);
            defBox.offsetMin = Vector2.zero;
            defBox.offsetMax = Vector2.zero;

            battleDefenderText = NotebookUITheme.CreateText("DefUnits", defBox, "", 13f, TextAlignmentOptions.TopLeft);
            NotebookUITheme.StretchFull(battleDefenderText.rectTransform, 10f);

            // Alt: Adım Adım Savaş Günlüğü
            RectTransform logBox = NotebookUITheme.CreatePanel("BattleLogBox", battlePanel, new Color(0.94f, 0.93f, 0.89f, 1f), true);
            logBox.anchorMin = new Vector2(0.02f, 0.11f);
            logBox.anchorMax = new Vector2(0.98f, 0.325f);
            logBox.offsetMin = Vector2.zero;
            logBox.offsetMax = Vector2.zero;

            battleLogText = NotebookUITheme.CreateText("LogTxt", logBox, "", 12f, TextAlignmentOptions.TopLeft);
            NotebookUITheme.StretchFull(battleLogText.rectTransform, 8f);

            Button hideBattleBtn = NotebookUITheme.CreateButton("HideBattleBtn", battlePanel, "Hide Viewer (View Map / Plan)", () =>
            {
                hideBattleViewerByUser = true;
                battlePanel.gameObject.SetActive(false);
            }, 13.5f);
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
                empireStatsLineText.text =
                    $"{L.T("You", "Sen")}: P{local.playerId + 1} | " +
                    $"{L.T("Idle Pop", "Boş Nüfus")}: {local.GetAvailableWorkers()}/{local.GetTotalPopulation()} | " +
                    $"{L.T("Ships", "Gemi")}: {shipUsed}/{shipCap} | " +
                    $"{L.T("Settlements", "Yerleşke")}: {local.settlements.Count} | " +
                    $"{L.T("Regions", "Bölge")}: {ownedRegions}";

                switchPlayerLabel.text = isOnline
                    ? $"{L.T("Online", "Çevrimiçi")}: P{local.playerId + 1}"
                    : $"{L.T("Player", "Oyuncu")}: P{local.playerId + 1}";
            }

            switch (gpm.CurrentPhase)
            {
                case GamePhase.Draft:
                    int draftTurn = DraftManager.Instance != null ? DraftManager.Instance.CurrentTurnPlayerID + 1 : 1;
                    phaseText.text = L.T($"PHASE: REGION DRAFT  |  Turn: P{draftTurn}", $"FAZ: BÖLGE SEÇİMİ  |  Sıra: P{draftTurn}");
                    hintText.text = L.T("Pick adjacent regions (Left-Drag: Pan, Wheel: Zoom).", "Bitişik bölgeler seçin (Sol Sürükle: Kaydır, Tekerlek: Zoom).");
                    primaryPhaseButton.interactable = !isOnline || (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsHost);
                    primaryPhaseLabel.text = L.T("Auto Draft", "Oto Draft");
                    break;

                case GamePhase.InitialPlacement:
                    string reqName = gpm.CurrentRequiredInitialSettlement == SettlementType.Capital
                        ? L.T("Capital (2x2)", "Başkent (2x2)")
                        : L.T("Village (2x2)", "Köy (2x2)");
                    phaseText.text = L.T($"PHASE: PLACEMENT  |  Turn: P{gpm.InitialPlacementPlayerId + 1}", $"FAZ: İLK YERLEŞİM  |  Sıra: P{gpm.InitialPlacementPlayerId + 1}");
                    hintText.text = L.T($"Place {reqName} onto your territory on the map.", $"{reqName} yerleşkesini kendi bölgenize kurun.");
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
                    phaseText.text = L.T($"DAY {gpm.CurrentDay} — PLANNING  |  {mins:00}:{secs:00}", $"GÜN {gpm.CurrentDay} — PLANLAMA  |  {mins:00}:{secs:00}");
                    hintText.text = L.T($"Build settlements/armies; click Ready when done. ({readyCount}/{gpm.Players.Count})",
                        $"Yerleşke/ordu yönetin; bitince Hazır verin. ({readyCount}/{gpm.Players.Count})");
                    primaryPhaseButton.interactable = local != null && !local.isReady;
                    primaryPhaseLabel.text = (local != null && local.isReady)
                        ? L.T("Ready!", "Hazır!")
                        : L.T("Ready / End Day", "Hazır / Günü Bitir");
                    break;

                case GamePhase.BattleResolution:
                    phaseText.text = L.T($"END OF DAY {gpm.CurrentDay} — BATTLES", $"GÜN {gpm.CurrentDay} SONU — SAVAŞLAR");
                    hintText.text = L.T("Management locked until battles finish.", "Savaşlar bitene kadar ülke yönetimi kilitlidir.");
                    primaryPhaseButton.interactable = true;
                    primaryPhaseLabel.text = L.T("Battle Screen", "Savaş Ekranı");
                    break;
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
                L.T($"ATTACKER (P{battle.attackerPlayerId + 1})", $"SALDIRAN (P{battle.attackerPlayerId + 1})"),
                battle.attackerArmy);

            battleDefenderText.text = FormatFormationPanel(
                L.T($"DEFENDER (P{battle.defenderPlayerId + 1})", $"SAVUNAN (P{battle.defenderPlayerId + 1})"),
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
            string resultStr = battle.outcome == BattleOutcome.AttackerWon
                ? L.T("ATTACKER VICTORY — Settlement & Buildings Captured!", "SALDIRAN KAZANDI — Yerleşke ve Binalar Ele Geçirildi!")
                : L.T("DEFENSE HELD — Attacker Repelled!", "SAVUNMA KAZANDI — Saldırı Püskürtüldü!");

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
    }
}
