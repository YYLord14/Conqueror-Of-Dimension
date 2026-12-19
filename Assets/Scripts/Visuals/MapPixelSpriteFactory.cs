using System.Collections.Generic;
using UnityEngine;
using ConquerorOfDimension.Data;

namespace ConquerorOfDimension.Visuals
{
    /// <summary>
    /// Dünya haritası üzerindeki yerleşkeler, köprüler, askeri gemiler (ülke renkli) ve sade balıkçı tekneleri için
    /// tamamen keskin (FilterMode.Point) piksel sprite'lar üretir.
    /// </summary>
    public static class MapPixelSpriteFactory
    {
        private static readonly Dictionary<SettlementType, Sprite> settlementSprites = new Dictionary<SettlementType, Sprite>();
        private static Sprite harborHorizSprite;
        private static Sprite bridgeHorizSprite;
        private static Sprite bridgeVertSprite;

        private static readonly Dictionary<string, Sprite> militaryShipCache = new Dictionary<string, Sprite>();
        private static Sprite fishingBoatSprite;
        private static Sprite fishingShipSprite;
        private static Sprite whalingShipSprite;

        public static Sprite GetSettlementSprite(SettlementType type, bool rotated = false)
        {
            if (type == SettlementType.Harbor && rotated)
            {
                if (harborHorizSprite == null) harborHorizSprite = BuildHarborSprite(true);
                return harborHorizSprite;
            }

            if (settlementSprites.TryGetValue(type, out Sprite cached) && cached != null)
                return cached;

            Sprite created;
            switch (type)
            {
                case SettlementType.Village: created = BuildVillageSprite(); break;
                case SettlementType.Town: created = BuildTownSprite(); break;
                case SettlementType.Fortress: created = BuildFortressSprite(); break;
                case SettlementType.City: created = BuildCitadelSprite(isCapital: false); break;
                case SettlementType.Capital: created = BuildCitadelSprite(isCapital: true); break;
                case SettlementType.Harbor: created = BuildHarborSprite(false); break;
                default: created = BuildVillageSprite(); break;
            }

            settlementSprites[type] = created;
            return created;
        }

        public static Sprite GetBridgeSprite(bool horizontal)
        {
            if (horizontal)
            {
                if (bridgeHorizSprite == null) bridgeHorizSprite = BuildBridgeSprite(true);
                return bridgeHorizSprite;
            }
            if (bridgeVertSprite == null) bridgeVertSprite = BuildBridgeSprite(false);
            return bridgeVertSprite;
        }

        public static Sprite GetMilitaryShipSprite(ShipType shipType, Color ownerColor)
        {
            int tier = shipType == ShipType.TransportShip ? 0 : ((shipType == ShipType.Warship || shipType == ShipType.Flagship) ? 2 : 1);
            Color32 c32 = new Color32(
                (byte)Mathf.RoundToInt(Mathf.Clamp01(ownerColor.r) * 255f),
                (byte)Mathf.RoundToInt(Mathf.Clamp01(ownerColor.g) * 255f),
                (byte)Mathf.RoundToInt(Mathf.Clamp01(ownerColor.b) * 255f),
                255);
            string key = $"{tier}_{c32.r}_{c32.g}_{c32.b}";
            if (militaryShipCache.TryGetValue(key, out Sprite cached) && cached != null)
                return cached;

            Sprite sp = BuildMilitaryShipSprite(tier, c32);
            militaryShipCache[key] = sp;
            return sp;
        }

        public static Sprite GetFishingVesselSprite(string buildingId)
        {
            if (buildingId == "fishing_boat")
            {
                if (fishingBoatSprite == null) fishingBoatSprite = BuildFishingBoatSprite();
                return fishingBoatSprite;
            }
            if (buildingId == "fishing_ship")
            {
                if (fishingShipSprite == null) fishingShipSprite = BuildPlainFishingShipSprite(false);
                return fishingShipSprite;
            }
            if (whalingShipSprite == null) whalingShipSprite = BuildPlainFishingShipSprite(true);
            return whalingShipSprite;
        }

