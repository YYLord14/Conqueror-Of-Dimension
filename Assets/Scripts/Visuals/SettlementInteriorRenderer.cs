using System.Collections.Generic;
using UnityEngine;
using ConquerorOfDimension.Data;
using ConquerorOfDimension.Simulation;

namespace ConquerorOfDimension.Visuals
{
    public struct InteriorInteractiveRect
    {
        public RectInt pixelRect;
        public string title;
        public string subtitle;

        public InteriorInteractiveRect(RectInt rect, string title, string subtitle)
        {
            this.pixelRect = rect;
            this.title = title;
            this.subtitle = subtitle;
        }
    }

    public struct WalkingNpcPath
    {
        public Vector2Int start;
        public Vector2Int end;
        public float speed;
        public float phaseOffset;
        public Color32 shirtColor;
    }

    public struct SleepingNpcSpot
    {
        public Vector2Int pos;
        public float phaseOffset;
        public Color32 blanketColor;
    }

    public class SettlementInteriorCanvasData
    {
        public const int Width = 360;
        public const int Height = 270;

        public Texture2D texture;
        public Color32[] basePixels;
        public Color32[] workPixels;
        public readonly List<Vector2Int> riverPixels = new List<Vector2Int>();
        public readonly List<Vector2Int> seaPixels = new List<Vector2Int>();
        public readonly List<Vector2Int> fountainPixels = new List<Vector2Int>();
        public readonly List<InteriorInteractiveRect> interactiveRects = new List<InteriorInteractiveRect>();
        public readonly List<WalkingNpcPath> walkingNpcs = new List<WalkingNpcPath>();
        public readonly List<SleepingNpcSpot> sleepingNpcs = new List<SleepingNpcSpot>();
    }

    /// <summary>
    /// Yerleşkeler için 90 derece kuş bakışı, tamamen keskin FilterMode.Point pixel-art
    /// ve defter ızgarası dokulu iç mekan dokusu üretir.
    /// </summary>
    public static class SettlementInteriorRenderer
    {
        private const int W = SettlementInteriorCanvasData.Width;
        private const int H = SettlementInteriorCanvasData.Height;

        private static readonly Color32 GrassLight = new Color32(158, 198, 124, 255);
        private static readonly Color32 GrassMid = new Color32(142, 184, 110, 255);
        private static readonly Color32 GrassDark = new Color32(126, 168, 96, 255);
        private static readonly Color32 GridTint = new Color32(114, 144, 102, 255);

        private static readonly Color32 DirtLight = new Color32(190, 162, 120, 255);
        private static readonly Color32 DirtDark = new Color32(168, 138, 98, 255);

        private static readonly Color32 CobbleLight = new Color32(174, 170, 162, 255);
        private static readonly Color32 CobbleMid = new Color32(152, 148, 140, 255);
        private static readonly Color32 CobbleDark = new Color32(124, 120, 114, 255);

        private static readonly Color32 RiverDeep = new Color32(52, 112, 176, 255);
        private static readonly Color32 RiverMid = new Color32(74, 142, 206, 255);
        private static readonly Color32 BankSand = new Color32(194, 176, 130, 255);

        private static readonly Color32 SeaDeep = new Color32(44, 90, 144, 255);
        private static readonly Color32 SeaShallow = new Color32(76, 134, 188, 255);
        private static readonly Color32 BeachSand = new Color32(214, 194, 142, 255);

        private static readonly Color32 StoneWallLight = new Color32(168, 168, 172, 255);
        private static readonly Color32 StoneWallMid = new Color32(130, 130, 136, 255);
        private static readonly Color32 StoneWallDark = new Color32(84, 86, 92, 255);

        private static readonly Color32 WoodLight = new Color32(156, 112, 68, 255);
        private static readonly Color32 WoodMid = new Color32(126, 88, 52, 255);
        private static readonly Color32 WoodDark = new Color32(86, 58, 34, 255);

        private static readonly Color32 ShadowCol = new Color32(46, 58, 42, 255);

        public static SettlementInteriorCanvasData Render(SettlementInstance settlement, Color ownerColor)
        {
            SettlementInteriorCanvasData data = new SettlementInteriorCanvasData();
            data.basePixels = new Color32[W * H];
            data.workPixels = new Color32[W * H];

            Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            data.texture = tex;

            if (settlement == null || settlement.definition == null)
            {
                FillRect(data, 0, 0, W, H, GrassMid);
                ApplyBaseToTexture(data);
                return data;
            }

            SettlementType sType = settlement.definition.settlementType;
            int builtCount = settlement.buildings != null ? settlement.buildings.Count : 0;
            int seed = (settlement.settlementId ?? "set").GetHashCode();
            System.Random rng = new System.Random(seed);

            // 1) Kuş bakışı piksel çim zemin + kareli defter çizgileri
            DrawGrassAndNotebookGrid(data, rng);

            // 2) Yollar (inşa edilen bina sayısına göre toprak -> taş yol)
            bool pavedRoads = builtCount >= 5 || sType == SettlementType.Capital || sType == SettlementType.City || sType == SettlementType.Fortress;
            DrawRoadsForSettlement(data, sType, pavedRoads);

            // 3) Kıyı / Deniz / Liman Rıhtımları & Gemiler
            bool showCoast = sType == SettlementType.Harbor || settlement.hasCoastAccess;
            if (showCoast)
            {
                DrawCoastAndHarborFeatures(data, settlement, sType);
            }

            // 4) Nehir (nehre bitişikse veya Başkent / Şehir ise akan piksel nehir + köprü)
            bool showRiver = settlement.hasRiverAccess || sType == SettlementType.Capital || sType == SettlementType.City;
            if (showRiver)
            {
                bool formalCanal = !settlement.hasRiverAccess && (sType == SettlementType.Capital || sType == SettlementType.City);
                DrawFlowingRiverAndBridge(data, formalCanal);
            }

            // 5) Ana Meydan & Aşamalı Çeşme (30+ binada büyük çeşme; küçük yerleşkelerde orantılı eşik)
            DrawPlazaAndProgressiveFountain(data, sType, builtCount);

            // 6) Yerleşke Özel Yapıları (Saray / Kale Surları / Oyuncu Surları)
            DrawSettlementLandmarksAndWalls(data, settlement, sType, ownerColor);

            // 7) Bina Slotları (İnşa edildikçe piksel evler/atölyeler belirir)
            List<Vector2Int> slots = BuildSlotCenters(sType, settlement.MaxBuildingSlots);
            for (int i = 0; i < slots.Count; i++)
            {
                Vector2Int c = slots[i];
                if (i < builtCount && settlement.buildings[i] != null)
                {
                    DrawBuildingAtSlot(data, c.x, c.y, settlement.buildings[i], ownerColor, i);
                }
                else
                {
                    DrawEmptyPlotMarkers(data, c.x, c.y);
                }
            }

            // 8) Ağaçlar & Çalılar (yollar, su, binalar ve surlar üzerine taşmadan doğa dokusu)
            DrawTreesAndBushes(data, sType, slots, builtCount, showCoast, showRiver, rng);

            // 9) Çalışan (yürüyen) & Boşta (yerde zzz uyuyan) Piksel NPC'ler
            int livingPop = settlement.GetLocalPopulation();
            int workingPop = Mathf.Min(livingPop, settlement.GetTotalRequiredWorkers());
            int idlePop = Mathf.Max(0, livingPop - workingPop);
            PopulateSettlementNpcs(data, sType, slots, workingPop, idlePop, showCoast, showRiver, ownerColor, rng);

            System.Array.Copy(data.basePixels, data.workPixels, data.basePixels.Length);
            ApplyAnimatedWater(data, 0f);
            return data;
        }

