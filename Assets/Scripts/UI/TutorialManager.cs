using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ConquerorOfDimension.Data;
using ConquerorOfDimension.Managers;
using ConquerorOfDimension.Simulation;
using ConquerorOfDimension.Visuals;

namespace ConquerorOfDimension.UI
{
    /// <summary>
    /// 2 bölgeli öğretici (Tutorial) modunu adım adım ok ve açıklama kutusu ile yönetir.
    /// Bot rakibin bölge seçimi, 1 sn arayla yerleşke kurulumu, ordusunu hazırlaması ve otomatik hazır vermesini kontrol eder.
    /// </summary>
    public class TutorialManager : MonoBehaviour
    {
        public static TutorialManager Instance { get; private set; }

        private enum Step
        {
            Intro,
            DraftSelect,
            PlaceCapital,
            PlaceVillage,
            BotPlacing,
            TopWood,
            TopFood,
            TopStone,
            TopIron,
            TopGold,
            SelectCapital,
            LeftSettlements,
            LeftDemolish,
            RightEconomyOpen,
            RightEconomyOverview,
            BuildEconomyTask,
            PressReady1,
            ExplainWorkersCap,
            BuildHouseTask,
            OpenInteriorTask,
            ExplainPolitical,
            ExplainMilitary,
            ExplainDiplomacy,
            GrantAndTrainTask,
            ExplainArmyFormation,
            ArmyWarViewTask,
            ExplainHistoryTask,
            PressReadyBattle,
            WaitingBattleEnd,
            Done
        }

        private Step step = Step.Intro;
        private bool botDraftScheduled = false;
        private bool botPlacementRunning = false;
        private bool botArmySpawned = false;
        private bool resourcesGranted1500 = false;
        private int initialDayWhenReady1 = 1;
        private int initialDayWhenBattleReady = 1;
        private int houseCountBaseline = 0;

        private Canvas tutCanvas;
        private RectTransform cardRt;
        private TextMeshProUGUI titleText;
        private TextMeshProUGUI bodyText;
        private Button nextButton;
        private TextMeshProUGUI nextButtonLabel;
        private RectTransform arrowRt;
        private TextMeshProUGUI arrowText;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            BuildTutorialUI();
            EnterStep(Step.Intro);
        }

        private void BuildTutorialUI()
        {
            tutCanvas = NotebookUITheme.EnsureOverlayCanvas("TutorialOverlayCanvas", 92);

            // Orta / üst-orta açıklama kartı (raycast sadece kartın kendisinde; haritayı ve butonları kilitlemez)
            cardRt = NotebookUITheme.CreatePanel("TutorialCard", tutCanvas.transform, new Color(0.97f, 0.94f, 0.86f, 0.97f), true, true);
            cardRt.anchorMin = new Vector2(0.27f, 0.64f);
            cardRt.anchorMax = new Vector2(0.73f, 0.87f);
            cardRt.offsetMin = Vector2.zero;
            cardRt.offsetMax = Vector2.zero;

            RectTransform hdr = NotebookUITheme.CreatePanel("TutHdr", cardRt, new Color(0.18f, 0.38f, 0.22f, 1f), false);
            hdr.anchorMin = new Vector2(0.02f, 0.78f);
            hdr.anchorMax = new Vector2(0.98f, 0.96f);
            hdr.offsetMin = Vector2.zero;
            hdr.offsetMax = Vector2.zero;

            titleText = NotebookUITheme.CreateText("TutTitle", hdr, "", 16.5f, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
            titleText.rectTransform.anchorMin = new Vector2(0.02f, 0.04f);
            titleText.rectTransform.anchorMax = new Vector2(0.90f, 0.96f);
            titleText.rectTransform.offsetMin = Vector2.zero;
            titleText.rectTransform.offsetMax = Vector2.zero;

            Button closeBtn = NotebookUITheme.CreateButton("TutCloseBtn", hdr, "X", () =>
            {
                if (cardRt != null) cardRt.gameObject.SetActive(false);
            }, 13.5f, new Color(0.66f, 0.16f, 0.16f, 1f), Color.white);
            RectTransform cRt = closeBtn.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.91f, 0.10f);
            cRt.anchorMax = new Vector2(0.99f, 0.90f);
            cRt.offsetMin = Vector2.zero;
            cRt.offsetMax = Vector2.zero;

            bodyText = NotebookUITheme.CreateText("TutBody", cardRt, "", 14.5f, TextAlignmentOptions.Center, NotebookUITheme.InkBlack, FontStyles.Normal);
            bodyText.rectTransform.anchorMin = new Vector2(0.04f, 0.25f);
            bodyText.rectTransform.anchorMax = new Vector2(0.96f, 0.76f);
            bodyText.rectTransform.offsetMin = Vector2.zero;
            bodyText.rectTransform.offsetMax = Vector2.zero;

            nextButton = NotebookUITheme.CreateButton("TutNextBtn", cardRt, L.T("Continue", "Devam"), OnNextClicked, 14f,
                NotebookUITheme.ButtonSelected, Color.white);
            nextButtonLabel = nextButton.GetComponentInChildren<TextMeshProUGUI>();
            RectTransform nRt = nextButton.GetComponent<RectTransform>();
            nRt.anchorMin = new Vector2(0.32f, 0.04f);
            nRt.anchorMax = new Vector2(0.68f, 0.22f);
            nRt.offsetMin = Vector2.zero;
            nRt.offsetMax = Vector2.zero;

            // Hedefi gösteren büyük animasyonlu ok
            GameObject arrowGo = new GameObject("TutorialArrow", typeof(RectTransform));
            arrowRt = arrowGo.GetComponent<RectTransform>();
            arrowRt.SetParent(tutCanvas.transform, false);
            arrowRt.sizeDelta = new Vector2(72f, 72f);

            arrowText = NotebookUITheme.CreateText("ArrowTxt", arrowRt, "▼", 48f, TextAlignmentOptions.Center, new Color(0.84f, 0.16f, 0.12f, 1f), FontStyles.Bold);
            NotebookUITheme.StretchFull(arrowText.rectTransform, 0f);
            arrowRt.gameObject.SetActive(false);
        }