        // Köy: 2 ev altta, 1 ev üst ortada (yandan görünüş: kare duvar üstüne üçgen çatı)
        private static Sprite BuildVillageSprite()
        {
            const int w = 32, h = 32;
            Color32[] buf = CreateClearBuffer(w, h);
            DrawSideHouse(buf, w, h, 10, 17, 12, 12, new Color32(182, 78, 58, 255));
            DrawSideHouse(buf, w, h, 2, 2, 12, 12, new Color32(168, 86, 56, 255));
            DrawSideHouse(buf, w, h, 18, 2, 12, 12, new Color32(174, 72, 54, 255));
            return ToPointSprite(buf, w, h, 16f);
        }

        // Kasaba: 2 ev üstte, 3 ev ortada, 2 ev altta (yandan görünüş: kare + üçgen çatı)
        private static Sprite BuildTownSprite()
        {
            const int w = 36, h = 36;
            Color32[] buf = CreateClearBuffer(w, h);
            Color32 roofA = new Color32(178, 76, 58, 255);
            Color32 roofB = new Color32(154, 88, 56, 255);

            // 2 üstte
            DrawSideHouse(buf, w, h, 6, 24, 10, 10, roofA);
            DrawSideHouse(buf, w, h, 20, 24, 10, 10, roofB);

            // 3 ortada
            DrawSideHouse(buf, w, h, 1, 13, 10, 10, roofB);
            DrawSideHouse(buf, w, h, 13, 13, 10, 10, roofA);
            DrawSideHouse(buf, w, h, 25, 13, 10, 10, roofB);

            // 2 altta
            DrawSideHouse(buf, w, h, 6, 2, 10, 10, roofB);
            DrawSideHouse(buf, w, h, 20, 2, 10, 10, roofA);

            return ToPointSprite(buf, w, h, 12f);
        }

        // Kale: Tek başına uzun siyah bir kule + üstünde bayrak
        private static Sprite BuildFortressSprite()
        {
            const int w = 16, h = 32;
            Color32[] buf = CreateClearBuffer(w, h);

            Color32 blackEdge = new Color32(12, 12, 14, 255);
            Color32 blackBody = new Color32(34, 36, 42, 255);
            Color32 blackTop = new Color32(58, 62, 70, 255);

            FillRect(buf, w, h, 3, 3, 10, 20, blackEdge);
            FillRect(buf, w, h, 4, 4, 8, 18, blackBody);
            FillRect(buf, w, h, 2, 19, 12, 5, blackEdge);
            FillRect(buf, w, h, 3, 20, 10, 3, blackTop);
            SetPx(buf, w, h, 3, 24, blackEdge);
            SetPx(buf, w, h, 7, 24, blackEdge);
            SetPx(buf, w, h, 11, 24, blackEdge);

            DrawFlag(buf, w, h, 8, 23, new Color32(216, 52, 52, 255));
            return ToPointSprite(buf, w, h, 16f);
        }

        // Şehir (Açık Gri) ve Başkent (Koyu Gri): 2 gri kalenin ortasında birleşik bir ev + bayraklar
        private static Sprite BuildCitadelSprite(bool isCapital)
        {
            const int w = 32, h = 32;
            Color32[] buf = CreateClearBuffer(w, h);

            Color32 wallEdge = isCapital ? new Color32(30, 32, 36, 255) : new Color32(108, 114, 122, 255);
            Color32 wallBody = isCapital ? new Color32(70, 74, 82, 255) : new Color32(182, 188, 196, 255);
            Color32 wallLight = isCapital ? new Color32(94, 100, 110, 255) : new Color32(214, 218, 224, 255);
            Color32 roofMid = isCapital ? new Color32(154, 46, 48, 255) : new Color32(182, 92, 66, 255);
            Color32 flagCol = isCapital ? new Color32(236, 188, 52, 255) : new Color32(214, 62, 62, 255);

            DrawCastleTower(buf, w, h, 2, 5, 9, 19, wallEdge, wallBody, wallLight);
            DrawCastleTower(buf, w, h, 21, 5, 9, 19, wallEdge, wallBody, wallLight);

            FillRect(buf, w, h, 9, 6, 14, 10, wallEdge);
            FillRect(buf, w, h, 10, 7, 12, 8, wallBody);
            DrawSideHouse(buf, w, h, 10, 6, 12, 13, roofMid);

            DrawFlag(buf, w, h, 6, 23, flagCol);
            DrawFlag(buf, w, h, 25, 23, flagCol);
            DrawFlag(buf, w, h, 16, 19, flagCol);

            return ToPointSprite(buf, w, h, 16f);
        }

