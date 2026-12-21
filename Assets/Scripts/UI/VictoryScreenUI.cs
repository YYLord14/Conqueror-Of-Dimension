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

        private RectTransform rootPanel;
        private TextMeshProUGUI titleText;
        private TextMeshProUGUI metricHeaderText;
        private TextMeshProUGUI yAxisMaxText;
        private TextMeshProUGUI yAxisMidText;
        private TextMeshProUGUI xAxisText;
        private TextMeshProUGUI legendText;
        private RawImage chartImage;
        private Texture2D chartTexture;

        private readonly Dictionary<VictoryGraphMetric, Button> metricButtons = new Dictionary<VictoryGraphMetric, Button>();
        private VictoryGraphMetric activeMetric = VictoryGraphMetric.Score;
        private int winnerId = -1;

        private const int TexWidth = 760;
        private const int TexHeight = 360;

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
            titleText.text = L.T($"VICTORY! {winnerName} CONQUERED THE WORLD!", $"ZAFER! {winnerName} KAZANDI!");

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

            metricHeaderText = NotebookUITheme.CreateText("MetricHeader", rootPanel, "", 17f, TextAlignmentOptions.Center, NotebookUITheme.InkBlack, FontStyles.Bold);
            metricHeaderText.rectTransform.anchorMin = new Vector2(0.04f, 0.83f);
            metricHeaderText.rectTransform.anchorMax = new Vector2(0.96f, 0.885f);
            metricHeaderText.rectTransform.offsetMin = Vector2.zero;
            metricHeaderText.rectTransform.offsetMax = Vector2.zero;

            RectTransform chartBox = NotebookUITheme.CreatePanel("ChartBox", rootPanel, NotebookUITheme.CardSurface, true);
            chartBox.anchorMin = new Vector2(0.07f, 0.24f);
            chartBox.anchorMax = new Vector2(0.76f, 0.82f);
            chartBox.offsetMin = Vector2.zero;
            chartBox.offsetMax = Vector2.zero;

            chartTexture = new Texture2D(TexWidth, TexHeight, TextureFormat.RGBA32, false);
            chartTexture.filterMode = FilterMode.Bilinear;

            GameObject rawGo = new GameObject("ChartRawImage", typeof(RectTransform), typeof(RawImage));
            RectTransform rawRt = rawGo.GetComponent<RectTransform>();
            rawRt.SetParent(chartBox, false);
            NotebookUITheme.StretchFull(rawRt, 8f);
            chartImage = rawGo.GetComponent<RawImage>();
            chartImage.texture = chartTexture;

            yAxisMaxText = NotebookUITheme.CreateText("YMax", rootPanel, "0", 12.5f, TextAlignmentOptions.TopRight, NotebookUITheme.SlateGray, FontStyles.Bold);
            yAxisMaxText.rectTransform.anchorMin = new Vector2(0.01f, 0.75f);
            yAxisMaxText.rectTransform.anchorMax = new Vector2(0.065f, 0.82f);
            yAxisMaxText.rectTransform.offsetMin = Vector2.zero;
            yAxisMaxText.rectTransform.offsetMax = Vector2.zero;

            yAxisMidText = NotebookUITheme.CreateText("YMid", rootPanel, "0", 12.5f, TextAlignmentOptions.MidlineRight, NotebookUITheme.SlateGray, FontStyles.Bold);
            yAxisMidText.rectTransform.anchorMin = new Vector2(0.01f, 0.49f);
            yAxisMidText.rectTransform.anchorMax = new Vector2(0.065f, 0.56f);
            yAxisMidText.rectTransform.offsetMin = Vector2.zero;
            yAxisMidText.rectTransform.offsetMax = Vector2.zero;

            xAxisText = NotebookUITheme.CreateText("XAxis", rootPanel, "", 12.5f, TextAlignmentOptions.Center, NotebookUITheme.SlateGray, FontStyles.Bold);
            xAxisText.rectTransform.anchorMin = new Vector2(0.07f, 0.20f);
            xAxisText.rectTransform.anchorMax = new Vector2(0.76f, 0.238f);
            xAxisText.rectTransform.offsetMin = Vector2.zero;
            xAxisText.rectTransform.offsetMax = Vector2.zero;

            RectTransform legendBox = NotebookUITheme.CreatePanel("LegendBox", rootPanel, NotebookUITheme.CardSurface, true);
            legendBox.anchorMin = new Vector2(0.775f, 0.24f);
            legendBox.anchorMax = new Vector2(0.98f, 0.82f);
            legendBox.offsetMin = Vector2.zero;
            legendBox.offsetMax = Vector2.zero;

            legendText = NotebookUITheme.CreateText("LegendTxt", legendBox, "", 14f, TextAlignmentOptions.TopLeft, NotebookUITheme.InkBlack);
            NotebookUITheme.StretchFull(legendText.rectTransform, 10f);

            // Alt buton barı (Skor + 7 detaylı grafik butonu)
            RectTransform btnBar = NotebookUITheme.CreatePanel("MetricBtnBar", rootPanel, new Color(0f, 0f, 0f, 0f), false);
            btnBar.anchorMin = new Vector2(0.02f, 0.105f);
            btnBar.anchorMax = new Vector2(0.98f, 0.19f);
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

            Button menuBtn = NotebookUITheme.CreateButton("MainMenuBtn", rootPanel, L.T("Return to Main Menu", "Ana Menüye Dön"), () =>
            {
                SceneManager.LoadScene(0);
            }, 15f, NotebookUITheme.ButtonSelected, Color.white);
            RectTransform mRt = menuBtn.GetComponent<RectTransform>();
            mRt.anchorMin = new Vector2(0.38f, 0.02f);
            mRt.anchorMax = new Vector2(0.62f, 0.088f);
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
            Color32 gridCol = new Color32(210, 206, 194, 255);
            Color32[] pixels = new Color32[TexWidth * TexHeight];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = bg;

            // Yatay ve dikey ızgara çizgileri
            for (int g = 1; g < 4; g++)
            {
                int y = (TexHeight * g) / 4;
                for (int x = 0; x < TexWidth; x++) pixels[y * TexWidth + x] = gridCol;
            }
            for (int g = 1; g < 6; g++)
            {
                int x = (TexWidth * g) / 6;
                for (int y = 0; y < TexHeight; y++) pixels[y * TexWidth + x] = gridCol;
            }

            GamePhaseManager gpm = GamePhaseManager.Instance;
            if (gpm == null || gpm.Players.Count == 0)
            {
                chartTexture.SetPixels32(pixels);
                chartTexture.Apply();
                return;
            }

            int maxDay = Mathf.Max(1, gpm.CurrentDay);
            int maxVal = 10;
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

            yAxisMaxText.text = maxVal.ToString();
            yAxisMidText.text = (maxVal / 2).ToString();
            xAxisText.text = $"{L.T("Day 1", "Gün 1")}  ----------------------------------------------------  {L.T("Day", "Gün")} {maxDay}";

            var legendSb = new System.Text.StringBuilder();
            legendSb.AppendLine($"<b>{L.T("PLAYERS", "OYUNCULAR")}</b>\n");

            int pad = 14;
            int plotW = TexWidth - pad * 2;
            int plotH = TexHeight - pad * 2;

            for (int p = 0; p < gpm.Players.Count; p++)
            {
                PlayerState ps = gpm.Players[p];
                Color pColor = DraftManager.Instance != null ? DraftManager.Instance.GetPlayerColor(ps.playerId) : Color.black;
                Color32 lineCol = new Color32((byte)(pColor.r * 255), (byte)(pColor.g * 255), (byte)(pColor.b * 255), 255);
                string hex = ColorUtility.ToHtmlStringRGB(pColor);

                int latestVal = ps.dailyStats.Count > 0 ? GetMetricValue(ps.dailyStats[ps.dailyStats.Count - 1], metric) : 0;
                string winBadge = ps.playerId == winnerId ? $" ★" : (ps.isAlive ? "" : $" ({L.T("Defeated", "Yenildi")})");
                legendSb.AppendLine($"<color=#{hex}>■</color> <b>{ps.displayName}</b>{winBadge}: {latestVal}");

                if (ps.dailyStats.Count == 0) continue;

                for (int i = 0; i < ps.dailyStats.Count; i++)
                {
                    DailyStatSnapshot cur = ps.dailyStats[i];
                    float tx = maxDay <= 1 ? 0.5f : (float)(cur.day - 1) / (maxDay - 1);
                    float ty = (float)GetMetricValue(cur, metric) / Mathf.Max(1, maxVal);
                    int x1 = pad + Mathf.RoundToInt(tx * plotW);
                    int y1 = pad + Mathf.RoundToInt(ty * plotH);

                    DrawDot(pixels, x1, y1, 4, lineCol);

                    if (i > 0)
                    {
                        DailyStatSnapshot prev = ps.dailyStats[i - 1];
                        float ptx = maxDay <= 1 ? 0.5f : (float)(prev.day - 1) / (maxDay - 1);
                        float pty = (float)GetMetricValue(prev, metric) / Mathf.Max(1, maxVal);
                        int x0 = pad + Mathf.RoundToInt(ptx * plotW);
                        int y0 = pad + Mathf.RoundToInt(pty * plotH);
                        DrawThickLine(pixels, x0, y0, x1, y1, 2, lineCol);
                    }
                }
            }

            legendText.text = legendSb.ToString();
            chartTexture.SetPixels32(pixels);
            chartTexture.Apply();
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
