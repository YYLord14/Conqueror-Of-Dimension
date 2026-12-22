using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using ConquerorOfDimension.Managers;
using ConquerorOfDimension.Simulation;

namespace ConquerorOfDimension.UI
{
    public enum VictoryGraphMetric
    {
        Score = 0,
        Soldiers = 1,
        Workers = 2,
        ProducedWood = 3,
        ProducedFood = 4,
        ProducedStone = 5,
        ProducedIron = 6,
        ProducedGold = 7
    }

    /// <summary>
    /// Oyun sonu zafer ekranı: Oyuncu renklerine göre gün bazlı skor ve kaynak/birlik grafikleri çizer.
    /// </summary>
    public class VictoryScreenUI : MonoBehaviour
    {
        public static VictoryScreenUI Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance.rootPanel != null && Instance.rootPanel.gameObject.activeSelf;

        private RectTransform rootPanel;
        private TextMeshProUGUI titleText;
        private TextMeshProUGUI metricHeaderText;
        private TextMeshProUGUI legendText;
        private RectTransform yAxisContainer;
        private RectTransform xAxisContainer;
        private TextMeshProUGUI tutorialFinishBanner;
        private Button mainMenuButton;
        private TextMeshProUGUI mainMenuButtonLabel;
        private RawImage chartImage;
        private Texture2D chartTexture;

        private readonly Dictionary<VictoryGraphMetric, Button> metricButtons = new Dictionary<VictoryGraphMetric, Button>();
        private VictoryGraphMetric activeMetric = VictoryGraphMetric.Score;
        private int winnerId = -1;

        private const int TexWidth = 760;
        private const int TexHeight = 360;
        private const int PlotPadLeft = 18;
        private const int PlotPadRight = 18;
        private const int PlotPadTop = 18;
        private const int PlotPadBottom = 18;

