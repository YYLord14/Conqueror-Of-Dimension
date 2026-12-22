using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Video;
using TMPro;
using ConquerorOfDimension.Networking;
using ConquerorOfDimension.Visuals;

namespace ConquerorOfDimension.UI
{
    public class MainMenuNotebookUI : MonoBehaviour
    {
        private enum MenuPage
        {
            Home,
            CreateRoom,
            JoinRoom,
            Lobby,
            Settings,
            About
        }

        private MenuPage activePage = MenuPage.Home;
        private Canvas menuCanvas;
        private RawImage paperBackground;

        private RectTransform homePanel;
        private RectTransform createPanel;
        private RectTransform joinPanel;
        private RectTransform lobbyPanel;
        private RectTransform settingsPanel;
        private RectTransform aboutPanel;

        // Home
        private static bool introAlreadyPlayed = false;
        private TMP_InputField playerNameInput;
        private TextMeshProUGUI playerNamePlaceholder;
        private TextMeshProUGUI homeSubtitleText;
        private TextMeshProUGUI[] homeButtonLabels = new TextMeshProUGUI[5];
        private Button dimensionButton;
        private TextMeshProUGUI dimensionButtonLabel;
        private Button tutorialButton;
        private TextMeshProUGUI tutorialButtonLabel;
        private RectTransform dimensionModal;
        private int selectedDimension = 2;
        private bool hasShownInitialPage = false;

        // Create Room State
        private int createPlayerCount = 4;
        private AllianceMode createAllianceMode = AllianceMode.FreeForAll;
        private bool createAllowBetrayal = false;
        private bool createEliminateOnCapitalLoss = false;
        private int createFirstDayMinutes = 6;
        private int createDayMinutes = 3;
        private int createDraftRegions = 4;
        private MapPreset createMapPreset = MapPreset.TwinContinents16;

        private TextMeshProUGUI createTitleText;
        private TextMeshProUGUI createPlayersValueText;
        private TextMeshProUGUI createAllianceValueText;
        private TextMeshProUGUI createBetrayalValueText;
        private TextMeshProUGUI createCapRuleValueText;
        private TextMeshProUGUI createFirstDayDurationValueText;
        private TextMeshProUGUI createDurationValueText;
        private TextMeshProUGUI createDraftValueText;
        private TextMeshProUGUI mapSectionHeaderText;
        private TextMeshProUGUI mapNameValueText;
        private TextMeshProUGUI mapDetailsText;
        private RawImage mapPreviewImage;
        private readonly Dictionary<MapPreset, Texture2D> mapPreviewCache = new Dictionary<MapPreset, Texture2D>();
        private TextMeshProUGUI startResourcesHeaderText;
        private TMP_InputField woodInput, foodInput, stoneInput, ironInput, goldInput, popInput;
        private TextMeshProUGUI createStatusText;
        private TextMeshProUGUI createBackLabel, createOfflineLabel, createOnlineLabel;

        // Join Room
        private TextMeshProUGUI joinTitleText;
        private TMP_InputField joinCodeInput;
        private TextMeshProUGUI joinCodePlaceholder;
        private TextMeshProUGUI joinStatusText;
        private TextMeshProUGUI joinBackLabel, joinSubmitLabel;

        // Lobby
        private TextMeshProUGUI lobbyTitleText;
        private TextMeshProUGUI lobbyCodeBigText;
        private TextMeshProUGUI lobbySettingsSummaryText;
        private TextMeshProUGUI lobbyPlayersListText;
        private TextMeshProUGUI lobbyStatusText;
        private TextMeshProUGUI lobbyCopyLabel, lobbyLeaveLabel;
        private Button lobbyStartMatchBtn;
        private TextMeshProUGUI lobbyStartMatchLabel;
        private RawImage lobbyMapPreviewImage;
        private TextMeshProUGUI lobbyMapHeaderText, lobbyMapNameText, lobbyMapDetailsText;
        private MapPreset lobbyPreviewedMap = MapPreset.TwinContinents16;
        private bool lobbyMapUserBrowsing;
        private Image lobbyColorSwatch;
        private TextMeshProUGUI lobbyColorNameText;
        private RectTransform lobbyTeamGroup;
        private TextMeshProUGUI lobbyTeamLetterText;
        private int localLobbyColorIdx = 0;
        private int localLobbyTeamIdx = 0;

        // Settings
        private TextMeshProUGUI settingsTitleText;
        private TextMeshProUGUI musicLabelText;
        private Button muteBtn;
        private Slider volumeSlider;
        private TextMeshProUGUI sfxLabelText;
        private Button sfxMuteBtn;
        private Slider sfxVolumeSlider;
        private TextMeshProUGUI langLabelText;
        private TextMeshProUGUI controlsHeaderText;
        private TextMeshProUGUI controlsBodyText;
        private Button langEnBtn;
        private Button langTrBtn;
        private Button langEsBtn;
        private Button langPtBtn;
        private Button langKoBtn;
        private Button langJaBtn;
        private Button langPtBrBtn;
        private Button langEsLatamBtn;
        private TextMeshProUGUI settingsBackLabel;

        // About
        private TextMeshProUGUI aboutBackLabel;

        private void Awake()
        {
            HideLegacyMainMenuObjects();
            EnsureEventSystemAndRoomSettings();
            OnlineSessionManager.EnsureInstance();
        }

        private void Start()
        {
            BuildAllPages();
            L.OnLanguageChanged += OnLanguageChanged;

            if (OnlineSessionManager.Instance != null)
            {
                OnlineSessionManager.Instance.OnLobbyUpdated += RefreshLobbyUI;
                OnlineSessionManager.Instance.OnStatusChanged += OnOnlineStatusChanged;
            }

            ShowPage(MenuPage.Home);
            RefreshLocalizedTexts();

            if (!introAlreadyPlayed)
            {
                introAlreadyPlayed = true;
                StartCoroutine(RunIntroSequenceRoutine());
            }
            else
            {
                BackgroundMusic.Instance?.StartMusicIfNotPlaying();
            }
        }

        private void OnDestroy()
        {
            L.OnLanguageChanged -= OnLanguageChanged;
            if (OnlineSessionManager.Instance != null)
            {
                OnlineSessionManager.Instance.OnLobbyUpdated -= RefreshLobbyUI;
                OnlineSessionManager.Instance.OnStatusChanged -= OnOnlineStatusChanged;
            }
            foreach (var kvp in mapPreviewCache)
            {
                if (kvp.Value != null) Destroy(kvp.Value);
            }
            mapPreviewCache.Clear();
        }

        private void Update()
        {
            if (paperBackground != null)
            {
                float aspect = Screen.width / Mathf.Max(1f, (float)Screen.height);
                paperBackground.uvRect = new Rect(0f, 0f, 18f * aspect, 18f);
            }
        }

        private static void HideLegacyMainMenuObjects()
        {
            string[] legacyNames =
            {
                "Canvas", "Canvas2", "RoomCreationPanel", "mainmenu1", "mainmenu1 (1)",
                "yeni oda", "odaya katıl", "ayarlar", "hakkında", "çıkış",
                "ArkaPlanlar", "butonlar", "canvaslar",
                "back", "back (1)", "back (2)", "back (3)", "back (4)"
            };

            for (int i = 0; i < legacyNames.Length; i++)
            {
                GameObject go = GameObject.Find(legacyNames[i]);
                if (go != null) go.SetActive(false);
            }

            GameObject camRoot = GameObject.Find("Kameralar");
            if (camRoot != null) camRoot.SetActive(true);

            Camera[] cams = Resources.FindObjectsOfTypeAll<Camera>();
            Camera mainCam = null;
            for (int i = 0; i < cams.Length; i++)
            {
                if (cams[i] == null || !cams[i].gameObject.scene.IsValid()) continue;
                if (cams[i].gameObject.name == "Main Camera")
                {
                    mainCam = cams[i];
                    break;
                }
            }

            for (int i = 0; i < cams.Length; i++)
            {
                if (cams[i] == null || !cams[i].gameObject.scene.IsValid()) continue;
                if (mainCam == null) mainCam = cams[i];
                bool isMain = cams[i] == mainCam;
                cams[i].gameObject.SetActive(isMain);
                AudioListener al = cams[i].GetComponent<AudioListener>();
                if (al != null) al.enabled = isMain;
            }

            if (mainCam != null)
            {
                mainCam.backgroundColor = new Color(0.94f, 0.93f, 0.90f, 1f);
            }
        }

        private static void EnsureEventSystemAndRoomSettings()
        {
            if (FindObjectOfType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                DontDestroyOnLoad(es);
            }

            if (RoomSettings.Instance == null)
            {
                GameObject rs = new GameObject("RoomSettingsManager");
                rs.AddComponent<RoomSettings>();
            }
        }

        private void BuildAllPages()
        {
            menuCanvas = NotebookUITheme.EnsureOverlayCanvas("NotebookMainMenuCanvas", 40);

            GameObject bgGo = new GameObject("GraphPaperBackground", typeof(RectTransform), typeof(RawImage));
            RectTransform bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.SetParent(menuCanvas.transform, false);
            NotebookUITheme.StretchFull(bgRt, 0f);
            paperBackground = bgGo.GetComponent<RawImage>();
            paperBackground.texture = NotebookTextureGenerator.GetNotebookPaperTexture();
            paperBackground.color = Color.white;

            BuildHomePage();
            BuildCreateRoomPage();
            BuildJoinRoomPage();
            BuildLobbyPage();
            BuildSettingsPage();
            BuildAboutPage();
        }

