using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ConquerorOfDimension.Managers;
using ConquerorOfDimension.Networking;
using ConquerorOfDimension.Simulation;

namespace ConquerorOfDimension.UI
{
    public class InGameChatManager : MonoBehaviour
    {
        public static InGameChatManager Instance { get; private set; }
        public static bool IsTyping => Instance != null && Instance.isInputOpen;

        private RectTransform chatRoot;
        private RectTransform messagesBox;
        private ScrollRect chatScrollRect;
        private TextMeshProUGUI messagesText;
        private RectTransform inputRow;
        private Button channelToggleBtn;
        private TextMeshProUGUI channelToggleLabel;
        private TMP_InputField chatInput;
        private TextMeshProUGUI chatPlaceholder;

        private bool isInputOpen = false;
        private bool isTeamChannel = false;
        private readonly List<string> chatHistory = new List<string>();
        private float collapseTimer = 0f;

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
            BuildChatUI();
            L.OnLanguageChanged += OnLanguageChanged;
            RefreshChannelUI();
        }

        private void OnDestroy()
        {
            L.OnLanguageChanged -= OnLanguageChanged;
            if (Instance == this) Instance = null;
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            RefreshChannelUI();
        }

        private void Update()
        {
            if (chatInput == null) return;

            if (!isInputOpen)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                {
                    OpenChatInput();
                }

                if (messagesBox != null && messagesBox.gameObject.activeSelf)
                {
                    collapseTimer -= Time.deltaTime;
                    if (collapseTimer <= 0f)
                    {
                        messagesBox.gameObject.SetActive(false);
                    }
                }
                return;
            }

