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
        private TextMeshProUGUI homeSubtitleText;
        private TextMeshProUGUI[] homeButtonLabels = new TextMeshProUGUI[5];

        // Create Room State
        private int createPlayerCount = 4;
        private AllianceMode createAllianceMode = AllianceMode.FreeForAll;
        private bool createAllowBetrayal = false;
        private int createDayMinutes = 5;
        private int createDraftRegions = 4;

        private TextMeshProUGUI createTitleText;
        private TextMeshProUGUI createPlayersValueText;
        private TextMeshProUGUI createAllianceValueText;
        private TextMeshProUGUI createBetrayalValueText;
        private TextMeshProUGUI createDurationValueText;
        private TextMeshProUGUI createDraftValueText;
        private TMP_InputField woodInput, foodInput, stoneInput, ironInput, goldInput, popInput;
        private TextMeshProUGUI createStatusText;

        // Join Room
        private TextMeshProUGUI joinTitleText;
        private TMP_InputField joinCodeInput;
        private TextMeshProUGUI joinStatusText;

        // Lobby
        private TextMeshProUGUI lobbyTitleText;
        private TextMeshProUGUI lobbyCodeBigText;
        private TextMeshProUGUI lobbySettingsSummaryText;
        private TextMeshProUGUI lobbyPlayersListText;
        private TextMeshProUGUI lobbyStatusText;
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
        }

        private void Update()
        {
            // Arka plan kareli kağıt dokusunu ekran oranına göre net tut
            if (paperBackground != null)
            {
                float aspect = Screen.width / Mathf.Max(1f, (float)Screen.height);
                paperBackground.uvRect = new Rect(0f, 0f, 16f * aspect, 16f);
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

            // Kameralar üst objesini kapatma; yalnızca 1 ana kamerayı açık bırak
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

            // Tam ekran kareli kağıt arka planı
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
            homePanel = CreateCenteredCard("HomePanel", 0.30f, 0.14f, 0.70f, 0.88f);

            TextMeshProUGUI title = NotebookUITheme.CreateText("GameTitle", homePanel, "CONQUEROR OF DIMENSION", 30f, TextAlignmentOptions.Center, NotebookUITheme.InkBlack, FontStyles.Bold);
            title.rectTransform.anchorMin = new Vector2(0.05f, 0.82f);
            title.rectTransform.anchorMax = new Vector2(0.95f, 0.96f);
            title.rectTransform.offsetMin = Vector2.zero;
            title.rectTransform.offsetMax = Vector2.zero;

            homeSubtitleText = NotebookUITheme.CreateText("Subtitle", homePanel, "", 14f, TextAlignmentOptions.Center, NotebookUITheme.SlateGray);
            homeSubtitleText.rectTransform.anchorMin = new Vector2(0.05f, 0.75f);
            homeSubtitleText.rectTransform.anchorMax = new Vector2(0.95f, 0.83f);
            homeSubtitleText.rectTransform.offsetMin = Vector2.zero;
            homeSubtitleText.rectTransform.offsetMax = Vector2.zero;

            string savedName = PlayerPrefs.GetString("COD_PlayerName", "Commander");
            playerNameInput = NotebookUITheme.CreateInputField("PlayerNameInput", homePanel, "Commander Name...", savedName, 15f, 18);
            RectTransform pnRt = playerNameInput.GetComponent<RectTransform>();
            pnRt.anchorMin = new Vector2(0.16f, 0.64f);
            pnRt.anchorMax = new Vector2(0.84f, 0.72f);
            pnRt.offsetMin = Vector2.zero;
            pnRt.offsetMax = Vector2.zero;
            playerNameInput.onEndEdit.AddListener(v =>
            {
                PlayerPrefs.SetString("COD_PlayerName", string.IsNullOrWhiteSpace(v) ? "Commander" : v.Trim());
                PlayerPrefs.Save();
            });

            string[] defaultNames = { "Create New Room", "Join Room", "Settings", "About", "Exit" };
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
                Button btn = NotebookUITheme.CreateButton($"MenuBtn_{idx}", homePanel, defaultNames[idx], () => actions[idx].Invoke(), 17f,
                    isPrimary ? NotebookUITheme.ButtonSelected : NotebookUITheme.ButtonNormal,
                    isPrimary ? Color.white : NotebookUITheme.InkBlack);
                RectTransform rt = btn.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.16f, yBot);
                rt.anchorMax = new Vector2(0.84f, yTop);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                homeButtonLabels[idx] = btn.GetComponentInChildren<TextMeshProUGUI>();
            }
        }

        private void BuildCreateRoomPage()
        {
            createPanel = CreateCenteredCard("CreateRoomPanel", 0.20f, 0.08f, 0.80f, 0.92f);

            createTitleText = NotebookUITheme.CreateText("CreateTitle", createPanel, "CREATE NEW ROOM", 24f, TextAlignmentOptions.Center, style: FontStyles.Bold);
            SetAnchors(createTitleText.rectTransform, 0.05f, 0.88f, 0.95f, 0.97f);

            // Seçenek Satırları
            createPlayersValueText = AddStepperRow(createPanel, 0.78f,
                () => L.T("Players", "Oyuncu Sayısı"),
                () => { createPlayerCount = createPlayerCount <= 2 ? 8 : createPlayerCount - 1; RefreshCreateRoomValues(); },
                () => { createPlayerCount = createPlayerCount >= 8 ? 2 : createPlayerCount + 1; RefreshCreateRoomValues(); });

            createAllianceValueText = AddStepperRow(createPanel, 0.69f,
                () => L.T("Alliance Mode", "İttifak Modu"),
                () => CycleAlliance(-1),
                () => CycleAlliance(+1));

            createBetrayalValueText = AddStepperRow(createPanel, 0.60f,
                () => L.T("Allow Betrayal", "İhanet Olsun mu?"),
                () => { createAllowBetrayal = !createAllowBetrayal; RefreshCreateRoomValues(); },
                () => { createAllowBetrayal = !createAllowBetrayal; RefreshCreateRoomValues(); });

            createDurationValueText = AddStepperRow(createPanel, 0.51f,
                () => L.T("Day Duration", "Gün Süresi"),
                () => { createDayMinutes = createDayMinutes <= 1 ? 10 : createDayMinutes - 1; RefreshCreateRoomValues(); },
                () => { createDayMinutes = createDayMinutes >= 10 ? 1 : createDayMinutes + 1; RefreshCreateRoomValues(); });

            createDraftValueText = AddStepperRow(createPanel, 0.42f,
                () => L.T("Draft Regions / Player", "Kişi Başı Bölge"),
                () => { createDraftRegions = createDraftRegions <= 2 ? 8 : createDraftRegions - 1; RefreshCreateRoomValues(); },
                () => { createDraftRegions = createDraftRegions >= 8 ? 2 : createDraftRegions + 1; RefreshCreateRoomValues(); });

            // Başlangıç Kaynakları Satırı
            TextMeshProUGUI resLbl = NotebookUITheme.CreateText("StartResLbl", createPanel, "Starting Resources (Wood / Food / Stone / Iron / Gold / Pop):", 13.5f, TextAlignmentOptions.MidlineLeft, NotebookUITheme.InkBlack, FontStyles.Bold);
            SetAnchors(resLbl.rectTransform, 0.05f, 0.34f, 0.95f, 0.40f);

            woodInput = CreateLabeledInput(createPanel, "W", "300", 0.05f, 0.25f, 0.19f, 0.33f);
            foodInput = CreateLabeledInput(createPanel, "F", "300", 0.205f, 0.25f, 0.345f, 0.33f);
            stoneInput = CreateLabeledInput(createPanel, "S", "150", 0.36f, 0.25f, 0.50f, 0.33f);
            ironInput = CreateLabeledInput(createPanel, "I", "0", 0.515f, 0.25f, 0.655f, 0.33f);
            goldInput = CreateLabeledInput(createPanel, "G", "50", 0.67f, 0.25f, 0.805f, 0.33f);
            popInput = CreateLabeledInput(createPanel, "Pop", "10", 0.82f, 0.25f, 0.95f, 0.33f);

            createStatusText = NotebookUITheme.CreateText("CreateStatus", createPanel, "", 13f, TextAlignmentOptions.Center, NotebookUITheme.SlateGray);
            SetAnchors(createStatusText.rectTransform, 0.05f, 0.16f, 0.95f, 0.23f);

            Button backBtn = NotebookUITheme.CreateButton("CreateBackBtn", createPanel, "Back", () => ShowPage(MenuPage.Home), 15f);
            SetAnchors(backBtn.GetComponent<RectTransform>(), 0.05f, 0.04f, 0.26f, 0.14f);

            Button offlineBtn = NotebookUITheme.CreateButton("OfflineTestBtn", createPanel, "Offline / Solo Test", OnOfflineTestClicked, 14f);
            SetAnchors(offlineBtn.GetComponent<RectTransform>(), 0.28f, 0.04f, 0.58f, 0.14f);

            Button hostOnlineBtn = NotebookUITheme.CreateButton("HostOnlineBtn", createPanel, "Create Online Room", OnCreateOnlineRoomClicked, 15f,
                NotebookUITheme.ButtonSelected, Color.white);
            SetAnchors(hostOnlineBtn.GetComponent<RectTransform>(), 0.60f, 0.04f, 0.95f, 0.14f);
        }

        private void BuildJoinRoomPage()
        {
            joinPanel = CreateCenteredCard("JoinRoomPanel", 0.28f, 0.24f, 0.72f, 0.76f);

            joinTitleText = NotebookUITheme.CreateText("JoinTitle", joinPanel, "JOIN ROOM", 26f, TextAlignmentOptions.Center, style: FontStyles.Bold);
            SetAnchors(joinTitleText.rectTransform, 0.05f, 0.78f, 0.95f, 0.94f);

            joinCodeInput = NotebookUITheme.CreateInputField("JoinCodeInput", joinPanel, "Enter 5-6 character code (e.g. X7K9P2)", "", 20f, 8);
            SetAnchors(joinCodeInput.GetComponent<RectTransform>(), 0.12f, 0.52f, 0.88f, 0.68f);
            joinCodeInput.onValueChanged.AddListener(val =>
            {
                string upper = val.ToUpperInvariant();
                if (upper != val) joinCodeInput.text = upper;
            });

            joinStatusText = NotebookUITheme.CreateText("JoinStatus", joinPanel, "", 13.5f, TextAlignmentOptions.Center, NotebookUITheme.SlateGray);
            SetAnchors(joinStatusText.rectTransform, 0.08f, 0.34f, 0.92f, 0.48f);

            Button backBtn = NotebookUITheme.CreateButton("JoinBackBtn", joinPanel, "Back", () => ShowPage(MenuPage.Home), 15f);
            SetAnchors(backBtn.GetComponent<RectTransform>(), 0.08f, 0.10f, 0.36f, 0.26f);

            Button joinBtn = NotebookUITheme.CreateButton("JoinSubmitBtn", joinPanel, "Join Online Room", OnJoinOnlineRoomClicked, 16f,
                NotebookUITheme.ButtonSelected, Color.white);
            SetAnchors(joinBtn.GetComponent<RectTransform>(), 0.40f, 0.10f, 0.92f, 0.26f);
        }

        private void BuildLobbyPage()
        {
            lobbyPanel = CreateCenteredCard("LobbyPanel", 0.22f, 0.12f, 0.78f, 0.88f);

            lobbyTitleText = NotebookUITheme.CreateText("LobbyTitle", lobbyPanel, "ROOM LOBBY", 25f, TextAlignmentOptions.Center, style: FontStyles.Bold);
            SetAnchors(lobbyTitleText.rectTransform, 0.05f, 0.86f, 0.95f, 0.96f);

            RectTransform codeCard = NotebookUITheme.CreatePanel("LobbyCodeBox", lobbyPanel, NotebookUITheme.PanelMuted, true);
            SetAnchors(codeCard, 0.06f, 0.71f, 0.94f, 0.84f);

            lobbyCodeBigText = NotebookUITheme.CreateText("CodeTxt", codeCard, "ROOM CODE: ------", 22f, TextAlignmentOptions.MidlineLeft, style: FontStyles.Bold);
            SetAnchors(lobbyCodeBigText.rectTransform, 0.04f, 0.1f, 0.70f, 0.9f);

            Button copyBtn = NotebookUITheme.CreateButton("CopyCodeBtn", codeCard, "Copy Code", () =>
            {
                string code = OnlineSessionManager.Instance != null ? OnlineSessionManager.Instance.ActiveRoomCode : RoomSettings.Instance.roomCode;
                GUIUtility.systemCopyBuffer = code;
                lobbyStatusText.text = L.T($"Copied code: {code}", $"Kod kopyalandı: {code}");
            }, 14f);
            SetAnchors(copyBtn.GetComponent<RectTransform>(), 0.72f, 0.15f, 0.97f, 0.85f);

            lobbySettingsSummaryText = NotebookUITheme.CreateText("LobbySettings", lobbyPanel, "", 13.5f, TextAlignmentOptions.TopLeft, NotebookUITheme.SlateGray);
            SetAnchors(lobbySettingsSummaryText.rectTransform, 0.06f, 0.56f, 0.94f, 0.69f);

            RectTransform playersBox = NotebookUITheme.CreatePanel("PlayersListBox", lobbyPanel, NotebookUITheme.PanelMuted, true);
            SetAnchors(playersBox, 0.06f, 0.24f, 0.94f, 0.54f);

            lobbyPlayersListText = NotebookUITheme.CreateText("PlayersTxt", playersBox, "", 15f, TextAlignmentOptions.TopLeft, NotebookUITheme.InkBlack);
            NotebookUITheme.StretchFull(lobbyPlayersListText.rectTransform, 10f);

            lobbyStatusText = NotebookUITheme.CreateText("LobbyStatus", lobbyPanel, "", 13f, TextAlignmentOptions.Center, NotebookUITheme.SlateGray);
            SetAnchors(lobbyStatusText.rectTransform, 0.06f, 0.16f, 0.94f, 0.23f);

            Button leaveBtn = NotebookUITheme.CreateButton("LeaveLobbyBtn", lobbyPanel, "Leave Room", OnLeaveLobbyClicked, 15f);
            SetAnchors(leaveBtn.GetComponent<RectTransform>(), 0.06f, 0.04f, 0.36f, 0.14f);

            lobbyStartMatchBtn = NotebookUITheme.CreateButton("StartMatchBtn", lobbyPanel, "Start Game", () =>
            {
                OnlineSessionManager.Instance?.HostStartMatch();
            }, 16f, NotebookUITheme.ButtonSelected, Color.white);
            lobbyStartMatchLabel = lobbyStartMatchBtn.GetComponentInChildren<TextMeshProUGUI>();
            SetAnchors(lobbyStartMatchBtn.GetComponent<RectTransform>(), 0.40f, 0.04f, 0.94f, 0.14f);
        }

        private void BuildSettingsPage()
        {
            settingsPanel = CreateCenteredCard("SettingsPanel", 0.26f, 0.20f, 0.74f, 0.80f);

            settingsTitleText = NotebookUITheme.CreateText("SettingsTitle", settingsPanel, "SETTINGS", 26f, TextAlignmentOptions.Center, style: FontStyles.Bold);
            SetAnchors(settingsTitleText.rectTransform, 0.05f, 0.82f, 0.95f, 0.94f);

            // Müzik Ses Seviyesi ve Aç/Kapa
            float initVol = BackgroundMusic.Instance != null ? BackgroundMusic.Instance.Volume : 0.6f;
            musicLabelText = NotebookUITheme.CreateText("MusicLbl", settingsPanel, $"Music Volume: {Mathf.RoundToInt(initVol * 100)}%", 16f, TextAlignmentOptions.MidlineLeft, style: FontStyles.Bold);
            SetAnchors(musicLabelText.rectTransform, 0.08f, 0.66f, 0.62f, 0.76f);

            muteBtn = NotebookUITheme.CreateButton("MuteBtn", settingsPanel, "Mute", () =>
            {
                BackgroundMusic.Instance?.ToggleMute();
                RefreshSettingsUI();
            }, 14f);
            SetAnchors(muteBtn.GetComponent<RectTransform>(), 0.66f, 0.66f, 0.92f, 0.76f);

            volumeSlider = NotebookUITheme.CreateSlider("VolumeSlider", settingsPanel, 0f, 1f, initVol, val =>
            {
                BackgroundMusic.Instance?.SetVolume(val);
                RefreshSettingsUI();
            });
            SetAnchors(volumeSlider.GetComponent<RectTransform>(), 0.08f, 0.54f, 0.92f, 0.62f);

            // Dil Ayarı
            langLabelText = NotebookUITheme.CreateText("LangLbl", settingsPanel, "Language:", 16f, TextAlignmentOptions.MidlineLeft, style: FontStyles.Bold);
            SetAnchors(langLabelText.rectTransform, 0.08f, 0.38f, 0.92f, 0.48f);

            langEnBtn = NotebookUITheme.CreateButton("LangEnBtn", settingsPanel, "English", () => L.SetLanguage(GameLanguage.English), 15f);
            SetAnchors(langEnBtn.GetComponent<RectTransform>(), 0.08f, 0.25f, 0.48f, 0.36f);

            langTrBtn = NotebookUITheme.CreateButton("LangTrBtn", settingsPanel, "Türkçe", () => L.SetLanguage(GameLanguage.Turkish), 15f);
            SetAnchors(langTrBtn.GetComponent<RectTransform>(), 0.52f, 0.25f, 0.92f, 0.36f);

            Button backBtn = NotebookUITheme.CreateButton("SettingsBackBtn", settingsPanel, "Back", () => ShowPage(MenuPage.Home), 15f);
            SetAnchors(backBtn.GetComponent<RectTransform>(), 0.30f, 0.06f, 0.70f, 0.17f);
        }

        private void BuildAboutPage()
        {
            aboutPanel = CreateCenteredCard("AboutPanel", 0.24f, 0.12f, 0.76f, 0.88f);

            // Kullanıcı isteği: Hakkında ekranı tamamen İngilizce ve her şeyde Yusuf yazacak!
            TextMeshProUGUI title = NotebookUITheme.CreateText("AboutTitle", aboutPanel, "ABOUT — CONQUEROR OF DIMENSION", 24f, TextAlignmentOptions.Center, style: FontStyles.Bold);
            SetAnchors(title.rectTransform, 0.05f, 0.84f, 0.95f, 0.95f);

            RectTransform box = NotebookUITheme.CreatePanel("CreditsBox", aboutPanel, NotebookUITheme.PanelMuted, true);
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

            TextMeshProUGUI creditsTxt = NotebookUITheme.CreateText("CreditsText", box, credits, 16f, TextAlignmentOptions.Center, NotebookUITheme.InkBlack, FontStyles.Bold);
            NotebookUITheme.StretchFull(creditsTxt.rectTransform, 14f);

            Button backBtn = NotebookUITheme.CreateButton("AboutBackBtn", aboutPanel, "Back", () => ShowPage(MenuPage.Home), 15f);
            SetAnchors(backBtn.GetComponent<RectTransform>(), 0.30f, 0.05f, 0.70f, 0.15f);
        }

        private RectTransform CreateCenteredCard(string name, float x0, float y0, float x1, float y1)
        {
            RectTransform rt = NotebookUITheme.CreatePanel(name, menuCanvas.transform, NotebookUITheme.PaperWhite, true);
            SetAnchors(rt, x0, y0, x1, y1);
            return rt;
        }

        private TextMeshProUGUI AddStepperRow(Transform parent, float yBottom, Func<string> getLabel, Action onPrev, Action onNext)
        {
            RectTransform row = NotebookUITheme.CreatePanel($"Row_{yBottom}", parent, NotebookUITheme.PanelMuted, true);
            SetAnchors(row, 0.05f, yBottom, 0.95f, yBottom + 0.075f);

            TextMeshProUGUI label = NotebookUITheme.CreateText("Lbl", row, getLabel(), 14f, TextAlignmentOptions.MidlineLeft, style: FontStyles.Bold);
            label.gameObject.AddComponent<LocalizedRowLabel>().Bind(label, getLabel);
            SetAnchors(label.rectTransform, 0.03f, 0.1f, 0.45f, 0.9f);

            Button prev = NotebookUITheme.CreateButton("Prev", row, "<", () => onPrev?.Invoke(), 16f);
            SetAnchors(prev.GetComponent<RectTransform>(), 0.47f, 0.12f, 0.55f, 0.88f);

            TextMeshProUGUI val = NotebookUITheme.CreateText("Val", row, "", 14f, TextAlignmentOptions.Center, NotebookUITheme.InkBlack, FontStyles.Bold);
            SetAnchors(val.rectTransform, 0.56f, 0.1f, 0.88f, 0.9f);

            Button next = NotebookUITheme.CreateButton("Next", row, ">", () => onNext?.Invoke(), 16f);
            SetAnchors(next.GetComponent<RectTransform>(), 0.89f, 0.12f, 0.97f, 0.88f);

            return val;
        }

        private TMP_InputField CreateLabeledInput(Transform parent, string tag, string defaultVal, float x0, float y0, float x1, float y1)
        {
            TMP_InputField inp = NotebookUITheme.CreateInputField($"Inp_{tag}", parent, tag, defaultVal, 13.5f, 5);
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
            homeButtonLabels[0].text = L.T("Create New Room", "Yeni Oda Kur");
            homeButtonLabels[1].text = L.T("Join Room", "Odaya Katıl");
            homeButtonLabels[2].text = L.T("Settings", "Ayarlar");
            homeButtonLabels[3].text = L.T("About", "Hakkında");
            homeButtonLabels[4].text = L.T("Exit", "Çıkış");

            createTitleText.text = L.T("CREATE NEW ROOM", "YENİ ODA KUR");
            joinTitleText.text = L.T("JOIN ROOM", "ODAYA KATIL");
            lobbyTitleText.text = L.T("ROOM LOBBY", "ODA LOBİSİ");
            settingsTitleText.text = L.T("SETTINGS", "AYARLAR");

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
            createPlayersValueText.text = $"{createPlayerCount} {L.T("Players", "Oyuncu")}";
            createAllianceValueText.text = GetAllianceDisplay(createAllianceMode);
            createBetrayalValueText.text = createAllowBetrayal ? L.T("ON (Allowed)", "AÇIK (İhanet Var)") : L.T("OFF (Fixed)", "KAPALI (Sabit)");
            createDurationValueText.text = $"{createDayMinutes} {L.T("Min", "Dakika")}";
            createDraftValueText.text = $"{createDraftRegions}";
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
            if (langLabelText != null) langLabelText.text = L.T("Language / Dil:", "Dil / Language:");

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
                $"{L.T("Max Players", "Oyuncu")}: {RoomSettings.Instance.maxPlayers}  |  " +
                $"{L.T("Mode", "Mod")}: {GetAllianceDisplay(RoomSettings.Instance.allianceMode)}  |  " +
                $"{L.T("Betrayal", "İhanet")}: {(RoomSettings.Instance.allowBetrayal ? L.T("ON", "Açık") : L.T("OFF", "Kapalı"))}  |  " +
                $"{L.T("Day", "Gün")}: {RoomSettings.Instance.dayDurationInSeconds / 60}m";

            List<string> players = OnlineSessionManager.Instance != null
                ? OnlineSessionManager.Instance.GetLobbyPlayerLabels()
                : new List<string> { "Player 1" };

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
