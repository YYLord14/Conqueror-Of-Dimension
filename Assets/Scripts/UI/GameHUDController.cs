using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using ConquerorOfDimension;
using ConquerorOfDimension.Managers;
using ConquerorOfDimension.Networking;
using ConquerorOfDimension.Simulation;
using ConquerorOfDimension.Visuals;

namespace ConquerorOfDimension.UI
{
    public class GameHUDController : MonoBehaviour
    {
        public static GameHUDController Instance { get; private set; }

        private Canvas overlayCanvas;
        private RectTransform resRowRect;
        private readonly RectTransform[] resourceSlotRects = new RectTransform[5];
        private readonly TextMeshProUGUI[] resourceSlotTexts = new TextMeshProUGUI[5];
        private TextMeshProUGUI empireStatsLineText;
        private TextMeshProUGUI phaseText;
        private TextMeshProUGUI hintText;

        private Button switchPlayerButton;
        private TextMeshProUGUI switchPlayerLabel;
        private Button battleHistoryButton;
        private TextMeshProUGUI battleHistoryLabel;
        private Button primaryPhaseButton;
        private TextMeshProUGUI primaryPhaseLabel;

        // Üst üste biriken alt bildirimler (ör. birlik üretimi)
        private RectTransform stackedToastContainer;
        private struct StackedToastItem { public RectTransform rt; public float timer; }
        private readonly List<StackedToastItem> stackedToasts = new List<StackedToastItem>();

        public RectTransform GetResourceSlotRect(int index)
        {
            if (index >= 0 && index < resourceSlotRects.Length) return resourceSlotRects[index];
            return null;
        }
        public RectTransform BattleHistoryButtonRect => battleHistoryButton != null ? battleHistoryButton.GetComponent<RectTransform>() : null;
        public RectTransform PrimaryPhaseButtonRect => primaryPhaseButton != null ? primaryPhaseButton.GetComponent<RectTransform>() : null;
        public bool IsHistoryModalOpen => battleHistoryPanel != null && battleHistoryPanel.gameObject.activeSelf;

        // Gelen Saldırı Uyarısı Şeridi
        private RectTransform warningBanner;
        private TextMeshProUGUI warningBannerText;

        // Gün Geçişi & Aşama Bildirim Şeridi (Ekranın tam ortasında, her şeyin üstünde)
        private Canvas topBannerCanvas;
        private RectTransform toastBanner;
        private TextMeshProUGUI toastBannerText;
        private float toastTimer = 0f;

        // Alt Talimat Şeridi (Bölge Seçim Aşaması yönlendirmesi)
        private RectTransform draftHintBanner;
        private TextMeshProUGUI draftHintBannerText;

        // ESC Menüsü (Ayarlar, Hakkında, Oyundan Çıkış)
        private RectTransform escMenuPanel;
        private RectTransform escMainBox;
        private RectTransform escSettingsBox;
        private RectTransform escAboutBox;
        private Slider escMusicSlider;
        private Slider escSfxSlider;
        private TextMeshProUGUI escMusicLabel;
        private TextMeshProUGUI escSfxLabel;
        private TextMeshProUGUI escLangLabel;
        private TextMeshProUGUI escControlsText;
        private TextMeshProUGUI escAboutText;

        // Tarihçe Modalı (Savaşlar + Anlaşmalar)
        private RectTransform battleHistoryPanel;
        private TextMeshProUGUI battleHistoryHeaderLabel;
        private Button historyBattlesTabBtn;
        private Button historyTreatiesTabBtn;
        private bool historyShowTreaties = false;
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
        private Button confirmBattleButton;
        private TextMeshProUGUI confirmBattleLabel;
        private readonly List<string> battleLogLines = new List<string>();
        private bool hideBattleViewerByUser = false;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            Instance = this;
            BuildHUD();

            if (GamePhaseManager.Instance != null)
            {
                GamePhaseManager.Instance.OnPhaseChanged += HandlePhaseChanged;
                GamePhaseManager.Instance.OnDayChanged += HandleDayChanged;
                GamePhaseManager.Instance.OnPlayerDefeated += HandlePlayerDefeated;
                GamePhaseManager.Instance.OnGameOver += HandleGameOver;
                GamePhaseManager.Instance.OnBattleStepExecuted += HandleBattleStep;
                GamePhaseManager.Instance.OnBattleCompleted += HandleBattleCompleted;
                GamePhaseManager.Instance.OnPostBattleReportReady += HandlePostBattleReport;
                GamePhaseManager.Instance.OnMilitaryAccessDeniedPrompt += HandleMilitaryAccessDeniedPrompt;
                GamePhaseManager.Instance.OnLast15SecondsWarning += HandleLast15SecondsWarning;
                GamePhaseManager.Instance.OnBattleConfirmationTick += HandleBattleConfirmationTick;

                if (GamePhaseManager.Instance.CurrentPhase == GamePhase.Draft)
                {
                    NotebookSoundFX.PlayDayPassed();
                    ShowToastBanner(L.T("REGION SELECTION PHASE", "BÖLGE SEÇİM AŞAMASI"), NotebookUITheme.HeaderDark, 4.0f);
                }
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (GamePhaseManager.Instance != null)
            {
                GamePhaseManager.Instance.OnPhaseChanged -= HandlePhaseChanged;
                GamePhaseManager.Instance.OnDayChanged -= HandleDayChanged;
                GamePhaseManager.Instance.OnPlayerDefeated -= HandlePlayerDefeated;
                GamePhaseManager.Instance.OnGameOver -= HandleGameOver;
                GamePhaseManager.Instance.OnBattleStepExecuted -= HandleBattleStep;
                GamePhaseManager.Instance.OnBattleCompleted -= HandleBattleCompleted;
                GamePhaseManager.Instance.OnPostBattleReportReady -= HandlePostBattleReport;
                GamePhaseManager.Instance.OnMilitaryAccessDeniedPrompt -= HandleMilitaryAccessDeniedPrompt;
                GamePhaseManager.Instance.OnLast15SecondsWarning -= HandleLast15SecondsWarning;
                GamePhaseManager.Instance.OnBattleConfirmationTick -= HandleBattleConfirmationTick;
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                ToggleEscMenu();
            }

            RefreshTopBar();
            if (toastTimer > 0f)
            {
                toastTimer -= Time.unscaledDeltaTime;
                if (toastTimer <= 0f && toastBanner != null)
                    toastBanner.gameObject.SetActive(false);
            }

            UpdateStackedToasts(Time.unscaledDeltaTime);
        }