        private void Update()
        {
            GamePhaseManager gpm = GamePhaseManager.Instance;
            if (gpm == null || step == Step.Done) return;

            if (gpm.CurrentPhase == GamePhase.GameOver || VictoryScreenUI.IsOpen)
            {
                step = Step.Done;
                if (cardRt != null) cardRt.gameObject.SetActive(false);
                if (arrowRt != null) arrowRt.gameObject.SetActive(false);
                return;
            }

            // Ok sallanma animasyonu
            UpdateArrowTarget();

            // Bot otomatik işlemleri ve oyuncu görev ilerleyişi
            PlayerState local = gpm.GetPlayer(0);
            PlayerState bot = gpm.GetPlayer(1);

            switch (step)
            {
                case Step.DraftSelect:
                    if (DraftManager.Instance != null && !DraftManager.Instance.IsDraftFinished)
                    {
                        if (DraftManager.Instance.CurrentTurnPlayerID == 1 && !botDraftScheduled)
                        {
                            botDraftScheduled = true;
                            StartCoroutine(BotDraftPickRoutine());
                        }
                    }
                    else if (gpm.CurrentPhase == GamePhase.InitialPlacement)
                    {
                        EnterStep(Step.PlaceCapital);
                    }
                    break;

                case Step.PlaceCapital:
                    if (gpm.CurrentPhase == GamePhase.InitialPlacement &&
                        gpm.InitialPlacementPlayerId == 0 &&
                        gpm.CurrentRequiredInitialSettlement == SettlementType.Village)
                    {
                        EnterStep(Step.PlaceVillage);
                    }
                    break;

                case Step.PlaceVillage:
                    if (gpm.CurrentPhase == GamePhase.InitialPlacement && gpm.InitialPlacementPlayerId == 1)
                    {
                        EnterStep(Step.BotPlacing);
                        if (!botPlacementRunning) StartCoroutine(BotInitialPlacementRoutine());
                    }
                    else if (gpm.CurrentPhase == GamePhase.Planning)
                    {
                        EnsureBotArmySpawned();
                        EnterStep(Step.TopWood);
                    }
                    break;

                case Step.BotPlacing:
                    if (gpm.CurrentPhase == GamePhase.Planning && !botPlacementRunning)
                    {
                        EnsureBotArmySpawned();
                        EnterStep(Step.TopWood);
                    }
                    break;

                case Step.SelectCapital:
                    if (RegionGridUIManager.Instance != null &&
                        RegionGridUIManager.Instance.SelectedSettlement != null &&
                        RegionGridUIManager.Instance.SelectedSettlement.ownerPlayerId == 0)
                    {
                        EnterStep(Step.LeftSettlements);
                    }
                    break;

                case Step.RightEconomyOpen:
                    if (RegionGridUIManager.Instance != null && RegionGridUIManager.Instance.ActiveCategoryId == "Economy")
                    {
                        EnterStep(Step.RightEconomyOverview);
                    }
                    break;

                case Step.BuildEconomyTask:
                    if (local != null)
                    {
                        int lc = CountBuildingInEmpire(local, "lumber_camp");
                        int bg = CountBuildingInEmpire(local, "berry_gatherer");
                        int ir = CountBuildingInEmpire(local, "iron_smelter");

                        bodyText.text = L.T(
                            $"Build in your Capital:\n• Lumber Camp: {lc}/1\n• Berry Gatherer: {bg}/2\n• Iron Smelter: {ir}/1",
                            $"Başkentine inşa et:\n• Oduncu Kampı: {lc}/1\n• Yemiş Toplayıcısı: {bg}/2\n• Demir Ocağı: {ir}/1");

                        if (lc >= 1 && bg >= 2 && ir >= 1)
                        {
                            initialDayWhenReady1 = gpm.CurrentDay;
                            EnterStep(Step.PressReady1);
                        }
                    }
                    break;

                case Step.PressReady1:
                    if (local != null && bot != null && local.isReady && !bot.isReady)
                    {
                        gpm.ExecuteSetPlayerReadyAuthoritative(1, true);
                    }
                    if (gpm.CurrentDay > initialDayWhenReady1)
                    {
                        EnterStep(Step.ExplainWorkersCap);
                    }
                    break;

                case Step.BuildHouseTask:
                    if (local != null)
                    {
                        int nowHouses = CountBuildingInEmpire(local, "house");
                        if (nowHouses > houseCountBaseline)
                        {
                            EnterStep(Step.OpenInteriorTask);
                        }
                    }
                    break;

                case Step.OpenInteriorTask:
                    if (SettlementInteriorViewUI.IsOpen)
                    {
                        EnterStep(Step.ExplainPolitical);
                    }
                    break;

                case Step.GrantAndTrainTask:
                    if (local != null)
                    {
                        int shields = CountUnitInEmpire(local, "shield_soldier");
                        int archers = CountUnitInEmpire(local, "archer");

                        bodyText.text = L.T(
                            $"We gave you +1500 of every resource!\nBuild Infantry & Archery Barracks, then train:\n• Shieldbearer: {shields}/20\n• Archer: {archers}/20",
                            $"Sana her kaynaktan +1500 verildi!\nYaya Kışlası ve Okçu Kışlası kur, ardından üret:\n• Kalkanlı Asker: {shields}/20\n• Okçu: {archers}/20");

                        if (shields >= 20 && archers >= 20)
                        {
                            EnterStep(Step.ExplainArmyFormation);
                        }
                    }
                    break;

                case Step.ArmyWarViewTask:
                    if (local != null && bot != null)
                    {
                        ClampTutorialMarchDaysToOne(local);
                        bool atWar = local.IsAtWarWith(bot);
                        bool marching = HasMarchingArmy(local);
                        bodyText.text = L.T(
                            $"Open Army > War, click 'View on Map', declare war ({(atWar ? "DONE" : "TODO")}), and attack the Bot's region ({(marching ? "DONE" : "TODO")}).",
                            $"Ordu > Savaş bölümünü aç, 'Haritada Göster' de, Bot'a savaş aç ({(atWar ? "TAMAM" : "BEKLİYOR")}) ve ordunu Bot'un bölgesine gönder ({(marching ? "TAMAM" : "BEKLİYOR")}).");

                        if (atWar && marching)
                        {
                            EnterStep(Step.ExplainHistoryTask);
                        }
                    }
                    break;

                case Step.ExplainHistoryTask:
                    if (local != null) ClampTutorialMarchDaysToOne(local);
                    if (GameHUDController.Instance != null && GameHUDController.Instance.IsHistoryModalOpen)
                    {
                        nextButton.gameObject.SetActive(true);
                    }
                    break;

                case Step.PressReadyBattle:
                    if (local != null) ClampTutorialMarchDaysToOne(local);
                    if (local != null && bot != null && local.isReady && !bot.isReady)
                    {
                        EnsureBotArmySpawned();
                        gpm.ExecuteSetPlayerReadyAuthoritative(1, true);
                    }
                    if (gpm.CurrentPhase == GamePhase.BattleResolution || gpm.CurrentDay > initialDayWhenBattleReady)
                    {
                        EnterStep(Step.WaitingBattleEnd);
                    }
                    break;
            }
        }

