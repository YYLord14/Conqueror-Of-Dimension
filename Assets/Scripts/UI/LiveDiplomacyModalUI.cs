using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ConquerorOfDimension.Managers;
using ConquerorOfDimension.Networking;
using ConquerorOfDimension.Simulation;

namespace ConquerorOfDimension.UI
{
    /// <summary>
    /// İki oyuncunun aynı anda tekliflerini (kaynak + ayrıcalıklar) düzenleyip
    /// onayladığı eş zamanlı canlı diplomasi anlaşma masası.
    /// </summary>
    public class LiveDiplomacyModalUI : MonoBehaviour
    {
        public static LiveDiplomacyModalUI Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance.modalPanel != null && Instance.modalPanel.gameObject.activeSelf;

        private Canvas overlayCanvas;
        private RectTransform modalPanel;
        private TextMeshProUGUI headerText;
        private TextMeshProUGUI colAHeader;
        private TextMeshProUGUI colBHeader;
        private RectTransform colAContent;
        private RectTransform colBContent;
        private TextMeshProUGUI privilegesSummaryText;
        private TextMeshProUGUI statusText;

        private Button privToggleBtn;
        private RectTransform privDrawerPanel;
        private RectTransform privContent;

        private Button sideABtn;
        private Button sideBBtn;
        private TextMeshProUGUI sideALabel;
        private TextMeshProUGUI sideBLabel;
        private Button confirmBtn;
        private TextMeshProUGUI confirmLabel;

        private LiveTreatySession localSession;
        private bool editingSideA = true;
        private bool privilegesOpen = false;
        private readonly HashSet<ResourceType> shownResA = new HashSet<ResourceType>();
        private readonly HashSet<ResourceType> shownResB = new HashSet<ResourceType>();
        private string lastSessionId = string.Empty;