        private void BuildHUD()
        {
            overlayCanvas = NotebookUITheme.EnsureOverlayCanvas("NotebookOverlayCanvas", 25);

            RectTransform topBar = NotebookUITheme.CreatePanel("NotebookTopHUD", overlayCanvas.transform, NotebookUITheme.PaperWhite, true, true);
            topBar.anchorMin = new Vector2(0.005f, 0.900f);
            topBar.anchorMax = new Vector2(0.995f, 0.995f);
            topBar.offsetMin = Vector2.zero;
            topBar.offsetMax = Vector2.zero;

            RectTransform resRow = new GameObject("ResourcesIconRow", typeof(RectTransform), typeof(HorizontalLayoutGroup)).GetComponent<RectTransform>();
            resRow.SetParent(topBar, false);
            resRow.anchorMin = new Vector2(0.008f, 0.50f);
            resRow.anchorMax = new Vector2(0.435f, 0.96f);
            resRow.offsetMin = Vector2.zero;
            resRow.offsetMax = Vector2.zero;
            HorizontalLayoutGroup resHlg = resRow.GetComponent<HorizontalLayoutGroup>();
            resHlg.spacing = 3f;
            resHlg.childAlignment = TextAnchor.MiddleLeft;
            resHlg.childControlWidth = true;
            resHlg.childControlHeight = true;
            resHlg.childForceExpandWidth = true;
            resHlg.childForceExpandHeight = true;

            ResourceType[] resOrder = { ResourceType.Wood, ResourceType.Food, ResourceType.Stone, ResourceType.Iron, ResourceType.Gold };
            for (int i = 0; i < 5; i++)
            {
                GameObject slotGo = new GameObject($"ResSlot_{resOrder[i]}", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                slotGo.transform.SetParent(resRow, false);
                HorizontalLayoutGroup sHlg = slotGo.GetComponent<HorizontalLayoutGroup>();
                sHlg.spacing = 3f;
                sHlg.childAlignment = TextAnchor.MiddleLeft;
                sHlg.childControlWidth = true;
                sHlg.childControlHeight = false;
                sHlg.childForceExpandWidth = false;

                NotebookUITheme.CreateResourceIcon(slotGo.transform, resOrder[i], 17f);
                TextMeshProUGUI valTxt = NotebookUITheme.CreateText($"ResVal_{i}", slotGo.transform, "0", 12.5f, TextAlignmentOptions.MidlineLeft, NotebookUITheme.InkBlack, FontStyles.Bold);
                valTxt.enableAutoSizing = true;
                valTxt.fontSizeMin = 8f;
                valTxt.fontSizeMax = 12.5f;
                LayoutElement vle = valTxt.gameObject.AddComponent<LayoutElement>();
                vle.flexibleWidth = 1f;
                vle.preferredHeight = 22f;
                resourceSlotRects[i] = slotGo.GetComponent<RectTransform>();
                resourceSlotTexts[i] = valTxt;
            }
            resRowRect = resRow;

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
            BuildToastBanner();
            BuildStackedToastContainer();
            BuildDraftHintBanner();
            BuildEscMenu();
        }

        private void BuildToastBanner()
        {
            topBannerCanvas = NotebookUITheme.EnsureOverlayCanvas("NotebookTopBannerCanvas", 80);
            toastBanner = NotebookUITheme.CreatePanel("DayToastBanner", topBannerCanvas.transform, NotebookUITheme.HeaderDark, true, true);
            toastBanner.anchorMin = new Vector2(0.20f, 0.43f);
            toastBanner.anchorMax = new Vector2(0.80f, 0.57f);
            toastBanner.offsetMin = Vector2.zero;
            toastBanner.offsetMax = Vector2.zero;

            toastBannerText = NotebookUITheme.CreateText("ToastTxt", toastBanner, "", 32f, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
            NotebookUITheme.StretchFull(toastBannerText.rectTransform, 12f);
            Image toastImg = toastBanner.GetComponent<Image>();
            if (toastImg != null) toastImg.raycastTarget = false;
            toastBanner.gameObject.SetActive(false);
        }

        private void BuildStackedToastContainer()
        {
            if (topBannerCanvas == null) topBannerCanvas = NotebookUITheme.EnsureOverlayCanvas("NotebookTopBannerCanvas", 80);
            GameObject go = new GameObject("StackedToastContainer", typeof(RectTransform), typeof(VerticalLayoutGroup));
            stackedToastContainer = go.GetComponent<RectTransform>();
            stackedToastContainer.SetParent(topBannerCanvas.transform, false);
            stackedToastContainer.anchorMin = new Vector2(0.30f, 0.085f);
            stackedToastContainer.anchorMax = new Vector2(0.70f, 0.36f);
            stackedToastContainer.offsetMin = Vector2.zero;
            stackedToastContainer.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = go.GetComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.LowerCenter;
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
        }

        public void ShowStackedNotification(string message, Color? bgColor = null, float duration = 3.2f)
        {
            if (stackedToastContainer == null) BuildStackedToastContainer();
            if (stackedToastContainer == null) return;

            while (stackedToasts.Count >= 5)
            {
                if (stackedToasts[0].rt != null) Destroy(stackedToasts[0].rt.gameObject);
                stackedToasts.RemoveAt(0);
            }

            Color col = bgColor ?? new Color(0.18f, 0.13f, 0.09f, 0.94f);
            RectTransform itemRt = NotebookUITheme.CreatePanel("StackedToast", stackedToastContainer, col, true, true);
            Image itemImg = itemRt.GetComponent<Image>();
            if (itemImg != null) itemImg.raycastTarget = false;
            LayoutElement le = itemRt.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 40f;
            le.minHeight = 36f;

            TextMeshProUGUI txt = NotebookUITheme.CreateText("Txt", itemRt, message, 15.5f, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
            NotebookUITheme.StretchFull(txt.rectTransform, 6f);

            // Yeni bildirim üstte belirsin (önceki bildirim altta kalsın)
            itemRt.SetAsFirstSibling();
            stackedToasts.Add(new StackedToastItem { rt = itemRt, timer = duration });
        }

        private void UpdateStackedToasts(float dt)
        {
            for (int i = stackedToasts.Count - 1; i >= 0; i--)
            {
                StackedToastItem item = stackedToasts[i];
                item.timer -= dt;
                if (item.timer <= 0f || item.rt == null)
                {
                    if (item.rt != null) Destroy(item.rt.gameObject);
                    stackedToasts.RemoveAt(i);
                }
                else
                {
                    stackedToasts[i] = item;
                }
            }
        }

        private void BuildDraftHintBanner()
        {
            draftHintBanner = NotebookUITheme.CreatePanel("DraftHintBanner", overlayCanvas.transform, NotebookUITheme.PaperWhite, true, true);
            draftHintBanner.anchorMin = new Vector2(0.22f, 0.015f);
            draftHintBanner.anchorMax = new Vector2(0.78f, 0.075f);
            draftHintBanner.offsetMin = Vector2.zero;
            draftHintBanner.offsetMax = Vector2.zero;

            draftHintBannerText = NotebookUITheme.CreateText("DraftHintTxt", draftHintBanner, "", 16f, TextAlignmentOptions.Center, NotebookUITheme.InkBlack, FontStyles.Bold);
            NotebookUITheme.StretchFull(draftHintBannerText.rectTransform, 6f);
            Image draftImg = draftHintBanner.GetComponent<Image>();
            if (draftImg != null) draftImg.raycastTarget = false;
            draftHintBanner.gameObject.SetActive(false);
        }

        private void HandleLast15SecondsWarning()
        {
            NotebookSoundFX.PlayBattleAlert();
            ShowToastBanner(L.T("LAST 15 SECONDS!", "SON 15 SANİYE!"), new Color(0.75f, 0.30f, 0.08f, 0.96f), 3.0f);
        }

        private void HandleDayChanged(int newDay)
        {
            NotebookSoundFX.PlayDayPassed();
            ShowToastBanner(L.T($"DAY {newDay} HAS BEGUN!", $"GÜN {newDay} BAŞLADI!"), NotebookUITheme.HeaderDark, 3.5f);
        }

        private void HandlePlayerDefeated(PlayerState defeatedPlayer)
        {
            if (defeatedPlayer == null) return;
            string coloredName = GamePhaseManager.Instance != null
                ? GamePhaseManager.Instance.GetColoredPlayerName(defeatedPlayer.playerId)
                : defeatedPlayer.displayName;
            string msg = L.T($"{coloredName} DEFEATED!", $"{coloredName} YENİLDİ!");
            ShowToastBanner(msg, new Color(0.62f, 0.14f, 0.14f, 0.96f), 5.0f);
        }

        private void HandleGameOver(int winnerPlayerId)
        {
            VictoryScreenUI.EnsureExists().Show(winnerPlayerId);
        }

        public void ShowToastBanner(string message, Color bgColor, float duration = 3.5f)
        {
            if (toastBanner == null || toastBannerText == null) return;
            Image img = toastBanner.GetComponent<Image>();
            if (img != null) img.color = bgColor;
            toastBannerText.text = message;
            toastTimer = duration;
            toastBanner.gameObject.SetActive(true);
            toastBanner.SetAsLastSibling();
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
            hbRt.anchorMin = new Vector2(0.04f, 0.02f);
            hbRt.anchorMax = new Vector2(0.48f, 0.095f);
            hbRt.offsetMin = Vector2.zero;
            hbRt.offsetMax = Vector2.zero;

            confirmBattleButton = NotebookUITheme.CreateButton("ConfirmBattleBtn", battlePanel, "Confirm (5.0s)", () =>
            {
                if (GamePhaseManager.Instance != null)
                {
                    GamePhaseManager.Instance.ConfirmActiveBattle(GamePhaseManager.Instance.LocalPlayerId);
                    if (confirmBattleLabel != null) confirmBattleLabel.text = L.T("Confirmed!", "Onaylandı!");
                    confirmBattleButton.interactable = false;
                }
            }, 14.5f, NotebookUITheme.ButtonSelected, Color.white);
            confirmBattleLabel = confirmBattleButton.GetComponentInChildren<TextMeshProUGUI>();
            RectTransform cbRt = confirmBattleButton.GetComponent<RectTransform>();
            cbRt.anchorMin = new Vector2(0.52f, 0.02f);
            cbRt.anchorMax = new Vector2(0.96f, 0.095f);
            cbRt.offsetMin = Vector2.zero;
            cbRt.offsetMax = Vector2.zero;
            confirmBattleButton.gameObject.SetActive(false);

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

                ResourceType[] resOrder = { ResourceType.Wood, ResourceType.Food, ResourceType.Stone, ResourceType.Iron, ResourceType.Gold };
                int[] vals = { local.resources.wood, local.resources.food, local.resources.stone, local.resources.iron, local.resources.gold };
                int[] deltas = { inc.wood, netFood, inc.stone, inc.iron, inc.gold };
                for (int i = 0; i < 5; i++)
                {
                    if (resourceSlotTexts[i] != null)
                        resourceSlotTexts[i].text = $"{L.Res(resOrder[i])}: {vals[i]} ({FormatDelta(deltas[i])})";
                }

                int ownedRegions = gpm.GetRegionsOwnedBy(local.playerId).Count;
                int shipUsed = local.GetUsedShipSlots(gpm.catalog);
                int shipCap = local.GetTotalShipCapacity();
                string localColored = gpm.GetColoredPlayerName(local.playerId);
                empireStatsLineText.text =
                    $"{L.T("Time", "Oyun Süresi")}: <b>{matchClock}</b> | " +
                    $"{L.T("You", "Sen")}: {localColored} | " +
                    $"{L.T("Pop", "Nüfus")}: {local.GetAvailableWorkers()}/{local.GetTotalPopulation()} | " +
                    $"{L.T("Ships", "Gemi")}: {shipUsed}/{shipCap} | " +
                    $"{L.T("Regions", "Bölge")}: {ownedRegions}";

                switchPlayerLabel.text = isOnline
                    ? $"{L.T("Online", "Çevrimiçi")}: {localColored}"
                    : $"{L.T("Player", "Oyuncu")}: {localColored}";
            }

            switch (gpm.CurrentPhase)
            {
                case GamePhase.Draft:
                    int draftTurnId = DraftManager.Instance != null ? DraftManager.Instance.CurrentTurnPlayerID : 0;
                    string draftColored = gpm.GetColoredPlayerName(draftTurnId);
                    phaseText.text = L.T($"REGION DRAFT  |  Turn: {draftColored}  |  {matchClock}",
                        $"BÖLGE SEÇİMİ  |  Sıra: {draftColored}  |  {matchClock}");
                    hintText.text = L.T("Pick adjacent regions. Press Enter to chat (Tab: Team/All).",
                        "Bitişik bölgeler seçin. Sohbet için Enter (Tab: Takım/Genel).");
                    primaryPhaseButton.interactable = !isOnline || (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsHost);
                    primaryPhaseLabel.text = L.T("Auto Draft", "Oto Draft");
                    break;

                case GamePhase.InitialPlacement:
                    string reqName = gpm.CurrentRequiredInitialSettlement == SettlementType.Capital
                        ? L.T("Capital (2x2)", "Başkent (2x2)")
                        : L.T("Village (2x2)", "Köy (2x2)");
                    string initColored = gpm.GetColoredPlayerName(gpm.InitialPlacementPlayerId);
                    phaseText.text = L.T($"INITIAL PLACEMENT  |  Turn: {initColored}  |  {matchClock}",
                        $"İLK YERLEŞİM  |  Sıra: {initColored}  |  {matchClock}");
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
                    hintText.text = L.T("Enter: Chat | Esc: Menu", "Enter: Sohbet | Esc: Menü");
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
                int count = (gpm.BattleHistory != null ? gpm.BattleHistory.Count : 0) +
                            (gpm.TreatyHistory != null ? gpm.TreatyHistory.Count : 0);
                battleHistoryLabel.text = L.T($"History ({count})", $"Tarihçe ({count})");
            }

            if (warningBanner != null && local != null)
            {
                List<IncomingAttackWarning> warnings = gpm.GetIncomingAttackWarningsForPlayer(local.playerId);
                if (warnings.Count > 0)
                {
                    StringBuilder wb = new StringBuilder();
                    wb.Append(L.T("INCOMING ATTACK: ", "SALDIRI UYARISI: "));
                    for (int i = 0; i < warnings.Count; i++)
                    {
                        if (i > 0) wb.Append("  |  ");
                        IncomingAttackWarning w = warnings[i];
                        int dispDays = GamePhaseManager.GetDisplayTravelDays(w.remainingDays);
                        string atkColored = gpm.GetColoredPlayerName(w.attackerPlayerId);
                        wb.Append(L.T(
                            $"{atkColored} -> {w.targetRegionName} (~{w.estimatedTroops} troops, {dispDays}d)",
                            $"{atkColored} -> {w.targetRegionName} (~{w.estimatedTroops} asker, {dispDays} gün)"));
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

            RefreshDraftHintBanner(gpm, isOnline);
        }

        private void RefreshDraftHintBanner(GamePhaseManager gpm, bool isOnline)
        {
            if (draftHintBanner == null || draftHintBannerText == null || gpm == null) return;
            if (gpm.CurrentPhase != GamePhase.Draft)
            {
                if (draftHintBanner.gameObject.activeSelf) draftHintBanner.gameObject.SetActive(false);
                return;
            }

            draftHintBanner.gameObject.SetActive(true);
            DraftManager dm = DraftManager.Instance;
            int turnId = dm != null ? dm.CurrentTurnPlayerID : 0;
            string turnColored = gpm.GetColoredPlayerName(turnId);

            if (isOnline && gpm.LocalPlayerId != turnId)
            {
                draftHintBannerText.text = L.T(
                    $"It is not your turn! Currently picking: {turnColored}",
                    $"Şuan sıra sende değil! Seçim sırası: {turnColored}");
                return;
            }

            int ownedCount = dm != null ? dm.GetPlayerRegionCount(turnId) : 0;
            WorldGridMap grid = NotebookMapBuilder.Instance != null ? NotebookMapBuilder.Instance.GridMap : null;
            if (ownedCount > 0 && grid != null && grid.HasAnyUnownedAdjacentRegionForPlayer(turnId))
            {
                draftHintBannerText.text = L.T(
                    $"{turnColored}: Pick a region bordering your own territory.",
                    $"{turnColored}: Kendi bölgene sınır bir yer seç.");
            }
            else
            {
                draftHintBannerText.text = L.T(
                    $"{turnColored}: Pick a region.",
                    $"{turnColored}: Bir bölge seç.");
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

        private void HandleBattleConfirmationTick(BattleState battle, float remainingSec)
        {
            if (battlePanel == null || battle == null) return;
            GamePhaseManager gpm = GamePhaseManager.Instance;
            if (!hideBattleViewerByUser && !battlePanel.gameObject.activeSelf)
                battlePanel.gameObject.SetActive(true);

            string atkColored = gpm != null ? gpm.GetColoredPlayerName(battle.attackerPlayerId) : $"P{battle.attackerPlayerId + 1}";
            string defColored = gpm != null ? gpm.GetColoredPlayerName(battle.defenderPlayerId) : $"P{battle.defenderPlayerId + 1}";

            battleHeaderText.text = L.T($"DEPLOYING AT {battle.regionId}", $"{battle.regionId} — TARAFLAR DİZİLDİ");
            battleRangeText.text = L.T($"Engagement Range: {battle.currentDistance}", $"Çatışma Mesafesi: {battle.currentDistance}");
            battleWallText.text = L.T($"Defense Wall HP: {battle.GetRemainingWallHealth()}", $"Savunma Sur Canı: {battle.GetRemainingWallHealth()}");
            battleAttackerText.text = FormatFormationPanel(L.T($"ATTACKER ({atkColored})", $"SALDIRAN ({atkColored})"), battle.attackerArmy);
            battleDefenderText.text = battle.isWallSiegeOnly
                ? $"<b>{L.T("FORTIFICATION WALL / GATE", "SAVUNMA SURU / KAPISI")}</b>"
                : FormatFormationPanel(L.T($"DEFENDER ({defColored})", $"SAVUNAN ({defColored})"), battle.defenderArmy);

            if (confirmBattleButton != null)
            {
                bool active = remainingSec > 0.05f;
                confirmBattleButton.gameObject.SetActive(active);
                if (active && confirmBattleButton.interactable && confirmBattleLabel != null)
                {
                    confirmBattleLabel.text = L.T($"Confirm ({remainingSec:0.0}s)", $"Onayla ({remainingSec:0.0}sn)");
                }
                else if (!active)
                {
                    confirmBattleButton.interactable = true;
                }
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

            GamePhaseManager gpm = GamePhaseManager.Instance;
            string atkColored = gpm != null ? gpm.GetColoredPlayerName(battle.attackerPlayerId) : $"P{battle.attackerPlayerId + 1}";
            string defColored = gpm != null ? gpm.GetColoredPlayerName(battle.defenderPlayerId) : $"P{battle.defenderPlayerId + 1}";

            battleAttackerText.text = FormatFormationPanel(
                L.T($"ATTACKER ({atkColored})", $"SALDIRAN ({atkColored})"),
                battle.attackerArmy);

            battleDefenderText.text = battle.isWallSiegeOnly
                ? $"<b>{L.T("FORTIFICATION WALL / GATE", "SAVUNMA SURU / KAPISI")}</b>\n{L.T("Remaining Wall HP", "Kalan Sur Canı")}: {report.remainingWallHealth}\n({L.T("Only Siege Machines can damage walls!", "Sadece Kuşatma Makineleri duvarı kırabilir!")})"
                : FormatFormationPanel(
                    L.T($"DEFENDER ({defColored})", $"SAVUNAN ({defColored})"),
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

            // 2) Tarihçe Modalı (Savaş Tarihleri & Anlaşma Tarihleri)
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

            battleHistoryHeaderLabel = NotebookUITheme.CreateText("HistoryHeaderTxt", bhHdr, "HISTORY", 19f, TextAlignmentOptions.MidlineLeft, Color.white, FontStyles.Bold);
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

            historyBattlesTabBtn = NotebookUITheme.CreateButton("HistoryBattlesTab", battleHistoryPanel, "Battle History", () =>
            {
                historyShowTreaties = false;
                RefreshHistoryModal();
            }, 14.5f);
            RectTransform hbTabRt = historyBattlesTabBtn.GetComponent<RectTransform>();
            hbTabRt.anchorMin = new Vector2(0.02f, 0.81f);
            hbTabRt.anchorMax = new Vector2(0.49f, 0.88f);
            hbTabRt.offsetMin = Vector2.zero;
            hbTabRt.offsetMax = Vector2.zero;

            historyTreatiesTabBtn = NotebookUITheme.CreateButton("HistoryTreatiesTab", battleHistoryPanel, "Treaty History", () =>
            {
                historyShowTreaties = true;
                RefreshHistoryModal();
            }, 14.5f);
            RectTransform htTabRt = historyTreatiesTabBtn.GetComponent<RectTransform>();
            htTabRt.anchorMin = new Vector2(0.51f, 0.81f);
            htTabRt.anchorMax = new Vector2(0.98f, 0.88f);
            htTabRt.offsetMin = Vector2.zero;
            htTabRt.offsetMax = Vector2.zero;

            battleHistoryContent = CreateScrollList(battleHistoryPanel, new Vector2(0.02f, 0.03f), new Vector2(0.98f, 0.795f));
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
            RefreshHistoryModal();
        }

        private void RefreshHistoryModal()
        {
            battleHistoryHeaderLabel.text = L.T("HISTORY", "TARİHÇE");

            if (historyBattlesTabBtn != null)
            {
                historyBattlesTabBtn.GetComponentInChildren<TextMeshProUGUI>().text = L.T("Battle History", "Savaş Tarihleri");
                historyBattlesTabBtn.GetComponent<Image>().color = !historyShowTreaties ? NotebookUITheme.ButtonSelected : NotebookUITheme.ButtonNormal;
                historyBattlesTabBtn.GetComponentInChildren<TextMeshProUGUI>().color = !historyShowTreaties ? Color.white : NotebookUITheme.InkBlack;
            }
            if (historyTreatiesTabBtn != null)
            {
                historyTreatiesTabBtn.GetComponentInChildren<TextMeshProUGUI>().text = L.T("Treaty History", "Anlaşma Tarihleri");
                historyTreatiesTabBtn.GetComponent<Image>().color = historyShowTreaties ? NotebookUITheme.ButtonSelected : NotebookUITheme.ButtonNormal;
                historyTreatiesTabBtn.GetComponentInChildren<TextMeshProUGUI>().color = historyShowTreaties ? Color.white : NotebookUITheme.InkBlack;
            }

            for (int i = battleHistoryContent.childCount - 1; i >= 0; i--)
            {
                Destroy(battleHistoryContent.GetChild(i).gameObject);
            }

            GamePhaseManager gpm = GamePhaseManager.Instance;
            if (historyShowTreaties)
            {
                if (gpm == null || gpm.TreatyHistory.Count == 0)
                {
                    RectTransform emptyRow = NotebookUITheme.CreatePanel("EmptyTreatyHistory", battleHistoryContent, NotebookUITheme.CardSurface, true);
                    emptyRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 60f;
                    TextMeshProUGUI txt = NotebookUITheme.CreateText("EmptyTxt", emptyRow,
                        L.T("No treaties or wars recorded yet.", "Henüz hiçbir anlaşma veya savaş ilanı kaydedilmedi."), 15f, TextAlignmentOptions.Center);
                    NotebookUITheme.StretchFull(txt.rectTransform, 8f);
                    return;
                }

                for (int i = gpm.TreatyHistory.Count - 1; i >= 0; i--)
                {
                    TreatyHistoryEntry th = gpm.TreatyHistory[i];
                    RectTransform card = NotebookUITheme.CreatePanel($"THist_{i}", battleHistoryContent, NotebookUITheme.CardSurface, true);
                    card.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;
                    string msg = L.CurrentLanguage == GameLanguage.Turkish ? th.summaryTr : th.summaryEn;
                    TextMeshProUGUI txt = NotebookUITheme.CreateText("THistTxt", card, $"<b>{L.T("Day", "Gün")} {th.day}:</b> {msg}", 14.5f, TextAlignmentOptions.MidlineLeft);
                    NotebookUITheme.StretchFull(txt.rectTransform, 8f);
                }
                return;
            }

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

            for (int i = gpm.BattleHistory.Count - 1; i >= 0; i--)
            {
                BattleHistoryEntry e = gpm.BattleHistory[i];
                RectTransform card = NotebookUITheme.CreatePanel($"Hist_{i}", battleHistoryContent, NotebookUITheme.CardSurface, true);
                LayoutElement le = card.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = 98f;

                string atkTag = gpm.GetColoredPlayerName(e.attackerPlayerId);
                string defTag = gpm.GetColoredPlayerName(e.defenderPlayerId);
                string winTag = gpm.GetColoredPlayerName(e.winnerPlayerId);
                string capturedStr = (e.capturedBuildingNames != null && e.capturedBuildingNames.Count > 0)
                    ? string.Join(", ", e.capturedBuildingNames)
                    : L.T("None", "Yok");

                string line =
                    $"<b>{L.T("Day", "Gün")} {e.dayNumber} — {e.regionName} ({e.settlementName})</b>\n" +
                    $"{L.T("Forces", "Güçler")}: {atkTag} ({e.initialAttackerTroops} {L.T("lost", "kayıp")}: {e.attackerLost})  vs  {defTag} ({e.initialDefenderTroops} {L.T("lost", "kayıp")}: {e.defenderLost})\n" +
                    $"{L.T("Winner", "Kazanan")}: <b>{winTag}</b>  |  " +
                    $"{L.T("Loot", "Ganimet")}: {e.lootedResources.wood}W {e.lootedResources.food}F {e.lootedResources.stone}S {e.lootedResources.iron}I {e.lootedResources.gold}G  |  " +
                    $"{L.T("Buildings", "Binalar")}: {capturedStr}";

                TextMeshProUGUI txt = NotebookUITheme.CreateText("HistTxt", card, line, 14f, TextAlignmentOptions.MidlineLeft);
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
                string atkName = gpm != null ? gpm.GetColoredPlayerName(e.attackerPlayerId) : $"P{e.attackerPlayerId + 1}";
                string defName = gpm != null ? gpm.GetColoredPlayerName(e.defenderPlayerId) : $"P{e.defenderPlayerId + 1}";
                string winName = gpm != null ? gpm.GetColoredPlayerName(e.winnerPlayerId) : $"P{e.winnerPlayerId + 1}";
                postBattleHeaderLabel.text = L.T("BATTLE SUMMARY", "SAVAŞ RAPORU");
                sb.AppendLine($"<b>{e.regionName} ({e.settlementName})</b> — {L.T("Day", "Gün")} {e.dayNumber}");
                sb.AppendLine($"{atkName} ({e.initialAttackerTroops}, -{e.attackerLost}) vs {defName} ({e.initialDefenderTroops}, -{e.defenderLost})");
                sb.AppendLine($"<b>{L.T("Winner", "Kazanan")}:</b> {winName}");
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
            string targetName = gpm != null ? gpm.GetColoredPlayerName(targetPlayerId) : $"{L.T("Player", "Oyuncu")} {targetPlayerId + 1}";
            passageUltimatumHeaderLabel.text = L.T("MILITARY ACCESS DENIED", "GEÇİŞ İZNİ REDDEDİLDİ");
            passageUltimatumBodyText.text = L.T(
                $"{targetName} rejected your request for troop passage.\nDeclare war on {targetName} or withdraw?",
                $"{targetName} ordu geçiş izni talebinizi reddetti.\n{targetName} ile savaşa mı girmek istersiniz yoksa vazgeçmek mi?");
            passageDeclareWarLabel.text = L.T("Declare War", "Savaş Aç");
            passageWithdrawLabel.text = L.T("Cancel", "Vazgeç");
            passageUltimatumPanel.gameObject.SetActive(true);
        }

        private void BuildEscMenu()
        {
            Canvas menuCanvas = topBannerCanvas != null ? topBannerCanvas : overlayCanvas;
            escMenuPanel = NotebookUITheme.CreatePanel("EscMenuOverlay", menuCanvas.transform, new Color(0.08f, 0.08f, 0.10f, 0.55f), false, true);
            escMenuPanel.anchorMin = Vector2.zero;
            escMenuPanel.anchorMax = Vector2.one;
            escMenuPanel.offsetMin = Vector2.zero;
            escMenuPanel.offsetMax = Vector2.zero;

            // Ana ESC kutusu
            escMainBox = NotebookUITheme.CreatePanel("EscMainBox", escMenuPanel, NotebookUITheme.PaperWhite, true, true);
            escMainBox.anchorMin = new Vector2(0.36f, 0.25f);
            escMainBox.anchorMax = new Vector2(0.64f, 0.75f);
            escMainBox.offsetMin = Vector2.zero;
            escMainBox.offsetMax = Vector2.zero;

            TextMeshProUGUI title = NotebookUITheme.CreateText("EscTitle", escMainBox, L.T("GAME MENU", "OYUN MENÜSÜ"), 22f, TextAlignmentOptions.Center, NotebookUITheme.InkBlack, FontStyles.Bold);
            title.rectTransform.anchorMin = new Vector2(0.06f, 0.80f);
            title.rectTransform.anchorMax = new Vector2(0.94f, 0.94f);
            title.rectTransform.offsetMin = Vector2.zero;
            title.rectTransform.offsetMax = Vector2.zero;

            Button resumeBtn = NotebookUITheme.CreateButton("EscResumeBtn", escMainBox, L.T("Resume", "Devam Et"), () => ToggleEscMenu(false), 16f, NotebookUITheme.ButtonSelected, Color.white);
            RectTransform rRt = resumeBtn.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.12f, 0.62f);
            rRt.anchorMax = new Vector2(0.88f, 0.75f);
            rRt.offsetMin = Vector2.zero;
            rRt.offsetMax = Vector2.zero;

            Button settingsBtn = NotebookUITheme.CreateButton("EscSettingsBtn", escMainBox, L.T("Settings", "Ayarlar"), () =>
            {
                escMainBox.gameObject.SetActive(false);
                escSettingsBox.gameObject.SetActive(true);
                RefreshEscMenuTexts();
            }, 16f);
            RectTransform sRt = settingsBtn.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.12f, 0.45f);
            sRt.anchorMax = new Vector2(0.88f, 0.58f);
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;

            Button aboutBtn = NotebookUITheme.CreateButton("EscAboutBtn", escMainBox, L.T("About", "Hakkında"), () =>
            {
                escMainBox.gameObject.SetActive(false);
                escAboutBox.gameObject.SetActive(true);
                RefreshEscMenuTexts();
            }, 16f);
            RectTransform aRt = aboutBtn.GetComponent<RectTransform>();
            aRt.anchorMin = new Vector2(0.12f, 0.28f);
            aRt.anchorMax = new Vector2(0.88f, 0.41f);
            aRt.offsetMin = Vector2.zero;
            aRt.offsetMax = Vector2.zero;

            Button exitBtn = NotebookUITheme.CreateButton("EscExitBtn", escMainBox, L.T("Exit to Menu", "Ana Menüye Dön / Çıkış"), () =>
            {
                if (OnlineSessionManager.Instance != null)
                {
                    _ = OnlineSessionManager.Instance.LeaveRoomAsync();
                }
                SceneManager.LoadScene("MainManu");
            }, 15f, new Color(0.65f, 0.16f, 0.16f, 1f), Color.white);
            RectTransform eRt = exitBtn.GetComponent<RectTransform>();
            eRt.anchorMin = new Vector2(0.12f, 0.09f);
            eRt.anchorMax = new Vector2(0.88f, 0.22f);
            eRt.offsetMin = Vector2.zero;
            eRt.offsetMax = Vector2.zero;

            // Ayarlar kutusu (Sol: Ses/Müzik/Dil, Sağ: Tuş Rehberi)
            escSettingsBox = NotebookUITheme.CreatePanel("EscSettingsBox", escMenuPanel, NotebookUITheme.PaperWhite, true, true);
            escSettingsBox.anchorMin = new Vector2(0.18f, 0.16f);
            escSettingsBox.anchorMax = new Vector2(0.82f, 0.84f);
            escSettingsBox.offsetMin = Vector2.zero;
            escSettingsBox.offsetMax = Vector2.zero;

            TextMeshProUGUI sTitle = NotebookUITheme.CreateText("EscSetTitle", escSettingsBox, L.T("SETTINGS & CONTROLS", "AYARLAR VE TUŞLAR"), 21f, TextAlignmentOptions.Center, NotebookUITheme.InkBlack, FontStyles.Bold);
            sTitle.rectTransform.anchorMin = new Vector2(0.04f, 0.86f);
            sTitle.rectTransform.anchorMax = new Vector2(0.96f, 0.96f);
            sTitle.rectTransform.offsetMin = Vector2.zero;
            sTitle.rectTransform.offsetMax = Vector2.zero;

            float initMusic = BackgroundMusic.Instance != null ? BackgroundMusic.Instance.Volume : 0.6f;
            escMusicLabel = NotebookUITheme.CreateText("EscMusicLbl", escSettingsBox, "", 15f, TextAlignmentOptions.MidlineLeft, style: FontStyles.Bold);
            escMusicLabel.rectTransform.anchorMin = new Vector2(0.05f, 0.74f);
            escMusicLabel.rectTransform.anchorMax = new Vector2(0.49f, 0.82f);
            escMusicLabel.rectTransform.offsetMin = Vector2.zero;
            escMusicLabel.rectTransform.offsetMax = Vector2.zero;

            escMusicSlider = NotebookUITheme.CreateSlider("EscMusicSlider", escSettingsBox, 0f, 1f, initMusic, val =>
            {
                BackgroundMusic.Instance?.SetVolume(val);
                RefreshEscMenuTexts();
            });
            RectTransform msRt = escMusicSlider.GetComponent<RectTransform>();
            msRt.anchorMin = new Vector2(0.05f, 0.65f);
            msRt.anchorMax = new Vector2(0.49f, 0.72f);
            msRt.offsetMin = Vector2.zero;
            msRt.offsetMax = Vector2.zero;

            float initSfx = NotebookSoundFX.Volume;
            escSfxLabel = NotebookUITheme.CreateText("EscSfxLbl", escSettingsBox, "", 15f, TextAlignmentOptions.MidlineLeft, style: FontStyles.Bold);
            escSfxLabel.rectTransform.anchorMin = new Vector2(0.05f, 0.53f);
            escSfxLabel.rectTransform.anchorMax = new Vector2(0.49f, 0.61f);
            escSfxLabel.rectTransform.offsetMin = Vector2.zero;
            escSfxLabel.rectTransform.offsetMax = Vector2.zero;

            escSfxSlider = NotebookUITheme.CreateSlider("EscSfxSlider", escSettingsBox, 0f, 1f, initSfx, val =>
            {
                NotebookSoundFX.SetVolume(val);
                RefreshEscMenuTexts();
            });
            RectTransform ssRt = escSfxSlider.GetComponent<RectTransform>();
            ssRt.anchorMin = new Vector2(0.05f, 0.44f);
            ssRt.anchorMax = new Vector2(0.49f, 0.51f);
            ssRt.offsetMin = Vector2.zero;
            ssRt.offsetMax = Vector2.zero;

            escLangLabel = NotebookUITheme.CreateText("EscLangLbl", escSettingsBox, "", 15f, TextAlignmentOptions.MidlineLeft, style: FontStyles.Bold);
            escLangLabel.rectTransform.anchorMin = new Vector2(0.05f, 0.32f);
            escLangLabel.rectTransform.anchorMax = new Vector2(0.49f, 0.40f);
            escLangLabel.rectTransform.offsetMin = Vector2.zero;
            escLangLabel.rectTransform.offsetMax = Vector2.zero;

            GameLanguage[] langs =
            {
                GameLanguage.Turkish, GameLanguage.English, GameLanguage.Spanish, GameLanguage.LatinAmericanSpanish,
                GameLanguage.Portuguese, GameLanguage.BrazilianPortuguese, GameLanguage.Korean, GameLanguage.Japanese
            };
            string[] langNames = { "TR", "EN", "ES", "ES-LA", "PT", "PT-BR", "KO", "JA" };
            for (int i = 0; i < langs.Length; i++)
            {
                GameLanguage captured = langs[i];
                Button lb = NotebookUITheme.CreateButton($"EscLang_{langNames[i]}", escSettingsBox, langNames[i], () =>
                {
                    L.SetLanguage(captured);
                    RefreshEscMenuTexts();
                }, 12.5f);
                RectTransform lrt = lb.GetComponent<RectTransform>();
                int row = i / 4;
                int col = i % 4;
                float x0 = 0.05f + col * 0.112f;
                float y0 = row == 0 ? 0.24f : 0.14f;
                lrt.anchorMin = new Vector2(x0, y0);
                lrt.anchorMax = new Vector2(x0 + 0.104f, y0 + 0.085f);
                lrt.offsetMin = Vector2.zero;
                lrt.offsetMax = Vector2.zero;
            }

            RectTransform escCtrlBox = NotebookUITheme.CreatePanel("EscControlsBox", escSettingsBox, NotebookUITheme.CardSurface, true);
            escCtrlBox.anchorMin = new Vector2(0.52f, 0.20f);
            escCtrlBox.anchorMax = new Vector2(0.95f, 0.82f);
            escCtrlBox.offsetMin = Vector2.zero;
            escCtrlBox.offsetMax = Vector2.zero;

            escControlsText = NotebookUITheme.CreateText("EscCtrlTxt", escCtrlBox, "", 13.5f, TextAlignmentOptions.TopLeft);
            NotebookUITheme.StretchFull(escControlsText.rectTransform, 10f);

            Button setBackBtn = NotebookUITheme.CreateButton("EscSetBackBtn", escSettingsBox, L.T("Back", "Geri"), () =>
            {
                escSettingsBox.gameObject.SetActive(false);
                escMainBox.gameObject.SetActive(true);
            }, 15f);
            RectTransform sbRt = setBackBtn.GetComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(0.35f, 0.05f);
            sbRt.anchorMax = new Vector2(0.65f, 0.14f);
            sbRt.offsetMin = Vector2.zero;
            sbRt.offsetMax = Vector2.zero;
            escSettingsBox.gameObject.SetActive(false);

            // Hakkında kutusu
            escAboutBox = NotebookUITheme.CreatePanel("EscAboutBox", escMenuPanel, NotebookUITheme.PaperWhite, true, true);
            escAboutBox.anchorMin = new Vector2(0.30f, 0.24f);
            escAboutBox.anchorMax = new Vector2(0.70f, 0.76f);
            escAboutBox.offsetMin = Vector2.zero;
            escAboutBox.offsetMax = Vector2.zero;

            TextMeshProUGUI abTitle = NotebookUITheme.CreateText("EscAboutTitle", escAboutBox, L.T("ABOUT", "HAKKINDA"), 21f, TextAlignmentOptions.Center, NotebookUITheme.InkBlack, FontStyles.Bold);
            abTitle.rectTransform.anchorMin = new Vector2(0.06f, 0.82f);
            abTitle.rectTransform.anchorMax = new Vector2(0.94f, 0.94f);
            abTitle.rectTransform.offsetMin = Vector2.zero;
            abTitle.rectTransform.offsetMax = Vector2.zero;

            escAboutText = NotebookUITheme.CreateText("EscAboutBody", escAboutBox, "", 14.5f, TextAlignmentOptions.TopLeft);
            escAboutText.rectTransform.anchorMin = new Vector2(0.07f, 0.20f);
            escAboutText.rectTransform.anchorMax = new Vector2(0.93f, 0.79f);
            escAboutText.rectTransform.offsetMin = Vector2.zero;
            escAboutText.rectTransform.offsetMax = Vector2.zero;

            Button abBackBtn = NotebookUITheme.CreateButton("EscAbBackBtn", escAboutBox, L.T("Back", "Geri"), () =>
            {
                escAboutBox.gameObject.SetActive(false);
                escMainBox.gameObject.SetActive(true);
            }, 15f);
            RectTransform abbRt = abBackBtn.GetComponent<RectTransform>();
            abbRt.anchorMin = new Vector2(0.28f, 0.06f);
            abbRt.anchorMax = new Vector2(0.72f, 0.16f);
            abbRt.offsetMin = Vector2.zero;
            abbRt.offsetMax = Vector2.zero;
            escAboutBox.gameObject.SetActive(false);

            escMenuPanel.gameObject.SetActive(false);
        }

        private void ToggleEscMenu(bool? forceState = null)
        {
            if (escMenuPanel == null) return;
            bool next = forceState ?? !escMenuPanel.gameObject.activeSelf;
            escMenuPanel.gameObject.SetActive(next);
            if (next)
            {
                escMainBox.gameObject.SetActive(true);
                escSettingsBox.gameObject.SetActive(false);
                escAboutBox.gameObject.SetActive(false);
                RefreshEscMenuTexts();
                escMenuPanel.SetAsLastSibling();
            }
        }

        private void RefreshEscMenuTexts()
        {
            if (escMusicLabel != null)
            {
                int mv = Mathf.RoundToInt((BackgroundMusic.Instance != null ? BackgroundMusic.Instance.Volume : 0.6f) * 100f);
                escMusicLabel.text = L.T($"Music Volume: {mv}%", $"Müzik Sesi: %{mv}");
            }
            if (escSfxLabel != null)
            {
                int sv = Mathf.RoundToInt(NotebookSoundFX.Volume * 100f);
                escSfxLabel.text = L.T($"SFX Volume: {sv}%", $"Efekt Sesi: %{sv}");
            }
            if (escLangLabel != null)
            {
                escLangLabel.text = L.T("Language:", "Dil Seçimi:");
            }
            if (escControlsText != null)
            {
                escControlsText.text = L.T(
                    "<b>CONTROLS</b>\n" +
                    "• <b>W/A/S/D</b> or Arrows: Move camera\n" +
                    "• <b>Mouse Wheel</b>: Zoom in / out\n" +
                    "• <b>Right/Middle Drag</b>: Pan map\n" +
                    "• <b>Left Click / Double</b>: Select / Open or Demolish\n" +
                    "• <b>R</b>: Rotate Harbor or Bridge\n" +
                    "• <b>Enter</b>: Open chat / history / send\n" +
                    "• <b>Tab</b>: Switch chat channel\n" +
                    "• <b>Esc</b>: Menu / Cancel",
                    "<b>TUŞLAR VE KONTROLLER</b>\n" +
                    "• <b>W/A/S/D</b> veya Oklar: Kamera hareketi\n" +
                    "• <b>Fare Tekerleği</b>: Yakınlaş / Uzaklaş\n" +
                    "• <b>Sağ/Orta Sürükle</b>: Haritayı kaydır\n" +
                    "• <b>Sol / Çift Tık</b>: Seç / İç görünüm veya Duvar yık\n" +
                    "• <b>R</b>: Liman / Köprü döndür\n" +
                    "• <b>Enter</b>: Sohbeti aç / geçmiş / gönder\n" +
                    "• <b>Tab</b>: Sohbet kanalı değiştir\n" +
                    "• <b>Esc</b>: Menü / İptal");
            }
            if (escAboutText != null)
            {
                escAboutText.text = L.T(
                    "<b>Conqueror Of Dimension</b>\nTurn-based strategy on graph paper.\n\n• Claim regions and establish settlements.\n• Build economy, recruit armies and militias.\n• Siege enemy walls and conquer settlements one by one.",
                    "<b>Conqueror Of Dimension</b>\nKareli defter üzerinde sıra tabanlı strateji oyunu.\n\n• Bölgeleri fethedin ve yerleşkeler kurun.\n• Ekonomiyi güçlendirin, ordular ve milisler yetiştirin.\n• Düşman surlarını yıkın ve yerleşkeleri tek tek kuşatıp ele geçirin.");
            }
        }
    }
}