        // Liman: Kahverengi üstünde çizikler olan dikey (1x2) veya yatay (2x1) iskele/rıhtım
        private static Sprite BuildHarborSprite(bool horizontal)
        {
            int w = horizontal ? 32 : 16;
            int h = horizontal ? 16 : 32;
            Color32[] buf = CreateClearBuffer(w, h);

            Color32 woodDk = new Color32(72, 42, 20, 255);
            Color32 woodMd = new Color32(138, 90, 46, 255);
            Color32 woodLt = new Color32(166, 116, 66, 255);

            FillRect(buf, w, h, 2, 2, w - 4, h - 4, woodDk);
            FillRect(buf, w, h, 3, 3, w - 6, h - 6, woodMd);

            if (horizontal)
            {
                for (int x = 5; x < w - 4; x += 3)
                {
                    FillRect(buf, w, h, x, 3, 1, h - 6, woodDk);
                    FillRect(buf, w, h, x + 1, 4, 1, h - 9, woodLt);
                }
            }
            else
            {
                for (int y = 5; y < h - 4; y += 3)
                {
                    FillRect(buf, w, h, 3, y, w - 6, 1, woodDk);
                    FillRect(buf, w, h, 4, y + 1, w - 9, 1, woodLt);
                }
            }

            FillRect(buf, w, h, 2, 2, 3, 3, woodDk);
            FillRect(buf, w, h, w - 5, 2, 3, 3, woodDk);
            FillRect(buf, w, h, 2, h - 5, 3, 3, woodDk);
            FillRect(buf, w, h, w - 5, h - 5, 3, 3, woodDk);

            return ToPointSprite(buf, w, h, 16f);
        }

        // Köprü: 2 ucunda taş ayağı olan, ortası tahta/kahverengi görünüm
        private static Sprite BuildBridgeSprite(bool horizontal)
        {
            int w = horizontal ? 48 : 14;
            int h = horizontal ? 14 : 48;
            Color32[] buf = CreateClearBuffer(w, h);

            Color32 pierDark = new Color32(78, 82, 88, 255);
            Color32 pierLight = new Color32(154, 158, 164, 255);
            Color32 woodDark = new Color32(84, 50, 24, 255);
            Color32 woodPlank = new Color32(154, 102, 54, 255);
            Color32 woodHi = new Color32(178, 124, 72, 255);

            if (horizontal)
            {
                FillRect(buf, w, h, 0, 2, w, h - 4, woodDark);
                FillRect(buf, w, h, 1, 3, w - 2, h - 6, woodPlank);
                for (int x = 6; x < w - 6; x += 4)
                {
                    FillRect(buf, w, h, x, 3, 1, h - 6, woodDark);
                    FillRect(buf, w, h, x + 1, 4, 2, h - 8, woodHi);
                }
                FillRect(buf, w, h, 0, 0, 7, h, pierDark);
                FillRect(buf, w, h, 1, 1, 5, h - 2, pierLight);
                FillRect(buf, w, h, w - 7, 0, 7, h, pierDark);
                FillRect(buf, w, h, w - 6, 1, 5, h - 2, pierLight);
            }
            else
            {
                FillRect(buf, w, h, 2, 0, w - 4, h, woodDark);
                FillRect(buf, w, h, 3, 1, w - 6, h - 2, woodPlank);
                for (int y = 6; y < h - 6; y += 4)
                {
                    FillRect(buf, w, h, 3, y, w - 6, 1, woodDark);
                    FillRect(buf, w, h, 4, y + 1, w - 8, 2, woodHi);
                }
                FillRect(buf, w, h, 0, 0, w, 7, pierDark);
                FillRect(buf, w, h, 1, 1, w - 2, 5, pierLight);
                FillRect(buf, w, h, 0, h - 7, w, 7, pierDark);
                FillRect(buf, w, h, 1, h - 6, w - 2, 5, pierLight);
            }

            return ToPointSprite(buf, w, h, 12f);
        }