        public static LiveDiplomacyModalUI EnsureExists()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("LiveDiplomacyModalUI");
            return go.AddComponent<LiveDiplomacyModalUI>();
        }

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
            if (GamePhaseManager.Instance != null)
            {
                GamePhaseManager.Instance.OnNegotiationUpdated += HandleNegotiationUpdated;
            }
        }

        private void OnDestroy()
        {
            if (GamePhaseManager.Instance != null)
            {
                GamePhaseManager.Instance.OnNegotiationUpdated -= HandleNegotiationUpdated;
            }
            if (Instance == this) Instance = null;
        }

        private void HandleNegotiationUpdated(LiveTreatySession session)
        {
            GamePhaseManager gpm = GamePhaseManager.Instance;
            if (gpm == null || session == null || !session.isActive)
            {
                if (modalPanel != null) modalPanel.gameObject.SetActive(false);
                localSession = null;
                lastSessionId = string.Empty;
                return;
            }

            bool isOnline = NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline;
            if (isOnline && gpm.LocalPlayerId != session.playerAId && gpm.LocalPlayerId != session.playerBId)
            {
                return;
            }

            BuildUI();
            if (lastSessionId != session.sessionId)
            {
                lastSessionId = session.sessionId;
                shownResA.Clear();
                shownResB.Clear();
                editingSideA = (gpm.LocalPlayerId == session.playerAId);
                privilegesOpen = false;
            }

            localSession = session;
            SyncShownResources(session.offerFromA, shownResA);
            SyncShownResources(session.offerFromB, shownResB);

            modalPanel.gameObject.SetActive(true);
            modalPanel.SetAsLastSibling();
            RefreshUI();
        }

        private static void SyncShownResources(ResourceBundle b, HashSet<ResourceType> set)
        {
            ResourceType[] all = { ResourceType.Wood, ResourceType.Food, ResourceType.Stone, ResourceType.Iron, ResourceType.Gold };
            for (int i = 0; i < all.Length; i++)
            {
                if (b.Get(all[i]) > 0) set.Add(all[i]);
            }
        }

        private void BuildUI()
        {
            if (modalPanel != null) return;
            overlayCanvas = NotebookUITheme.EnsureOverlayCanvas("NotebookOverlayCanvas", 34);

            modalPanel = NotebookUITheme.CreatePanel("LiveDiplomacyOverlay", overlayCanvas.transform, new Color(0.08f, 0.08f, 0.10f, 0.62f), false, true);
            NotebookUITheme.StretchFull(modalPanel, 0f);

            RectTransform frame = NotebookUITheme.CreatePanel("NegotiationFrame", modalPanel, NotebookUITheme.PaperWhite, true, true);
            frame.anchorMin = new Vector2(0.11f, 0.06f);
            frame.anchorMax = new Vector2(0.89f, 0.94f);
            frame.offsetMin = Vector2.zero;
            frame.offsetMax = Vector2.zero;

            // Üst Başlık
            RectTransform hdr = NotebookUITheme.CreatePanel("NegHdr", frame, NotebookUITheme.HeaderDark, false);
            hdr.anchorMin = new Vector2(0.015f, 0.905f);
            hdr.anchorMax = new Vector2(0.985f, 0.985f);
            hdr.offsetMin = Vector2.zero;
            hdr.offsetMax = Vector2.zero;

            headerText = NotebookUITheme.CreateText("NegHdrTxt", hdr, "", 19f, TextAlignmentOptions.MidlineLeft, Color.white, FontStyles.Bold);
            headerText.rectTransform.anchorMin = new Vector2(0.02f, 0.05f);
            headerText.rectTransform.anchorMax = new Vector2(0.88f, 0.95f);
            headerText.rectTransform.offsetMin = Vector2.zero;
            headerText.rectTransform.offsetMax = Vector2.zero;

            Button closeBtn = NotebookUITheme.CreateButton("NegCloseBtn", hdr, "X", () =>
            {
                GamePhaseManager.Instance?.TryCloseNegotiation();
            }, 15f, new Color(0.68f, 0.22f, 0.22f, 1f), Color.white);
            RectTransform cRt = closeBtn.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.90f, 0.14f);
            cRt.anchorMax = new Vector2(0.985f, 0.86f);
            cRt.offsetMin = Vector2.zero;
            cRt.offsetMax = Vector2.zero;

            // Sol Sütun: A -> B Verecekleri
            RectTransform colAPanel = NotebookUITheme.CreatePanel("OfferColA", frame, NotebookUITheme.CardSurface, true);
            colAPanel.anchorMin = new Vector2(0.015f, 0.36f);
            colAPanel.anchorMax = new Vector2(0.49f, 0.89f);
            colAPanel.offsetMin = Vector2.zero;
            colAPanel.offsetMax = Vector2.zero;

            colAHeader = NotebookUITheme.CreateText("ColAHdr", colAPanel, "", 16f, TextAlignmentOptions.Center, NotebookUITheme.InkBlack, FontStyles.Bold);
            colAHeader.rectTransform.anchorMin = new Vector2(0.03f, 0.88f);
            colAHeader.rectTransform.anchorMax = new Vector2(0.97f, 0.98f);
            colAHeader.rectTransform.offsetMin = Vector2.zero;
            colAHeader.rectTransform.offsetMax = Vector2.zero;

            RectTransform scA = NotebookUITheme.CreateScrollArea("ScrollA", colAPanel, out colAContent);
            scA.anchorMin = new Vector2(0.02f, 0.02f);
            scA.anchorMax = new Vector2(0.98f, 0.86f);
            scA.offsetMin = Vector2.zero;
            scA.offsetMax = Vector2.zero;

            // Sağ Sütun: B -> A Verecekleri
            RectTransform colBPanel = NotebookUITheme.CreatePanel("OfferColB", frame, NotebookUITheme.CardSurface, true);
            colBPanel.anchorMin = new Vector2(0.51f, 0.36f);
            colBPanel.anchorMax = new Vector2(0.985f, 0.89f);
            colBPanel.offsetMin = Vector2.zero;
            colBPanel.offsetMax = Vector2.zero;

            colBHeader = NotebookUITheme.CreateText("ColBHdr", colBPanel, "", 16f, TextAlignmentOptions.Center, NotebookUITheme.InkBlack, FontStyles.Bold);
            colBHeader.rectTransform.anchorMin = new Vector2(0.03f, 0.88f);
            colBHeader.rectTransform.anchorMax = new Vector2(0.97f, 0.98f);
            colBHeader.rectTransform.offsetMin = Vector2.zero;
            colBHeader.rectTransform.offsetMax = Vector2.zero;

            RectTransform scB = NotebookUITheme.CreateScrollArea("ScrollB", colBPanel, out colBContent);
            scB.anchorMin = new Vector2(0.02f, 0.02f);
            scB.anchorMax = new Vector2(0.98f, 0.86f);
            scB.offsetMin = Vector2.zero;
            scB.offsetMax = Vector2.zero;

            // Ayrıcalıklar Özet Şeridi + Aç/Kapa Butonu
            RectTransform privBar = NotebookUITheme.CreatePanel("PrivBar", frame, NotebookUITheme.PanelMuted, true);
            privBar.anchorMin = new Vector2(0.015f, 0.255f);
            privBar.anchorMax = new Vector2(0.985f, 0.345f);
            privBar.offsetMin = Vector2.zero;
            privBar.offsetMax = Vector2.zero;

            privToggleBtn = NotebookUITheme.CreateButton("PrivToggleBtn", privBar, L.T("Privileges (+)", "Ayrıcalıklar (+)"), () =>
            {
                privilegesOpen = !privilegesOpen;
                RefreshUI();
            }, 14.5f, NotebookUITheme.ButtonSelected, Color.white);
            RectTransform ptRt = privToggleBtn.GetComponent<RectTransform>();
            ptRt.anchorMin = new Vector2(0.01f, 0.12f);
            ptRt.anchorMax = new Vector2(0.22f, 0.88f);
            ptRt.offsetMin = Vector2.zero;
            ptRt.offsetMax = Vector2.zero;

            privilegesSummaryText = NotebookUITheme.CreateText("PrivSumTxt", privBar, "", 14f, TextAlignmentOptions.MidlineLeft, NotebookUITheme.InkBlack, FontStyles.Bold);
            privilegesSummaryText.rectTransform.anchorMin = new Vector2(0.24f, 0.06f);
            privilegesSummaryText.rectTransform.anchorMax = new Vector2(0.98f, 0.94f);
            privilegesSummaryText.rectTransform.offsetMin = Vector2.zero;
            privilegesSummaryText.rectTransform.offsetMax = Vector2.zero;

            // Alt Kaynak Ekleme Çubuğu
            RectTransform resBar = NotebookUITheme.CreatePanel("ResPickerBar", frame, NotebookUITheme.CardSurface, true);
            resBar.anchorMin = new Vector2(0.015f, 0.135f);
            resBar.anchorMax = new Vector2(0.985f, 0.24f);
            resBar.offsetMin = Vector2.zero;
            resBar.offsetMax = Vector2.zero;

            sideABtn = NotebookUITheme.CreateButton("SideABtn", resBar, "", () => { editingSideA = true; RefreshUI(); }, 12.5f);
            sideALabel = sideABtn.GetComponentInChildren<TextMeshProUGUI>();
            RectTransform saRt = sideABtn.GetComponent<RectTransform>();
            saRt.anchorMin = new Vector2(0.01f, 0.14f);
            saRt.anchorMax = new Vector2(0.16f, 0.86f);
            saRt.offsetMin = Vector2.zero;
            saRt.offsetMax = Vector2.zero;

            sideBBtn = NotebookUITheme.CreateButton("SideBBtn", resBar, "", () => { editingSideA = false; RefreshUI(); }, 12.5f);
            sideBLabel = sideBBtn.GetComponentInChildren<TextMeshProUGUI>();
            RectTransform sbRt = sideBBtn.GetComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(0.17f, 0.14f);
            sbRt.anchorMax = new Vector2(0.32f, 0.86f);
            sbRt.offsetMin = Vector2.zero;
            sbRt.offsetMax = Vector2.zero;

            ResourceType[] resList = { ResourceType.Wood, ResourceType.Food, ResourceType.Stone, ResourceType.Iron, ResourceType.Gold };
            for (int i = 0; i < resList.Length; i++)
            {
                ResourceType rType = resList[i];
                float x0 = 0.34f + i * 0.13f;
                Button rb = NotebookUITheme.CreateButton($"AddRes_{rType}", resBar, $"+ {L.Res(rType)}", () => AddResourceToOffer(rType), 13.5f);
                RectTransform rRt = rb.GetComponent<RectTransform>();
                rRt.anchorMin = new Vector2(x0, 0.14f);
                rRt.anchorMax = new Vector2(x0 + 0.12f, 0.86f);
                rRt.offsetMin = Vector2.zero;
                rRt.offsetMax = Vector2.zero;
            }

            // Durum ve Onay Çubuğu
            RectTransform botBar = NotebookUITheme.CreatePanel("NegConfirmBar", frame, NotebookUITheme.PanelMuted, true);
            botBar.anchorMin = new Vector2(0.015f, 0.018f);
            botBar.anchorMax = new Vector2(0.985f, 0.12f);
            botBar.offsetMin = Vector2.zero;
            botBar.offsetMax = Vector2.zero;

            statusText = NotebookUITheme.CreateText("NegStatusTxt", botBar, "", 14f, TextAlignmentOptions.MidlineLeft, NotebookUITheme.InkBlack, FontStyles.Bold);
            statusText.rectTransform.anchorMin = new Vector2(0.02f, 0.06f);
            statusText.rectTransform.anchorMax = new Vector2(0.58f, 0.94f);
            statusText.rectTransform.offsetMin = Vector2.zero;
            statusText.rectTransform.offsetMax = Vector2.zero;

            confirmBtn = NotebookUITheme.CreateButton("NegConfirmBtn", botBar, L.T("Confirm Deal", "Onayla"), OnConfirmClicked, 15.5f,
                NotebookUITheme.ButtonSelected, Color.white);
            confirmLabel = confirmBtn.GetComponentInChildren<TextMeshProUGUI>();
            RectTransform cfRt = confirmBtn.GetComponent<RectTransform>();
            cfRt.anchorMin = new Vector2(0.60f, 0.12f);
            cfRt.anchorMax = new Vector2(0.81f, 0.88f);
            cfRt.offsetMin = Vector2.zero;
            cfRt.offsetMax = Vector2.zero;

            Button cancelBtn = NotebookUITheme.CreateButton("NegCancelBtn", botBar, L.T("Cancel", "İptal"), () =>
            {
                GamePhaseManager.Instance?.TryCloseNegotiation();
            }, 15f);
            RectTransform cnRt = cancelBtn.GetComponent<RectTransform>();
            cnRt.anchorMin = new Vector2(0.825f, 0.12f);
            cnRt.anchorMax = new Vector2(0.985f, 0.88f);
            cnRt.offsetMin = Vector2.zero;
            cnRt.offsetMax = Vector2.zero;

            // Açılır Ayrıcalıklar Paneli (ortada yüzen çekmece)
            privDrawerPanel = NotebookUITheme.CreatePanel("PrivilegesDrawer", frame, NotebookUITheme.PaperWhite, true, true);
            privDrawerPanel.anchorMin = new Vector2(0.14f, 0.36f);
            privDrawerPanel.anchorMax = new Vector2(0.86f, 0.84f);
            privDrawerPanel.offsetMin = Vector2.zero;
            privDrawerPanel.offsetMax = Vector2.zero;

            RectTransform pdHdr = NotebookUITheme.CreatePanel("PrivDrawerHdr", privDrawerPanel, NotebookUITheme.HeaderDark, false);
            pdHdr.anchorMin = new Vector2(0.02f, 0.85f);
            pdHdr.anchorMax = new Vector2(0.98f, 0.97f);
            pdHdr.offsetMin = Vector2.zero;
            pdHdr.offsetMax = Vector2.zero;
            TextMeshProUGUI pdTitle = NotebookUITheme.CreateText("PdTitle", pdHdr, L.T("PRIVILEGES & CLAUSES", "AYRICALIKLAR VE MADDELER"), 17f, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
            NotebookUITheme.StretchFull(pdTitle.rectTransform, 4f);

            Button pdClose = NotebookUITheme.CreateButton("PdClose", pdHdr, "X", () => { privilegesOpen = false; RefreshUI(); }, 14f, new Color(0.68f, 0.22f, 0.22f, 1f), Color.white);
            RectTransform pdcRt = pdClose.GetComponent<RectTransform>();
            pdcRt.anchorMin = new Vector2(0.90f, 0.12f);
            pdcRt.anchorMax = new Vector2(0.98f, 0.88f);
            pdcRt.offsetMin = Vector2.zero;
            pdcRt.offsetMax = Vector2.zero;

            RectTransform pdScroll = NotebookUITheme.CreateScrollArea("PrivScroll", privDrawerPanel, out privContent);
            pdScroll.anchorMin = new Vector2(0.02f, 0.03f);
            pdScroll.anchorMax = new Vector2(0.98f, 0.83f);
            pdScroll.offsetMin = Vector2.zero;
            pdScroll.offsetMax = Vector2.zero;

            privDrawerPanel.gameObject.SetActive(false);
            modalPanel.gameObject.SetActive(false);
        }

        private void AddResourceToOffer(ResourceType res)
        {
            if (localSession == null) return;
            if (editingSideA) shownResA.Add(res);
            else shownResB.Add(res);
            RefreshUI();
        }

        private void PushSessionUpdate()
        {
            if (localSession == null) return;
            GamePhaseManager.Instance?.TryUpdateNegotiation(localSession);
        }

        private void OnConfirmClicked()
        {
            GamePhaseManager gpm = GamePhaseManager.Instance;
            if (gpm == null || localSession == null) return;
            if (!gpm.TryConfirmNegotiation(out string err))
            {
                if (statusText != null) statusText.text = $"<color=#A82222>{err}</color>";
            }
        }

        private void RefreshUI()
        {
            GamePhaseManager gpm = GamePhaseManager.Instance;
            if (gpm == null || localSession == null || modalPanel == null) return;

            string nameA = gpm.GetColoredPlayerName(localSession.playerAId);
            string nameB = gpm.GetColoredPlayerName(localSession.playerBId);
            string plainA = gpm.GetPlayerDisplayName(localSession.playerAId);
            string plainB = gpm.GetPlayerDisplayName(localSession.playerBId);

            headerText.text = L.T($"TREATY TABLE  —  {nameA}  <->  {nameB}", $"ANLAŞMA MASASI  —  {nameA}  <->  {nameB}");
            colAHeader.text = L.T($"{nameA} gives to {nameB}:", $"{nameA}  ->  {nameB} Verecekleri:");
            colBHeader.text = L.T($"{nameB} gives to {nameA}:", $"{nameB}  ->  {nameA} Verecekleri:");

            sideALabel.text = L.T($"{plainA} -> {plainB}", $"{plainA} -> {plainB}");
            sideBLabel.text = L.T($"{plainB} -> {plainA}", $"{plainB} -> {plainA}");
            SetHighlight(sideABtn, editingSideA);
            SetHighlight(sideBBtn, !editingSideA);

            RebuildOfferColumn(colAContent, shownResA, true);
            RebuildOfferColumn(colBContent, shownResB, false);

            // Ayrıcalıklar özeti
            List<string> pList = new List<string>();
            if (localSession.includeCeasefire) pList.Add(L.T($"Ceasefire ({localSession.ceasefireDays}d)", $"Ateşkes ({localSession.ceasefireDays} gün)"));
            if (localSession.includeAlliance) pList.Add(L.T("Alliance", "İttifak"));
            if (localSession.includePeace) pList.Add(L.T("Peace", "Barış"));
            if (localSession.includeTribute)
            {
                string payerStr = gpm.GetPlayerDisplayName(localSession.tributePayerId);
                pList.Add(L.T($"Tribute: {payerStr} {localSession.tributeDailyAmount} {L.Res(localSession.tributeResource)}/d ({localSession.tributeDays}d)",
                    $"Haraç: {payerStr} {localSession.tributeDailyAmount} {L.Res(localSession.tributeResource)}/g ({localSession.tributeDays} gün)"));
            }
            privilegesSummaryText.text = pList.Count > 0
                ? string.Join("  |  ", pList)
                : L.T("No privileges added yet.", "Henüz ayrıcalık eklenmedi.");

            privDrawerPanel.gameObject.SetActive(privilegesOpen);
            if (privilegesOpen)
            {
                privDrawerPanel.SetAsLastSibling();
                RebuildPrivilegesDrawer(plainA, plainB);
            }

            string stA = localSession.acceptedByA ? "<color=#1E7A34>✓</color>" : "...";
            string stB = localSession.acceptedByB ? "<color=#1E7A34>✓</color>" : "...";
            statusText.text = $"{plainA}: {stA}   |   {plainB}: {stB}";
            confirmLabel.text = L.T("Confirm Deal", "Anlaşmayı Onayla");
        }

        private void RebuildOfferColumn(RectTransform parent, HashSet<ResourceType> shown, bool isSideA)
        {
            for (int i = parent.childCount - 1; i >= 0; i--) Destroy(parent.GetChild(i).gameObject);

            if (shown.Count == 0)
            {
                RectTransform empty = NotebookUITheme.CreatePanel("EmptyOffer", parent, NotebookUITheme.PaperWhite, false);
                empty.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;
                TextMeshProUGUI et = NotebookUITheme.CreateText("ETxt", empty, L.T("No resources added.", "Kaynak eklenmedi (alttan ekleyin)."), 13.5f, TextAlignmentOptions.Center, NotebookUITheme.SlateGray);
                NotebookUITheme.StretchFull(et.rectTransform, 4f);
                return;
            }

            foreach (ResourceType res in shown)
            {
                ResourceType rType = res;
                int curVal = isSideA ? localSession.offerFromA.Get(rType) : localSession.offerFromB.Get(rType);

                RectTransform row = NotebookUITheme.CreatePanel($"OfferRow_{rType}", parent, NotebookUITheme.PaperWhite, true);
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = 52f;

                TextMeshProUGUI lbl = NotebookUITheme.CreateText("RLbl", row, $"<b>{L.Res(rType)}</b>", 14.5f, TextAlignmentOptions.MidlineLeft, NotebookUITheme.InkBlack, FontStyles.Bold);
                lbl.rectTransform.anchorMin = new Vector2(0.04f, 0.1f);
                lbl.rectTransform.anchorMax = new Vector2(0.42f, 0.9f);
                lbl.rectTransform.offsetMin = Vector2.zero;
                lbl.rectTransform.offsetMax = Vector2.zero;

                TMP_InputField amtInput = NotebookUITheme.CreateInputField($"Amt_{rType}", row, "0", curVal > 0 ? curVal.ToString() : "", 14.5f, 6);
                amtInput.contentType = TMP_InputField.ContentType.IntegerNumber;
                RectTransform iRt = amtInput.GetComponent<RectTransform>();
                iRt.anchorMin = new Vector2(0.44f, 0.14f);
                iRt.anchorMax = new Vector2(0.81f, 0.86f);
                iRt.offsetMin = Vector2.zero;
                iRt.offsetMax = Vector2.zero;
                amtInput.onEndEdit.AddListener(val =>
                {
                    int parsed = 0;
                    int.TryParse(val, out parsed);
                    parsed = Mathf.Max(0, parsed);
                    if (isSideA) SetBundleValue(ref localSession.offerFromA, rType, parsed);
                    else SetBundleValue(ref localSession.offerFromB, rType, parsed);
                    PushSessionUpdate();
                });

                Button rmBtn = NotebookUITheme.CreateButton($"Rm_{rType}", row, "X", () =>
                {
                    if (isSideA) { shownResA.Remove(rType); SetBundleValue(ref localSession.offerFromA, rType, 0); }
                    else { shownResB.Remove(rType); SetBundleValue(ref localSession.offerFromB, rType, 0); }
                    PushSessionUpdate();
                    RefreshUI();
                }, 13f, new Color(0.68f, 0.22f, 0.22f, 1f), Color.white);
                RectTransform rmRt = rmBtn.GetComponent<RectTransform>();
                rmRt.anchorMin = new Vector2(0.84f, 0.16f);
                rmRt.anchorMax = new Vector2(0.97f, 0.84f);
                rmRt.offsetMin = Vector2.zero;
                rmRt.offsetMax = Vector2.zero;
            }
        }

        private void RebuildPrivilegesDrawer(string plainA, string plainB)
        {
            for (int i = privContent.childCount - 1; i >= 0; i--) Destroy(privContent.GetChild(i).gameObject);

            // 1) Ateşkes Antlaşması (1-15 Gün)
            RectTransform cfRow = NotebookUITheme.CreatePanel("PrivCeasefire", privContent, NotebookUITheme.CardSurface, true);
            cfRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 58f;
            TextMeshProUGUI cfLbl = NotebookUITheme.CreateText("CfLbl", cfRow,
                $"<b>{L.T("Ceasefire Treaty", "Ateşkes Antlaşması")}</b>  ({localSession.ceasefireDays} {L.T("Days", "Gün")})", 14.5f, TextAlignmentOptions.MidlineLeft);
            cfLbl.rectTransform.anchorMin = new Vector2(0.03f, 0.1f);
            cfLbl.rectTransform.anchorMax = new Vector2(0.52f, 0.9f);
            cfLbl.rectTransform.offsetMin = Vector2.zero;
            cfLbl.rectTransform.offsetMax = Vector2.zero;

            Button cfMinus = NotebookUITheme.CreateButton("CfM", cfRow, "<", () =>
            {
                localSession.ceasefireDays = localSession.ceasefireDays <= 1 ? 15 : localSession.ceasefireDays - 1;
                PushSessionUpdate();
            }, 14f);
            RectTransform cfmRt = cfMinus.GetComponent<RectTransform>();
            cfmRt.anchorMin = new Vector2(0.54f, 0.16f); cfmRt.anchorMax = new Vector2(0.62f, 0.84f); cfmRt.offsetMin = Vector2.zero; cfmRt.offsetMax = Vector2.zero;

            Button cfPlusDay = NotebookUITheme.CreateButton("CfP", cfRow, ">", () =>
            {
                localSession.ceasefireDays = localSession.ceasefireDays >= 15 ? 1 : localSession.ceasefireDays + 1;
                PushSessionUpdate();
            }, 14f);
            RectTransform cfpRt = cfPlusDay.GetComponent<RectTransform>();
            cfpRt.anchorMin = new Vector2(0.63f, 0.16f); cfpRt.anchorMax = new Vector2(0.71f, 0.84f); cfpRt.offsetMin = Vector2.zero; cfpRt.offsetMax = Vector2.zero;

            Button cfAdd = NotebookUITheme.CreateButton("CfAdd", cfRow, localSession.includeCeasefire ? "-" : "+", () =>
            {
                localSession.includeCeasefire = !localSession.includeCeasefire;
                PushSessionUpdate();
            }, 16f, localSession.includeCeasefire ? NotebookUITheme.ButtonSelected : NotebookUITheme.ButtonNormal, localSession.includeCeasefire ? Color.white : NotebookUITheme.InkBlack);
            RectTransform cfaRt = cfAdd.GetComponent<RectTransform>();
            cfaRt.anchorMin = new Vector2(0.75f, 0.16f); cfaRt.anchorMax = new Vector2(0.97f, 0.84f); cfaRt.offsetMin = Vector2.zero; cfaRt.offsetMax = Vector2.zero;

            // 2) İttifak Antlaşması
            AddSimplePrivilegeRow(L.T("Alliance Treaty", "İttifak Antlaşması"), localSession.includeAlliance, () =>
            {
                localSession.includeAlliance = !localSession.includeAlliance;
                PushSessionUpdate();
            });

            // 3) Barış Antlaşması
            AddSimplePrivilegeRow(L.T("Peace Treaty (End War)", "Barış Antlaşması (Savaşı Bitir)"), localSession.includePeace, () =>
            {
                localSession.includePeace = !localSession.includePeace;
                PushSessionUpdate();
            });

            // 4) Günlük Haraç (1-15 Gün)
            RectTransform trRow = NotebookUITheme.CreatePanel("PrivTribute", privContent, NotebookUITheme.CardSurface, true);
            trRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 68f;
            string payerName = localSession.tributePayerId == localSession.playerBId ? plainB : plainA;
            TextMeshProUGUI trLbl = NotebookUITheme.CreateText("TrLbl", trRow,
                $"<b>{L.T("Daily Tribute", "Günlük Haraç")}</b>\n{payerName} | {L.Res(localSession.tributeResource)} | {localSession.tributeDays}{L.T("d", "g")}", 13f, TextAlignmentOptions.MidlineLeft);
            trLbl.rectTransform.anchorMin = new Vector2(0.03f, 0.08f);
            trLbl.rectTransform.anchorMax = new Vector2(0.36f, 0.92f);
            trLbl.rectTransform.offsetMin = Vector2.zero;
            trLbl.rectTransform.offsetMax = Vector2.zero;

            Button trPayerBtn = NotebookUITheme.CreateButton("TrPay", trRow, payerName, () =>
            {
                localSession.tributePayerId = localSession.tributePayerId == localSession.playerAId ? localSession.playerBId : localSession.playerAId;
                PushSessionUpdate();
            }, 11.5f);
            RectTransform tpRt = trPayerBtn.GetComponent<RectTransform>();
            tpRt.anchorMin = new Vector2(0.37f, 0.16f); tpRt.anchorMax = new Vector2(0.50f, 0.84f); tpRt.offsetMin = Vector2.zero; tpRt.offsetMax = Vector2.zero;

            Button trResBtn = NotebookUITheme.CreateButton("TrRes", trRow, L.Res(localSession.tributeResource), () =>
            {
                localSession.tributeResource = (ResourceType)(((int)localSession.tributeResource + 1) % 5);
                PushSessionUpdate();
            }, 11.5f);
            RectTransform trsRt = trResBtn.GetComponent<RectTransform>();
            trsRt.anchorMin = new Vector2(0.51f, 0.16f); trsRt.anchorMax = new Vector2(0.62f, 0.84f); trsRt.offsetMin = Vector2.zero; trsRt.offsetMax = Vector2.zero;

            TMP_InputField trAmt = NotebookUITheme.CreateInputField("TrAmt", trRow, "0", localSession.tributeDailyAmount > 0 ? localSession.tributeDailyAmount.ToString() : "", 13f, 5);
            trAmt.contentType = TMP_InputField.ContentType.IntegerNumber;
            RectTransform taRt = trAmt.GetComponent<RectTransform>();
            taRt.anchorMin = new Vector2(0.63f, 0.16f); taRt.anchorMax = new Vector2(0.73f, 0.84f); taRt.offsetMin = Vector2.zero; taRt.offsetMax = Vector2.zero;
            trAmt.onEndEdit.AddListener(v =>
            {
                int.TryParse(v, out int parsed);
                localSession.tributeDailyAmount = Mathf.Max(0, parsed);
                PushSessionUpdate();
            });

            Button trDaysBtn = NotebookUITheme.CreateButton("TrDay", trRow, $"{localSession.tributeDays}{L.T("d", "g")}", () =>
            {
                localSession.tributeDays = localSession.tributeDays >= 15 ? 1 : localSession.tributeDays + 1;
                PushSessionUpdate();
            }, 12f);
            RectTransform tdRt = trDaysBtn.GetComponent<RectTransform>();
            tdRt.anchorMin = new Vector2(0.74f, 0.16f); tdRt.anchorMax = new Vector2(0.83f, 0.84f); tdRt.offsetMin = Vector2.zero; tdRt.offsetMax = Vector2.zero;

            Button trAdd = NotebookUITheme.CreateButton("TrAdd", trRow, localSession.includeTribute ? "-" : "+", () =>
            {
                localSession.includeTribute = !localSession.includeTribute;
                PushSessionUpdate();
            }, 16f, localSession.includeTribute ? NotebookUITheme.ButtonSelected : NotebookUITheme.ButtonNormal, localSession.includeTribute ? Color.white : NotebookUITheme.InkBlack);
            RectTransform traRt = trAdd.GetComponent<RectTransform>();
            traRt.anchorMin = new Vector2(0.845f, 0.16f); traRt.anchorMax = new Vector2(0.97f, 0.84f); traRt.offsetMin = Vector2.zero; traRt.offsetMax = Vector2.zero;
        }

        private void AddSimplePrivilegeRow(string title, bool active, Action onToggle)
        {
            RectTransform row = NotebookUITheme.CreatePanel($"Priv_{title}", privContent, NotebookUITheme.CardSurface, true);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 54f;
            TextMeshProUGUI lbl = NotebookUITheme.CreateText("Lbl", row, $"<b>{title}</b>", 14.5f, TextAlignmentOptions.MidlineLeft);
            lbl.rectTransform.anchorMin = new Vector2(0.03f, 0.1f);
            lbl.rectTransform.anchorMax = new Vector2(0.72f, 0.9f);
            lbl.rectTransform.offsetMin = Vector2.zero;
            lbl.rectTransform.offsetMax = Vector2.zero;

            Button btn = NotebookUITheme.CreateButton("Tog", row, active ? "-" : "+", () => onToggle?.Invoke(), 16f,
                active ? NotebookUITheme.ButtonSelected : NotebookUITheme.ButtonNormal,
                active ? Color.white : NotebookUITheme.InkBlack);
            RectTransform bRt = btn.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.75f, 0.16f); bRt.anchorMax = new Vector2(0.97f, 0.84f); bRt.offsetMin = Vector2.zero; bRt.offsetMax = Vector2.zero;
        }

        private static void SetBundleValue(ref ResourceBundle b, ResourceType type, int amount)
        {
            switch (type)
            {
                case ResourceType.Wood: b.wood = amount; break;
                case ResourceType.Food: b.food = amount; break;
                case ResourceType.Stone: b.stone = amount; break;
                case ResourceType.Iron: b.iron = amount; break;
                case ResourceType.Gold: b.gold = amount; break;
            }
        }

        private static void SetHighlight(Button btn, bool active)
        {
            if (btn == null) return;
            Image img = btn.GetComponent<Image>();
            TextMeshProUGUI txt = btn.GetComponentInChildren<TextMeshProUGUI>();
            if (img != null) img.color = active ? NotebookUITheme.ButtonSelected : NotebookUITheme.ButtonNormal;
            if (txt != null) txt.color = active ? Color.white : NotebookUITheme.InkBlack;
        }
    }
}