        public static SettlementInteriorCanvasData RenderBridge(MapBridgeInstance bridge, Color ownerColor)
        {
            SettlementInteriorCanvasData data = new SettlementInteriorCanvasData();
            data.basePixels = new Color32[W * H];
            data.workPixels = new Color32[W * H];

            Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            data.texture = tex;

            int seed = bridge != null && bridge.bridgeId != null ? bridge.bridgeId.GetHashCode() : 77;
            System.Random rng = new System.Random(seed);

            DrawGrassAndNotebookGrid(data, rng);

            // Geniş akan nehir (merkezde dikey x = 132..228)
            for (int y = 0; y < H; y++)
            {
                int centerX = 180 + Mathf.RoundToInt(Mathf.Sin(y * 0.04f) * 6f);
                int halfW = 44;
                for (int x = centerX - halfW - 4; x <= centerX + halfW + 4; x++)
                {
                    if (x < 0 || x >= W) continue;
                    if (Mathf.Abs(x - centerX) > halfW)
                    {
                        SetBasePixel(data, x, y, BankSand);
                    }
                    else
                    {
                        bool deep = Mathf.Abs(x - centerX) < halfW - 7;
                        SetBasePixel(data, x, y, deep ? RiverDeep : RiverMid);
                        data.riverPixels.Add(new Vector2Int(x, y));
                    }
                }
            }

            // İki yakadaki yaklaşım taş yolları
            DrawRoadStrip(data, 0, 118, 134, 152, true);
            DrawRoadStrip(data, 226, 118, W, 152, true);

            // Köprü ayakları ve ahşap/taş köprü gövdesi (x = 126..234, y = 114..156)
            FillRect(data, 126, 110, 108, 4, ShadowCol);
            for (int y = 114; y < 156; y++)
            {
                for (int x = 126; x < 234; x++)
                {
                    bool rail = y <= 117 || y >= 152;
                    bool post = rail && ((x - 126) % 18 < 3);
                    if (post) SetBasePixel(data, x, y, StoneWallDark);
                    else if (rail) SetBasePixel(data, x, y, StoneWallLight);
                    else
                    {
                        Color32 plank = ((x % 4 == 0) ? WoodDark : ((y % 6 == 0) ? WoodMid : WoodLight));
                        SetBasePixel(data, x, y, plank);
                    }
                }
            }

            Color32 bannerCol = new Color32(
                (byte)Mathf.RoundToInt(Mathf.Clamp01(ownerColor.r) * 255f),
                (byte)Mathf.RoundToInt(Mathf.Clamp01(ownerColor.g) * 255f),
                (byte)Mathf.RoundToInt(Mathf.Clamp01(ownerColor.b) * 255f), 255);
            FillRect(data, 128, 112, 6, 6, bannerCol);
            FillRect(data, 128, 152, 6, 6, bannerCol);
            FillRect(data, 226, 112, 6, 6, bannerCol);
            FillRect(data, 226, 152, 6, 6, bannerCol);

            // Kıyı ağaçları ve çalıları
            for (int i = 0; i < 65; i++)
            {
                int tx = rng.Next(10, W - 10);
                int ty = rng.Next(10, H - 10);
                if (tx > 116 && tx < 244) continue;
                if (ty > 102 && ty < 168) continue;
                if (i % 2 == 0) DrawPixelTree(data, tx, ty, i % 4 == 0);
                else DrawPixelBush(data, tx, ty, i % 3 == 0);
            }

            // Köprü üzerinde yürüyen yolcular
            Color32[] shirts = { bannerCol, new Color32(62, 108, 168, 255), new Color32(168, 74, 58, 255), new Color32(182, 144, 54, 255) };
            for (int i = 0; i < 6; i++)
            {
                int laneY = 124 + (i % 4) * 7;
                data.walkingNpcs.Add(new WalkingNpcPath
                {
                    start = new Vector2Int(30, laneY),
                    end = new Vector2Int(330, laneY),
                    speed = 0.08f + (i % 3) * 0.03f,
                    phaseOffset = i * 0.19f,
                    shirtColor = shirts[i % shirts.Length]
                });
            }

            data.interactiveRects.Add(new InteriorInteractiveRect(
                new RectInt(126, 114, 108, 42),
                L.T("River Bridge", "Nehir Köprüsü"),
                L.T("Allows land armies to cross the river without ships", "Kara ordularının gemisiz nehri geçmesini sağlar")));

            System.Array.Copy(data.basePixels, data.workPixels, data.basePixels.Length);
            ApplyAnimatedWater(data, 0f);
            return data;
        }

        public static void ApplyAnimatedWater(SettlementInteriorCanvasData data, float timeSeconds)
        {
            if (data == null || data.texture == null || data.basePixels == null) return;

            System.Array.Copy(data.basePixels, data.workPixels, data.basePixels.Length);
            int phase = Mathf.FloorToInt(timeSeconds * 4f);

            // Nehir akışı (aşağı doğru akan piksel köpükleri)
            for (int i = 0; i < data.riverPixels.Count; i++)
            {
                Vector2Int p = data.riverPixels[i];
                if ((p.x * 3 + p.y + phase) % 13 == 0 && (p.x + p.y * 2) % 3 == 0)
                {
                    SetWorkPixel(data, p.x, p.y, new Color32(150, 206, 246, 255));
                }
            }

            // Deniz dalga ışıltısı
            for (int i = 0; i < data.seaPixels.Count; i++)
            {
                Vector2Int p = data.seaPixels[i];
                if ((p.x + p.y * 2 + phase) % 19 == 0 && (p.x * 5 + p.y) % 4 == 0)
                {
                    SetWorkPixel(data, p.x, p.y, new Color32(168, 218, 250, 255));
                }
            }

            // Çeşme su parıltısı
            for (int i = 0; i < data.fountainPixels.Count; i++)
            {
                Vector2Int p = data.fountainPixels[i];
                if ((p.x + p.y + phase) % 3 == 0)
                {
                    SetWorkPixel(data, p.x, p.y, new Color32(196, 238, 255, 255));
                }
            }

            // Yollarda yürüyen çalışan piksel insanlar (3-5 px kuş bakışı)
            Color32 skin = new Color32(238, 198, 162, 255);
            Color32 hair = new Color32(58, 40, 28, 255);
            for (int i = 0; i < data.walkingNpcs.Count; i++)
            {
                WalkingNpcPath npc = data.walkingNpcs[i];
                float t = Mathf.PingPong(timeSeconds * npc.speed + npc.phaseOffset, 1f);
                int cx = Mathf.RoundToInt(Mathf.Lerp(npc.start.x, npc.end.x, t));
                int cy = Mathf.RoundToInt(Mathf.Lerp(npc.start.y, npc.end.y, t));
                bool stepAlt = ((phase + i) % 2) == 0;

                // Gölge
                SetWorkPixel(data, cx - 1, cy - 2, ShadowCol);
                SetWorkPixel(data, cx, cy - 2, ShadowCol);
                // Bacak/adım pikseli
                SetWorkPixel(data, stepAlt ? cx - 1 : cx + 1, cy - 1, new Color32(48, 46, 52, 255));
                // Gövde (3x2)
                SetWorkPixel(data, cx - 1, cy, npc.shirtColor);
                SetWorkPixel(data, cx, cy, npc.shirtColor);
                SetWorkPixel(data, cx + 1, cy, npc.shirtColor);
                // Kafa
                SetWorkPixel(data, cx, cy + 1, skin);
                SetWorkPixel(data, cx, cy + 2, hair);
            }

            // Boşta olup yerde uyuyan & üzerinden "z z z" çıkan insanlar
            for (int i = 0; i < data.sleepingNpcs.Count; i++)
            {
                SleepingNpcSpot sp = data.sleepingNpcs[i];
                int sx = sp.pos.x;
                int sy = sp.pos.y;

                // Yerde yatan piksel gövde (5x2 + gölge)
                for (int dx = -2; dx <= 2; dx++) SetWorkPixel(data, sx + dx, sy - 1, ShadowCol);
                SetWorkPixel(data, sx - 2, sy, hair);
                SetWorkPixel(data, sx - 1, sy, skin);
                SetWorkPixel(data, sx, sy, sp.blanketColor);
                SetWorkPixel(data, sx + 1, sy, sp.blanketColor);
                SetWorkPixel(data, sx + 2, sy, sp.blanketColor);
                SetWorkPixel(data, sx, sy + 1, sp.blanketColor);
                SetWorkPixel(data, sx + 1, sy + 1, sp.blanketColor);

                // Yükselen mini "z z z" harfleri
                int floatStep = (phase + Mathf.RoundToInt(sp.phaseOffset * 10f)) % 8;
                DrawMiniZ(data, sx - 1, sy + 3 + (floatStep % 4));
                if (floatStep >= 2) DrawMiniZ(data, sx + 2, sy + 5 + (floatStep % 4));
            }

            data.texture.SetPixels32(data.workPixels);
            data.texture.Apply(false);
        }

