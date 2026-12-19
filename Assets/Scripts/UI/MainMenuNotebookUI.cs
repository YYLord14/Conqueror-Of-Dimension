using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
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
        private TMP_InputField playerNameInput;
        private TextMeshProUGUI playerNamePlaceholder;
        private TextMeshProUGUI homeSubtitleText;
        private TextMeshProUGUI[] homeButtonLabels = new TextMeshProUGUI[5];

        // Create Room State
        private int createPlayerCount = 4;
        private AllianceMode createAllianceMode = AllianceMode.FreeForAll;
        private bool createAllowBetrayal = false;
        private int createDayMinutes = 5;
        private int createDraftRegions = 4;
        private MapPreset createMapPreset = MapPreset.TwinContinents16;

        private TextMeshProUGUI createTitleText;
        private TextMeshProUGUI createPlayersValueText;
        private TextMeshProUGUI createAllianceValueText;
        private TextMeshProUGUI createBetrayalValueText;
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

        // Settings
        private TextMeshProUGUI settingsTitleText;
        private TextMeshProUGUI musicLabelText;
        private Button muteBtn;
        private Slider volumeSlider;
        private TextMeshProUGUI langLabelText;
        private Button langEnBtn;
        private Button langTrBtn;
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
            homePanel = CreateCenteredCard("HomePanel", 0.28f, 0.12f, 0.72f, 0.88f);

            RectTransform banner = NotebookUITheme.CreatePanel("TitleBanner", homePanel, NotebookUITheme.HeaderDark, false);
            SetAnchors(banner, 0.03f, 0.82f, 0.97f, 0.97f);

            TextMeshProUGUI title = NotebookUITheme.CreateText("GameTitle", banner, "CONQUEROR OF DIMENSION", 30f, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
            NotebookUITheme.StretchFull(title.rectTransform, 6f);

            homeSubtitleText = NotebookUITheme.CreateText("Subtitle", homePanel, "", 15f, TextAlignmentOptions.Center, NotebookUITheme.SlateGray, FontStyles.Bold);
            SetAnchors(homeSubtitleText.rectTransform, 0.05f, 0.74f, 0.95f, 0.81f);

            string savedName = PlayerPrefs.GetString("COD_PlayerName", "Commander");
            playerNameInput = NotebookUITheme.CreateInputField("PlayerNameInput", homePanel, "Commander Name...", savedName, 17f, 18);
            playerNamePlaceholder = playerNameInput.placeholder as TextMeshProUGUI;
            SetAnchors(playerNameInput.GetComponent<RectTransform>(), 0.15f, 0.64f, 0.85f, 0.72f);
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
                float yTop = 0.60f - idx * 0.112f;
                float yBot = yTop - 0.092f;
                bool isPrimary = (idx == 0);
                Button btn = NotebookUITheme.CreateButton($"MenuBtn_{idx}", homePanel, "", () => actions[idx].Invoke(), 18f,
                    isPrimary ? NotebookUITheme.ButtonSelected : NotebookUITheme.ButtonNormal,
                    isPrimary ? Color.white : NotebookUITheme.InkBlack);
                SetAnchors(btn.GetComponent<RectTransform>(), 0.15f, yBot, 0.85f, yTop);
                homeButtonLabels[idx] = btn.GetComponentInChildren<TextMeshProUGUI>();
            }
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

            createBetrayalValueText = AddStepperRow(createPanel, 0.61f,
                () => L.T("Allow Betrayal", "İhanet İzni"),
                () => { createAllowBetrayal = !createAllowBetrayal; RefreshCreateRoomValues(); },
                () => { createAllowBetrayal = !createAllowBetrayal; RefreshCreateRoomValues(); },
                0.03f, 0.56f);

            createDurationValueText = AddStepperRow(createPanel, 0.52f,
                () => L.T("Day Duration", "Gün Süresi"),
                () => { createDayMinutes = createDayMinutes <= 1 ? 10 : createDayMinutes - 1; RefreshCreateRoomValues(); },
                () => { createDayMinutes = createDayMinutes >= 10 ? 1 : createDayMinutes + 1; RefreshCreateRoomValues(); },
                0.03f, 0.56f);

            createDraftValueText = AddStepperRow(createPanel, 0.43f,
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
            lobbyPanel = CreateCenteredCard("LobbyPanel", 0.20f, 0.10f, 0.80f, 0.90f);

            RectTransform banner = NotebookUITheme.CreatePanel("LobbyBanner", lobbyPanel, NotebookUITheme.HeaderDark, false);
            SetAnchors(banner, 0.02f, 0.86f, 0.98f, 0.97f);
            lobbyTitleText = NotebookUITheme.CreateText("LobbyTitle", banner, "", 24f, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
            NotebookUITheme.StretchFull(lobbyTitleText.rectTransform, 4f);

            RectTransform codeCard = NotebookUITheme.CreatePanel("LobbyCodeBox", lobbyPanel, NotebookUITheme.PanelMuted, true);
            SetAnchors(codeCard, 0.05f, 0.71f, 0.95f, 0.84f);

            lobbyCodeBigText = NotebookUITheme.CreateText("CodeTxt", codeCard, "", 22f, TextAlignmentOptions.MidlineLeft, style: FontStyles.Bold);
            SetAnchors(lobbyCodeBigText.rectTransform, 0.04f, 0.1f, 0.70f, 0.9f);

            Button copyBtn = NotebookUITheme.CreateButton("CopyCodeBtn", codeCard, "", () =>
            {
                string code = OnlineSessionManager.Instance != null ? OnlineSessionManager.Instance.ActiveRoomCode : RoomSettings.Instance.roomCode;
                GUIUtility.systemCopyBuffer = code;
                lobbyStatusText.text = L.T($"Copied code: {code}", $"Kod kopyalandı: {code}");
            }, 15f);
            lobbyCopyLabel = copyBtn.GetComponentInChildren<TextMeshProUGUI>();
            SetAnchors(copyBtn.GetComponent<RectTransform>(), 0.72f, 0.15f, 0.97f, 0.85f);

            lobbySettingsSummaryText = NotebookUITheme.CreateText("LobbySettings", lobbyPanel, "", 14.5f, TextAlignmentOptions.TopLeft, NotebookUITheme.SlateGray, FontStyles.Bold);
            SetAnchors(lobbySettingsSummaryText.rectTransform, 0.05f, 0.56f, 0.95f, 0.69f);

            RectTransform playersBox = NotebookUITheme.CreatePanel("PlayersListBox", lobbyPanel, NotebookUITheme.CardSurface, true);
            SetAnchors(playersBox, 0.05f, 0.24f, 0.95f, 0.54f);

            lobbyPlayersListText = NotebookUITheme.CreateText("PlayersTxt", playersBox, "", 16f, TextAlignmentOptions.TopLeft, NotebookUITheme.InkBlack);
            NotebookUITheme.StretchFull(lobbyPlayersListText.rectTransform, 12f);

            lobbyStatusText = NotebookUITheme.CreateText("LobbyStatus", lobbyPanel, "", 14f, TextAlignmentOptions.Center, NotebookUITheme.SlateGray);
            SetAnchors(lobbyStatusText.rectTransform, 0.05f, 0.16f, 0.95f, 0.23f);

            Button leaveBtn = NotebookUITheme.CreateButton("LeaveLobbyBtn", lobbyPanel, "", OnLeaveLobbyClicked, 16f);
            lobbyLeaveLabel = leaveBtn.GetComponentInChildren<TextMeshProUGUI>();
            SetAnchors(leaveBtn.GetComponent<RectTransform>(), 0.05f, 0.04f, 0.36f, 0.14f);

            lobbyStartMatchBtn = NotebookUITheme.CreateButton("StartMatchBtn", lobbyPanel, "", () =>
            {
                OnlineSessionManager.Instance?.HostStartMatch();
            }, 17f, NotebookUITheme.ButtonSelected, Color.white);
            lobbyStartMatchLabel = lobbyStartMatchBtn.GetComponentInChildren<TextMeshProUGUI>();
            SetAnchors(lobbyStartMatchBtn.GetComponent<RectTransform>(), 0.40f, 0.04f, 0.95f, 0.14f);
        }

        private void BuildSettingsPage()
        {
            settingsPanel = CreateCenteredCard("SettingsPanel", 0.25f, 0.18f, 0.75f, 0.82f);

            RectTransform banner = NotebookUITheme.CreatePanel("SettingsBanner", settingsPanel, NotebookUITheme.HeaderDark, false);
            SetAnchors(banner, 0.03f, 0.82f, 0.97f, 0.96f);
            settingsTitleText = NotebookUITheme.CreateText("SettingsTitle", banner, "", 25f, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
            NotebookUITheme.StretchFull(settingsTitleText.rectTransform, 4f);

            float initVol = BackgroundMusic.Instance != null ? BackgroundMusic.Instance.Volume : 0.6f;
            musicLabelText = NotebookUITheme.CreateText("MusicLbl", settingsPanel, "", 17f, TextAlignmentOptions.MidlineLeft, style: FontStyles.Bold);
            SetAnchors(musicLabelText.rectTransform, 0.08f, 0.66f, 0.62f, 0.76f);

            muteBtn = NotebookUITheme.CreateButton("MuteBtn", settingsPanel, "", () =>
            {
                BackgroundMusic.Instance?.ToggleMute();
                RefreshSettingsUI();
            }, 15f);
            SetAnchors(muteBtn.GetComponent<RectTransform>(), 0.66f, 0.66f, 0.92f, 0.76f);

            volumeSlider = NotebookUITheme.CreateSlider("VolumeSlider", settingsPanel, 0f, 1f, initVol, val =>
            {
                BackgroundMusic.Instance?.SetVolume(val);
                RefreshSettingsUI();
            });
            SetAnchors(volumeSlider.GetComponent<RectTransform>(), 0.08f, 0.54f, 0.92f, 0.62f);

            langLabelText = NotebookUITheme.CreateText("LangLbl", settingsPanel, "", 17f, TextAlignmentOptions.MidlineLeft, style: FontStyles.Bold);
            SetAnchors(langLabelText.rectTransform, 0.08f, 0.38f, 0.92f, 0.48f);

            langEnBtn = NotebookUITheme.CreateButton("LangEnBtn", settingsPanel, "English", () => L.SetLanguage(GameLanguage.English), 16f);
            SetAnchors(langEnBtn.GetComponent<RectTransform>(), 0.08f, 0.25f, 0.48f, 0.36f);

            langTrBtn = NotebookUITheme.CreateButton("LangTrBtn", settingsPanel, "Türkçe", () => L.SetLanguage(GameLanguage.Turkish), 16f);
            SetAnchors(langTrBtn.GetComponent<RectTransform>(), 0.52f, 0.25f, 0.92f, 0.36f);

            Button backBtn = NotebookUITheme.CreateButton("SettingsBackBtn", settingsPanel, "", () => ShowPage(MenuPage.Home), 16f);
            settingsBackLabel = backBtn.GetComponentInChildren<TextMeshProUGUI>();
            SetAnchors(backBtn.GetComponent<RectTransform>(), 0.30f, 0.06f, 0.70f, 0.17f);
        }

        private void BuildAboutPage()
        {
            aboutPanel = CreateCenteredCard("AboutPanel", 0.23f, 0.11f, 0.77f, 0.89f);

            RectTransform banner = NotebookUITheme.CreatePanel("AboutBanner", aboutPanel, NotebookUITheme.HeaderDark, false);
            SetAnchors(banner, 0.03f, 0.84f, 0.97f, 0.96f);
            TextMeshProUGUI title = NotebookUITheme.CreateText("AboutTitle", banner, "ABOUT — CONQUEROR OF DIMENSION", 23f, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
            NotebookUITheme.StretchFull(title.rectTransform, 4f);

            RectTransform box = NotebookUITheme.CreatePanel("CreditsBox", aboutPanel, NotebookUITheme.CardSurface, true);
            SetAnchors(box, 0.07f, 0.19f, 0.93f, 0.81f);

            string credits =
                "Game Creator & Director:  Yusuf\n" +
                "Lead Game Designer:  Yusuf\n" +
                "Lead Gameplay Programmer:  Yusuf\n" +
                "Multiplayer & Network Architect:  Yusuf\n" +
                "2D / 3D Artist & Modeler:  Yusuf\n" +
                "UI / UX Designer:  Yusuf\n" +
                "Sound & Music Director:  Yusuf\n" +
                "Map & Economy Balancing:  Yusuf\n" +
                "Quality Assurance & Testing:  Yusuf\n\n" +
                "Everything in Conqueror of Dimension was crafted by Yusuf.";

            TextMeshProUGUI creditsTxt = NotebookUITheme.CreateText("CreditsText", box, credits, 17f, TextAlignmentOptions.Center, NotebookUITheme.InkBlack, FontStyles.Bold);
            NotebookUITheme.StretchFull(creditsTxt.rectTransform, 14f);

            Button backBtn = NotebookUITheme.CreateButton("AboutBackBtn", aboutPanel, "Back", () => ShowPage(MenuPage.Home), 16f);
            aboutBackLabel = backBtn.GetComponentInChildren<TextMeshProUGUI>();
            SetAnchors(backBtn.GetComponent<RectTransform>(), 0.30f, 0.05f, 0.70f, 0.15f);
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
            activePage = page;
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
            if (langLabelText != null) langLabelText.text = L.T("Language:", "Dil:");

            SetButtonSelected(langEnBtn, L.CurrentLanguage == GameLanguage.English);
            SetButtonSelected(langTrBtn, L.CurrentLanguage == GameLanguage.Turkish);
        }

        private void RefreshLobbyUI()
        {
            if (lobbyPanel == null || RoomSettings.Instance == null) return;

            string code = OnlineSessionManager.Instance != null && !string.IsNullOrEmpty(OnlineSessionManager.Instance.ActiveRoomCode)
                ? OnlineSessionManager.Instance.ActiveRoomCode
                : RoomSettings.Instance.roomCode;

            lobbyCodeBigText.text = $"{L.T("ROOM CODE", "ODA KODU")}: {code}";
            lobbySettingsSummaryText.text =
                $"{L.T("Map", "Harita")}: {GetMapDisplayName(RoomSettings.Instance.selectedMapPreset)}  |  " +
                $"{L.T("Max Players", "Oyuncular")}: {RoomSettings.Instance.maxPlayers}  |  " +
                $"{L.T("Mode", "Mod")}: {GetAllianceDisplay(RoomSettings.Instance.allianceMode)}  |  " +
                $"{L.T("Betrayal", "İhanet")}: {(RoomSettings.Instance.allowBetrayal ? L.T("ON", "Açık") : L.T("OFF", "Kapalı"))}  |  " +
                $"{L.T("Day", "Gün")}: {RoomSettings.Instance.dayDurationInSeconds / 60} {L.T("Min", "Dk")}";

            List<string> players = OnlineSessionManager.Instance != null
                ? OnlineSessionManager.Instance.GetLobbyPlayerLabels()
                : new List<string> { L.T("Player 1", "Oyuncu 1") };

            lobbyPlayersListText.text = $"{L.T("Connected Players", "Bağlı Oyuncular")} ({players.Count}/{RoomSettings.Instance.maxPlayers}):\n\n• " +
                string.Join("\n• ", players);

            bool isHost = OnlineSessionManager.Instance == null || OnlineSessionManager.Instance.IsHost || !OnlineSessionManager.Instance.IsOnlineSession;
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