        private void BuildHomePage()
        {
            GameObject homeGo = new GameObject("HomePanel", typeof(RectTransform));
            homePanel = homeGo.GetComponent<RectTransform>();
            homePanel.SetParent(menuCanvas.transform, false);
            NotebookUITheme.StretchFull(homePanel, 0f);

            // 1) Orta Üst: Oyun Adı ve Alt Başlık
            RectTransform banner = NotebookUITheme.CreatePanel("TitleBanner", homePanel, NotebookUITheme.HeaderDark, true, true);
            SetAnchors(banner, 0.22f, 0.855f, 0.78f, 0.965f);

            TextMeshProUGUI title = NotebookUITheme.CreateText("GameTitle", banner, "CONQUEROR OF DIMENSION", 34f, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
            NotebookUITheme.StretchFull(title.rectTransform, 6f);

            homeSubtitleText = NotebookUITheme.CreateText("Subtitle", homePanel, "", 15.5f, TextAlignmentOptions.Center, NotebookUITheme.InkBlack, FontStyles.Bold);
            SetAnchors(homeSubtitleText.rectTransform, 0.22f, 0.80f, 0.78f, 0.85f);

            // 2) Ekranın Ortası: 3 Kuleli Detaylı Saray Görseli
            GameObject capGo = new GameObject("CenterCapitalShowcase", typeof(RectTransform), typeof(Image));
            RectTransform capRt = capGo.GetComponent<RectTransform>();
            capRt.SetParent(homePanel, false);
            SetAnchors(capRt, 0.33f, 0.24f, 0.67f, 0.72f);
            Image capImg = capGo.GetComponent<Image>();
            capImg.sprite = MapPixelSpriteFactory.GetDetailedCapitalFrontSprite();
            capImg.preserveAspect = true;
            capImg.raycastTarget = false;

            // 3) Sağ Alt: Küçültülmüş Eskimiş Tahta Panel Üzerinde Yırtık Kağıt Butonlar
            RectTransform rightMenuCard = NotebookUITheme.CreatePanel("RightBottomMenuCard", homePanel, new Color(0.32f, 0.21f, 0.12f, 1f), true, true);
            SetAnchors(rightMenuCard, 0.77f, 0.04f, 0.97f, 0.49f);

            GameObject woodBgGo = new GameObject("WoodMenuBacking", typeof(RectTransform), typeof(RawImage));
            woodBgGo.transform.SetParent(rightMenuCard, false);
            NotebookUITheme.StretchFull(woodBgGo.GetComponent<RectTransform>(), 4f);
            RawImage woodRaw = woodBgGo.GetComponent<RawImage>();
            woodRaw.texture = NotebookTextureGenerator.GetAgedWoodDeskTexture();
            woodRaw.raycastTarget = false;

            string savedName = PlayerPrefs.GetString("COD_PlayerName", "Commander");
            playerNameInput = NotebookUITheme.CreateInputField("PlayerNameInput", rightMenuCard, "Commander Name...", savedName, 14f, 18);
            playerNamePlaceholder = playerNameInput.placeholder as TextMeshProUGUI;
            SetAnchors(playerNameInput.GetComponent<RectTransform>(), 0.07f, 0.82f, 0.93f, 0.94f);
            playerNameInput.onEndEdit.AddListener(v =>
            {
                PlayerPrefs.SetString("COD_PlayerName", string.IsNullOrWhiteSpace(v) ? "Commander" : v.Trim());
                PlayerPrefs.Save();
            });

            Action[] actions =
            {
                () => ShowPage(MenuPage.CreateRoom),
                () => ShowPage(MenuPage.JoinRoom),
                () => ShowPage(MenuPage.Settings),
                () => ShowPage(MenuPage.About),
                QuitGame
            };

            for (int i = 0; i < 5; i++)
            {
                int idx = i;
                float yTop = 0.78f - idx * 0.148f;
                float yBot = yTop - 0.125f;
                bool isPrimary = (idx == 0);
                Button btn = NotebookUITheme.CreateButton($"MenuBtn_{idx}", rightMenuCard, "", () => actions[idx].Invoke(), 14.5f,
                    isPrimary ? NotebookUITheme.ButtonSelected : NotebookUITheme.ButtonNormal,
                    isPrimary ? Color.white : NotebookUITheme.InkBlack);
                SetAnchors(btn.GetComponent<RectTransform>(), 0.07f, yBot, 0.93f, yTop);
                homeButtonLabels[idx] = btn.GetComponentInChildren<TextMeshProUGUI>();
            }

            // 4) Sol Alt: Öğretici / Tutorial Butonu ve Dimension Seçim Butonu
            tutorialButton = NotebookUITheme.CreateButton("TutorialBtn", homePanel, L.T("Tutorial", "Öğretici"), StartTutorialMatch, 15.5f,
                new Color(0.18f, 0.42f, 0.24f, 1f), Color.white);
            tutorialButtonLabel = tutorialButton.GetComponentInChildren<TextMeshProUGUI>();
            SetAnchors(tutorialButton.GetComponent<RectTransform>(), 0.03f, 0.135f, 0.21f, 0.21f);

            dimensionButton = NotebookUITheme.CreateButton("DimensionSelectBtn", homePanel, "Dimension: 2", () =>
            {
                if (dimensionModal != null)
                {
                    dimensionModal.gameObject.SetActive(!dimensionModal.gameObject.activeSelf);
                    dimensionModal.SetAsLastSibling();
                }
            }, 15.5f, NotebookUITheme.HeaderDark, Color.white);
            dimensionButtonLabel = dimensionButton.GetComponentInChildren<TextMeshProUGUI>();
            SetAnchors(dimensionButton.GetComponent<RectTransform>(), 0.03f, 0.04f, 0.21f, 0.12f);

            BuildDimensionModal();

            MainMenuDioramaAnimator diorama = gameObject.AddComponent<MainMenuDioramaAnimator>();
            diorama.Initialize(homePanel);
        }

        private void BuildDimensionModal()
        {
            dimensionModal = NotebookUITheme.CreatePanel("DimensionModal", homePanel, NotebookUITheme.PaperWhite, true, true);
            SetAnchors(dimensionModal, 0.03f, 0.14f, 0.28f, 0.62f);

            RectTransform hdr = NotebookUITheme.CreatePanel("DimHdr", dimensionModal, NotebookUITheme.HeaderDark, false);
            SetAnchors(hdr, 0.04f, 0.85f, 0.96f, 0.97f);
            TextMeshProUGUI hTxt = NotebookUITheme.CreateText("DimHdrTxt", hdr, L.T("SELECT DIMENSION", "BOYUT SEÇİMİ"), 15f, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
            NotebookUITheme.StretchFull(hTxt.rectTransform, 4f);

            for (int d = 1; d <= 6; d++)
            {
                int dimNum = d;
                bool unlocked = (dimNum == 2);
                float yTop = 0.82f - (d - 1) * 0.13f;
                float yBot = yTop - 0.11f;

                string lbl = unlocked
                    ? $"Dimension {dimNum}  ({L.T("Unlocked", "Açık")})"
                    : $"Dimension {dimNum}  ({L.T("Locked", "Kilitli")})";

                Button db = NotebookUITheme.CreateButton($"DimBtn_{dimNum}", dimensionModal, lbl, () =>
                {
                    if (!unlocked) return;
                    selectedDimension = dimNum;
                    if (RoomSettings.Instance != null) RoomSettings.Instance.selectedDimension = dimNum;
                    if (dimensionButtonLabel != null) dimensionButtonLabel.text = $"Dimension: {selectedDimension}";
                    dimensionModal.gameObject.SetActive(false);
                }, 13.5f,
                unlocked ? NotebookUITheme.ButtonSelected : NotebookUITheme.PanelMuted,
                unlocked ? Color.white : NotebookUITheme.SlateGray);

                db.interactable = unlocked;
                SetAnchors(db.GetComponent<RectTransform>(), 0.06f, yBot, 0.94f, yTop);
            }

            dimensionModal.gameObject.SetActive(false);
        }

        private IEnumerator RunIntroSequenceRoutine()
        {
            Canvas introCanvas = NotebookUITheme.EnsureOverlayCanvas("IntroSequenceCanvas", 100);
            RectTransform root = NotebookUITheme.CreatePanel("IntroRoot", introCanvas.transform, new Color(0.05f, 0.05f, 0.06f, 1f), false, true);
            NotebookUITheme.StretchFull(root, 0f);

            // Sıralı giriş videoları: önce yeni video (intro_video_first.mp4), ardından önceki video (intro_video.mp4)
            string[] videoFiles = { "intro_video_first.mp4", "intro_video.mp4" };
            for (int v = 0; v < videoFiles.Length; v++)
            {
                string videoPath = Path.Combine(Application.streamingAssetsPath, videoFiles[v]);
                if (File.Exists(videoPath))
                {
                    yield return StartCoroutine(PlayIntroVideoRoutine(root, videoPath));
                    yield return null; // Tek tuş/tıklama ile iki videonun birden atlanmasını önler
                }
            }

            Destroy(introCanvas.gameObject);
            BackgroundMusic.Instance?.StartMusicIfNotPlaying();
        }

        private IEnumerator PlayIntroVideoRoutine(RectTransform root, string videoPath)
        {
            for (int i = root.childCount - 1; i >= 0; i--) Destroy(root.GetChild(i).gameObject);

            RenderTexture rt = new RenderTexture(1280, 720, 0);
            GameObject vidGo = new GameObject("IntroVideoRaw", typeof(RectTransform), typeof(RawImage), typeof(VideoPlayer));
            vidGo.transform.SetParent(root, false);
            NotebookUITheme.StretchFull(vidGo.GetComponent<RectTransform>(), 0f);

            RawImage vidRaw = vidGo.GetComponent<RawImage>();
            vidRaw.texture = rt;

            VideoPlayer vp = vidGo.GetComponent<VideoPlayer>();
            vp.playOnAwake = false;
            vp.renderMode = VideoRenderMode.RenderTexture;
            vp.targetTexture = rt;
            vp.source = VideoSource.Url;
            vp.url = videoPath;
            vp.isLooping = false;

            bool videoEnded = false;
            vp.loopPointReached += _ => videoEnded = true;
            vp.errorReceived += (_, _) => videoEnded = true;
            vp.Prepare();

            float prepWait = 3.0f;
            while (!vp.isPrepared && !videoEnded && prepWait > 0f)
            {
                prepWait -= Time.unscaledDeltaTime;
                yield return null;
            }

            if (vp.isPrepared)
            {
                vp.Play();
                while (!videoEnded)
                {
                    if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(0))
                        break;
                    yield return null;
                }
                vp.Stop();
            }

            Destroy(vidGo);
            Destroy(rt);
        }

        private void BuildCreateRoomPage()
        {
            createPanel = CreateCenteredCard("CreateRoomPanel", 0.10f, 0.05f, 0.90f, 0.95f);

            RectTransform banner = NotebookUITheme.CreatePanel("CreateBanner", createPanel, NotebookUITheme.HeaderDark, false);
            SetAnchors(banner, 0.02f, 0.89f, 0.98f, 0.975f);
            createTitleText = NotebookUITheme.CreateText("CreateTitle", banner, "", 24f, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
            NotebookUITheme.StretchFull(createTitleText.rectTransform, 4f);

            createPlayersValueText = AddStepperRow(createPanel, 0.79f,
                () => L.T("Players", "Oyuncular"),
                () => { createPlayerCount = createPlayerCount <= 2 ? 8 : createPlayerCount - 1; RefreshCreateRoomValues(); },
                () => { createPlayerCount = createPlayerCount >= 8 ? 2 : createPlayerCount + 1; RefreshCreateRoomValues(); },
                0.03f, 0.56f);

            createAllianceValueText = AddStepperRow(createPanel, 0.70f,
                () => L.T("Alliance Mode", "İttifak Modu"),
                () => CycleAlliance(-1),
                () => CycleAlliance(+1),
                0.03f, 0.56f);

            createBetrayalValueText = AddStepperRow(createPanel, 0.64f,
                () => L.T("Allow Betrayal", "İhanet İzni"),
                () => { createAllowBetrayal = !createAllowBetrayal; RefreshCreateRoomValues(); },
                () => { createAllowBetrayal = !createAllowBetrayal; RefreshCreateRoomValues(); },
                0.03f, 0.56f);

            createCapRuleValueText = AddStepperRow(createPanel, 0.57f,
                () => L.T("Capital Destroyed", "Başkent Yıkılınca"),
                () => { createEliminateOnCapitalLoss = !createEliminateOnCapitalLoss; RefreshCreateRoomValues(); },
                () => { createEliminateOnCapitalLoss = !createEliminateOnCapitalLoss; RefreshCreateRoomValues(); },
                0.03f, 0.56f);

            createFirstDayDurationValueText = AddStepperRow(createPanel, 0.50f,
                () => L.T("Day 1 Duration", "1. Gün Süresi"),
                () => { createFirstDayMinutes = createFirstDayMinutes <= 1 ? 15 : createFirstDayMinutes - 1; RefreshCreateRoomValues(); },
                () => { createFirstDayMinutes = createFirstDayMinutes >= 15 ? 1 : createFirstDayMinutes + 1; RefreshCreateRoomValues(); },
                0.03f, 0.56f);

            createDurationValueText = AddStepperRow(createPanel, 0.43f,
                () => L.T("Day 2+ Duration", "Sonraki Günler"),
                () => { createDayMinutes = createDayMinutes <= 1 ? 10 : createDayMinutes - 1; RefreshCreateRoomValues(); },
                () => { createDayMinutes = createDayMinutes >= 10 ? 1 : createDayMinutes + 1; RefreshCreateRoomValues(); },
                0.03f, 0.56f);

            createDraftValueText = AddStepperRow(createPanel, 0.36f,
                () => L.T("Draft Regions / Player", "Kişi Başı Bölge"),
                () => { createDraftRegions = createDraftRegions <= 2 ? 8 : createDraftRegions - 1; RefreshCreateRoomValues(); },
                () => { createDraftRegions = createDraftRegions >= 8 ? 2 : createDraftRegions + 1; RefreshCreateRoomValues(); },
                0.03f, 0.56f);

            // Sağ Sütun: Harita Seçimi ve Küçük Önizleme Görseli
            RectTransform mapCard = NotebookUITheme.CreatePanel("MapSelectionCard", createPanel, NotebookUITheme.CardSurface, true);
            SetAnchors(mapCard, 0.58f, 0.43f, 0.97f, 0.865f);

            mapSectionHeaderText = NotebookUITheme.CreateText("MapSecHdr", mapCard, "", 16f, TextAlignmentOptions.Center, NotebookUITheme.InkBlack, FontStyles.Bold);
            SetAnchors(mapSectionHeaderText.rectTransform, 0.04f, 0.86f, 0.96f, 0.97f);

            RectTransform previewBox = NotebookUITheme.CreatePanel("MapPreviewBox", mapCard, new Color(0.18f, 0.28f, 0.38f, 1f), true);
            SetAnchors(previewBox, 0.06f, 0.36f, 0.94f, 0.85f);

            GameObject rawGo = new GameObject("MapPreviewRaw", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            rawGo.transform.SetParent(previewBox, false);
            RectTransform rawRt = rawGo.GetComponent<RectTransform>();
            NotebookUITheme.StretchFull(rawRt, 4f);
            mapPreviewImage = rawGo.GetComponent<RawImage>();
            AspectRatioFitter arf = rawGo.GetComponent<AspectRatioFitter>();
            arf.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            arf.aspectRatio = (float)NotebookMapBuilder.GridWidth / NotebookMapBuilder.GridHeight;

            Button prevMapBtn = NotebookUITheme.CreateButton("PrevMapBtn", mapCard, "<", () => CycleMap(-1), 18f);
            SetAnchors(prevMapBtn.GetComponent<RectTransform>(), 0.04f, 0.17f, 0.15f, 0.32f);

            mapNameValueText = NotebookUITheme.CreateText("MapNameVal", mapCard, "", 15f, TextAlignmentOptions.Center, NotebookUITheme.InkBlack, FontStyles.Bold);
            SetAnchors(mapNameValueText.rectTransform, 0.16f, 0.17f, 0.84f, 0.32f);

            Button nextMapBtn = NotebookUITheme.CreateButton("NextMapBtn", mapCard, ">", () => CycleMap(+1), 18f);
            SetAnchors(nextMapBtn.GetComponent<RectTransform>(), 0.85f, 0.17f, 0.96f, 0.32f);

            mapDetailsText = NotebookUITheme.CreateText("MapDetails", mapCard, "", 14f, TextAlignmentOptions.Center, NotebookUITheme.SlateGray, FontStyles.Bold);
            SetAnchors(mapDetailsText.rectTransform, 0.04f, 0.03f, 0.96f, 0.16f);

            startResourcesHeaderText = NotebookUITheme.CreateText("StartResLbl", createPanel, "", 15f, TextAlignmentOptions.MidlineLeft, NotebookUITheme.InkBlack, FontStyles.Bold);
            SetAnchors(startResourcesHeaderText.rectTransform, 0.03f, 0.34f, 0.97f, 0.40f);

            woodInput = CreateLabeledInput(createPanel, "Wood", "300", 0.03f, 0.24f, 0.175f, 0.33f);
            foodInput = CreateLabeledInput(createPanel, "Food", "300", 0.19f, 0.24f, 0.335f, 0.33f);
            stoneInput = CreateLabeledInput(createPanel, "Stone", "150", 0.35f, 0.24f, 0.495f, 0.33f);
            ironInput = CreateLabeledInput(createPanel, "Iron", "0", 0.51f, 0.24f, 0.655f, 0.33f);
            goldInput = CreateLabeledInput(createPanel, "Gold", "50", 0.67f, 0.24f, 0.815f, 0.33f);
            popInput = CreateLabeledInput(createPanel, "Pop", "10", 0.83f, 0.24f, 0.97f, 0.33f);

            createStatusText = NotebookUITheme.CreateText("CreateStatus", createPanel, "", 14f, TextAlignmentOptions.Center, NotebookUITheme.SlateGray);
            SetAnchors(createStatusText.rectTransform, 0.03f, 0.15f, 0.97f, 0.22f);

            Button backBtn = NotebookUITheme.CreateButton("CreateBackBtn", createPanel, "", () => ShowPage(MenuPage.Home), 16f);
            createBackLabel = backBtn.GetComponentInChildren<TextMeshProUGUI>();
            SetAnchors(backBtn.GetComponent<RectTransform>(), 0.03f, 0.04f, 0.25f, 0.135f);

            Button offlineBtn = NotebookUITheme.CreateButton("OfflineTestBtn", createPanel, "", OnOfflineTestClicked, 15f);
            createOfflineLabel = offlineBtn.GetComponentInChildren<TextMeshProUGUI>();
            SetAnchors(offlineBtn.GetComponent<RectTransform>(), 0.27f, 0.04f, 0.58f, 0.135f);

            Button hostOnlineBtn = NotebookUITheme.CreateButton("HostOnlineBtn", createPanel, "", OnCreateOnlineRoomClicked, 16f,
                NotebookUITheme.ButtonSelected, Color.white);
            createOnlineLabel = hostOnlineBtn.GetComponentInChildren<TextMeshProUGUI>();
            SetAnchors(hostOnlineBtn.GetComponent<RectTransform>(), 0.60f, 0.04f, 0.97f, 0.135f);
        }

        private void BuildJoinRoomPage()
        {
            joinPanel = CreateCenteredCard("JoinRoomPanel", 0.26f, 0.22f, 0.74f, 0.78f);

            RectTransform banner = NotebookUITheme.CreatePanel("JoinBanner", joinPanel, NotebookUITheme.HeaderDark, false);
            SetAnchors(banner, 0.03f, 0.78f, 0.97f, 0.95f);
            joinTitleText = NotebookUITheme.CreateText("JoinTitle", banner, "", 25f, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
            NotebookUITheme.StretchFull(joinTitleText.rectTransform, 4f);

            joinCodeInput = NotebookUITheme.CreateInputField("JoinCodeInput", joinPanel, "", "", 21f, 8);
            joinCodePlaceholder = joinCodeInput.placeholder as TextMeshProUGUI;
            SetAnchors(joinCodeInput.GetComponent<RectTransform>(), 0.10f, 0.50f, 0.90f, 0.68f);
            joinCodeInput.onValueChanged.AddListener(val =>
            {
                string upper = val.ToUpperInvariant();
                if (upper != val) joinCodeInput.text = upper;
            });

            joinStatusText = NotebookUITheme.CreateText("JoinStatus", joinPanel, "", 14.5f, TextAlignmentOptions.Center, NotebookUITheme.SlateGray);
            SetAnchors(joinStatusText.rectTransform, 0.08f, 0.32f, 0.92f, 0.47f);

            Button backBtn = NotebookUITheme.CreateButton("JoinBackBtn", joinPanel, "", () => ShowPage(MenuPage.Home), 16f);
            joinBackLabel = backBtn.GetComponentInChildren<TextMeshProUGUI>();
            SetAnchors(backBtn.GetComponent<RectTransform>(), 0.08f, 0.10f, 0.36f, 0.26f);

            Button joinBtn = NotebookUITheme.CreateButton("JoinSubmitBtn", joinPanel, "", OnJoinOnlineRoomClicked, 17f,
                NotebookUITheme.ButtonSelected, Color.white);
            joinSubmitLabel = joinBtn.GetComponentInChildren<TextMeshProUGUI>();
            SetAnchors(joinBtn.GetComponent<RectTransform>(), 0.40f, 0.10f, 0.92f, 0.26f);
        }

        private void BuildLobbyPage()
        {
            lobbyPanel = CreateCenteredCard("LobbyPanel", 0.14f, 0.08f, 0.86f, 0.92f);

            RectTransform banner = NotebookUITheme.CreatePanel("LobbyBanner", lobbyPanel, NotebookUITheme.HeaderDark, false);
            SetAnchors(banner, 0.02f, 0.87f, 0.98f, 0.97f);
            lobbyTitleText = NotebookUITheme.CreateText("LobbyTitle", banner, "", 24f, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
            NotebookUITheme.StretchFull(lobbyTitleText.rectTransform, 4f);

            RectTransform codeCard = NotebookUITheme.CreatePanel("LobbyCodeBox", lobbyPanel, NotebookUITheme.PanelMuted, true);
            SetAnchors(codeCard, 0.03f, 0.74f, 0.97f, 0.85f);

            lobbyCodeBigText = NotebookUITheme.CreateText("CodeTxt", codeCard, "", 22f, TextAlignmentOptions.MidlineLeft, style: FontStyles.Bold);
            SetAnchors(lobbyCodeBigText.rectTransform, 0.03f, 0.1f, 0.72f, 0.9f);

            Button copyBtn = NotebookUITheme.CreateButton("CopyCodeBtn", codeCard, "", () =>
            {
                string code = OnlineSessionManager.Instance != null ? OnlineSessionManager.Instance.ActiveRoomCode : RoomSettings.Instance.roomCode;
                GUIUtility.systemCopyBuffer = code;
                lobbyStatusText.text = L.T($"Copied code: {code}", $"Kod kopyalandı: {code}");
            }, 15f);
            lobbyCopyLabel = copyBtn.GetComponentInChildren<TextMeshProUGUI>();
            SetAnchors(copyBtn.GetComponent<RectTransform>(), 0.74f, 0.15f, 0.97f, 0.85f);

            // Sol Sütun: Kurallar + Oyuncular
            RectTransform rulesBox = NotebookUITheme.CreatePanel("LobbyRulesBox", lobbyPanel, NotebookUITheme.PanelMuted, true);
            SetAnchors(rulesBox, 0.03f, 0.50f, 0.53f, 0.72f);
            lobbySettingsSummaryText = NotebookUITheme.CreateText("LobbySettings", rulesBox, "", 13.5f, TextAlignmentOptions.TopLeft, NotebookUITheme.InkBlack, FontStyles.Bold);
            NotebookUITheme.StretchFull(lobbySettingsSummaryText.rectTransform, 10f);

            RectTransform playersBox = NotebookUITheme.CreatePanel("PlayersListBox", lobbyPanel, NotebookUITheme.CardSurface, true);
            SetAnchors(playersBox, 0.03f, 0.30f, 0.53f, 0.49f);
            lobbyPlayersListText = NotebookUITheme.CreateText("PlayersTxt", playersBox, "", 14.5f, TextAlignmentOptions.TopLeft, NotebookUITheme.InkBlack);
            NotebookUITheme.StretchFull(lobbyPlayersListText.rectTransform, 10f);

            // Renk ve Takım Harfi Seçimi Satırı
            RectTransform setupBar = NotebookUITheme.CreatePanel("LobbyColorTeamBar", lobbyPanel, NotebookUITheme.PanelMuted, true);
            SetAnchors(setupBar, 0.03f, 0.21f, 0.53f, 0.29f);

            Button colPrev = NotebookUITheme.CreateButton("ColPrev", setupBar, "<", () => CycleLocalLobbyColor(-1), 15f);
            SetAnchors(colPrev.GetComponent<RectTransform>(), 0.02f, 0.14f, 0.10f, 0.86f);

            GameObject swGo = new GameObject("ColorSwatch", typeof(RectTransform), typeof(Image));
            swGo.transform.SetParent(setupBar, false);
            lobbyColorSwatch = swGo.GetComponent<Image>();
            SetAnchors(swGo.GetComponent<RectTransform>(), 0.115f, 0.22f, 0.18f, 0.78f);

            lobbyColorNameText = NotebookUITheme.CreateText("ColName", setupBar, "", 13.5f, TextAlignmentOptions.Center, NotebookUITheme.InkBlack, FontStyles.Bold);
            SetAnchors(lobbyColorNameText.rectTransform, 0.19f, 0.10f, 0.42f, 0.90f);

            Button colNext = NotebookUITheme.CreateButton("ColNext", setupBar, ">", () => CycleLocalLobbyColor(+1), 15f);
            SetAnchors(colNext.GetComponent<RectTransform>(), 0.43f, 0.14f, 0.51f, 0.86f);

            lobbyTeamGroup = new GameObject("TeamSelectGroup", typeof(RectTransform)).GetComponent<RectTransform>();
            lobbyTeamGroup.SetParent(setupBar, false);
            SetAnchors(lobbyTeamGroup, 0.53f, 0.04f, 0.99f, 0.96f);

            Button teamPrev = NotebookUITheme.CreateButton("TeamPrev", lobbyTeamGroup, "<", () => CycleLocalLobbyTeam(-1), 15f);
            SetAnchors(teamPrev.GetComponent<RectTransform>(), 0.02f, 0.10f, 0.20f, 0.90f);

            lobbyTeamLetterText = NotebookUITheme.CreateText("TeamLetterTxt", lobbyTeamGroup, "", 13.5f, TextAlignmentOptions.Center, NotebookUITheme.InkBlack, FontStyles.Bold);
            SetAnchors(lobbyTeamLetterText.rectTransform, 0.22f, 0.08f, 0.78f, 0.92f);

            Button teamNext = NotebookUITheme.CreateButton("TeamNext", lobbyTeamGroup, ">", () => CycleLocalLobbyTeam(+1), 15f);
            SetAnchors(teamNext.GetComponent<RectTransform>(), 0.80f, 0.10f, 0.98f, 0.90f);

            // Sağ Sütun: Harita Seçimi (Host) ve Önizleme (Tüm Oyuncular)
            RectTransform lobbyMapCard = NotebookUITheme.CreatePanel("LobbyMapCard", lobbyPanel, NotebookUITheme.CardSurface, true);
            SetAnchors(lobbyMapCard, 0.55f, 0.22f, 0.97f, 0.72f);

            lobbyMapHeaderText = NotebookUITheme.CreateText("LobbyMapHdr", lobbyMapCard, "", 14.5f, TextAlignmentOptions.Center, NotebookUITheme.InkBlack, FontStyles.Bold);
            SetAnchors(lobbyMapHeaderText.rectTransform, 0.03f, 0.87f, 0.97f, 0.97f);

            RectTransform lPreviewBox = NotebookUITheme.CreatePanel("LobbyMapPreviewBox", lobbyMapCard, new Color(0.18f, 0.28f, 0.38f, 1f), true);
            SetAnchors(lPreviewBox, 0.05f, 0.32f, 0.95f, 0.85f);

            GameObject lRawGo = new GameObject("LobbyMapPreviewRaw", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            lRawGo.transform.SetParent(lPreviewBox, false);
            NotebookUITheme.StretchFull(lRawGo.GetComponent<RectTransform>(), 4f);
            lobbyMapPreviewImage = lRawGo.GetComponent<RawImage>();
            AspectRatioFitter lArf = lRawGo.GetComponent<AspectRatioFitter>();
            lArf.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            lArf.aspectRatio = (float)NotebookMapBuilder.GridWidth / NotebookMapBuilder.GridHeight;

            Button lPrevBtn = NotebookUITheme.CreateButton("LobbyPrevMap", lobbyMapCard, "<", () => CycleLobbyMap(-1), 18f);
            SetAnchors(lPrevBtn.GetComponent<RectTransform>(), 0.04f, 0.16f, 0.15f, 0.29f);

            lobbyMapNameText = NotebookUITheme.CreateText("LobbyMapName", lobbyMapCard, "", 14.5f, TextAlignmentOptions.Center, NotebookUITheme.InkBlack, FontStyles.Bold);
            SetAnchors(lobbyMapNameText.rectTransform, 0.16f, 0.16f, 0.84f, 0.29f);

            Button lNextBtn = NotebookUITheme.CreateButton("LobbyNextMap", lobbyMapCard, ">", () => CycleLobbyMap(+1), 18f);
            SetAnchors(lNextBtn.GetComponent<RectTransform>(), 0.85f, 0.16f, 0.96f, 0.29f);

            lobbyMapDetailsText = NotebookUITheme.CreateText("LobbyMapDet", lobbyMapCard, "", 13f, TextAlignmentOptions.Center, NotebookUITheme.SlateGray, FontStyles.Bold);
            SetAnchors(lobbyMapDetailsText.rectTransform, 0.03f, 0.02f, 0.97f, 0.15f);

            lobbyStatusText = NotebookUITheme.CreateText("LobbyStatus", lobbyPanel, "", 14f, TextAlignmentOptions.Center, NotebookUITheme.SlateGray);
            SetAnchors(lobbyStatusText.rectTransform, 0.03f, 0.14f, 0.97f, 0.21f);

            Button leaveBtn = NotebookUITheme.CreateButton("LeaveLobbyBtn", lobbyPanel, "", OnLeaveLobbyClicked, 16f);
            lobbyLeaveLabel = leaveBtn.GetComponentInChildren<TextMeshProUGUI>();
            SetAnchors(leaveBtn.GetComponent<RectTransform>(), 0.03f, 0.03f, 0.35f, 0.13f);

            lobbyStartMatchBtn = NotebookUITheme.CreateButton("StartMatchBtn", lobbyPanel, "", () =>
            {
                OnlineSessionManager.Instance?.HostStartMatch();
            }, 17f, NotebookUITheme.ButtonSelected, Color.white);
            lobbyStartMatchLabel = lobbyStartMatchBtn.GetComponentInChildren<TextMeshProUGUI>();
            SetAnchors(lobbyStartMatchBtn.GetComponent<RectTransform>(), 0.38f, 0.03f, 0.97f, 0.13f);
        }

        private async void CycleLocalLobbyColor(int delta)
        {
            int count = RoomSettings.PlayerColorPalette.Length;
            localLobbyColorIdx = (localLobbyColorIdx + delta + count) % count;
            if (OnlineSessionManager.Instance != null)
                await OnlineSessionManager.Instance.UpdateLocalPlayerLobbyChoicesAsync(localLobbyColorIdx, localLobbyTeamIdx);
            else if (RoomSettings.Instance != null)
                RoomSettings.Instance.playerColorIndices[0] = localLobbyColorIdx;
            RefreshLobbyUI();
        }

        private async void CycleLocalLobbyTeam(int delta)
        {
            int maxTeams = RoomSettings.Instance != null ? RoomSettings.Instance.GetMaxTeamCount() : 2;
            if (maxTeams <= 1) return;
            localLobbyTeamIdx = (localLobbyTeamIdx + delta + maxTeams) % maxTeams;
            if (OnlineSessionManager.Instance != null)
                await OnlineSessionManager.Instance.UpdateLocalPlayerLobbyChoicesAsync(localLobbyColorIdx, localLobbyTeamIdx);
            else if (RoomSettings.Instance != null)
                RoomSettings.Instance.playerTeamIds[0] = localLobbyTeamIdx;
            RefreshLobbyUI();
        }

        private async void CycleLobbyMap(int delta)
        {
            bool isHost = OnlineSessionManager.Instance == null || OnlineSessionManager.Instance.IsHost || !OnlineSessionManager.Instance.IsOnlineSession;
            MapPreset baseMap = isHost && RoomSettings.Instance != null ? RoomSettings.Instance.selectedMapPreset : lobbyPreviewedMap;
            int idx = ((int)baseMap + delta + 4) % 4;
            MapPreset next = (MapPreset)idx;
            lobbyPreviewedMap = next;

            if (isHost)
            {
                lobbyMapUserBrowsing = false;
                if (OnlineSessionManager.Instance != null)
                    await OnlineSessionManager.Instance.HostUpdateLobbyMapAsync(next);
                else if (RoomSettings.Instance != null)
                    RoomSettings.Instance.selectedMapPreset = next;
            }
            else
            {
                lobbyMapUserBrowsing = RoomSettings.Instance != null && next != RoomSettings.Instance.selectedMapPreset;
            }
            RefreshLobbyUI();
        }

        private void BuildSettingsPage()
        {
            settingsPanel = CreateCenteredCard("SettingsPanel", 0.14f, 0.10f, 0.86f, 0.90f);

            RectTransform banner = NotebookUITheme.CreatePanel("SettingsBanner", settingsPanel, NotebookUITheme.HeaderDark, false);
            SetAnchors(banner, 0.02f, 0.86f, 0.98f, 0.97f);
            settingsTitleText = NotebookUITheme.CreateText("SettingsTitle", banner, "", 24f, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
            NotebookUITheme.StretchFull(settingsTitleText.rectTransform, 4f);

            // Sol Sütun: Ses, Efekt ve Dil
            float initVol = BackgroundMusic.Instance != null ? BackgroundMusic.Instance.Volume : 0.6f;
            musicLabelText = NotebookUITheme.CreateText("MusicLbl", settingsPanel, "", 16f, TextAlignmentOptions.MidlineLeft, style: FontStyles.Bold);
            SetAnchors(musicLabelText.rectTransform, 0.04f, 0.74f, 0.36f, 0.82f);

            muteBtn = NotebookUITheme.CreateButton("MuteBtn", settingsPanel, "", () =>
            {
                BackgroundMusic.Instance?.ToggleMute();
                RefreshSettingsUI();
            }, 14f);
            SetAnchors(muteBtn.GetComponent<RectTransform>(), 0.37f, 0.74f, 0.50f, 0.82f);

            volumeSlider = NotebookUITheme.CreateSlider("VolumeSlider", settingsPanel, 0f, 1f, initVol, val =>
            {
                BackgroundMusic.Instance?.SetVolume(val);
                RefreshSettingsUI();
            });
            SetAnchors(volumeSlider.GetComponent<RectTransform>(), 0.04f, 0.65f, 0.50f, 0.72f);

            NotebookSoundFX.EnsureInstance();
            float initSfx = NotebookSoundFX.Volume;
            sfxLabelText = NotebookUITheme.CreateText("SfxLbl", settingsPanel, "", 16f, TextAlignmentOptions.MidlineLeft, style: FontStyles.Bold);
            SetAnchors(sfxLabelText.rectTransform, 0.04f, 0.54f, 0.36f, 0.62f);

            sfxMuteBtn = NotebookUITheme.CreateButton("SfxMuteBtn", settingsPanel, "", () =>
            {
                NotebookSoundFX.ToggleMute();
                RefreshSettingsUI();
            }, 14f);
            SetAnchors(sfxMuteBtn.GetComponent<RectTransform>(), 0.37f, 0.54f, 0.50f, 0.62f);

            sfxVolumeSlider = NotebookUITheme.CreateSlider("SfxVolumeSlider", settingsPanel, 0f, 1f, initSfx, val =>
            {
                NotebookSoundFX.SetVolume(val);
                RefreshSettingsUI();
            });
            SetAnchors(sfxVolumeSlider.GetComponent<RectTransform>(), 0.04f, 0.45f, 0.50f, 0.52f);

            langLabelText = NotebookUITheme.CreateText("LangLbl", settingsPanel, "", 16f, TextAlignmentOptions.MidlineLeft, style: FontStyles.Bold);
            SetAnchors(langLabelText.rectTransform, 0.04f, 0.37f, 0.50f, 0.43f);

            langEnBtn = NotebookUITheme.CreateButton("LangEnBtn", settingsPanel, "English", () => L.SetLanguage(GameLanguage.English), 13.5f);
            SetAnchors(langEnBtn.GetComponent<RectTransform>(), 0.04f, 0.285f, 0.185f, 0.36f);

            langTrBtn = NotebookUITheme.CreateButton("LangTrBtn", settingsPanel, "Türkçe", () => L.SetLanguage(GameLanguage.Turkish), 13.5f);
            SetAnchors(langTrBtn.GetComponent<RectTransform>(), 0.198f, 0.285f, 0.343f, 0.36f);

            langEsBtn = NotebookUITheme.CreateButton("LangEsBtn", settingsPanel, "Español", () => L.SetLanguage(GameLanguage.Spanish), 13.5f);
            SetAnchors(langEsBtn.GetComponent<RectTransform>(), 0.355f, 0.285f, 0.50f, 0.36f);

            langPtBtn = NotebookUITheme.CreateButton("LangPtBtn", settingsPanel, "Português", () => L.SetLanguage(GameLanguage.Portuguese), 13.5f);
            SetAnchors(langPtBtn.GetComponent<RectTransform>(), 0.04f, 0.20f, 0.185f, 0.275f);

            langKoBtn = NotebookUITheme.CreateButton("LangKoBtn", settingsPanel, "한국어", () => L.SetLanguage(GameLanguage.Korean), 13.5f);
            SetAnchors(langKoBtn.GetComponent<RectTransform>(), 0.198f, 0.20f, 0.343f, 0.275f);

            langJaBtn = NotebookUITheme.CreateButton("LangJaBtn", settingsPanel, "日本語", () => L.SetLanguage(GameLanguage.Japanese), 13.5f);
            SetAnchors(langJaBtn.GetComponent<RectTransform>(), 0.355f, 0.20f, 0.50f, 0.275f);

            langPtBrBtn = NotebookUITheme.CreateButton("LangPtBrBtn", settingsPanel, "Português (BR)", () => L.SetLanguage(GameLanguage.BrazilianPortuguese), 13f);
            SetAnchors(langPtBrBtn.GetComponent<RectTransform>(), 0.04f, 0.115f, 0.26f, 0.19f);

            langEsLatamBtn = NotebookUITheme.CreateButton("LangEsLatamBtn", settingsPanel, "Español (LATAM)", () => L.SetLanguage(GameLanguage.LatinAmericanSpanish), 13f);
            SetAnchors(langEsLatamBtn.GetComponent<RectTransform>(), 0.28f, 0.115f, 0.50f, 0.19f);

            // Sağ Sütun: Tuşlar ve Kontroller Rehberi
            RectTransform ctrlBox = NotebookUITheme.CreatePanel("ControlsGuideBox", settingsPanel, NotebookUITheme.CardSurface, true);
            SetAnchors(ctrlBox, 0.53f, 0.16f, 0.96f, 0.82f);

            controlsHeaderText = NotebookUITheme.CreateText("CtrlHdr", ctrlBox, "", 18f, TextAlignmentOptions.Center, NotebookUITheme.InkBlack, FontStyles.Bold);
            SetAnchors(controlsHeaderText.rectTransform, 0.04f, 0.86f, 0.96f, 0.96f);

            controlsBodyText = NotebookUITheme.CreateText("CtrlBody", ctrlBox, "", 14f, TextAlignmentOptions.TopLeft, NotebookUITheme.InkBlack);
            SetAnchors(controlsBodyText.rectTransform, 0.05f, 0.04f, 0.95f, 0.84f);

            Button backBtn = NotebookUITheme.CreateButton("SettingsBackBtn", settingsPanel, "", () => ShowPage(MenuPage.Home), 16f);
            settingsBackLabel = backBtn.GetComponentInChildren<TextMeshProUGUI>();
            SetAnchors(backBtn.GetComponent<RectTransform>(), 0.34f, 0.03f, 0.66f, 0.13f);
        }

        private void BuildAboutPage()
        {
            aboutPanel = CreateCenteredCard("AboutPanel", 0.21f, 0.09f, 0.79f, 0.91f);

            // Üst Başlık: Solda yuvarlak Paperwork Studios logosu, ortada "Paper Work Studios", sağda yuvarlak oyun logosu
            RectTransform banner = NotebookUITheme.CreatePanel("AboutBanner", aboutPanel, NotebookUITheme.HeaderDark, false);
            SetAnchors(banner, 0.03f, 0.79f, 0.97f, 0.97f);

            CreateCircularLogo(banner, "Intro/company_logo", "AboutCompanyLogo", 0.02f, 0.08f, 0.16f, 0.92f);
            CreateCircularLogo(banner, "Intro/game_logo", "AboutGameLogo", 0.84f, 0.08f, 0.98f, 0.92f);

            TextMeshProUGUI title = NotebookUITheme.CreateText("AboutTitle", banner, "Paper Work Studios", 28f, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
            SetAnchors(title.rectTransform, 0.17f, 0.36f, 0.83f, 0.92f);

            TextMeshProUGUI subTitle = NotebookUITheme.CreateText("AboutSubTitle", banner, "CONQUEROR OF DIMENSION", 15f, TextAlignmentOptions.Center, new Color(0.95f, 0.86f, 0.62f, 1f), FontStyles.Bold);
            SetAnchors(subTitle.rectTransform, 0.17f, 0.08f, 0.83f, 0.36f);

            // Yapımcılar Kutusu (Testing çıkarıldı, üstte Yusuf Yazan yazıyor)
            RectTransform creditsBox = NotebookUITheme.CreatePanel("CreditsBox", aboutPanel, NotebookUITheme.CardSurface, true);
            SetAnchors(creditsBox, 0.06f, 0.18f, 0.94f, 0.76f);

            string credits =
                "<size=135%><b>Yusuf Yazan</b></size>\n\n" +
                "Game Creator & Director\n" +
                "Lead Game Designer  •  Lead Gameplay Programmer\n" +
                "Multiplayer & Network Architect\n" +
                "2D / 3D Artist & Modeler  •  UI / UX Designer\n" +
                "Sound & Music Director  •  Map & Economy Balancing\n\n" +
                "<size=92%>Everything in Conqueror of Dimension was crafted by Yusuf Yazan.</size>";

            TextMeshProUGUI creditsTxt = NotebookUITheme.CreateText("CreditsText", creditsBox, credits, 17.5f, TextAlignmentOptions.Center, NotebookUITheme.InkBlack, FontStyles.Bold);
            NotebookUITheme.StretchFull(creditsTxt.rectTransform, 14f);

            // Testers (Test Ediciler) Kutusu
            RectTransform testersBox = NotebookUITheme.CreatePanel("TestersBox", aboutPanel, NotebookUITheme.CardSurface, true);
            SetAnchors(testersBox, 0.06f, 0.18f, 0.94f, 0.76f);

            string testers =
                $"<size=125%><b>{L.T("TESTERS", "TEST EDİCİLER")}</b></size>\n\n" +
                "Yusuf Yazan\n" +
                "Arif Güneş Usta\n" +
                "Sudenaz Merve Sıgırta\n" +
                "Bilal Sarıtaş\n" +
                "Mehmet Şa\n" +
                "Yusuf Talha Şahintürk";

            TextMeshProUGUI testersTxt = NotebookUITheme.CreateText("TestersText", testersBox, testers, 19f, TextAlignmentOptions.Center, NotebookUITheme.InkBlack, FontStyles.Bold);
            NotebookUITheme.StretchFull(testersTxt.rectTransform, 16f);
            testersBox.gameObject.SetActive(false);

            // Alt Butonlar: Sol = Testers (Test Ediciler), Sağ = Back (Geri)
            TextMeshProUGUI testersBtnLabel = null;
            Button testersBtn = NotebookUITheme.CreateButton("AboutTestersBtn", aboutPanel, L.T("Testers", "Testers (Test Ediciler)"), () =>
            {
                bool showTesters = !testersBox.gameObject.activeSelf;
                testersBox.gameObject.SetActive(showTesters);
                creditsBox.gameObject.SetActive(!showTesters);
                if (testersBtnLabel != null)
                    testersBtnLabel.text = showTesters ? L.T("Credits", "Yapımcılar") : L.T("Testers", "Testers (Test Ediciler)");
            }, 15.5f, NotebookUITheme.ButtonSelected, Color.white);
            testersBtnLabel = testersBtn.GetComponentInChildren<TextMeshProUGUI>();
            SetAnchors(testersBtn.GetComponent<RectTransform>(), 0.10f, 0.04f, 0.48f, 0.14f);

            Button backBtn = NotebookUITheme.CreateButton("AboutBackBtn", aboutPanel, "Back", () =>
            {
                testersBox.gameObject.SetActive(false);
                creditsBox.gameObject.SetActive(true);
                if (testersBtnLabel != null)
                    testersBtnLabel.text = L.T("Testers", "Testers (Test Ediciler)");
                ShowPage(MenuPage.Home);
            }, 15.5f);
            aboutBackLabel = backBtn.GetComponentInChildren<TextMeshProUGUI>();
            SetAnchors(backBtn.GetComponent<RectTransform>(), 0.52f, 0.04f, 0.90f, 0.14f);
        }

        private static void CreateCircularLogo(Transform parent, string resourcePath, string objName, float x0, float y0, float x1, float y1)
        {
            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex == null) return;

            GameObject maskGo = new GameObject(objName + "_Mask", typeof(RectTransform), typeof(Image), typeof(Mask));
            maskGo.transform.SetParent(parent, false);
            RectTransform maskRt = maskGo.GetComponent<RectTransform>();
            SetAnchors(maskRt, x0, y0, x1, y1);

            Image maskImg = maskGo.GetComponent<Image>();
            maskImg.sprite = GetCircleMaskSprite();
            maskImg.raycastTarget = false;
            Mask mask = maskGo.GetComponent<Mask>();
            mask.showMaskGraphic = false;

            GameObject imgGo = new GameObject(objName, typeof(RectTransform), typeof(RawImage));
            imgGo.transform.SetParent(maskRt, false);
            NotebookUITheme.StretchFull(imgGo.GetComponent<RectTransform>(), 0f);
            RawImage ri = imgGo.GetComponent<RawImage>();
            ri.texture = tex;
            ri.raycastTarget = false;

            AspectRatioFitter arf = imgGo.AddComponent<AspectRatioFitter>();
            arf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            arf.aspectRatio = (float)tex.width / Mathf.Max(1, tex.height);
        }

        private static Sprite cachedCircleMaskSprite;
        private static Sprite GetCircleMaskSprite()
        {
            if (cachedCircleMaskSprite != null) return cachedCircleMaskSprite;
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float r = size * 0.5f;
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - r;
                    float dy = (y + 0.5f) - r;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((r - dist) * 1.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            cachedCircleMaskSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            return cachedCircleMaskSprite;
        }

        private RectTransform CreateCenteredCard(string name, float x0, float y0, float x1, float y1)
        {
            RectTransform rt = NotebookUITheme.CreatePanel(name, menuCanvas.transform, NotebookUITheme.PaperWhite, true, true);
            SetAnchors(rt, x0, y0, x1, y1);
            return rt;
        }

        private TextMeshProUGUI AddStepperRow(Transform parent, float yBottom, Func<string> getLabel, Action onPrev, Action onNext, float xMin = 0.05f, float xMax = 0.95f)
        {
            RectTransform row = NotebookUITheme.CreatePanel($"Row_{yBottom}", parent, NotebookUITheme.CardSurface, true);
            SetAnchors(row, xMin, yBottom, xMax, yBottom + 0.075f);

            TextMeshProUGUI label = NotebookUITheme.CreateText("Lbl", row, getLabel(), 15.5f, TextAlignmentOptions.MidlineLeft, style: FontStyles.Bold);
            label.gameObject.AddComponent<LocalizedRowLabel>().Bind(label, getLabel);
            SetAnchors(label.rectTransform, 0.03f, 0.1f, 0.45f, 0.9f);

            Button prev = NotebookUITheme.CreateButton("Prev", row, "<", () => onPrev?.Invoke(), 18f);
            SetAnchors(prev.GetComponent<RectTransform>(), 0.47f, 0.12f, 0.55f, 0.88f);

            TextMeshProUGUI val = NotebookUITheme.CreateText("Val", row, "", 15.5f, TextAlignmentOptions.Center, NotebookUITheme.InkBlack, FontStyles.Bold);
            SetAnchors(val.rectTransform, 0.56f, 0.1f, 0.88f, 0.9f);

            Button next = NotebookUITheme.CreateButton("Next", row, ">", () => onNext?.Invoke(), 18f);
            SetAnchors(next.GetComponent<RectTransform>(), 0.89f, 0.12f, 0.97f, 0.88f);

            return val;
        }

        private TMP_InputField CreateLabeledInput(Transform parent, string tag, string defaultVal, float x0, float y0, float x1, float y1)
        {
            TMP_InputField inp = NotebookUITheme.CreateInputField($"Inp_{tag}", parent, tag, defaultVal, 15f, 5);
            inp.contentType = TMP_InputField.ContentType.IntegerNumber;
            SetAnchors(inp.GetComponent<RectTransform>(), x0, y0, x1, y1);
            return inp;
        }

        private void CycleAlliance(int delta)
        {
            AllianceMode[] modes =
            {
                AllianceMode.FreeForAll,
                AllianceMode.Teams1v1,
                AllianceMode.Teams2v2,
                AllianceMode.Teams3v3,
                AllianceMode.Teams4v4,
                AllianceMode.Teams2v2v2
            };

            int idx = Array.IndexOf(modes, createAllianceMode);
            if (idx < 0) idx = 0;
            idx = (idx + delta + modes.Length) % modes.Length;
            createAllianceMode = modes[idx];
            RefreshCreateRoomValues();
        }

        private void CycleMap(int delta)
        {
            int idx = ((int)createMapPreset + delta + 4) % 4;
            createMapPreset = (MapPreset)idx;
            RefreshCreateRoomValues();
        }

        private void ApplyCreateOptionsToRoomSettings()
        {
            RoomSettings s = RoomSettings.Instance;
            if (s == null) return;

            s.maxPlayers = createPlayerCount;
            s.allianceMode = createAllianceMode;
            s.allianceType = GetAllianceDisplay(createAllianceMode);
            s.allowBetrayal = createAllowBetrayal;
            s.eliminateOnCapitalLoss = createEliminateOnCapitalLoss;
            s.firstDayDurationInSeconds = createFirstDayMinutes * 60;
            s.dayDurationInSeconds = createDayMinutes * 60;
            s.regionsPerPlayerInDraft = createDraftRegions;
            s.selectedMapPreset = createMapPreset;

            s.startingResources = new ResourceBundle(
                ParseIntOrDefault(woodInput, 300),
                ParseIntOrDefault(foodInput, 300),
                ParseIntOrDefault(stoneInput, 150),
                ParseIntOrDefault(ironInput, 0),
                ParseIntOrDefault(goldInput, 50)
            );
            s.startingBasePopulation = Mathf.Max(1, ParseIntOrDefault(popInput, 10));
            s.ResetDefaultTeamsAndColors();
        }

        private static int ParseIntOrDefault(TMP_InputField field, int fallback)
        {
            if (field == null || !int.TryParse(field.text.Trim(), out int v)) return fallback;
            return Mathf.Max(0, v);
        }

        private async void OnCreateOnlineRoomClicked()
        {
            ApplyCreateOptionsToRoomSettings();
            string pName = playerNameInput != null ? playerNameInput.text : "Commander";
            createStatusText.text = L.T("Creating Unity Lobby & Relay room...", "Unity Lobby ve Relay odası kuruluyor...");

            bool ok = await OnlineSessionManager.Instance.CreateOnlineRoomAsync(RoomSettings.Instance, pName);
            if (ok)
            {
                ShowPage(MenuPage.Lobby);
                RefreshLobbyUI();
            }
            else
            {
                createStatusText.text = OnlineSessionManager.Instance.StatusMessage;
            }
        }

        private void OnOfflineTestClicked()
        {
            ApplyCreateOptionsToRoomSettings();
            OnlineSessionManager.Instance?.StartOfflineLocalMatch();
        }

        private async void OnJoinOnlineRoomClicked()
        {
            string code = joinCodeInput != null ? joinCodeInput.text : string.Empty;
            string pName = playerNameInput != null ? playerNameInput.text : "Commander";
            joinStatusText.text = L.T("Connecting to room...", "Odaya bağlanılıyor...");

            bool ok = await OnlineSessionManager.Instance.JoinOnlineRoomByCodeAsync(code, pName);
            if (ok)
            {
                ShowPage(MenuPage.Lobby);
                RefreshLobbyUI();
            }
            else
            {
                joinStatusText.text = OnlineSessionManager.Instance.StatusMessage;
            }
        }

        private async void OnLeaveLobbyClicked()
        {
            if (OnlineSessionManager.Instance != null)
            {
                await OnlineSessionManager.Instance.LeaveRoomAsync();
            }
            ShowPage(MenuPage.Home);
        }

        private void ShowPage(MenuPage page)
        {
            if (hasShownInitialPage && activePage != page)
            {
                NotebookSoundFX.PlayPageTurn();
            }
            hasShownInitialPage = true;
            activePage = page;
            if (dimensionModal != null) dimensionModal.gameObject.SetActive(false);
            homePanel.gameObject.SetActive(page == MenuPage.Home);
            createPanel.gameObject.SetActive(page == MenuPage.CreateRoom);
            joinPanel.gameObject.SetActive(page == MenuPage.JoinRoom);
            lobbyPanel.gameObject.SetActive(page == MenuPage.Lobby);
            settingsPanel.gameObject.SetActive(page == MenuPage.Settings);
            aboutPanel.gameObject.SetActive(page == MenuPage.About);

            RefreshLocalizedTexts();
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            RefreshLocalizedTexts();
        }

        private void OnOnlineStatusChanged(string msg)
        {
            if (createStatusText != null && activePage == MenuPage.CreateRoom) createStatusText.text = msg;
            if (joinStatusText != null && activePage == MenuPage.JoinRoom) joinStatusText.text = msg;
            if (lobbyStatusText != null && activePage == MenuPage.Lobby) lobbyStatusText.text = msg;
        }

        private void RefreshLocalizedTexts()
        {
            if (homePanel == null) return;

            homeSubtitleText.text = L.T("Turn-Based Online Strategy on Graph Paper", "Kareli Defter Üzerinde Online Sıra Tabanlı Strateji");
            if (playerNamePlaceholder != null) playerNamePlaceholder.text = L.T("Commander Name...", "Komutan Adı...");
            homeButtonLabels[0].text = L.T("Create New Room", "Yeni Oda Kur");
            homeButtonLabels[1].text = L.T("Join Room", "Odaya Katıl");
            homeButtonLabels[2].text = L.T("Settings", "Ayarlar");
            homeButtonLabels[3].text = L.T("About", "Hakkında");
            homeButtonLabels[4].text = L.T("Exit", "Çıkış");
            if (tutorialButtonLabel != null) tutorialButtonLabel.text = L.T("Tutorial", "Öğretici");

            createTitleText.text = L.T("CREATE NEW ROOM", "YENİ ODA KUR");
            startResourcesHeaderText.text = L.T(
                "Starting Resources (Wood / Food / Stone / Iron / Gold / Pop):",
                "Başlangıç Kaynakları (Odun / Yemek / Taş / Demir / Altın / Nüfus):");
            createBackLabel.text = L.T("Back", "Geri");
            createOfflineLabel.text = L.T("Offline / Solo Test", "Çevrimdışı Test");
            createOnlineLabel.text = L.T("Create Online Room", "Online Oda Kur");

            joinTitleText.text = L.T("JOIN ROOM", "ODAYA KATIL");
            if (joinCodePlaceholder != null) joinCodePlaceholder.text = L.T("Enter 5-6 character code (e.g. X7K9P2)", "5-6 haneli kodu girin (örn. X7K9P2)");
            joinBackLabel.text = L.T("Back", "Geri");
            joinSubmitLabel.text = L.T("Join Online Room", "Odaya Katıl");

            lobbyTitleText.text = L.T("ROOM LOBBY", "ODA LOBİSİ");
            lobbyCopyLabel.text = L.T("Copy Code", "Kodu Kopyala");
            lobbyLeaveLabel.text = L.T("Leave Room", "Odadan Ayrıl");

            settingsTitleText.text = L.T("SETTINGS", "AYARLAR");
            settingsBackLabel.text = L.T("Back", "Geri");
            aboutBackLabel.text = L.T("Back", "Geri");

            foreach (LocalizedRowLabel lbl in GetComponentsInChildren<LocalizedRowLabel>(true))
            {
                lbl.Refresh();
            }

            RefreshCreateRoomValues();
            RefreshSettingsUI();
            RefreshLobbyUI();
        }

        private void RefreshCreateRoomValues()
        {
            if (createPlayersValueText == null) return;
            createPlayersValueText.text = $"{createPlayerCount} {L.T("Players", "Oyuncular")}";
            createAllianceValueText.text = GetAllianceDisplay(createAllianceMode);
            createBetrayalValueText.text = createAllowBetrayal ? L.T("ON (Allowed)", "AÇIK (İhanet Var)") : L.T("OFF (Fixed)", "KAPALI (Sabit)");
            if (createCapRuleValueText != null)
                createCapRuleValueText.text = createEliminateOnCapitalLoss
                    ? L.T("Yes (Fast Game)", "Evet (Hızlı Oyun)")
                    : L.T("No (Transfer Capital)", "Hayır (Başkent Taşınır)");
            if (createFirstDayDurationValueText != null)
                createFirstDayDurationValueText.text = $"{createFirstDayMinutes} {L.T("Min", "Dakika")}";
            createDurationValueText.text = $"{createDayMinutes} {L.T("Min", "Dakika")}";
            createDraftValueText.text = $"{createDraftRegions}";

            if (mapSectionHeaderText != null)
                mapSectionHeaderText.text = L.T("SELECT MAP", "HARİTA SEÇİMİ");
            if (mapNameValueText != null)
                mapNameValueText.text = GetMapDisplayName(createMapPreset);
            if (mapDetailsText != null)
                mapDetailsText.text = GetMapDetails(createMapPreset);
            if (mapPreviewImage != null)
            {
                if (!mapPreviewCache.TryGetValue(createMapPreset, out Texture2D tex) || tex == null)
                {
                    tex = NotebookMapBuilder.GenerateMapPreviewTexture(createMapPreset);
                    mapPreviewCache[createMapPreset] = tex;
                }
                mapPreviewImage.texture = tex;
            }
        }

        private static string GetMapDisplayName(MapPreset preset)
        {
            switch (preset)
            {
                case MapPreset.HorizontalIsland8: return L.T("Horizontal Isle (2-4P)", "Yatay Tek Ada (2-4 Kişilik)");
                case MapPreset.KidneyCrescent12: return L.T("Crescent / Kidney (2-4P)", "Hilal / Böbrek (2-4 Kişilik)");
                case MapPreset.TwinContinents16: return L.T("4-8 Players Classic", "4-8 Kişilik Klasik Harita");
                case MapPreset.LargeLAndIslands24: return L.T("Large L-Continent & Isles", "Büyük L Kıtası ve Adalar");
                default: return "Map";
            }
        }

        private static string GetMapDetails(MapPreset preset)
        {
            switch (preset)
            {
                case MapPreset.HorizontalIsland8: return L.T("8 Regions  |  Single Horizontal Island", "8 Parça  |  Tek Yatay Ada");
                case MapPreset.KidneyCrescent12: return L.T("12 Regions  |  Curved Crescent Island", "12 Parça  |  Hilal / Böbrek Ada");
                case MapPreset.TwinContinents16: return L.T("16 Regions  |  Twin Continents + Isle", "16 Parça  |  İki Kıta + Orta Ada");
                case MapPreset.LargeLAndIslands24: return L.T("24 Regions  |  Big L + Upper Isle + 2 Isles", "24 Parça  |  Büyük L + Üst Ada + 2 Küçük Ada");
                default: return "";
            }
        }

        private static string GetAllianceDisplay(AllianceMode mode)
        {
            switch (mode)
            {
                case AllianceMode.FreeForAll: return L.T("Free For All (1v1v1...)", "Herkes Tek (1v1v1...)");
                case AllianceMode.Teams1v1: return L.T("Duel (1v1)", "Teke Tek (1v1)");
                case AllianceMode.Teams2v2: return L.T("Teams (2v2)", "Takımlı (2v2)");
                case AllianceMode.Teams3v3: return L.T("Teams (3v3)", "Takımlı (3v3)");
                case AllianceMode.Teams4v4: return L.T("Teams (4v4)", "Takımlı (4v4)");
                case AllianceMode.Teams2v2v2: return L.T("Three Teams (2v2v2)", "Üçlü Takım (2v2v2)");
                default: return "FFA";
            }
        }

        private void RefreshSettingsUI()
        {
            if (musicLabelText == null) return;
            float vol = BackgroundMusic.Instance != null ? BackgroundMusic.Instance.Volume : 0.6f;
            bool muted = BackgroundMusic.Instance != null && BackgroundMusic.Instance.IsMuted;

            musicLabelText.text = $"{L.T("Music Volume", "Müzik Sesi")}: {Mathf.RoundToInt(vol * 100)}%";
            if (muteBtn != null)
            {
                TextMeshProUGUI mTxt = muteBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (mTxt != null) mTxt.text = muted ? L.T("Unmute", "Sesi Aç") : L.T("Mute", "Sustur");
            }

            if (sfxLabelText != null)
            {
                sfxLabelText.text = $"{L.T("Game Sound (SFX)", "Oyun Sesi (Efekt)")}: {Mathf.RoundToInt(NotebookSoundFX.Volume * 100)}%";
            }
            if (sfxMuteBtn != null)
            {
                TextMeshProUGUI sTxt = sfxMuteBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (sTxt != null) sTxt.text = NotebookSoundFX.IsMuted ? L.T("Unmute", "Sesi Aç") : L.T("Mute", "Sustur");
            }
            if (langLabelText != null) langLabelText.text = L.T("Language:", "Dil:");

            SetButtonSelected(langEnBtn, L.CurrentLanguage == GameLanguage.English);
            SetButtonSelected(langTrBtn, L.CurrentLanguage == GameLanguage.Turkish);
            SetButtonSelected(langEsBtn, L.CurrentLanguage == GameLanguage.Spanish);
            SetButtonSelected(langPtBtn, L.CurrentLanguage == GameLanguage.Portuguese);
            SetButtonSelected(langKoBtn, L.CurrentLanguage == GameLanguage.Korean);
            SetButtonSelected(langJaBtn, L.CurrentLanguage == GameLanguage.Japanese);
            SetButtonSelected(langPtBrBtn, L.CurrentLanguage == GameLanguage.BrazilianPortuguese);
            SetButtonSelected(langEsLatamBtn, L.CurrentLanguage == GameLanguage.LatinAmericanSpanish);

            if (controlsHeaderText != null)
                controlsHeaderText.text = L.T("CONTROLS & KEYBINDINGS", "TUŞLAR VE KONTROLLER");
            if (controlsBodyText != null)
            {
                controlsBodyText.text = L.T(
                    "• <b>W / A / S / D</b> or Arrow Keys: Move camera across map\n" +
                    "• <b>Mouse Wheel</b>: Zoom in / out\n" +
                    "• <b>Right / Middle Drag</b>: Pan map camera\n" +
                    "• <b>Left Click</b>: Select region, settlement or wall\n" +
                    "• <b>Double Click</b>: Open settlement view / demolish wall\n" +
                    "• <b>R</b>: Rotate Harbor or Bridge while placing\n" +
                    "• <b>Enter</b>: Open chat / view history / send message\n" +
                    "• <b>Tab</b>: Switch chat channel (ALL / TEAM)\n" +
                    "• <b>Esc</b>: Open Game Menu or cancel placement",
                    "• <b>W / A / S / D</b> veya Ok Tuşları: Haritada kamera hareketi\n" +
                    "• <b>Fare Tekerleği</b>: Yakınlaştır / Uzaklaştır\n" +
                    "• <b>Sağ / Orta Fare Sürükle</b>: Haritayı kaydır\n" +
                    "• <b>Sol Tık</b>: Bölge, yerleşke veya duvar seç\n" +
                    "• <b>Çift Tık</b>: Yerleşke iç görünümü aç / duvar yık\n" +
                    "• <b>R</b>: Liman veya Köprü kurarken yönünü döndür\n" +
                    "• <b>Enter</b>: Sohbeti aç / geçmişi gör / mesaj gönder\n" +
                    "• <b>Tab</b>: Sohbet kanalını değiştir (GENEL / TAKIM)\n" +
                    "• <b>Esc</b>: Oyun menüsünü aç / kapat veya işlemi iptal et");
            }
        }

        private void RefreshLobbyUI()
        {
            if (lobbyPanel == null || RoomSettings.Instance == null) return;

            RoomSettings rs = RoomSettings.Instance;
            string code = OnlineSessionManager.Instance != null && !string.IsNullOrEmpty(OnlineSessionManager.Instance.ActiveRoomCode)
                ? OnlineSessionManager.Instance.ActiveRoomCode
                : rs.roomCode;

            bool isHost = OnlineSessionManager.Instance == null || OnlineSessionManager.Instance.IsHost || !OnlineSessionManager.Instance.IsOnlineSession;
            if (isHost || !lobbyMapUserBrowsing)
                lobbyPreviewedMap = rs.selectedMapPreset;

            lobbyCodeBigText.text = $"{L.T("ROOM CODE", "ODA KODU")}: {code}";
            lobbySettingsSummaryText.text =
                $"<b>{L.T("GAME RULES", "OYUN KURALLARI")}</b>\n" +
                $"• {L.T("Active Map", "Seçili Harita")}: {GetMapDisplayName(rs.selectedMapPreset)}\n" +
                $"• {L.T("Mode", "Mod")}: {GetAllianceDisplay(rs.allianceMode)}  |  {L.T("Betrayal", "İhanet")}: {(rs.allowBetrayal ? L.T("ON", "Açık") : L.T("OFF", "Kapalı"))}\n" +
                $"• {L.T("Day 1", "1. Gün")}: {rs.firstDayDurationInSeconds / 60} {L.T("Min", "Dk")}  |  {L.T("Day 2+", "Sonraki")}: {rs.dayDurationInSeconds / 60} {L.T("Min", "Dk")}\n" +
                $"• {L.T("Draft", "Seçim")}: {rs.regionsPerPlayerInDraft} {L.T("Regions", "Bölge")}  |  {L.T("Start Pop", "Başl. Nüfus")}: {rs.startingBasePopulation}\n" +
                $"• {L.T("Start Res", "Başl. Kaynak")}: {rs.startingResources.wood}W / {rs.startingResources.food}F / {rs.startingResources.stone}S / {rs.startingResources.iron}I / {rs.startingResources.gold}G";

            if (lobbyMapHeaderText != null)
            {
                bool showingActive = lobbyPreviewedMap == rs.selectedMapPreset;
                lobbyMapHeaderText.text = isHost
                    ? L.T("HOST MAP SELECTION (LIVE)", "KURUCU HARİTA SEÇİMİ (CANLI)")
                    : (showingActive
                        ? L.T("ACTIVE ROOM MAP (BROWSE < >)", "ODA HARİTASI (DİĞERLERİNİ GÖR < >)")
                        : L.T("PREVIEWING MAP (HOST CHOOSES)", "ÖNİZLEME (SEÇİLİ DEĞİL)"));
            }
            if (lobbyMapNameText != null) lobbyMapNameText.text = GetMapDisplayName(lobbyPreviewedMap);
            if (lobbyMapDetailsText != null) lobbyMapDetailsText.text = GetMapDetails(lobbyPreviewedMap);
            if (lobbyMapPreviewImage != null)
            {
                if (!mapPreviewCache.TryGetValue(lobbyPreviewedMap, out Texture2D tex) || tex == null)
                {
                    tex = NotebookMapBuilder.GenerateMapPreviewTexture(lobbyPreviewedMap);
                    mapPreviewCache[lobbyPreviewedMap] = tex;
                }
                lobbyMapPreviewImage.texture = tex;
            }

            List<string> players = OnlineSessionManager.Instance != null
                ? OnlineSessionManager.Instance.GetLobbyPlayerLabels()
                : new List<string> { L.T("Player 1", "Oyuncu 1") };

            lobbyPlayersListText.text = $"{L.T("Connected Players", "Bağlı Oyuncular")} ({players.Count}/{rs.maxPlayers}):\n\n• " +
                string.Join("\n• ", players);

            if (lobbyColorSwatch != null)
                lobbyColorSwatch.color = RoomSettings.PlayerColorPalette[Mathf.Abs(localLobbyColorIdx) % RoomSettings.PlayerColorPalette.Length];
            if (lobbyColorNameText != null)
                lobbyColorNameText.text = RoomSettings.GetColorDisplayName(localLobbyColorIdx);
            if (lobbyTeamGroup != null)
            {
                bool showTeam = rs.IsTeamMode();
                lobbyTeamGroup.gameObject.SetActive(showTeam);
                if (showTeam && lobbyTeamLetterText != null)
                {
                    int clampedTeam = Mathf.Clamp(localLobbyTeamIdx, 0, Mathf.Max(0, rs.GetMaxTeamCount() - 1));
                    lobbyTeamLetterText.text = $"{L.T("Team", "Takım")} {(char)('A' + clampedTeam)}";
                }
            }

            lobbyStartMatchBtn.interactable = isHost;
            lobbyStartMatchLabel.text = isHost
                ? L.T("Start Match", "Oyunu Başlat")
                : L.T("Waiting for Host...", "Kurucu Bekleniyor...");
        }

        private static void SetButtonSelected(Button btn, bool selected)
        {
            if (btn == null) return;
            Image img = btn.GetComponent<Image>();
            TextMeshProUGUI txt = btn.GetComponentInChildren<TextMeshProUGUI>();
            if (img != null) img.color = selected ? NotebookUITheme.ButtonSelected : NotebookUITheme.ButtonNormal;
            if (txt != null) txt.color = selected ? Color.white : NotebookUITheme.InkBlack;
        }

        private static void SetAnchors(RectTransform rt, float x0, float y0, float x1, float y1)
        {
            rt.anchorMin = new Vector2(x0, y0);
            rt.anchorMax = new Vector2(x1, y1);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private void StartTutorialMatch()
        {
            if (RoomSettings.Instance != null)
            {
                string localName = playerNameInput != null && !string.IsNullOrWhiteSpace(playerNameInput.text)
                    ? playerNameInput.text.Trim()
                    : PlayerPrefs.GetString("COD_PlayerName", "Commander");

                RoomSettings.Instance.isTutorialMode = true;
                RoomSettings.Instance.maxPlayers = 2;
                RoomSettings.Instance.regionsPerPlayerInDraft = 1;
                RoomSettings.Instance.selectedMapPreset = MapPreset.TutorialIsland2;
                RoomSettings.Instance.allianceMode = AllianceMode.Teams1v1;
                RoomSettings.Instance.allowBetrayal = false;
                RoomSettings.Instance.eliminateOnCapitalLoss = true;
                RoomSettings.Instance.firstDayDurationInSeconds = 3600;
                RoomSettings.Instance.dayDurationInSeconds = 3600;
                RoomSettings.Instance.startingResources = new ResourceBundle(400, 400, 200, 50, 100);
                RoomSettings.Instance.playerNames[0] = localName;
                RoomSettings.Instance.playerNames[1] = L.T("Bot Commander", "Bot Komutan");
                RoomSettings.Instance.playerColorIndices[0] = 1; // Mavi
                RoomSettings.Instance.playerColorIndices[1] = 0; // Kırmızı
            }

            OnlineSessionManager.Instance?.StartOfflineLocalMatch();
        }

        private static void QuitGame()
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }

    internal class LocalizedRowLabel : MonoBehaviour
    {
        private TextMeshProUGUI target;
        private Func<string> getter;

        public void Bind(TextMeshProUGUI target, Func<string> getter)
        {
            this.target = target;
            this.getter = getter;
        }

        public void Refresh()
        {
            if (target != null && getter != null) target.text = getter();
        }
    }
}