        // Askeri / Donanma Gemileri (3 boyut, ülke renginde yelken + ahşap gövde)
        private static Sprite BuildMilitaryShipSprite(int tier, Color32 countryCol)
        {
            int size = tier == 0 ? 12 : (tier == 1 ? 16 : 20);
            Color32[] buf = CreateClearBuffer(size, size);

            Color32 hullDk = new Color32(64, 40, 20, 255);
            Color32 hullMd = new Color32(128, 84, 44, 255);
            Color32 sailEdge = new Color32(
                (byte)Mathf.Max(20, countryCol.r - 45),
                (byte)Mathf.Max(20, countryCol.g - 45),
                (byte)Mathf.Max(20, countryCol.b - 45), 255);

            int mid = size / 2;
            int halfLen = tier == 0 ? 4 : (tier == 1 ? 6 : 8);

            // Basit gövde alt tabanı
            FillRect(buf, size, size, mid - halfLen, 2, halfLen * 2 + 1, 3, hullDk);
            FillRect(buf, size, size, mid - halfLen + 1, 3, halfLen * 2 - 1, 1, hullMd);

            // Ülke renginde yelken(ler)
            if (tier == 0)
            {
                FillRect(buf, size, size, mid, 4, 1, 5, hullDk);
                FillRect(buf, size, size, mid - 2, 5, 4, 4, sailEdge);
                FillRect(buf, size, size, mid - 1, 6, 3, 2, countryCol);
            }
            else if (tier == 1)
            {
                FillRect(buf, size, size, mid, 4, 1, 8, hullDk);
                FillRect(buf, size, size, mid - 3, 6, 6, 6, sailEdge);
                FillRect(buf, size, size, mid - 2, 7, 4, 4, countryCol);
            }
            else
            {
                FillRect(buf, size, size, mid - 3, 4, 1, 10, hullDk);
                FillRect(buf, size, size, mid + 3, 4, 1, 11, hullDk);
                FillRect(buf, size, size, mid - 6, 7, 5, 7, sailEdge);
                FillRect(buf, size, size, mid - 5, 8, 3, 5, countryCol);
                FillRect(buf, size, size, mid + 1, 7, 5, 8, sailEdge);
                FillRect(buf, size, size, mid + 2, 8, 3, 6, countryCol);
            }

            return ToPointSprite(buf, size, size, size);
        }

        // En küçük en sade balıkçı teknesi: düz bir çubuk üstünde bir direk ve beyaz bir çizgi
        private static Sprite BuildFishingBoatSprite()
        {
            const int s = 10;
            Color32[] buf = CreateClearBuffer(s, s);
            Color32 stick = new Color32(118, 76, 38, 255);
            Color32 mast = new Color32(72, 46, 22, 255);
            Color32 whiteLine = new Color32(250, 250, 250, 255);

            // Altta düz çubuk (tekne gövdesi)
            FillRect(buf, s, s, 2, 2, 6, 1, stick);
            // Üstünde dikey direk
            FillRect(buf, s, s, 4, 3, 1, 5, mast);
            // Yanında tek beyaz ince çizgi (yelken)
            FillRect(buf, s, s, 5, 4, 1, 4, whiteLine);

            return ToPointSprite(buf, s, s, s);
        }

        // Limana özel diğer balıkçı gemileri (sade doğal ahşap & krem-beyaz)
        private static Sprite BuildPlainFishingShipSprite(bool whaling)
        {
            int size = whaling ? 18 : 14;
            Color32[] buf = CreateClearBuffer(size, size);
            Color32 hullDk = new Color32(82, 52, 28, 255);
            Color32 hullMd = new Color32(142, 96, 56, 255);
            Color32 sailPlain = new Color32(244, 240, 232, 255);
            Color32 sailEdge = new Color32(182, 176, 166, 255);

            int mid = size / 2;
            int halfLen = whaling ? 7 : 5;
            FillRect(buf, size, size, mid - halfLen, 2, halfLen * 2 + 1, 3, hullDk);
            FillRect(buf, size, size, mid - halfLen + 1, 3, halfLen * 2 - 1, 1, hullMd);

            if (!whaling)
            {
                FillRect(buf, size, size, mid, 4, 1, 6, hullDk);
                FillRect(buf, size, size, mid - 2, 6, 4, 4, sailEdge);
                FillRect(buf, size, size, mid - 1, 7, 2, 2, sailPlain);
            }
            else
            {
                FillRect(buf, size, size, mid - 2, 4, 1, 9, hullDk);
                FillRect(buf, size, size, mid + 2, 4, 1, 8, hullDk);
                FillRect(buf, size, size, mid - 4, 7, 4, 5, sailEdge);
                FillRect(buf, size, size, mid - 3, 8, 2, 3, sailPlain);
                FillRect(buf, size, size, mid + 1, 7, 3, 5, sailEdge);
                FillRect(buf, size, size, mid + 2, 8, 1, 3, sailPlain);
            }

            return ToPointSprite(buf, size, size, size);
        }