        public static VictoryScreenUI EnsureExists()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("VictoryScreenUI");
            Instance = go.AddComponent<VictoryScreenUI>();
            return Instance;
        }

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
            if (chartTexture != null) Destroy(chartTexture);
            if (Instance == this) Instance = null;
        }

        public void Show(int winnerPlayerId)
        {
            winnerId = winnerPlayerId;
            if (rootPanel == null) BuildUI();

            GamePhaseManager gpm = GamePhaseManager.Instance;
            PlayerState winner = gpm != null ? gpm.GetPlayer(winnerPlayerId) : null;
            string winnerName = winner != null ? winner.displayName : $"Player {winnerPlayerId + 1}";
            bool isTutorial = RoomSettings.Instance != null && RoomSettings.Instance.isTutorialMode;

            if (isTutorial)
            {
                titleText.text = L.T("TUTORIAL COMPLETED! GRAPH & STATS SCREEN", "ÖĞRETİCİ TAMAMLANDI! GRAFİK VE İSTATİSTİK EKRANI");
                if (tutorialFinishBanner != null)
                {
                    tutorialFinishBanner.gameObject.SetActive(true);
                    tutorialFinishBanner.text = L.T(
                        "This graph screen compares players over the match. On the left you see days (e.g. Day 4, Day 8, Day 12) and at the bottom you see resource/score quantities on dashed grid lines. Switch tabs below to inspect each metric! Tutorial finished.",
                        "Bu grafik ekranı maç boyunca oyuncuları karşılaştırır. Solda günler (ör. 4. Gün, 8. Gün, 12. Gün), altta ise kesik çizgiler üzerinde miktarlar yer alır. Alttaki butonlardan farklı verileri inceleyebilirsiniz. Öğretici bitti!");
                }
                if (mainMenuButtonLabel != null)
                    mainMenuButtonLabel.text = L.T("Tutorial Complete - Return to Menu", "Öğretici Bitti - Ana Menüye Dön");
            }
            else
            {
                titleText.text = L.T($"VICTORY! {winnerName} CONQUERED THE WORLD!", $"ZAFER! {winnerName} KAZANDI!");
                if (tutorialFinishBanner != null) tutorialFinishBanner.gameObject.SetActive(false);
                if (mainMenuButtonLabel != null)
                    mainMenuButtonLabel.text = L.T("Return to Main Menu", "Ana Menüye Dön");
            }

            rootPanel.gameObject.SetActive(true);
            rootPanel.SetAsLastSibling();
            SelectMetric(VictoryGraphMetric.Score);
        }

        private void BuildUI()
        {
            Canvas canvas = NotebookUITheme.EnsureOverlayCanvas("NotebookOverlayCanvas", 25);

            rootPanel = NotebookUITheme.CreatePanel("VictoryScreenPanel", canvas.transform, NotebookUITheme.PaperWhite, true, true);
            rootPanel.anchorMin = new Vector2(0.08f, 0.06f);
            rootPanel.anchorMax = new Vector2(0.92f, 0.94f);
            rootPanel.offsetMin = Vector2.zero;
            rootPanel.offsetMax = Vector2.zero;

            RectTransform hdr = NotebookUITheme.CreatePanel("VictoryHeader", rootPanel, NotebookUITheme.HeaderDark, false);
            hdr.anchorMin = new Vector2(0.02f, 0.89f);
            hdr.anchorMax = new Vector2(0.98f, 0.98f);
            hdr.offsetMin = Vector2.zero;
            hdr.offsetMax = Vector2.zero;

            titleText = NotebookUITheme.CreateText("VictoryTitle", hdr, "", 24f, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
            NotebookUITheme.StretchFull(titleText.rectTransform, 8f);

            metricHeaderText = NotebookUITheme.CreateText("MetricHeader", rootPanel, "", 16.5f, TextAlignmentOptions.Center, NotebookUITheme.InkBlack, FontStyles.Bold);
            metricHeaderText.rectTransform.anchorMin = new Vector2(0.04f, 0.835f);
            metricHeaderText.rectTransform.anchorMax = new Vector2(0.96f, 0.885f);
            metricHeaderText.rectTransform.offsetMin = Vector2.zero;
            metricHeaderText.rectTransform.offsetMax = Vector2.zero;

            RectTransform chartBox = NotebookUITheme.CreatePanel("ChartBox", rootPanel, NotebookUITheme.CardSurface, true);
            chartBox.anchorMin = new Vector2(0.10f, 0.255f);
            chartBox.anchorMax = new Vector2(0.76f, 0.825f);
            chartBox.offsetMin = Vector2.zero;
            chartBox.offsetMax = Vector2.zero;

            chartTexture = new Texture2D(TexWidth, TexHeight, TextureFormat.RGBA32, false);
            chartTexture.filterMode = FilterMode.Bilinear;

            GameObject rawGo = new GameObject("ChartRawImage", typeof(RectTransform), typeof(RawImage));
            RectTransform rawRt = rawGo.GetComponent<RectTransform>();
            rawRt.SetParent(chartBox, false);
            NotebookUITheme.StretchFull(rawRt, 6f);
            chartImage = rawGo.GetComponent<RawImage>();
            chartImage.texture = chartTexture;

            // Sol eksen: Gün sayıları (5-6 adet gün etiketi: 1. Gün, 4. Gün, 8. Gün...)
            yAxisContainer = NotebookUITheme.CreatePanel("YAxisDays", rootPanel, new Color(0f, 0f, 0f, 0f), false);
            yAxisContainer.anchorMin = new Vector2(0.01f, 0.255f);
            yAxisContainer.anchorMax = new Vector2(0.095f, 0.825f);
            yAxisContainer.offsetMin = Vector2.zero;
            yAxisContainer.offsetMax = Vector2.zero;

            // Alt eksen: Daha sık üretilen miktar / değer etiketleri
            xAxisContainer = NotebookUITheme.CreatePanel("XAxisValues", rootPanel, new Color(0f, 0f, 0f, 0f), false);
            xAxisContainer.anchorMin = new Vector2(0.10f, 0.205f);
            xAxisContainer.anchorMax = new Vector2(0.76f, 0.252f);
            xAxisContainer.offsetMin = Vector2.zero;
            xAxisContainer.offsetMax = Vector2.zero;

            RectTransform legendBox = NotebookUITheme.CreatePanel("LegendBox", rootPanel, NotebookUITheme.CardSurface, true);
            legendBox.anchorMin = new Vector2(0.775f, 0.255f);
            legendBox.anchorMax = new Vector2(0.98f, 0.825f);
            legendBox.offsetMin = Vector2.zero;
            legendBox.offsetMax = Vector2.zero;

            legendText = NotebookUITheme.CreateText("LegendTxt", legendBox, "", 14f, TextAlignmentOptions.TopLeft, NotebookUITheme.InkBlack);
            NotebookUITheme.StretchFull(legendText.rectTransform, 10f);

            // Öğretici açıklama şeridi (sadece tutorial modunda görünür)
            tutorialFinishBanner = NotebookUITheme.CreateText("TutorialFinishBanner", rootPanel, "", 12.5f, TextAlignmentOptions.Center, new Color(0.16f, 0.34f, 0.14f, 1f), FontStyles.Bold);
            tutorialFinishBanner.rectTransform.anchorMin = new Vector2(0.04f, 0.171f);
            tutorialFinishBanner.rectTransform.anchorMax = new Vector2(0.96f, 0.205f);
            tutorialFinishBanner.rectTransform.offsetMin = Vector2.zero;
            tutorialFinishBanner.rectTransform.offsetMax = Vector2.zero;
            tutorialFinishBanner.gameObject.SetActive(false);

            // Alt buton barı (Skor + 7 detaylı grafik butonu)
            RectTransform btnBar = NotebookUITheme.CreatePanel("MetricBtnBar", rootPanel, new Color(0f, 0f, 0f, 0f), false);
            btnBar.anchorMin = new Vector2(0.02f, 0.095f);
            btnBar.anchorMax = new Vector2(0.98f, 0.168f);
            btnBar.offsetMin = Vector2.zero;
            btnBar.offsetMax = Vector2.zero;

            HorizontalLayoutGroup hlg = btnBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            AddMetricButton(btnBar, VictoryGraphMetric.Score, L.T("Score", "Skor Puanı"));
            AddMetricButton(btnBar, VictoryGraphMetric.Soldiers, L.T("Soldiers", "Asker Sayısı"));
            AddMetricButton(btnBar, VictoryGraphMetric.Workers, L.T("Workers", "İşçi Sayısı"));
            AddMetricButton(btnBar, VictoryGraphMetric.ProducedWood, L.T("Wood", "Üretilen Odun"));
            AddMetricButton(btnBar, VictoryGraphMetric.ProducedFood, L.T("Food", "Üretilen Yemek"));
            AddMetricButton(btnBar, VictoryGraphMetric.ProducedStone, L.T("Stone", "Üretilen Taş"));
            AddMetricButton(btnBar, VictoryGraphMetric.ProducedIron, L.T("Iron", "Üretilen Demir"));
            AddMetricButton(btnBar, VictoryGraphMetric.ProducedGold, L.T("Gold", "Üretilen Altın"));

            mainMenuButton = NotebookUITheme.CreateButton("MainMenuBtn", rootPanel, L.T("Return to Main Menu", "Ana Menüye Dön"), () =>
            {
                if (RoomSettings.Instance != null) RoomSettings.Instance.isTutorialMode = false;
                SceneManager.LoadScene("MainManu");
            }, 14.5f, NotebookUITheme.ButtonSelected, Color.white);
            mainMenuButtonLabel = mainMenuButton.GetComponentInChildren<TextMeshProUGUI>();
            RectTransform mRt = mainMenuButton.GetComponent<RectTransform>();
            mRt.anchorMin = new Vector2(0.32f, 0.018f);
            mRt.anchorMax = new Vector2(0.68f, 0.082f);
            mRt.offsetMin = Vector2.zero;
            mRt.offsetMax = Vector2.zero;

            rootPanel.gameObject.SetActive(false);
        }

        private void AddMetricButton(Transform parent, VictoryGraphMetric metric, string label)
        {
            Button btn = NotebookUITheme.CreateButton($"Metric_{metric}", parent, label, () => SelectMetric(metric), 12.5f);
            metricButtons[metric] = btn;
        }

        private void SelectMetric(VictoryGraphMetric metric)
        {
            activeMetric = metric;
            foreach (var kvp in metricButtons)
            {
                bool sel = kvp.Key == metric;
                Image img = kvp.Value.GetComponent<Image>();
                TextMeshProUGUI txt = kvp.Value.GetComponentInChildren<TextMeshProUGUI>();
                if (img != null) img.color = sel ? NotebookUITheme.ButtonSelected : NotebookUITheme.ButtonNormal;
                if (txt != null) txt.color = sel ? Color.white : NotebookUITheme.InkBlack;
            }

            metricHeaderText.text = GetMetricTitle(metric);
            RenderChart(metric);
        }

        private string GetMetricTitle(VictoryGraphMetric metric)
        {
            switch (metric)
            {
                case VictoryGraphMetric.Score: return L.T("Main Score Over Days (Soldiers + Workers + Victories + Resources)", "Günlere Göre Oyun Skor Puanı (Asker + İşçi + Galibiyet + Üretim)");
                case VictoryGraphMetric.Soldiers: return L.T("Soldier Count Over Days", "Günlere Göre Asker Sayısı");
                case VictoryGraphMetric.Workers: return L.T("Worker Count Over Days", "Günlere Göre İşçi Sayısı");
                case VictoryGraphMetric.ProducedWood: return L.T("Cumulative Produced Wood", "Günlere Göre Üretilen Odun");
                case VictoryGraphMetric.ProducedFood: return L.T("Cumulative Produced Food", "Günlere Göre Üretilen Yemek");
                case VictoryGraphMetric.ProducedStone: return L.T("Cumulative Produced Stone", "Günlere Göre Üretilen Taş");
                case VictoryGraphMetric.ProducedIron: return L.T("Cumulative Produced Iron", "Günlere Göre Üretilen Demir");
                case VictoryGraphMetric.ProducedGold: return L.T("Cumulative Produced Gold", "Günlere Göre Üretilen Altın");
                default: return string.Empty;
            }
        }

        private static int GetMetricValue(DailyStatSnapshot snap, VictoryGraphMetric metric)
        {
            switch (metric)
            {
                case VictoryGraphMetric.Score: return snap.score;
                case VictoryGraphMetric.Soldiers: return snap.soldierCount;
                case VictoryGraphMetric.Workers: return snap.workerCount;
                case VictoryGraphMetric.ProducedWood: return snap.producedWood;
                case VictoryGraphMetric.ProducedFood: return snap.producedFood;
                case VictoryGraphMetric.ProducedStone: return snap.producedStone;
                case VictoryGraphMetric.ProducedIron: return snap.producedIron;
                case VictoryGraphMetric.ProducedGold: return snap.producedGold;
                default: return 0;
            }
        }

        private void RenderChart(VictoryGraphMetric metric)
        {
            Color32 bg = new Color32(248, 246, 238, 255);
            Color32 dashCol = new Color32(182, 174, 156, 255);
            Color32 axisCol = new Color32(95, 82, 68, 255);
            Color32[] pixels = new Color32[TexWidth * TexHeight];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = bg;

            int plotW = TexWidth - PlotPadLeft - PlotPadRight;
            int plotH = TexHeight - PlotPadTop - PlotPadBottom;

            // Eksen çizgileri (sol gün ekseni ve alt miktar ekseni)
            for (int y = PlotPadBottom; y <= PlotPadBottom + plotH; y++)
            {
                pixels[y * TexWidth + PlotPadLeft] = axisCol;
                pixels[y * TexWidth + PlotPadLeft + 1] = axisCol;
            }
            for (int x = PlotPadLeft; x <= PlotPadLeft + plotW; x++)
            {
                pixels[PlotPadBottom * TexWidth + x] = axisCol;
                pixels[(PlotPadBottom + 1) * TexWidth + x] = axisCol;
            }

            // Altta daha sık kesik dikey ızgara çizgileri (8 aralık = 9 çizgi)
            const int xDivisions = 8;
            for (int g = 1; g <= xDivisions; g++)
            {
                int x = PlotPadLeft + Mathf.RoundToInt((plotW * g) / (float)xDivisions);
                for (int y = PlotPadBottom; y <= PlotPadBottom + plotH; y++)
                {
                    if (((y - PlotPadBottom) % 10) < 5)
                        pixels[y * TexWidth + x] = dashCol;
                }
            }

            // Solda 5-6 adet gün satırı için kesik yatay çizgiler
            GamePhaseManager gpm = GamePhaseManager.Instance;
            int maxDay = gpm != null ? Mathf.Max(1, gpm.CurrentDay) : 1;
            int maxVal = 10;
            if (gpm != null)
            {
                for (int p = 0; p < gpm.Players.Count; p++)
                {
                    PlayerState ps = gpm.Players[p];
                    for (int s = 0; s < ps.dailyStats.Count; s++)
                    {
                        int v = GetMetricValue(ps.dailyStats[s], metric);
                        if (v > maxVal) maxVal = v;
                        if (ps.dailyStats[s].day > maxDay) maxDay = ps.dailyStats[s].day;
                    }
                }
            }

            // Daha okunaklı üst sınır yuvarlama
            int stepUnit = Mathf.Max(1, Mathf.CeilToInt(maxVal / (float)xDivisions));
            int roundedMaxVal = stepUnit * xDivisions;

            const int yDayTicks = 5; // 0..5 => 6 adet gün etiketi (ör. 1. Gün, 4. Gün, 8. Gün, 12. Gün...)
            for (int g = 1; g <= yDayTicks; g++)
            {
                int y = PlotPadBottom + Mathf.RoundToInt((plotH * g) / (float)yDayTicks);
                for (int x = PlotPadLeft; x <= PlotPadLeft + plotW; x++)
                {
                    if (((x - PlotPadLeft) % 10) < 5)
                        pixels[y * TexWidth + x] = dashCol;
                }
            }

            RebuildAxisLabels(maxDay, roundedMaxVal, xDivisions, yDayTicks);

            if (gpm == null || gpm.Players.Count == 0)
            {
                chartTexture.SetPixels32(pixels);
                chartTexture.Apply();
                return;
            }

            var legendSb = new System.Text.StringBuilder();
            legendSb.AppendLine($"<b>{L.T("PLAYERS", "OYUNCULAR")}</b>\n");

            for (int p = 0; p < gpm.Players.Count; p++)
            {
                PlayerState ps = gpm.Players[p];
                Color pColor = DraftManager.Instance != null ? DraftManager.Instance.GetPlayerColor(ps.playerId) : Color.black;
                Color32 lineCol = new Color32((byte)(pColor.r * 255), (byte)(pColor.g * 255), (byte)(pColor.b * 255), 255);
                string hex = ColorUtility.ToHtmlStringRGB(pColor);

                int latestVal = ps.dailyStats.Count > 0 ? GetMetricValue(ps.dailyStats[ps.dailyStats.Count - 1], metric) : 0;
                string winBadge = ps.playerId == winnerId ? " ★" : (ps.isAlive ? "" : $" ({L.T("Defeated", "Yenildi")})");
                legendSb.AppendLine($"<color=#{hex}>■</color> <b>{ps.displayName}</b>{winBadge}: {latestVal}");

                if (ps.dailyStats.Count == 0) continue;

                // X = Miktar (altta), Y = Gün sayısı (solda)
                for (int i = 0; i < ps.dailyStats.Count; i++)
                {
                    DailyStatSnapshot cur = ps.dailyStats[i];
                    float tx = (float)GetMetricValue(cur, metric) / Mathf.Max(1, roundedMaxVal);
                    float ty = maxDay <= 1 ? 0.5f : (float)(cur.day - 1) / (maxDay - 1);
                    int x1 = PlotPadLeft + Mathf.RoundToInt(Mathf.Clamp01(tx) * plotW);
                    int y1 = PlotPadBottom + Mathf.RoundToInt(Mathf.Clamp01(ty) * plotH);

                    DrawDot(pixels, x1, y1, 4, lineCol);

                    if (i > 0)
                    {
                        DailyStatSnapshot prev = ps.dailyStats[i - 1];
                        float ptx = (float)GetMetricValue(prev, metric) / Mathf.Max(1, roundedMaxVal);
                        float pty = maxDay <= 1 ? 0.5f : (float)(prev.day - 1) / (maxDay - 1);
                        int x0 = PlotPadLeft + Mathf.RoundToInt(Mathf.Clamp01(ptx) * plotW);
                        int y0 = PlotPadBottom + Mathf.RoundToInt(Mathf.Clamp01(pty) * plotH);
                        DrawThickLine(pixels, x0, y0, x1, y1, 2, lineCol);
                    }
                }
            }

            legendText.text = legendSb.ToString();
            chartTexture.SetPixels32(pixels);
            chartTexture.Apply();
        }

        private void RebuildAxisLabels(int maxDay, int maxVal, int xDivisions, int yDayTicks)
        {
            if (xAxisContainer != null)
            {
                for (int i = xAxisContainer.childCount - 1; i >= 0; i--)
                    Destroy(xAxisContainer.GetChild(i).gameObject);

                float padFracL = PlotPadLeft / (float)TexWidth;
                float padFracR = PlotPadRight / (float)TexWidth;
                float span = 1f - padFracL - padFracR;

                for (int g = 0; g <= xDivisions; g++)
                {
                    float frac = padFracL + span * (g / (float)xDivisions);
                    int val = Mathf.RoundToInt((maxVal * g) / (float)xDivisions);
                    TextMeshProUGUI lbl = NotebookUITheme.CreateText($"XTick_{g}", xAxisContainer, val.ToString(), 11.5f, TextAlignmentOptions.Center, NotebookUITheme.InkBlack, FontStyles.Bold);
                    lbl.rectTransform.anchorMin = new Vector2(frac - 0.055f, 0f);
                    lbl.rectTransform.anchorMax = new Vector2(frac + 0.055f, 1f);
                    lbl.rectTransform.offsetMin = Vector2.zero;
                    lbl.rectTransform.offsetMax = Vector2.zero;
                }
            }

            if (yAxisContainer != null)
            {
                for (int i = yAxisContainer.childCount - 1; i >= 0; i--)
                    Destroy(yAxisContainer.GetChild(i).gameObject);

                float padFracB = PlotPadBottom / (float)TexHeight;
                float padFracT = PlotPadTop / (float)TexHeight;
                float span = 1f - padFracB - padFracT;

                int labelCount = Mathf.Min(yDayTicks + 1, 6);
                int lastShownDay = -1;
                for (int g = 0; g < labelCount; g++)
                {
                    float t = labelCount <= 1 ? 0.5f : g / (float)(labelCount - 1);
                    int dayNum = Mathf.Max(1, Mathf.RoundToInt(1 + t * (maxDay - 1)));
                    if (dayNum == lastShownDay && maxDay > 1) continue;
                    lastShownDay = dayNum;

                    float yFrac = padFracB + span * t;
                    string dayTxt = L.T($"Day {dayNum}", $"{dayNum}. Gün");
                    TextMeshProUGUI lbl = NotebookUITheme.CreateText($"YTick_{g}", yAxisContainer, dayTxt, 11.5f, TextAlignmentOptions.MidlineRight, NotebookUITheme.InkBlack, FontStyles.Bold);
                    lbl.rectTransform.anchorMin = new Vector2(0f, yFrac - 0.055f);
                    lbl.rectTransform.anchorMax = new Vector2(0.95f, yFrac + 0.055f);
                    lbl.rectTransform.offsetMin = Vector2.zero;
                    lbl.rectTransform.offsetMax = Vector2.zero;
                }
            }
        }

        private static void DrawDot(Color32[] pixels, int cx, int cy, int r, Color32 col)
        {
            for (int dy = -r; dy <= r; dy++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    if (dx * dx + dy * dy > r * r) continue;
                    int px = cx + dx;
                    int py = cy + dy;
                    if (px >= 0 && px < TexWidth && py >= 0 && py < TexHeight)
                        pixels[py * TexWidth + px] = col;
                }
            }
        }

        private static void DrawThickLine(Color32[] pixels, int x0, int y0, int x1, int y1, int thickness, Color32 col)
        {
            int dx = Mathf.Abs(x1 - x0);
            int dy = Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;

            while (true)
            {
                DrawDot(pixels, x0, y0, thickness, col);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 > -dy) { err -= dy; x0 += sx; }
                if (e2 < dx) { err += dx; y0 += sy; }
            }
        }
    }
}