        private void OnNextClicked()
        {
            GamePhaseManager gpm = GamePhaseManager.Instance;
            switch (step)
            {
                case Step.Intro:
                    EnterStep(Step.DraftSelect);
                    break;
                case Step.TopWood: EnterStep(Step.TopFood); break;
                case Step.TopFood: EnterStep(Step.TopStone); break;
                case Step.TopStone: EnterStep(Step.TopIron); break;
                case Step.TopIron: EnterStep(Step.TopGold); break;
                case Step.TopGold: EnterStep(Step.SelectCapital); break;
                case Step.LeftSettlements: EnterStep(Step.LeftDemolish); break;
                case Step.LeftDemolish: EnterStep(Step.RightEconomyOpen); break;
                case Step.RightEconomyOverview: EnterStep(Step.BuildEconomyTask); break;
                case Step.ExplainWorkersCap:
                    PlayerState lp = gpm != null ? gpm.GetPlayer(0) : null;
                    houseCountBaseline = lp != null ? CountBuildingInEmpire(lp, "house") : 0;
                    EnterStep(Step.BuildHouseTask);
                    break;
                case Step.OpenInteriorTask:
                    EnterStep(Step.ExplainPolitical);
                    break;
                case Step.ExplainPolitical: EnterStep(Step.ExplainMilitary); break;
                case Step.ExplainMilitary: EnterStep(Step.ExplainDiplomacy); break;
                case Step.ExplainDiplomacy: EnterStep(Step.GrantAndTrainTask); break;
                case Step.ExplainArmyFormation: EnterStep(Step.ArmyWarViewTask); break;
                case Step.ExplainHistoryTask:
                    initialDayWhenBattleReady = gpm != null ? gpm.CurrentDay : 1;
                    EnterStep(Step.PressReadyBattle);
                    break;
            }
        }