        // Yandan görünüşlü ev: Altı kare duvar + üstü üçgen çatı
        private static void DrawSideHouse(Color32[] buf, int w, int h, int x0, int y0, int bw, int bh, Color32 roof)
        {
            Color32 outline = new Color32(38, 30, 24, 255);
            Color32 wall = new Color32(232, 224, 206, 255);
            Color32 wallShade = new Color32(204, 194, 174, 255);
            Color32 door = new Color32(104, 64, 34, 255);
            Color32 roofDk = new Color32((byte)Mathf.Max(0, roof.r - 36), (byte)Mathf.Max(0, roof.g - 28), (byte)Mathf.Max(0, roof.b - 24), 255);

            int wallH = Mathf.Max(4, bh / 2);
            int roofH = Mathf.Max(4, bh - wallH);

            // Alt kare duvar
            FillRect(buf, w, h, x0 + 1, y0, bw - 2, wallH, outline);
            FillRect(buf, w, h, x0 + 2, y0 + 1, bw - 4, wallH - 1, wall);
            FillRect(buf, w, h, x0 + bw - 3, y0 + 1, 1, wallH - 1, wallShade);
            // Küçük kapı
            FillRect(buf, w, h, x0 + bw / 2 - 1, y0 + 1, 2, Mathf.Max(2, wallH / 2), door);

            // Üst üçgen çatı
            for (int ry = 0; ry < roofH; ry++)
            {
                float t = (float)ry / Mathf.Max(1, roofH - 1);
                int inset = Mathf.FloorToInt(t * (bw * 0.45f));
                int lx = x0 + inset;
                int rx = x0 + bw - 1 - inset;
                int py = y0 + wallH + ry;
                for (int px = lx; px <= rx; px++)
                {
                    bool edge = (px == lx || px == rx || ry == 0 || ry == roofH - 1);
                    SetPx(buf, w, h, px, py, edge ? outline : (px < x0 + bw / 2 ? roof : roofDk));
                }
            }
        }

        private static void DrawCastleTower(Color32[] buf, int w, int h, int x0, int y0, int tw, int th, Color32 edge, Color32 body, Color32 light)
        {
            FillRect(buf, w, h, x0, y0, tw, th, edge);
            FillRect(buf, w, h, x0 + 1, y0 + 1, tw - 2, th - 2, body);
            FillRect(buf, w, h, x0, y0 + th - 4, tw, 4, edge);
            FillRect(buf, w, h, x0 + 1, y0 + th - 3, tw - 2, 2, light);
            for (int x = x0; x < x0 + tw; x += 3) SetPx(buf, w, h, x, y0 + th, edge);
        }

        private static void DrawFlag(Color32[] buf, int w, int h, int poleX, int baseY, Color32 flagColor)
        {
            Color32 pole = new Color32(30, 26, 22, 255);
            for (int dy = 0; dy < 7; dy++) SetPx(buf, w, h, poleX, baseY + dy, pole);
            FillRect(buf, w, h, poleX + 1, baseY + 3, 4, 3, flagColor);
        }

        private static Color32[] CreateClearBuffer(int w, int h) => new Color32[w * h];

        private static void FillRect(Color32[] buf, int w, int h, int x0, int y0, int rw, int rh, Color32 col)
        {
            for (int y = Mathf.Max(0, y0); y < Mathf.Min(h, y0 + rh); y++)
            {
                for (int x = Mathf.Max(0, x0); x < Mathf.Min(w, x0 + rw); x++)
                {
                    buf[y * w + x] = col;
                }
            }
        }

        private static void SetPx(Color32[] buf, int w, int h, int x, int y, Color32 col)
        {
            if (x >= 0 && x < w && y >= 0 && y < h) buf[y * w + x] = col;
        }

        private static Sprite ToPointSprite(Color32[] buf, int w, int h, float ppu)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels32(buf);
            tex.Apply(false);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu);
        }
    }
}