        private static void DrawMiniZ(SettlementInteriorCanvasData data, int x0, int y0)
        {
            Color32 zCol = new Color32(252, 254, 255, 255);
            Color32 zBg = new Color32(34, 46, 56, 255);
            // 3x3 keskin Z harfi + hafif kontrast gölge
            SetWorkPixel(data, x0 + 1, y0 + 2, zBg);
            SetWorkPixel(data, x0, y0 + 2, zCol);
            SetWorkPixel(data, x0 + 1, y0 + 2, zCol);
            SetWorkPixel(data, x0 + 2, y0 + 2, zCol);
            SetWorkPixel(data, x0 + 1, y0 + 1, zCol);
            SetWorkPixel(data, x0, y0, zCol);
            SetWorkPixel(data, x0 + 1, y0, zCol);
            SetWorkPixel(data, x0 + 2, y0, zCol);
        }

        private static void DrawGrassAndNotebookGrid(SettlementInteriorCanvasData data, System.Random rng)
        {
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    int h = ((x * 73856093) ^ (y * 19349663) ^ rng.Next(0, 7)) & 7;
                    Color32 c = h < 2 ? GrassDark : (h > 5 ? GrassLight : GrassMid);

                    // Kareli defter ızgara çizgisi (her 12 pikselde bir)
                    if (x % 12 == 0 || y % 12 == 0)
                    {
                        c = Lerp32(c, GridTint, 0.28f);
                    }
                    SetBasePixel(data, x, y, c);
                }
            }
        }

        private static void DrawRoadsForSettlement(SettlementInteriorCanvasData data, SettlementType sType, bool paved)
        {
            if (sType == SettlementType.Harbor)
            {
                // Ana kıyı yolu & rıhtım bağlantısı
                DrawRoadStrip(data, 42, 130, 216, 140, paved);
                DrawRoadStrip(data, 120, 44, 130, 226, paved);
                return;
            }

            if (sType == SettlementType.Fortress)
            {
                // Güney yaklaşım yolu ve kale içi yollar
                DrawRoadStrip(data, 174, 0, 186, 44, false);
                DrawRoadStrip(data, 174, 44, 186, 172, true);
                DrawRoadStrip(data, 94, 126, 266, 136, true);
                return;
            }

            // Genel yerleşke ana bulvarları
            int maxNorthY = (sType == SettlementType.Capital || sType == SettlementType.City) ? 200 : 226;
            DrawRoadStrip(data, 175, 0, 185, maxNorthY, paved);

            int westRoadX = (sType == SettlementType.Capital || sType == SettlementType.City) ? 38 : 34;
            int eastRoadX = (sType == SettlementType.Capital || sType == SettlementType.City) ? 324 : 326;
            DrawRoadStrip(data, westRoadX, 136, eastRoadX, 146, paved);

            // Başkent & Şehir yan sokakları
            if (sType == SettlementType.Capital || sType == SettlementType.City)
            {
                DrawRoadStrip(data, 46, 86, 316, 92, paved);
                DrawRoadStrip(data, 46, 170, 316, 176, paved);
                DrawRoadStrip(data, 148, 46, 154, 196, paved);
                DrawRoadStrip(data, 206, 46, 212, 196, paved);
            }
            else if (sType == SettlementType.Town)
            {
                DrawRoadStrip(data, 82, 86, 278, 92, paved);
                DrawRoadStrip(data, 82, 184, 278, 190, paved);
            }
        }

        private static void DrawRoadStrip(SettlementInteriorCanvasData data, int x0, int y0, int x1, int y1, bool paved)
        {
            for (int y = Mathf.Max(0, y0); y < Mathf.Min(H, y1); y++)
            {
                for (int x = Mathf.Max(0, x0); x < Mathf.Min(W, x1); x++)
                {
                    Color32 c;
                    if (paved)
                    {
                        bool seam = (y % 4 == 0) || ((x + (y / 4) * 2) % 5 == 0);
                        c = seam ? CobbleDark : (((x + y) % 3 == 0) ? CobbleLight : CobbleMid);
                    }
                    else
                    {
                        c = ((x * 13 + y * 7) % 5 == 0) ? DirtDark : DirtLight;
                    }
                    SetBasePixel(data, x, y, c);
                }
            }
        }

        private static void DrawFlowingRiverAndBridge(SettlementInteriorCanvasData data, bool formalCanal)
        {
            for (int y = 0; y < H; y++)
            {
                int centerX = formalCanal
                    ? 24
                    : Mathf.RoundToInt(22f + Mathf.Sin(y * 0.055f) * 5.5f + Mathf.Cos(y * 0.11f) * 2.0f);
                int halfWidth = formalCanal ? 7 : 9;

                if (formalCanal)
                {
                    // Taş kanal kenarlığı
                    for (int bx = centerX - halfWidth - 2; bx <= centerX + halfWidth + 2; bx++)
                    {
                        if (bx < 0 || bx >= W) continue;
                        if (Mathf.Abs(bx - centerX) > halfWidth)
                        {
                            SetBasePixel(data, bx, y, (y % 4 == 0) ? StoneWallDark : StoneWallMid);
                        }
                    }
                }
                else
                {
                    // Doğal kumlu/toprak nehir kıyısı
                    for (int bx = centerX - halfWidth - 2; bx <= centerX + halfWidth + 2; bx++)
                    {
                        if (bx < 0 || bx >= W) continue;
                        if (Mathf.Abs(bx - centerX) > halfWidth)
                        {
                            SetBasePixel(data, bx, y, BankSand);
                        }
                    }
                }

                for (int wx = centerX - halfWidth; wx <= centerX + halfWidth; wx++)
                {
                    if (wx < 0 || wx >= W) continue;
                    bool deep = Mathf.Abs(wx - centerX) < halfWidth - 2;
                    SetBasePixel(data, wx, y, deep ? RiverDeep : RiverMid);
                    data.riverPixels.Add(new Vector2Int(wx, y));
                }
            }

            // Batı yolu üzerinden geçen piksel köprü (y = 135..147)
            for (int y = 134; y <= 148; y++)
            {
                for (int x = 10; x <= 38; x++)
                {
                    bool rail = y == 134 || y == 148;
                    if (rail)
                    {
                        SetBasePixel(data, x, y, formalCanal ? StoneWallDark : WoodDark);
                    }
                    else
                    {
                        Color32 plank = formalCanal
                            ? ((x % 4 == 0) ? CobbleDark : CobbleLight)
                            : ((x % 3 == 0) ? WoodDark : WoodLight);
                        SetBasePixel(data, x, y, plank);
                    }
                }
            }

            data.interactiveRects.Add(new InteriorInteractiveRect(
                new RectInt(12, 120, 26, 40),
                L.T("Flowing River & Bridge", "Akan Nehir ve Köprü"),
                formalCanal
                    ? L.T("City canal & stone bridge", "Şehir kanalı ve taş köprü")
                    : L.T("Natural river with bridge access", "Köprülü doğal nehir erişimi")
            ));
        }

        private static void DrawCoastAndHarborFeatures(SettlementInteriorCanvasData data, SettlementInstance settlement, SettlementType sType)
        {
            int coastStartX = sType == SettlementType.Harbor ? 224 : 326;

            for (int y = 0; y < H; y++)
            {
                int waveOffset = sType == SettlementType.Harbor ? 0 : Mathf.RoundToInt(Mathf.Sin(y * 0.09f) * 3f);
                int shoreX = coastStartX + waveOffset;

                if (sType != SettlementType.Harbor)
                {
                    for (int sx = shoreX - 6; sx < shoreX; sx++)
                    {
                        if (sx >= 0 && sx < W) SetBasePixel(data, sx, y, BeachSand);
                    }
                }
                else
                {
                    // Liman taş rıhtım duvarı
                    for (int qx = shoreX - 10; qx < shoreX; qx++)
                    {
                        Color32 qc = (qx == shoreX - 1) ? StoneWallDark : ((y % 6 == 0 || qx == shoreX - 10) ? CobbleDark : CobbleLight);
                        SetBasePixel(data, qx, y, qc);
                    }
                }

                for (int x = shoreX; x < W; x++)
                {
                    bool shallow = (x - shoreX) < 20;
                    SetBasePixel(data, x, y, shallow ? SeaShallow : SeaDeep);
                    data.seaPixels.Add(new Vector2Int(x, y));
                }
            }

            if (sType == SettlementType.Harbor)
            {
                // 3 ahşap iskele
                int[] pierYs = { 66, 134, 200 };
                for (int p = 0; p < pierYs.Length; p++)
                {
                    int py = pierYs[p];
                    DrawWoodenPier(data, 224, py - 5, 62, 10);
                }

                // Liman Deniz Feneri & Liman Binası
                DrawHarborLighthouseAndWarehouse(data, 184, 198);

                // İskelelerde demirli gemiler
                int shipCount = Mathf.Clamp(2 + settlement.GetShipCapacityBonus() / 6, 2, 4);
                DrawPixelShip(data, 250, 82, new Color32(180, 62, 52, 255));
                DrawPixelShip(data, 260, 150, new Color32(226, 222, 210, 255));
                if (shipCount >= 3) DrawPixelShip(data, 248, 216, new Color32(198, 154, 62, 255));
                if (shipCount >= 4) DrawPixelShip(data, 294, 114, new Color32(78, 112, 166, 255));

                data.interactiveRects.Add(new InteriorInteractiveRect(
                    new RectInt(214, 52, 92, 176),
                    L.T("Harbor Piers & Fleet", "Liman İskeleleri ve Filo"),
                    L.T($"Ship Capacity Bonus: +{settlement.GetShipCapacityBonus()}", $"Gemi Kapasitesi: +{settlement.GetShipCapacityBonus()}")
                ));
            }
            else
            {
                // Küçük kıyı teknesi
                DrawWoodenPier(data, coastStartX - 4, 136, 20, 6);
                DrawPixelShip(data, coastStartX + 14, 146, new Color32(224, 216, 196, 255));
            }
        }

        private static void DrawWoodenPier(SettlementInteriorCanvasData data, int x0, int y0, int w, int h)
        {
            for (int y = y0; y < y0 + h; y++)
            {
                for (int x = x0; x < x0 + w; x++)
                {
                    bool post = (y == y0 || y == y0 + h - 1) && ((x - x0) % 10 == 0);
                    Color32 c = post ? WoodDark : ((x % 3 == 0) ? WoodDark : WoodLight);
                    SetBasePixel(data, x, y, c);
                }
            }
        }

        private static void DrawHarborLighthouseAndWarehouse(SettlementInteriorCanvasData data, int x0, int y0)
        {
            // Liman Deposu (24x16)
            FillRect(data, x0 - 2, y0 - 2, 26, 18, ShadowCol);
            FillRect(data, x0, y0, 24, 16, WoodMid);
            DrawRoofPixels(data, x0 + 1, y0 + 1, 22, 14, new Color32(66, 98, 134, 255), new Color32(92, 128, 168, 255), new Color32(48, 72, 102, 255));

            // Deniz Feneri kulesi (14x14)
            int lx = x0 + 12;
            int ly = y0 - 24;
            FillRect(data, lx - 1, ly - 1, 14, 14, ShadowCol);
            FillRect(data, lx, ly, 12, 12, new Color32(224, 220, 212, 255));
            FillRect(data, lx + 2, ly + 2, 8, 8, new Color32(186, 52, 48, 255));
            FillRect(data, lx + 4, ly + 4, 4, 4, new Color32(252, 232, 118, 255));

            data.interactiveRects.Add(new InteriorInteractiveRect(
                new RectInt(x0, y0 - 24, 28, 42),
                L.T("Harbor Lighthouse & Warehouse", "Liman Feneri ve Deposu"),
                L.T("Naval trade & docking hub", "Deniz ticareti ve demirleme merkezi")
            ));
        }

        private static void DrawPixelShip(SettlementInteriorCanvasData data, int x0, int y0, Color32 sailColor)
        {
            // Gövde (22x9 kuş bakışı)
            for (int dy = -4; dy <= 4; dy++)
            {
                int halfLen = dy == 0 ? 11 : (Mathf.Abs(dy) <= 2 ? 9 : 6);
                for (int dx = -halfLen; dx <= halfLen; dx++)
                {
                    Color32 c = (Mathf.Abs(dy) == 4 || Mathf.Abs(dx) == halfLen) ? WoodDark : WoodLight;
                    SetBasePixel(data, x0 + dx, y0 + dy, c);
                }
            }
            // Yelken (ortada beyaz/renkli dikdörtgen)
            FillRect(data, x0 - 2, y0 - 5, 4, 10, sailColor);
            FillRect(data, x0, y0 - 1, 2, 2, WoodDark);
        }

        private static void DrawPlazaAndProgressiveFountain(SettlementInteriorCanvasData data, SettlementType sType, int builtCount)
        {
            if (sType == SettlementType.Harbor)
            {
                // Küçük liman meydanı
                FillStonePlaza(data, 106, 122, 34, 26);
                if (builtCount >= 6)
                {
                    DrawPixelFountain(data, 123, 135, 12);
                }
                else if (builtCount >= 3)
                {
                    DrawPixelWell(data, 123, 135);
                }
                return;
            }

            if (sType == SettlementType.Fortress)
            {
                FillStonePlaza(data, 164, 114, 32, 28);
                if (builtCount >= 6)
                {
                    DrawPixelFountain(data, 180, 128, 12);
                }
                else
                {
                    DrawPixelWell(data, 180, 128);
                }
                return;
            }

            int px = 156;
            int py = 124;
            int pw = 48;
            int ph = 32;
            if (sType == SettlementType.Village)
            {
                px = 166;
                py = 128;
                pw = 28;
                ph = 24;
            }
            else if (sType == SettlementType.Town)
            {
                px = 160;
                py = 126;
                pw = 40;
                ph = 28;
            }

            if (builtCount >= 5 || sType == SettlementType.Capital || sType == SettlementType.City)
            {
                FillStonePlaza(data, px, py, pw, ph);
            }

            int cx = px + pw / 2;
            int cy = py + ph / 2;

            // 30+ binada görkemli Çeşme! Küçük yerleşkelerde orantılı eşiklerde çeşme/kuyu
            int fountainThreshold = (sType == SettlementType.Capital || sType == SettlementType.City || sType == SettlementType.Town) ? 30 : 15;
            if (builtCount >= fountainThreshold)
            {
                DrawPixelFountain(data, cx, cy, (sType == SettlementType.Capital || sType == SettlementType.City) ? 18 : 14);
                data.interactiveRects.Add(new InteriorInteractiveRect(
                    new RectInt(cx - 10, cy - 10, 20, 20),
                    L.T("Grand Plaza Fountain", "Meydan Çeşmesi"),
                    L.T($"Unlocked at {fountainThreshold}+ buildings!", $"{fountainThreshold}+ binada açılan süs çeşmesi!")
                ));
            }
            else if (builtCount >= 10)
            {
                DrawPixelWell(data, cx, cy);
                data.interactiveRects.Add(new InteriorInteractiveRect(
                    new RectInt(cx - 6, cy - 6, 12, 12),
                    L.T("Town Stone Well", "Meydan Taş Kuyusu"),
                    L.T($"Upgrades to Fountain at {fountainThreshold} buildings", $"{fountainThreshold} binada çeşmeye dönüşür")
                ));
            }
        }

        private static void FillStonePlaza(SettlementInteriorCanvasData data, int x0, int y0, int w, int h)
        {
            for (int y = y0; y < y0 + h; y++)
            {
                for (int x = x0; x < x0 + w; x++)
                {
                    bool border = x == x0 || x == x0 + w - 1 || y == y0 || y == y0 + h - 1;
                    bool pattern = (x - x0) % 6 == 0 || (y - y0) % 6 == 0;
                    Color32 c = border ? StoneWallDark : (pattern ? CobbleDark : CobbleLight);
                    SetBasePixel(data, x, y, c);
                }
            }
        }

        private static void DrawPixelWell(SettlementInteriorCanvasData data, int cx, int cy)
        {
            FillRect(data, cx - 5, cy - 5, 10, 10, ShadowCol);
            FillRect(data, cx - 4, cy - 4, 8, 8, StoneWallMid);
            FillRect(data, cx - 2, cy - 2, 4, 4, RiverDeep);
            data.fountainPixels.Add(new Vector2Int(cx, cy));
            data.fountainPixels.Add(new Vector2Int(cx - 1, cy - 1));
        }

        private static void DrawPixelFountain(SettlementInteriorCanvasData data, int cx, int cy, int size)
        {
            int r = size / 2;
            for (int dy = -r; dy <= r; dy++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    int distSq = dx * dx + dy * dy;
                    if (distSq > r * r + 2) continue;

                    if (distSq >= (r - 2) * (r - 2))
                    {
                        SetBasePixel(data, cx + dx, cy + dy, (dx + dy) % 2 == 0 ? StoneWallLight : StoneWallMid);
                    }
                    else if (distSq <= 4)
                    {
                        SetBasePixel(data, cx + dx, cy + dy, StoneWallLight);
                    }
                    else
                    {
                        SetBasePixel(data, cx + dx, cy + dy, RiverMid);
                        data.fountainPixels.Add(new Vector2Int(cx + dx, cy + dy));
                    }
                }
            }
            SetBasePixel(data, cx, cy, new Color32(210, 242, 255, 255));
            data.fountainPixels.Add(new Vector2Int(cx, cy));
        }

        private static void DrawSettlementLandmarksAndWalls(SettlementInteriorCanvasData data, SettlementInstance settlement, SettlementType sType, Color ownerColor)
        {
            Color32 bannerCol = new Color32(
                (byte)Mathf.RoundToInt(Mathf.Clamp01(ownerColor.r) * 255f),
                (byte)Mathf.RoundToInt(Mathf.Clamp01(ownerColor.g) * 255f),
                (byte)Mathf.RoundToInt(Mathf.Clamp01(ownerColor.b) * 255f),
                255
            );

            // Başkent & Şehir Sarayı (büyük dikdörtgen saray)
            if (sType == SettlementType.Capital || sType == SettlementType.City)
            {
                int pw = sType == SettlementType.Capital ? 86 : 74;
                int ph = sType == SettlementType.Capital ? 44 : 38;
                int px = 180 - pw / 2;
                int py = 200;

                // Saray gölgesi & taş avlusu
                FillRect(data, px - 3, py - 3, pw + 6, ph + 6, ShadowCol);
                FillRect(data, px, py, pw, ph, CobbleLight);

                // Ana saray binası dikdörtgeni + iki yan kanat
                Color32 royalRed = new Color32(148, 42, 46, 255);
                Color32 royalRedHi = new Color32(182, 58, 62, 255);
                Color32 royalRedDk = new Color32(106, 26, 30, 255);
                Color32 goldTrim = new Color32(226, 186, 72, 255);

                // Sol & Sağ kanatlar
                DrawRoofPixels(data, px + 4, py + 4, 16, ph - 8, royalRed, royalRedHi, royalRedDk);
                DrawRoofPixels(data, px + pw - 20, py + 4, 16, ph - 8, royalRed, royalRedHi, royalRedDk);

                // Merkez Büyük Dikdörtgen Saray Salonu
                int cx = px + 18;
                int cw = pw - 36;
                DrawRoofPixels(data, cx, py + 6, cw, ph - 10, royalRed, royalRedHi, royalRedDk);

                // Altın kubbe / taç çizgisi ve giriş merdivenleri
                FillRect(data, 180 - 6, py + ph / 2 - 4, 12, 10, goldTrim);
                FillRect(data, 180 - 4, py + ph / 2 - 2, 8, 6, bannerCol);
                FillRect(data, 180 - 7, py, 14, 6, StoneWallLight);
                FillRect(data, 180 - 5, py + 1, 10, 4, WoodDark);

                data.interactiveRects.Add(new InteriorInteractiveRect(
                    new RectInt(px, py, pw, ph),
                    sType == SettlementType.Capital ? L.T("Royal Capital Palace", "Başkent Sarayı") : L.T("City Grand Palace", "Şehir Sarayı"),
                    L.T($"Administrative center ({settlement.UsedBuildingSlots}/{settlement.MaxBuildingSlots} built)",
                        $"Yönetim merkezi ({settlement.UsedBuildingSlots}/{settlement.MaxBuildingSlots} bina)")
                ));
            }

            // Kale: Tüm yerleşke taş surların içinde!
            if (sType == SettlementType.Fortress)
            {
                DrawPerimeterWall(data, 72, 40, 288, 230, isStone: true);

                // Kale İç Kalesi (Keep)
                int kx = 156;
                int ky = 172;
                FillRect(data, kx - 2, ky - 2, 52, 38, ShadowCol);
                FillRect(data, kx, ky, 48, 34, StoneWallMid);
                DrawRoofPixels(data, kx + 4, ky + 4, 40, 26, new Color32(84, 90, 104, 255), new Color32(106, 114, 130, 255), new Color32(58, 62, 74, 255));
                FillRect(data, 176, ky + 13, 8, 8, bannerCol);

                data.interactiveRects.Add(new InteriorInteractiveRect(
                    new RectInt(72, 40, 216, 190),
                    L.T("Stone Fortress & Citadel", "Taş Kale ve İç Hisar"),
                    L.T($"Fortified inside stone walls ({settlement.UsedBuildingSlots}/{settlement.MaxBuildingSlots})",
                        $"Tamamı taş surlarla çevrili ({settlement.UsedBuildingSlots}/{settlement.MaxBuildingSlots})")
                ));
            }
            else if (settlement.walls != null && settlement.walls.Count > 0)
            {
                // Oyuncunun ekstra inşa ettiği surlar (tahta veya taş)
                bool hasStone = false;
                for (int i = 0; i < settlement.walls.Count; i++)
                {
                    if (settlement.walls[i] != null && settlement.walls[i].IsStanding &&
                        settlement.walls[i].definition != null &&
                        settlement.walls[i].definition.wallType == WallType.StoneWall)
                    {
                        hasStone = true;
                        break;
                    }
                }
                int wallLeft = sType == SettlementType.Harbor ? 40 : 40;
                int wallRight = sType == SettlementType.Harbor ? 212 : 320;
                DrawPerimeterWall(data, wallLeft, 34, wallRight, 250, hasStone);
            }
        }

        private static void DrawPerimeterWall(SettlementInteriorCanvasData data, int x0, int y0, int x1, int y1, bool isStone)
        {
            int thick = isStone ? 8 : 5;
            Color32 light = isStone ? StoneWallLight : WoodLight;
            Color32 mid = isStone ? StoneWallMid : WoodMid;
            Color32 dark = isStone ? StoneWallDark : WoodDark;

            // 4 duvar kenarı (güney kapısı 172..188 açık)
            for (int x = x0; x < x1; x++)
            {
                bool isSouthGate = x >= 172 && x <= 188;
                // Kuzey duvarı
                for (int t = 0; t < thick; t++)
                {
                    bool battlement = isStone && (t == 0 || t == thick - 1) && (x % 4 < 2);
                    SetBasePixel(data, x, y1 - 1 - t, battlement ? dark : ((x + t) % 5 == 0 ? light : mid));
                }
                // Güney duvarı
                if (!isSouthGate)
                {
                    for (int t = 0; t < thick; t++)
                    {
                        bool battlement = isStone && (t == 0 || t == thick - 1) && (x % 4 < 2);
                        SetBasePixel(data, x, y0 + t, battlement ? dark : ((x + t) % 5 == 0 ? light : mid));
                    }
                }
            }

            for (int y = y0; y < y1; y++)
            {
                for (int t = 0; t < thick; t++)
                {
                    bool batL = isStone && (t == 0 || t == thick - 1) && (y % 4 < 2);
                    SetBasePixel(data, x0 + t, y, batL ? dark : ((y + t) % 5 == 0 ? light : mid));
                    SetBasePixel(data, x1 - 1 - t, y, batL ? dark : ((y + t) % 5 == 0 ? light : mid));
                }
            }

            // Köşe kuleleri / burçlar
            int tower = isStone ? 14 : 9;
            DrawWallTower(data, x0 - 2, y0 - 2, tower, light, mid, dark);
            DrawWallTower(data, x1 - tower + 2, y0 - 2, tower, light, mid, dark);
            DrawWallTower(data, x0 - 2, y1 - tower + 2, tower, light, mid, dark);
            DrawWallTower(data, x1 - tower + 2, y1 - tower + 2, tower, light, mid, dark);

            // Güney kapı kuleleri
            DrawWallTower(data, 164, y0 - 2, 10, light, mid, dark);
            DrawWallTower(data, 186, y0 - 2, 10, light, mid, dark);
        }

        private static void DrawWallTower(SettlementInteriorCanvasData data, int x0, int y0, int size, Color32 light, Color32 mid, Color32 dark)
        {
            FillRect(data, x0, y0, size, size, mid);
            for (int x = x0; x < x0 + size; x++)
            {
                SetBasePixel(data, x, y0, dark);
                SetBasePixel(data, x, y0 + size - 1, dark);
            }
            for (int y = y0; y < y0 + size; y++)
            {
                SetBasePixel(data, x0, y, dark);
                SetBasePixel(data, x0 + size - 1, y, dark);
            }
            FillRect(data, x0 + 2, y0 + 2, size - 4, size - 4, light);
        }

        private static List<Vector2Int> BuildSlotCenters(SettlementType sType, int maxCapacity)
        {
            List<Vector2Int> slots = new List<Vector2Int>(maxCapacity);

            switch (sType)
            {
                case SettlementType.Capital:
                    // Sol Üst (5x2 = 10)
                    AddGridSlots(slots, 56, 154, 5, 2, 20, 18);
                    // Sağ Üst (5x2 = 10)
                    AddGridSlots(slots, 222, 154, 5, 2, 20, 18);
                    // Sol Alt (5x4 = 20)
                    AddGridSlots(slots, 56, 52, 5, 4, 20, 20);
                    // Sağ Alt (5x4 = 20)
                    AddGridSlots(slots, 222, 52, 5, 4, 20, 20);
                    // Saray Yan Kanat Alanları (3 sol + 2 sağ = 5 -> Toplam 65)
                    AddGridSlots(slots, 72, 206, 3, 1, 20, 18);
                    AddGridSlots(slots, 240, 206, 2, 1, 20, 18);
                    break;

                case SettlementType.City:
                    // Sol Üst (4x2 = 8)
                    AddGridSlots(slots, 74, 154, 4, 2, 20, 18);
                    // Sağ Üst (4x2 = 8)
                    AddGridSlots(slots, 222, 154, 4, 2, 20, 18);
                    // Sol Alt (4x4 = 16)
                    AddGridSlots(slots, 74, 52, 4, 4, 20, 20);
                    // Sağ Alt (4x4 = 16)
                    AddGridSlots(slots, 222, 52, 4, 4, 20, 20);
                    // Saray Yanları (1 sol + 1 sağ = 2 -> Toplam 50)
                    slots.Add(new Vector2Int(118, 208));
                    slots.Add(new Vector2Int(242, 208));
                    break;

                case SettlementType.Town:
                    // Sol Üst (3x3 = 9)
                    AddGridSlots(slots, 96, 162, 3, 3, 21, 20);
                    // Sağ Üst (3x3 = 9)
                    AddGridSlots(slots, 218, 162, 3, 3, 21, 20);
                    // Sol Alt (3x3 = 9)
                    AddGridSlots(slots, 96, 62, 3, 3, 21, 20);
                    // Sağ Alt (3x2 = 6)
                    AddGridSlots(slots, 218, 82, 3, 2, 21, 20);
                    // Kuzey Merkez (2 -> Toplam 35)
                    slots.Add(new Vector2Int(164, 204));
                    slots.Add(new Vector2Int(196, 204));
                    break;

                case SettlementType.Village:
                    // 4 köşe kümesi x 5 = 20 slot
                    AddGridSlots(slots, 102, 166, 3, 1, 22, 22);
                    AddGridSlots(slots, 113, 190, 2, 1, 22, 22);
                    AddGridSlots(slots, 212, 166, 3, 1, 22, 22);
                    AddGridSlots(slots, 223, 190, 2, 1, 22, 22);
                    AddGridSlots(slots, 102, 92, 3, 1, 22, 22);
                    AddGridSlots(slots, 113, 68, 2, 1, 22, 22);
                    AddGridSlots(slots, 212, 92, 3, 1, 22, 22);
                    AddGridSlots(slots, 223, 68, 2, 1, 22, 22);
                    break;

                case SettlementType.Harbor:
                    // Liman rıhtımının batısındaki 10 arsa (2 sütun x 5 satır)
                    AddGridSlots(slots, 66, 56, 2, 5, 24, 26);
                    break;

                case SettlementType.Fortress:
                    // Tamamı taş surların içinde (5 batı avlu + 5 doğu avlu = 10)
                    AddGridSlots(slots, 96, 70, 2, 2, 22, 24);
                    slots.Add(new Vector2Int(107, 154));
                    AddGridSlots(slots, 238, 70, 2, 2, 22, 24);
                    slots.Add(new Vector2Int(249, 154));
                    break;
            }

            if (slots.Count > maxCapacity)
            {
                slots.RemoveRange(maxCapacity, slots.Count - maxCapacity);
            }
            return slots;
        }

        private static void AddGridSlots(List<Vector2Int> slots, int startX, int startY, int cols, int rows, int stepX, int stepY)
        {
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    slots.Add(new Vector2Int(startX + c * stepX, startY + r * stepY));
                }
            }
        }

        private static void DrawEmptyPlotMarkers(SettlementInteriorCanvasData data, int cx, int cy)
        {
            // Boş arsalarda çok hafif 4 piksel köşe işareti (inşa edildikçe ev gelecek)
            Color32 mark = new Color32(114, 150, 88, 255);
            int r = 6;
            SetBasePixel(data, cx - r, cy - r, mark);
            SetBasePixel(data, cx + r, cy - r, mark);
            SetBasePixel(data, cx - r, cy + r, mark);
            SetBasePixel(data, cx + r, cy + r, mark);
        }

        private static void DrawBuildingAtSlot(SettlementInteriorCanvasData data, int cx, int cy, BuildingDefinitionSO b, Color ownerColor, int index)
        {
            int x0 = cx - 7;
            int y0 = cy - 7;

            // Zemin gölgesi
            FillRect(data, x0 + 1, y0 - 1, 14, 14, ShadowCol);

            // Bina duvar temeli
            FillRect(data, x0, y0, 14, 14, new Color32(216, 206, 186, 255));

            string id = b.buildingId ?? string.Empty;
            Color32 roofBase;
            Color32 roofHi;
            Color32 roofDk;

            if (id == "stone_manor")
            {
                roofBase = new Color32(96, 108, 126, 255);
                roofHi = new Color32(124, 138, 160, 255);
                roofDk = new Color32(66, 74, 88, 255);
            }
            else if (id.Contains("lumber") || id == "sawmill")
            {
                roofBase = new Color32(138, 94, 52, 255);
                roofHi = new Color32(168, 118, 68, 255);
                roofDk = new Color32(96, 62, 32, 255);
            }
            else if (id.Contains("stone_") || id.Contains("iron_") || id.Contains("gold_"))
            {
                roofBase = new Color32(106, 102, 100, 255);
                roofHi = new Color32(134, 128, 126, 255);
                roofDk = new Color32(72, 68, 68, 255);
            }
            else if (b.category == BuildingCategory.Naval)
            {
                roofBase = new Color32(64, 102, 146, 255);
                roofHi = new Color32(88, 132, 182, 255);
                roofDk = new Color32(44, 72, 104, 255);
            }
            else if (b.category == BuildingCategory.Military)
            {
                roofBase = new Color32(126, 48, 48, 255);
                roofHi = new Color32(158, 66, 66, 255);
                roofDk = new Color32(84, 30, 30, 255);
            }
            else if (b.category == BuildingCategory.Political || b.category == BuildingCategory.ResourceConversion)
            {
                roofBase = new Color32(168, 132, 48, 255);
                roofHi = new Color32(204, 166, 70, 255);
                roofDk = new Color32(118, 88, 28, 255);
            }
            else
            {
                // Klasik ev / çiftlik çatısı (hafif renk varyasyonlu kiremit)
                int v = index % 3;
                roofBase = v == 0 ? new Color32(178, 84, 62, 255) : (v == 1 ? new Color32(164, 96, 64, 255) : new Color32(186, 104, 68, 255));
                roofHi = new Color32((byte)Mathf.Min(255, roofBase.r + 28), (byte)Mathf.Min(255, roofBase.g + 24), (byte)Mathf.Min(255, roofBase.b + 20), 255);
                roofDk = new Color32((byte)Mathf.Max(0, roofBase.r - 40), (byte)Mathf.Max(0, roofBase.g - 32), (byte)Mathf.Max(0, roofBase.b - 26), 255);
            }

            DrawRoofPixels(data, x0 + 1, y0 + 2, 12, 11, roofBase, roofHi, roofDk);

            // Kapı & baca detayı
            FillRect(data, cx - 1, y0, 2, 2, WoodDark);
            SetBasePixel(data, x0 + 9, y0 + 9, StoneWallDark);

            // Özel meslek/ocak piksel detayları
            if (id.Contains("farm") || id == "garden" || id == "berry_gatherer")
            {
                // Yan bahçede ekili sıralar
                FillRect(data, x0 + 1, y0 - 2, 12, 2, new Color32(188, 172, 74, 255));
            }
            else if (id.Contains("iron_") || id.Contains("gold_"))
            {
                // Ocak ateşi / altın parıltısı
                FillRect(data, cx - 1, cy, 2, 2, id.Contains("gold") ? new Color32(250, 214, 64, 255) : new Color32(244, 128, 38, 255));
            }
            else if (b.category == BuildingCategory.Military || b.category == BuildingCategory.Political)
            {
                // Sahip rengi sancağı
                FillRect(data, cx - 1, cy + 1, 3, 2, new Color32(
                    (byte)Mathf.RoundToInt(Mathf.Clamp01(ownerColor.r) * 255f),
                    (byte)Mathf.RoundToInt(Mathf.Clamp01(ownerColor.g) * 255f),
                    (byte)Mathf.RoundToInt(Mathf.Clamp01(ownerColor.b) * 255f), 255));
            }

            string bName = L.Name(b.buildingId, b.displayName);
            string sub = b.populationBonus > 0
                ? $"+{b.populationBonus} {L.T("Population", "Nüfus")}"
                : (b.shipCapacityBonus > 0
                    ? $"+{b.shipCapacityBonus} {L.T("Ship Cap", "Gemi Kap.")}"
                    : L.T("Constructed Building", "İnşa Edilmiş Bina"));

            data.interactiveRects.Add(new InteriorInteractiveRect(new RectInt(x0, y0, 14, 14), bName, sub));
        }

        private static void DrawRoofPixels(SettlementInteriorCanvasData data, int x0, int y0, int w, int h, Color32 mid, Color32 hi, Color32 dk)
        {
            int midY = y0 + h / 2;
            for (int y = y0; y < y0 + h; y++)
            {
                for (int x = x0; x < x0 + w; x++)
                {
                    bool edge = x == x0 || x == x0 + w - 1 || y == y0 || y == y0 + h - 1;
                    if (edge) SetBasePixel(data, x, y, dk);
                    else if (y == midY || y == midY + 1) SetBasePixel(data, x, y, hi);
                    else if (y < midY) SetBasePixel(data, x, y, mid);
                    else SetBasePixel(data, x, y, Lerp32(mid, hi, 0.35f));
                }
            }
        }

        private static void DrawTreesAndBushes(
            SettlementInteriorCanvasData data,
            SettlementType sType,
            List<Vector2Int> slots,
            int builtCount,
            bool showCoast,
            bool showRiver,
            System.Random rng)
        {
            int treeAttempts = sType == SettlementType.Capital || sType == SettlementType.City ? 85 : 105;
            int bushAttempts = 95;

            for (int i = 0; i < treeAttempts; i++)
            {
                int tx = rng.Next(8, W - 8);
                int ty = rng.Next(8, H - 8);
                if (!CanPlaceNatureProp(data, tx, ty, 6, sType, slots, showCoast, showRiver)) continue;
                DrawPixelTree(data, tx, ty, rng.Next(0, 2) == 0);
            }

            for (int i = 0; i < bushAttempts; i++)
            {
                int bx = rng.Next(6, W - 6);
                int by = rng.Next(6, H - 6);
                if (!CanPlaceNatureProp(data, bx, by, 3, sType, slots, showCoast, showRiver)) continue;
                DrawPixelBush(data, bx, by, builtCount >= 10 && rng.Next(0, 3) == 0);
            }

            // 15+ binadan sonra meydan çevresine düzenli park çalıları/ağaçları ekle
            if (builtCount >= 15 && sType != SettlementType.Fortress && sType != SettlementType.Harbor)
            {
                DrawPixelBush(data, 152, 122, true);
                DrawPixelBush(data, 208, 122, true);
                DrawPixelBush(data, 152, 158, true);
                DrawPixelBush(data, 208, 158, true);
            }
        }

        private static bool CanPlaceNatureProp(
            SettlementInteriorCanvasData data,
            int x, int y, int clearance,
            SettlementType sType,
            List<Vector2Int> slots,
            bool showCoast,
            bool showRiver)
        {
            if (showRiver && x < 42) return false;
            if (showCoast && x > (sType == SettlementType.Harbor ? 208 : 318)) return false;

            // Yollar & merkez meydan boş kalsın
            if (Mathf.Abs(x - 180) < 16) return false;
            if (Mathf.Abs(y - 141) < 16) return false;
            if (x > 146 && x < 214 && y > 116 && y < 166) return false;

            // Saray alanı
            if ((sType == SettlementType.Capital || sType == SettlementType.City) &&
                x > 130 && x < 230 && y > 192 && y < 252) return false;

            // Kale surları ve iç avlu dışı düzeni
            if (sType == SettlementType.Fortress && x > 64 && x < 296 && y > 32 && y < 238) return false;

            // Bina slotları
            for (int i = 0; i < slots.Count; i++)
            {
                if (Mathf.Abs(x - slots[i].x) < 10 + clearance && Mathf.Abs(y - slots[i].y) < 10 + clearance)
                    return false;
            }

            // Zemin çim olmalı
            Color32 ground = GetBasePixel(data, x, y);
            return ground.g > ground.r + 12 && ground.g > ground.b + 12;
        }

        private static void DrawPixelTree(SettlementInteriorCanvasData data, int cx, int cy, bool pineStyle)
        {
            // Gövde gölgesi
            FillRect(data, cx - 1, cy - 5, 3, 2, ShadowCol);
            SetBasePixel(data, cx, cy - 4, WoodDark);

            int rad = pineStyle ? 4 : 5;
            Color32 cDk = pineStyle ? new Color32(42, 92, 46, 255) : new Color32(54, 110, 50, 255);
            Color32 cMd = pineStyle ? new Color32(58, 118, 60, 255) : new Color32(74, 138, 64, 255);
            Color32 cHi = pineStyle ? new Color32(82, 146, 78, 255) : new Color32(104, 168, 84, 255);

            for (int dy = -rad; dy <= rad; dy++)
            {
                for (int dx = -rad; dx <= rad; dx++)
                {
                    if (dx * dx + dy * dy > rad * rad + 1) continue;
                    Color32 col = (dx + dy > 2) ? cHi : ((dx + dy < -2) ? cDk : cMd);
                    SetBasePixel(data, cx + dx, cy + dy, col);
                }
            }
        }

        private static void DrawPixelBush(SettlementInteriorCanvasData data, int cx, int cy, bool withFlowers)
        {
            Color32 bDk = new Color32(50, 98, 46, 255);
            Color32 bLt = new Color32(82, 146, 72, 255);
            for (int dy = -2; dy <= 2; dy++)
            {
                for (int dx = -2; dx <= 2; dx++)
                {
                    if (Mathf.Abs(dx) == 2 && Mathf.Abs(dy) == 2) continue;
                    SetBasePixel(data, cx + dx, cy + dy, (dx + dy > 0) ? bLt : bDk);
                }
            }
            if (withFlowers)
            {
                SetBasePixel(data, cx - 1, cy + 1, new Color32(238, 92, 96, 255));
                SetBasePixel(data, cx + 1, cy, new Color32(246, 214, 78, 255));
            }
        }

        private static void FillRect(SettlementInteriorCanvasData data, int x0, int y0, int w, int h, Color32 col)
        {
            for (int y = Mathf.Max(0, y0); y < Mathf.Min(H, y0 + h); y++)
            {
                for (int x = Mathf.Max(0, x0); x < Mathf.Min(W, x0 + w); x++)
                {
                    data.basePixels[y * W + x] = col;
                }
            }
        }

        private static void SetBasePixel(SettlementInteriorCanvasData data, int x, int y, Color32 col)
        {
            if (x >= 0 && x < W && y >= 0 && y < H)
            {
                data.basePixels[y * W + x] = col;
            }
        }

        private static Color32 GetBasePixel(SettlementInteriorCanvasData data, int x, int y)
        {
            if (x >= 0 && x < W && y >= 0 && y < H)
                return data.basePixels[y * W + x];
            return default;
        }

        private static void SetWorkPixel(SettlementInteriorCanvasData data, int x, int y, Color32 col)
        {
            if (x >= 0 && x < W && y >= 0 && y < H)
            {
                data.workPixels[y * W + x] = col;
            }
        }

        private static Color32 Lerp32(Color32 a, Color32 b, float t)
        {
            return new Color32(
                (byte)Mathf.RoundToInt(Mathf.Lerp(a.r, b.r, t)),
                (byte)Mathf.RoundToInt(Mathf.Lerp(a.g, b.g, t)),
                (byte)Mathf.RoundToInt(Mathf.Lerp(a.b, b.b, t)),
                255
            );
        }

        private static void ApplyBaseToTexture(SettlementInteriorCanvasData data)
        {
            System.Array.Copy(data.basePixels, data.workPixels, data.basePixels.Length);
            data.texture.SetPixels32(data.workPixels);
            data.texture.Apply(false);
        }

        private static void PopulateSettlementNpcs(
            SettlementInteriorCanvasData data,
            SettlementType sType,
            List<Vector2Int> slots,
            int workingPop,
            int idlePop,
            bool showCoast,
            bool showRiver,
            Color ownerColor,
            System.Random rng)
        {
            List<(Vector2Int a, Vector2Int b)> lanes = BuildRoadWalkLanes(sType);
            Color32 ownerShirt = new Color32(
                (byte)Mathf.RoundToInt(Mathf.Clamp01(ownerColor.r) * 255f),
                (byte)Mathf.RoundToInt(Mathf.Clamp01(ownerColor.g) * 255f),
                (byte)Mathf.RoundToInt(Mathf.Clamp01(ownerColor.b) * 255f), 255);
            Color32[] shirts =
            {
                ownerShirt,
                new Color32(64, 112, 174, 255),
                new Color32(174, 78, 56, 255),
                new Color32(182, 146, 56, 255),
                new Color32(94, 134, 72, 255)
            };

            int walkCount = Mathf.Min(workingPop, 45);
            for (int i = 0; i < walkCount; i++)
            {
                var lane = lanes[i % lanes.Count];
                int jitter = rng.Next(-2, 3);
                Vector2Int st = lane.a;
                Vector2Int en = lane.b;
                if (Mathf.Abs(st.x - en.x) < Mathf.Abs(st.y - en.y)) { st.x += jitter; en.x += jitter; }
                else { st.y += jitter; en.y += jitter; }

                data.walkingNpcs.Add(new WalkingNpcPath
                {
                    start = st,
                    end = en,
                    speed = 0.08f + (float)rng.NextDouble() * 0.09f,
                    phaseOffset = (float)rng.NextDouble() * 2f,
                    shirtColor = shirts[i % shirts.Length]
                });
            }

            int sleepCount = Mathf.Min(idlePop, 45);
            int placedSleep = 0;
            int tries = 0;
            while (placedSleep < sleepCount && tries < 600)
            {
                tries++;
                int sx = rng.Next(46, sType == SettlementType.Harbor ? 204 : 314);
                int sy = rng.Next(24, 240);
                if (sType == SettlementType.Fortress)
                {
                    if (sx < 86 || sx > 274 || sy < 52 || sy > 218) continue;
                    Color32 g = GetBasePixel(data, sx, sy);
                    if (g.g <= g.r + 12 || g.g <= g.b + 12) continue;
                    bool nearSlot = false;
                    for (int k = 0; k < slots.Count; k++)
                    {
                        if (Mathf.Abs(sx - slots[k].x) < 11 && Mathf.Abs(sy - slots[k].y) < 11) { nearSlot = true; break; }
                    }
                    if (nearSlot) continue;
                }
                else
                {
                    if (!CanPlaceNatureProp(data, sx, sy, 1, sType, slots, showCoast, showRiver)) continue;
                }

                data.sleepingNpcs.Add(new SleepingNpcSpot
                {
                    pos = new Vector2Int(sx, sy),
                    phaseOffset = (float)rng.NextDouble(),
                    blanketColor = shirts[(placedSleep + 1) % shirts.Length]
                });
                placedSleep++;
            }
        }

        private static List<(Vector2Int a, Vector2Int b)> BuildRoadWalkLanes(SettlementType sType)
        {
            List<(Vector2Int a, Vector2Int b)> lanes = new List<(Vector2Int, Vector2Int)>();
            if (sType == SettlementType.Harbor)
            {
                lanes.Add((new Vector2Int(48, 135), new Vector2Int(212, 135)));
                lanes.Add((new Vector2Int(125, 48), new Vector2Int(125, 222)));
                return lanes;
            }
            if (sType == SettlementType.Fortress)
            {
                lanes.Add((new Vector2Int(180, 48), new Vector2Int(180, 168)));
                lanes.Add((new Vector2Int(98, 131), new Vector2Int(262, 131)));
                return lanes;
            }

            lanes.Add((new Vector2Int(180, 22), new Vector2Int(180, 194)));
            lanes.Add((new Vector2Int(44, 141), new Vector2Int(316, 141)));
            if (sType == SettlementType.Capital || sType == SettlementType.City)
            {
                lanes.Add((new Vector2Int(52, 89), new Vector2Int(310, 89)));
                lanes.Add((new Vector2Int(52, 173), new Vector2Int(310, 173)));
                lanes.Add((new Vector2Int(151, 50), new Vector2Int(151, 194)));
                lanes.Add((new Vector2Int(209, 50), new Vector2Int(209, 194)));
            }
            else if (sType == SettlementType.Town)
            {
                lanes.Add((new Vector2Int(86, 89), new Vector2Int(274, 89)));
                lanes.Add((new Vector2Int(86, 187), new Vector2Int(274, 187)));
            }
            return lanes;
        }
    }
}