        private void EnterStep(Step next)
        {
            step = next;
            if (cardRt != null) cardRt.gameObject.SetActive(true);
            GamePhaseManager gpm = GamePhaseManager.Instance;
            bool showNext = false;
            SetCardPosition(0.27f, 0.64f, 0.73f, 0.87f);

            switch (step)
            {
                case Step.Intro:
                    titleText.text = L.T("TUTORIAL STARTED", "ÖĞRETİCİ BAŞLADI");
                    bodyText.text = L.T(
                        "Welcome to Conqueror Of Dimension!\nThis guided 2-region match will teach you every core mechanic step by step.",
                        "Conqueror Of Dimension'a hoş geldin!\nBu 2 bölgeli öğretici maçta oyunun tüm temel mekaniklerini adım adım öğreneceksin.");
                    showNext = true;
                    GameHUDController.Instance?.ShowToastBanner(L.T("TUTORIAL STARTED!", "ÖĞRETİCİ BAŞLADI!"), new Color(0.18f, 0.38f, 0.22f, 0.96f), 2.5f);
                    break;

                case Step.DraftSelect:
                    titleText.text = L.T("Step 1: Select a Region", "Adım 1: Bir Bölge Seç");
                    bodyText.text = L.T(
                        "Click one of the two regions on the map to claim it. The Bot will take the remaining region automatically.",
                        "Haritadaki iki bölgeden birine tıklayarak seç. Kalan bölgeyi Bot rakibin otomatik seçecek.");
                    break;

                case Step.PlaceCapital:
                    titleText.text = L.T("Step 2: Place Your Capital", "Adım 2: Başkentini Yerleştir");
                    bodyText.text = L.T(
                        "Click inside your region to place your Capital (2x2, 65 building slots, starts with 2 Houses).",
                        "Bölgenin içine tıklayarak Başkentini yerleştir (2x2, 65 bina kapasitesi, 2 hazır Ev ile başlar).");
                    break;

                case Step.PlaceVillage:
                    titleText.text = L.T("Step 3: Place Your Village", "Adım 3: Köyünü Yerleştir");
                    bodyText.text = L.T(
                        "Now click inside your region to place your Village (2x2, 20 building slots).",
                        "Şimdi bölgenin içine tıklayarak Köyünü yerleştir (2x2, 20 bina kapasitesi).");
                    break;

                case Step.BotPlacing:
                    titleText.text = L.T("Bot Placing Settlements...", "Bot Yerleşkelerini Yerleştiriyor...");
                    bodyText.text = L.T(
                        "Your Bot opponent is placing its Capital and Village (1 second apart).",
                        "Bot rakibin kendi Başkent ve Köyünü 1 saniye arayla yerleştiriyor...");
                    break;

                case Step.TopWood:
                    titleText.text = L.T("Top Bar: Wood", "Üst Bar: Odun");
                    bodyText.text = L.T(
                        "Your current Wood amount and daily Wood income (+X) are shown here. Wood is used for almost every building and wall.",
                        "Odun miktarın ve günlük üretim miktarın (+X) burada gösteriliyor. Neredeyse her bina ve duvar için odun gerekir.");
                    showNext = true;
                    break;

                case Step.TopFood:
                    titleText.text = L.T("Top Bar: Food (Warning!)", "Üst Bar: Yemek (Dikkat!)");
                    bodyText.text = L.T(
                        "Your Food amount and daily Food income are shown here.\nCAREFUL: Workers and soldiers eat Food every day — if income is too low, Food can drop below zero (-).",
                        "Yemek miktarın ve günlük üretim miktarın burada gösteriliyor.\nDİKKAT: İşçiler ve askerler her gün yemek yer; üretim yetersiz kalırsa yemek eksiye (-) düşebilir!");
                    showNext = true;
                    break;

                case Step.TopStone:
                    titleText.text = L.T("Top Bar: Stone", "Üst Bar: Taş");
                    bodyText.text = L.T(
                        "Your Stone amount and daily Stone income are shown here. Used for Cities, Fortresses, Stone Walls, and advanced buildings.",
                        "Taş miktarın ve günlük taş üretimin burada gösteriliyor. Şehir, Kale, Taş Sur ve gelişmiş binalar için kullanılır.");
                    showNext = true;
                    break;

                case Step.TopIron:
                    titleText.text = L.T("Top Bar: Iron", "Üst Bar: Demir");
                    bodyText.text = L.T(
                        "Your Iron amount and daily Iron income are shown here. Essential for soldiers, siege machines, and warships.",
                        "Demir miktarın ve günlük demir üretimin burada gösteriliyor. Askerler, kuşatma makineleri ve savaş gemileri için şarttır.");
                    showNext = true;
                    break;

                case Step.TopGold:
                    titleText.text = L.T("Top Bar: Gold", "Üst Bar: Altın");
                    bodyText.text = L.T(
                        "Your Gold amount and daily Gold income are shown here. Used for Guilds, Commanders, Captains, and elite troops.",
                        "Altın miktarın ve günlük altın üretimin burada gösteriliyor. Localar, Komutanlar, Kaptanlar ve seçkin birlikler için kullanılır.");
                    showNext = true;
                    break;

                case Step.SelectCapital:
                    titleText.text = L.T("Left Menu: Select Capital", "Sol Menü: Başkentini Seç");
                    bodyText.text = L.T(
                        "Click on your Capital on the map or from the left panel list to inspect it.",
                        "Haritadan veya soldaki listeden Başkentini seç.");
                    break;

                case Step.LeftSettlements:
                    SetCardPosition(0.28f, 0.44f, 0.72f, 0.72f);
                    titleText.text = L.T("Left Menu: New Settlements", "Sol Menü: Yeni Yerleşkeler");
                    bodyText.text = L.T(
                        "These top-left icons let you construct new settlements on your region:\n• Village (20 cap) & Town (35 cap): affordable expansion.\n• City (50 cap): large economic center & Militia source.\n• Fortress (10 cap): defensive outpost & Militia.\n• Harbor (10 cap, coast): unlocks ships & +18 ship slots.",
                        "Sol üstteki bu simgelerden yeni yerleşke kurabilirsin:\n• Köy (20 kap.) ve Kasaba (35 kap.): uygun maliyetli büyüme.\n• Şehir (50 kap.): büyük merkez ve Milis üretimi.\n• Kale (10 kap.): savunma noktası ve Milis.\n• Liman (10 kap., kıyı): gemi üretimi ve +18 gemi kapasitesi.");
                    showNext = true;
                    break;

                case Step.LeftDemolish:
                    SetCardPosition(0.28f, 0.44f, 0.72f, 0.70f);
                    titleText.text = L.T("Left Menu: Deleting Buildings", "Sol Menü: Bina Silme");
                    bodyText.text = L.T(
                        "If you built something by mistake, select it in the left list, click the (X) button next to it and confirm.\nYou will be refunded HALF of the resources you spent!",
                        "Yanlışlıkla bir bina inşa ettiysen sol alttaki listeden o binayı seçip yanındaki (X) çarpıya bas ve onayla.\nHarcadığın kaynağın YARISI sana iade edilir!");
                    showNext = true;
                    break;

                case Step.RightEconomyOpen:
                    titleText.text = L.T("Right Menu: Economy", "Sağ Menü: Ekonomi");
                    bodyText.text = L.T(
                        "Now let's explore the right command menu! Click the 'Economy' button on the right.",
                        "Şimdi sağdaki menüye geçelim! Sağ taraftaki 'Ekonomi' butonuna tıkla.");
                    break;

                case Step.RightEconomyOverview:
                    SetCardPosition(0.26f, 0.08f, 0.74f, 0.27f);
                    titleText.text = L.T("Economy Production Buildings", "Ekonomi Üretim Yerleri");
                    bodyText.text = L.T(
                        "Inside Economy you'll find 5 tabs: Wood, Stone, Iron, Food, Gold.\nEach building produces daily income and requires workers from your settlement.",
                        "Ekonomi altında 5 sekme var: Odun, Taş, Demir, Yemek, Altın.\nHer bina yerleşkenden işçi kullanarak günlük kaynak üretir.");
                    showNext = true;
                    break;

                case Step.BuildEconomyTask:
                    SetCardPosition(0.26f, 0.06f, 0.74f, 0.28f);
                    if (gpm != null)
                    {
                        gpm.GrantBonusResources(0, new ResourceBundle(100, 0, 50, 0, 0));
                    }
                    titleText.text = L.T("Task: Build Economy Buildings", "Görev: Ekonomi Binaları İnşa Et");
                    bodyText.text = L.T(
                        "Build 1 Lumber Camp, 2 Berry Gatherers, and 1 Iron Smelter in your Capital.",
                        "Başkentine 1 Oduncu Kampı, 2 Yemiş Toplayıcısı ve 1 Demir Ocağı inşa et.");
                    break;

                case Step.PressReady1:
                    titleText.text = L.T("Task: End the Day", "Görev: Hazır Ver");
                    bodyText.text = L.T(
                        "Great! Now click 'Ready / End Day' in the top-right to receive your first day's income!",
                        "Harika! Şimdi sağ üstteki 'Hazır / Günü Bitir' butonuna bas ve günlük gelirini al!");
                    break;

                case Step.ExplainWorkersCap:
                    titleText.text = L.T("Idle Workers & Settlement Capacity", "Boş İşçi & Yerleşke Kapasitesi");
                    bodyText.text = L.T(
                        "Every production building occupies workers (shown as 'Idle Workers: X/Y'). If idle workers hit 0, build Houses to gain more!\nEvery settlement also has a Building Slot Capacity (e.g. Capital: 65).",
                        "Her üretim binası işçi çalıştırır (üstte 'Boş İşçi: X/Y' olarak görünür). Boş işçi biterse Ev inşa ederek nüfus artır!\nAyrıca her yerleşkenin bina kapasitesi vardır (ör. Başkent: 65).");
                    showNext = true;
                    break;

                case Step.BuildHouseTask:
                    SetCardPosition(0.26f, 0.06f, 0.74f, 0.25f);
                    titleText.text = L.T("Social Tab: Build a House", "Sosyal Sekmesi: Ev İnşa Et");
                    bodyText.text = L.T(
                        "Open the 'Social' tab on the right and build 1 House (+5 Population / Workers).",
                        "Sağdaki 'Sosyal' sekmesine gir ve 1 tane Ev inşa et (+5 Nüfus / İşçi).");
                    break;

                case Step.OpenInteriorTask:
                    titleText.text = L.T("Capital Bird's Eye View", "Başkent Kuş Bakışı Görünümü");
                    bodyText.text = L.T(
                        "Double-click your Capital on the map (or click 'Open Bird's Eye View' on the left) to inspect its interior layout!",
                        "Başkentini kuş bakışı görmek için haritada Başkent'e çift tıkla (veya sol paneldeki Kuş Bakışı butonuna bas)!");
                    showNext = true;
                    break;

                case Step.ExplainPolitical:
                    SetCardPosition(0.26f, 0.08f, 0.74f, 0.29f);
                    titleText.text = L.T("Political Tab Buildings", "Siyasi Sekmesi Binaları");
                    bodyText.text = L.T(
                        "• Trade Guild: Unlocks converting resources to/from Gold (with 10% inflation every 3 uses).\n• Commander Guild: Lets you hire extra Commanders to form armies in multiple regions.\n• Captain Guild: Lets you hire Captains to command multiple naval Fleets.",
                        "• Ticaret Locası: Tüm kaynakları Altın'a ve Altın'ı kaynaklara çevirmeni sağlar (her 3 kullanımda %10 enflasyon).\n• Komutan Locası: Birden fazla bölgede ordu kurmak için yeni Komutan almanı sağlar.\n• Kaptan Locası: Birden fazla donanma kurmak için yeni Kaptan almanı sağlar.");
                    showNext = true;
                    break;

                case Step.ExplainMilitary:
                    SetCardPosition(0.26f, 0.08f, 0.74f, 0.29f);
                    titleText.text = L.T("Military Tab & Train Units", "Askeri Sekmesi & Birlik Üret");
                    bodyText.text = L.T(
                        "In 'Military > Train Units', troops are split into 4 classes: Infantry, Ranged, Cavalry, Siege Machine.\nTo unlock each class, build its matching Barracks under 'Military > Barracks' first!",
                        "'Askeri > Birlik Üret' kısmında askerler 4 sınıfa ayrılır: Yaya, Menzilli, Süvari, Kuşatma Makinesi.\nHer sınıfı üretmek için önce 'Askeri > Kışlalar' sekmesinden ilgili kışlayı inşa etmelisin!");
                    showNext = true;
                    break;

                case Step.ExplainDiplomacy:
                    SetCardPosition(0.26f, 0.08f, 0.74f, 0.27f);
                    titleText.text = L.T("Diplomacy Tab", "Diplomasi Sekmesi");
                    bodyText.text = L.T(
                        "• Negotiate: Opens a live treaty table on BOTH players' screens simultaneously (resource trades, 1-15 day Ceasefire, Alliance, Peace, Tribute).\n• War: Immediately declares war on that player (disabled during an active Ceasefire).",
                        "• Anlaş: İki oyuncunun ekranında aynı anda canlı anlaşma masası açar (kaynak takası, 1-15 gün Ateşkes, İttifak, Barış, Haraç).\n• Savaş Aç: O oyuncuya savaş ilan eder (aktif Ateşkes varsa engellenir).");
                    showNext = true;
                    break;

                case Step.GrantAndTrainTask:
                    SetCardPosition(0.26f, 0.06f, 0.74f, 0.29f);
                    if (!resourcesGranted1500 && gpm != null)
                    {
                        resourcesGranted1500 = true;
                        gpm.GrantBonusResources(0, new ResourceBundle(1500, 1500, 1500, 1500, 1500));
                        GameHUDController.Instance?.ShowStackedNotification(
                            L.T("+1500 of every resource granted!", "Her kaynaktan +1500 verildi!"),
                            new Color(0.18f, 0.42f, 0.22f, 0.95f), 4.0f);
                    }
                    titleText.text = L.T("Task: Train Your Army!", "Görev: Ordunu Üret!");
                    bodyText.text = L.T(
                        "We gave you +1500 of every resource!\nBuild Infantry & Archery Barracks, then train 20 Shieldbearers and 20 Archers.",
                        "Sana her kaynaktan +1500 verildi!\nYaya Kışlası ve Okçu Kışlası kur, ardından 20 Kalkanlı Asker ve 20 Okçu üret.");
                    break;

                case Step.ExplainArmyFormation:
                    SetCardPosition(0.26f, 0.08f, 0.74f, 0.29f);
                    titleText.text = L.T("Army Tab: Formation Order", "Ordu Sekmesi: Düzen Mantığı");
                    bodyText.text = L.T(
                        "All troops trained in a region join that region's Army (view under 'Army > Armies').\nIMPORTANT: The unit stack at the TOP takes incoming damage FIRST! Put Shieldbearers at the top and Archers behind them.",
                        "Bir bölgede üretilen tüm askerler o bölgenin ordusuna katılır ('Ordu > Ordu' kısmından görebilirsin).\nÖNEMLİ: Listedeki EN ÜSTTEKİ birlik ilk hasarı göğüsler! Kalkanlıları üste, Okçuları alta koy.");
                    showNext = true;
                    break;

                case Step.ArmyWarViewTask:
                    SetCardPosition(0.26f, 0.06f, 0.74f, 0.26f);
                    titleText.text = L.T("Task: View Army & Attack Bot!", "Görev: Ordunu Gör & Bot'a Saldır!");
                    bodyText.text = L.T(
                        "Open 'Army > War', view your army on the map, declare war on the Bot, and send your army to attack the Bot's region!",
                        "'Ordu > Savaş' sekmesine geç, ordunu haritada görüntüle, Bot'a savaş aç ve ordunu Bot'un bölgesine saldırıya gönder!");
                    break;

                case Step.ExplainHistoryTask:
                    SetCardPosition(0.26f, 0.08f, 0.74f, 0.26f);
                    titleText.text = L.T("History Button", "Tarihçe Bölümü");
                    bodyText.text = L.T(
                        "Click the 'History' button at the top-right to view past battles, casualties, loot, and treaties! Then press Continue.",
                        "Sağ üstteki 'Tarihçe' butonuna tıkla; geçmiş savaşları, kayıpları, ganimetleri ve anlaşmaları burada görebilirsin!");
                    showNext = true;
                    break;

                case Step.PressReadyBattle:
                    titleText.text = L.T("Task: Start the Battle!", "Görev: Savaşı Başlat!");
                    bodyText.text = L.T(
                        "Click 'Ready / End Day'! The Bot has 5 Swordsmen and 10 Shieldbearers. Win the battle to finish the tutorial!",
                        "'Hazır / Günü Bitir' butonuna bas! Bot'un 5 Kılıçlı ve 10 Kalkanlı askeri var. Savaşı kazandığında öğretici tamamlanacak!");
                    break;

                case Step.WaitingBattleEnd:
                    SetCardPosition(0.72f, 0.03f, 0.99f, 0.14f);
                    titleText.text = L.T("Battle In Progress", "Savaş Sürüyor");
                    bodyText.text = L.T("Defeat the Bot to inspect the Graph Screen!", "Grafik ekranını görmek için Bot'u yen!");
                    break;
            }

            if (nextButton != null) nextButton.gameObject.SetActive(showNext);
            if (nextButtonLabel != null) nextButtonLabel.text = L.T("Continue", "Devam");
        }