            // Sohbet açıkken Tab ile ALL <-> TEAM geçişi
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                ToggleChannel();
                // TMP_InputField'in odak kaybetmesini veya sekme karakteri eklemesini önle
                chatInput.text = chatInput.text.Replace("\t", "");
                chatInput.ActivateInputField();
                chatInput.MoveTextEnd(false);
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                CloseChatInput(true);
                return;
            }

            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                SubmitOrCloseChat();
            }
        }

        private void BuildChatUI()
        {
            Canvas canvas = NotebookUITheme.EnsureOverlayCanvas("NotebookOverlayCanvas", 25);

            chatRoot = NotebookUITheme.CreatePanel("ChatRoot", canvas.transform, new Color(0f, 0f, 0f, 0f), false);
            chatRoot.anchorMin = new Vector2(0.245f, 0.01f);
            chatRoot.anchorMax = new Vector2(0.625f, 0.24f);
            chatRoot.offsetMin = Vector2.zero;
            chatRoot.offsetMax = Vector2.zero;

            messagesBox = NotebookUITheme.CreatePanel("ChatMessages", chatRoot, new Color(0.95f, 0.91f, 0.82f, 0.90f), true, false);
            messagesBox.anchorMin = new Vector2(0f, 0.24f);
            messagesBox.anchorMax = new Vector2(1f, 1f);
            messagesBox.offsetMin = Vector2.zero;
            messagesBox.offsetMax = Vector2.zero;

            // ScrollRect + Viewport + Content + Scrollbar
            GameObject vpGo = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image));
            RectTransform vpRt = vpGo.GetComponent<RectTransform>();
            vpRt.SetParent(messagesBox, false);
            vpRt.anchorMin = new Vector2(0.01f, 0.03f);
            vpRt.anchorMax = new Vector2(0.94f, 0.97f);
            vpRt.offsetMin = Vector2.zero;
            vpRt.offsetMax = Vector2.zero;
            vpGo.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);

            GameObject contentGo = new GameObject("Content", typeof(RectTransform), typeof(ContentSizeFitter));
            RectTransform contentRt = contentGo.GetComponent<RectTransform>();
            contentRt.SetParent(vpRt, false);
            contentRt.anchorMin = new Vector2(0f, 0f);
            contentRt.anchorMax = new Vector2(1f, 0f);
            contentRt.pivot = new Vector2(0.5f, 0f);
            contentRt.offsetMin = Vector2.zero;
            contentRt.offsetMax = Vector2.zero;
            ContentSizeFitter csf = contentGo.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            messagesText = NotebookUITheme.CreateText("MsgTxt", contentRt, "", 14f, TextAlignmentOptions.BottomLeft, NotebookUITheme.InkBlack, FontStyles.Bold);
            NotebookUITheme.StretchFull(messagesText.rectTransform, 6f);
            ContentSizeFitter tCsf = messagesText.gameObject.AddComponent<ContentSizeFitter>();
            tCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Sağ kenar kaydırma çubuğu (Scrollbar)
            GameObject sbGo = new GameObject("ChatScrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
            RectTransform sbRt = sbGo.GetComponent<RectTransform>();
            sbRt.SetParent(messagesBox, false);
            sbRt.anchorMin = new Vector2(0.95f, 0.04f);
            sbRt.anchorMax = new Vector2(0.99f, 0.96f);
            sbRt.offsetMin = Vector2.zero;
            sbRt.offsetMax = Vector2.zero;
            sbGo.GetComponent<Image>().color = new Color(0.25f, 0.18f, 0.12f, 0.35f);

            GameObject handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            RectTransform handleRt = handleGo.GetComponent<RectTransform>();
            handleRt.SetParent(sbRt, false);
            NotebookUITheme.StretchFull(handleRt, 1f);
            Image handleImg = handleGo.GetComponent<Image>();
            handleImg.color = NotebookUITheme.ButtonSelected;

            Scrollbar sb = sbGo.GetComponent<Scrollbar>();
            sb.direction = Scrollbar.Direction.BottomToTop;
            sb.handleRect = handleRt;
            sb.targetGraphic = handleImg;

            chatScrollRect = messagesBox.gameObject.AddComponent<ScrollRect>();
            chatScrollRect.horizontal = false;
            chatScrollRect.vertical = true;
            chatScrollRect.movementType = ScrollRect.MovementType.Clamped;
            chatScrollRect.scrollSensitivity = 28f;
            chatScrollRect.viewport = vpRt;
            chatScrollRect.content = contentRt;
            chatScrollRect.verticalScrollbar = sb;
            chatScrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

            inputRow = NotebookUITheme.CreatePanel("ChatInputRow", chatRoot, new Color(0.97f, 0.96f, 0.92f, 0.65f), true, false);
            inputRow.anchorMin = new Vector2(0f, 0f);
            inputRow.anchorMax = new Vector2(1f, 0.22f);
            inputRow.offsetMin = Vector2.zero;
            inputRow.offsetMax = Vector2.zero;

            channelToggleBtn = NotebookUITheme.CreateButton("ChannelBtn", inputRow, "ALL", ToggleChannel, 13.5f,
                NotebookUITheme.ButtonSelected, Color.white);
            channelToggleLabel = channelToggleBtn.GetComponentInChildren<TextMeshProUGUI>();
            RectTransform cbRt = channelToggleBtn.GetComponent<RectTransform>();
            cbRt.anchorMin = new Vector2(0.01f, 0.10f);
            cbRt.anchorMax = new Vector2(0.19f, 0.90f);
            cbRt.offsetMin = Vector2.zero;
            cbRt.offsetMax = Vector2.zero;

            chatInput = NotebookUITheme.CreateInputField("ChatInput", inputRow, "", "", 14.5f, 140);
            Navigation chatNav = chatInput.navigation;
            chatNav.mode = Navigation.Mode.None;
            chatInput.navigation = chatNav;
            chatPlaceholder = chatInput.placeholder as TextMeshProUGUI;
            RectTransform ciRt = chatInput.GetComponent<RectTransform>();
            ciRt.anchorMin = new Vector2(0.205f, 0.10f);
            ciRt.anchorMax = new Vector2(0.99f, 0.90f);
            ciRt.offsetMin = Vector2.zero;
            ciRt.offsetMax = Vector2.zero;

            messagesBox.gameObject.SetActive(false);
            inputRow.gameObject.SetActive(false);
        }

        private void OpenChatInput()
        {
            isInputOpen = true;
            messagesBox.gameObject.SetActive(true);
            inputRow.gameObject.SetActive(true);
            RefreshChannelUI();
            if (chatScrollRect != null)
            {
                Canvas.ForceUpdateCanvases();
                chatScrollRect.verticalNormalizedPosition = 0f;
            }
            chatInput.text = string.Empty;
            chatInput.Select();
            chatInput.ActivateInputField();
        }

        private void CloseChatInput(bool hideMessagesImmediately = true)
        {
            isInputOpen = false;
            inputRow.gameObject.SetActive(false);
            if (hideMessagesImmediately && messagesBox != null)
            {
                messagesBox.gameObject.SetActive(false);
                collapseTimer = 0f;
            }
            else
            {
                collapseTimer = 4f;
            }
        }

        private void ToggleChannel()
        {
            isTeamChannel = !isTeamChannel;
            RefreshChannelUI();
        }

        private void RefreshChannelUI()
        {
            if (channelToggleLabel == null) return;
            channelToggleLabel.text = isTeamChannel ? L.T("TEAM", "TAKIM") : L.T("ALL", "GENEL");
            Image img = channelToggleBtn.GetComponent<Image>();
            if (img != null)
            {
                img.color = isTeamChannel ? NotebookUITheme.AccentBlue : NotebookUITheme.ButtonSelected;
            }
            if (chatPlaceholder != null)
            {
                chatPlaceholder.text = L.T("Type message... (Tab: Team/All, Enter: Send)", "Mesaj yaz... (Tab: Takım/Genel, Enter: Gönder)");
            }
        }

        private void SubmitOrCloseChat()
        {
            string msg = chatInput.text.Trim();
            if (string.IsNullOrEmpty(msg))
            {
                CloseChatInput(true);
                return;
            }

            int senderId = GamePhaseManager.Instance != null ? GamePhaseManager.Instance.LocalPlayerId : 0;

            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
            {
                NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
                {
                    type = (int)NetActionType.ChatMessage,
                    playerId = senderId,
                    intArg1 = isTeamChannel ? 1 : 0,
                    strArg = msg
                });
            }
            else
            {
                ReceiveNetworkChat(senderId, isTeamChannel, msg);
            }

            chatInput.text = string.Empty;
            CloseChatInput(false);
        }

        public void ReceiveNetworkChat(int senderPlayerId, bool teamOnly, string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return;

            GamePhaseManager gpm = GamePhaseManager.Instance;
            if (teamOnly && gpm != null)
            {
                PlayerState sender = gpm.GetPlayer(senderPlayerId);
                PlayerState local = gpm.GetLocalPlayer();
                if (sender != null && local != null && !sender.IsAlliedWith(local))
                {
                    // Rakip takımın takım içi mesajını gösterme
                    return;
                }
            }

            string chTag = teamOnly ? $"<color=#2E5B88>[{L.T("TEAM", "TAKIM")}]</color>" : $"[{L.T("ALL", "GENEL")}]";
            string senderTag = gpm != null ? gpm.GetColoredPlayerName(senderPlayerId) : $"{L.T("P", "O")}{senderPlayerId + 1}";
            chatHistory.Add($"{chTag} {senderTag}: {message}");
            if (chatHistory.Count > 100) chatHistory.RemoveAt(0);

            if (messagesText != null)
            {
                messagesText.text = string.Join("\n", chatHistory);
                if (chatScrollRect != null)
                {
                    Canvas.ForceUpdateCanvases();
                    chatScrollRect.verticalNormalizedPosition = 0f;
                }
            }

            if (messagesBox != null)
            {
                messagesBox.gameObject.SetActive(true);
                collapseTimer = 8f;
            }
        }
    }
}