        private void SetCardPosition(float x0, float y0, float x1, float y1)
        {
            if (cardRt == null) return;
            cardRt.anchorMin = new Vector2(x0, y0);
            cardRt.anchorMax = new Vector2(x1, y1);
            cardRt.offsetMin = Vector2.zero;
            cardRt.offsetMax = Vector2.zero;
        }

        private void UpdateArrowTarget()
        {
            if (arrowRt == null) return;

            RectTransform target = null;
            bool pointUp = true; // true: üstteki hedefi işaret et (▲), false: yandaki/alttaki hedefi işaret et
            string glyph = "▲";
            Vector2 offset = new Vector2(0f, -46f);

            GameHUDController hud = GameHUDController.Instance;
            RegionGridUIManager ui = RegionGridUIManager.Instance;

            switch (step)
            {
                case Step.TopWood: target = hud?.GetResourceSlotRect(0); glyph = "▲"; offset = new Vector2(0f, -42f); break;
                case Step.TopFood: target = hud?.GetResourceSlotRect(1); glyph = "▲"; offset = new Vector2(0f, -42f); break;
                case Step.TopStone: target = hud?.GetResourceSlotRect(2); glyph = "▲"; offset = new Vector2(0f, -42f); break;
                case Step.TopIron: target = hud?.GetResourceSlotRect(3); glyph = "▲"; offset = new Vector2(0f, -42f); break;
                case Step.TopGold: target = hud?.GetResourceSlotRect(4); glyph = "▲"; offset = new Vector2(0f, -42f); break;
                case Step.SelectCapital:
                case Step.LeftSettlements:
                    target = ui?.LeftPlacementRowRect ?? ui?.LeftSidebarRect; glyph = "◄"; offset = new Vector2(180f, 0f); pointUp = false; break;
                case Step.LeftDemolish:
                    target = ui?.LeftSidebarRect; glyph = "◄"; offset = new Vector2(210f, -120f); pointUp = false; break;
                case Step.RightEconomyOpen:
                case Step.RightEconomyOverview:
                    target = ui?.GetMainCategoryButtonRect(0); glyph = "►"; offset = new Vector2(-150f, 0f); pointUp = false; break;
                case Step.BuildHouseTask:
                    target = ui?.GetMainCategoryButtonRect(1); glyph = "►"; offset = new Vector2(-150f, 0f); pointUp = false; break;
                case Step.ExplainPolitical:
                    target = ui?.GetMainCategoryButtonRect(2); glyph = "►"; offset = new Vector2(-150f, 0f); pointUp = false; break;
                case Step.ExplainMilitary:
                    target = ui?.GetMainCategoryButtonRect(3); glyph = "►"; offset = new Vector2(-150f, 0f); pointUp = false; break;
                case Step.ExplainDiplomacy:
                    target = ui?.GetMainCategoryButtonRect(4); glyph = "►"; offset = new Vector2(-150f, 0f); pointUp = false; break;
                case Step.ExplainArmyFormation:
                case Step.ArmyWarViewTask:
                    target = ui?.GetMainCategoryButtonRect(5); glyph = "►"; offset = new Vector2(-150f, 0f); pointUp = false; break;
                case Step.ExplainHistoryTask:
                    target = hud?.BattleHistoryButtonRect; glyph = "▲"; offset = new Vector2(0f, -52f); break;
                case Step.PressReady1:
                case Step.PressReadyBattle:
                    target = hud?.PrimaryPhaseButtonRect; glyph = "▲"; offset = new Vector2(0f, -52f); break;
            }

            if (target == null || !target.gameObject.activeInHierarchy)
            {
                arrowRt.gameObject.SetActive(false);
                return;
            }

            arrowRt.gameObject.SetActive(true);
            arrowText.text = glyph;
            float bob = Mathf.Sin(Time.unscaledTime * 6f) * 8f;
            Vector3 worldCenter = target.TransformPoint(target.rect.center);
            Vector2 bobVec = pointUp ? new Vector2(0f, bob) : new Vector2(bob, 0f);
            arrowRt.position = worldCenter + (Vector3)(offset + bobVec);
        }

        private IEnumerator BotDraftPickRoutine()
        {
            yield return new WaitForSecondsRealtime(0.6f);
            GamePhaseManager gpm = GamePhaseManager.Instance;
            if (gpm != null && DraftManager.Instance != null && !DraftManager.Instance.IsDraftFinished)
            {
                List<Region> unowned = new List<Region>();
                for (int i = 0; i < gpm.allRegions.Count; i++)
                {
                    if (gpm.allRegions[i] != null && !gpm.allRegions[i].isSelected)
                        unowned.Add(gpm.allRegions[i]);
                }
                if (unowned.Count > 0)
                {
                    Region pick = unowned[Random.Range(0, unowned.Count)];
                    DraftManager.Instance.ExecuteSelectRegionAuthoritative(pick, out _);
                }
            }
            botDraftScheduled = false;
        }

        private IEnumerator BotInitialPlacementRoutine()
        {
            botPlacementRunning = true;
            GamePhaseManager gpm = GamePhaseManager.Instance;

            // Başkent (1 sn bekle)
            yield return new WaitForSecondsRealtime(1.0f);
            PlaceOneBotSettlement(gpm);

            // Köy (1 sn bekle)
            yield return new WaitForSecondsRealtime(1.0f);
            PlaceOneBotSettlement(gpm);

            EnsureBotArmySpawned();
            botPlacementRunning = false;
        }

        private static void PlaceOneBotSettlement(GamePhaseManager gpm)
        {
            if (gpm == null || gpm.CurrentPhase != GamePhase.InitialPlacement || gpm.InitialPlacementPlayerId != 1) return;
            WorldGridMap grid = NotebookMapBuilder.Instance?.GridMap;
            SettlementDefinitionSO def = gpm.catalog?.GetSettlement(gpm.CurrentRequiredInitialSettlement);
            if (grid == null || def == null) return;

            for (int y = 0; y < grid.height; y++)
            {
                for (int x = 0; x < grid.width; x++)
                {
                    if (grid.CanPlaceSettlement(def, x, y, 1, out _, out _, out _, out _))
                    {
                        gpm.ExecutePlaceInitialAuthoritative(x, y, out _, out _, out _);
                        return;
                    }
                }
            }
        }

        private void EnsureBotArmySpawned()
        {
            if (botArmySpawned) return;
            GamePhaseManager gpm = GamePhaseManager.Instance;
            PlayerState bot = gpm != null ? gpm.GetPlayer(1) : null;
            if (bot == null || gpm.catalog == null || bot.settlements.Count == 0) return;

            botArmySpawned = true;
            SettlementInstance botCap = bot.settlements[0];
            Army botArmy = bot.GetStationedArmyInRegion(botCap.regionId);
            if (botArmy == null)
            {
                botArmy = new Army($"army_bot_tut_{botCap.regionId}", 1, "Bot #1", botCap.regionId);
                botArmy.originSettlementId = botCap.settlementId;
                bot.armies.Add(botArmy);
            }

            UnitDefinitionSO sword = gpm.catalog.GetUnit("swordsman_militia");
            UnitDefinitionSO shield = gpm.catalog.GetUnit("shield_soldier");
            if (sword != null) botArmy.AddUnits(sword, 5);
            if (shield != null) botArmy.AddUnits(shield, 10);
        }

        private static int CountBuildingInEmpire(PlayerState ps, string buildingId)
        {
            int count = 0;
            for (int s = 0; s < ps.settlements.Count; s++)
            {
                var placed = ps.settlements[s].buildings;
                for (int b = 0; b < placed.Count; b++)
                {
                    if (placed[b] != null && placed[b].buildingId == buildingId)
                        count++;
                }
            }
            return count;
        }

        private static int CountUnitInEmpire(PlayerState ps, string unitId)
        {
            int total = 0;
            for (int a = 0; a < ps.armies.Count; a++)
            {
                Army army = ps.armies[a];
                if (army == null) continue;
                for (int f = 0; f < army.formation.Count; f++)
                {
                    UnitStack st = army.formation[f];
                    if (st != null && st.definition != null && st.definition.unitId == unitId)
                        total += st.count;
                }
            }
            return total;
        }

        private static void ClampTutorialMarchDaysToOne(PlayerState ps)
        {
            for (int a = 0; a < ps.armies.Count; a++)
            {
                Army army = ps.armies[a];
                if (army != null && army.isMarching && army.remainingTravelDays > 1)
                {
                    army.remainingTravelDays = 1;
                    army.totalTravelDays = 1;
                }
            }
        }

        private static bool HasMarchingArmy(PlayerState ps)
        {
            for (int a = 0; a < ps.armies.Count; a++)
            {
                if (ps.armies[a] != null && ps.armies[a].isMarching && ps.armies[a].HasAliveUnits())
                    return true;
            }
            return false;
        }
    }
}
