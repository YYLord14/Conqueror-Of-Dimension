using UnityEngine;

namespace ConquerorOfDimension.Visuals
{
    public static class NotebookTextureGenerator
    {
        private static Texture2D cachedPaperTexture;
        private static Texture2D cachedDeepSeaTexture;
        private static Texture2D cachedShallowSeaTexture;
        private static Texture2D cachedCrayonRiverTexture;
        private static Texture2D cachedAgedWoodDeskTexture;
        private static Sprite cachedWhiteSquareSprite;
        private static Sprite cachedWoodButtonSprite;
        private static Sprite cachedParchmentPanelSprite;
        private static Sprite cachedTornPaperButtonSprite;

        /// <summary>
        /// Her 1x1 UV biriminin bir harita karesine denk geldiği kareli defter kağıdı dokusu.
        /// </summary>
        public static Texture2D GetNotebookPaperTexture()
        {
            if (cachedPaperTexture != null) return cachedPaperTexture;
            cachedPaperTexture = CreateGridCellTexture(
                new Color(0.935f, 0.928f, 0.900f, 1f),
                new Color(0.76f, 0.77f, 0.79f, 1f),
                0.012f
            );
            return cachedPaperTexture;
        }

        public static Texture2D GetDeepSeaTexture()
        {
            if (cachedDeepSeaTexture != null) return cachedDeepSeaTexture;
            cachedDeepSeaTexture = CreateGridCellTexture(
                new Color(0.31f, 0.50f, 0.67f, 1f),
                new Color(0.22f, 0.38f, 0.53f, 1f),
                0.03f
            );
            return cachedDeepSeaTexture;
        }

        public static Texture2D GetShallowSeaTexture()
        {
            if (cachedShallowSeaTexture != null) return cachedShallowSeaTexture;
            cachedShallowSeaTexture = CreateGridCellTexture(
                new Color(0.47f, 0.65f, 0.80f, 1f),
                new Color(0.34f, 0.50f, 0.65f, 1f),
                0.025f
            );
            return cachedShallowSeaTexture;
        }

        // Geriye dönük uyumluluk
        public static Texture2D GetCrayonWaterTexture() => GetDeepSeaTexture();

        private static Texture2D CreateGridCellTexture(Color fillColor, Color gridLineColor, float noiseAmt)
        {
            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = (Mathf.PerlinNoise(x * 0.31f + 3.7f, y * 0.31f + 8.1f) - 0.5f) * noiseAmt;
                    Color c = new Color(
                        Mathf.Clamp01(fillColor.r + n),
                        Mathf.Clamp01(fillColor.g + n),
                        Mathf.Clamp01(fillColor.b + n),
                        1f
                    );

                    if (x == 0 || y == 0)
                    {
                        c = Color.Lerp(c, gridLineColor, 0.85f);
                    }

                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        public static Texture2D GetCrayonRiverTexture()
        {
            if (cachedCrayonRiverTexture != null) return cachedCrayonRiverTexture;

            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;

            Color riverBlue = new Color(0.28f, 0.55f, 0.82f, 1f);
            Color riverLine = new Color(0.18f, 0.38f, 0.62f, 1f);
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = (Mathf.PerlinNoise(x * 0.25f, y * 0.25f) - 0.5f) * 0.04f;
                    Color c = new Color(riverBlue.r + n, riverBlue.g + n, riverBlue.b + n, 1f);
                    if (x == 0 || y == 0) c = Color.Lerp(c, riverLine, 0.5f);
                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            cachedCrayonRiverTexture = tex;
            return cachedCrayonRiverTexture;
        }

        public static Sprite GetWhiteSquareSprite()
        {
            if (cachedWhiteSquareSprite != null) return cachedWhiteSquareSprite;
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] cols = new Color[16];
            for (int i = 0; i < 16; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.Apply();
            cachedWhiteSquareSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            return cachedWhiteSquareSprite;
        }

        /// <summary>
        /// Ana menü arka planı için eskimiş tahta okul sırası dokusu.
        /// </summary>
        public static Texture2D GetAgedWoodDeskTexture()
        {
            if (cachedAgedWoodDeskTexture != null) return cachedAgedWoodDeskTexture;

            const int w = 256, h = 256;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[w * h];
            Color baseWood = new Color(0.46f, 0.31f, 0.19f, 1f);
            Color darkGrain = new Color(0.32f, 0.20f, 0.11f, 1f);
            Color lightGrain = new Color(0.56f, 0.40f, 0.26f, 1f);

            for (int y = 0; y < h; y++)
            {
                // Yatay tahta kalas birleşim çizgileri
                bool plankSeam = (y % 64) == 0 || (y % 64) == 1;
                for (int x = 0; x < w; x++)
                {
                    float grain = Mathf.PerlinNoise(x * 0.03f, y * 0.22f + (y / 64) * 3.1f);
                    float fine = Mathf.PerlinNoise(x * 0.12f, y * 0.55f);
                    float wear = Mathf.PerlinNoise(x * 0.025f + 7.4f, y * 0.025f + 2.2f);

                    Color c = Color.Lerp(baseWood, grain > 0.55f ? lightGrain : darkGrain, Mathf.Abs(grain - 0.5f) * 1.4f);
                    c = Color.Lerp(c, darkGrain, (fine - 0.5f) * 0.18f);

                    // Eskimiş aşınma ve hafif kararma
                    if (wear > 0.68f) c = Color.Lerp(c, lightGrain, (wear - 0.68f) * 0.6f);
                    if (wear < 0.28f) c = Color.Lerp(c, darkGrain, (0.28f - wear) * 0.9f);

                    if (plankSeam) c = Color.Lerp(c, new Color(0.18f, 0.11f, 0.06f, 1f), 0.72f);

                    pixels[y * w + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            cachedAgedWoodDeskTexture = tex;
            return cachedAgedWoodDeskTexture;
        }

        /// <summary>
        /// Etrafı yırtılmış kareli kağıt buton sprite'ı (Resources/UI/torn_paper_button).
        /// </summary>
        public static Sprite GetTornPaperButtonSprite()
        {
            if (cachedTornPaperButtonSprite != null) return cachedTornPaperButtonSprite;

            Texture2D src = Resources.Load<Texture2D>("UI/torn_paper_button");
            if (src != null)
            {
                // Dış beyaz arka planı şeffaf hale getir (flood-fill benzeri kenar temizliği)
                try
                {
                    if (src.isReadable)
                    {
                        Color32[] px = src.GetPixels32();
                        for (int i = 0; i < px.Length; i++)
                        {
                            if (px[i].r > 240 && px[i].g > 240 && px[i].b > 240)
                                px[i].a = 0;
                        }
                        Texture2D clean = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
                        clean.filterMode = FilterMode.Bilinear;
                        clean.SetPixels32(px);
                        clean.Apply();
                        cachedTornPaperButtonSprite = Sprite.Create(clean, new Rect(0, 0, clean.width, clean.height), new Vector2(0.5f, 0.5f), 100f);
                        return cachedTornPaperButtonSprite;
                    }
                }
                catch { }

                cachedTornPaperButtonSprite = Sprite.Create(src, new Rect(0, 0, src.width, src.height), new Vector2(0.5f, 0.5f), 100f);
                return cachedTornPaperButtonSprite;
            }

            return GetWoodButtonSprite();
        }

        /// <summary>
        /// Köşeleri yumuşatılmış, iç çerçeveli ve kabartmalı 9-slice oyun butonu sprite'ı.
        /// </summary>
        public static Sprite GetWoodButtonSprite()
        {
            if (cachedWoodButtonSprite != null) return cachedWoodButtonSprite;
            cachedWoodButtonSprite = CreateFramed9SliceSprite(32, 32, 6, true);
            return cachedWoodButtonSprite;
        }

        /// <summary>
        /// Köşeleri hafif pahlı, ince çerçeveli 9-slice panel sprite'ı.
        /// </summary>
        public static Sprite GetParchmentPanelSprite()
        {
            if (cachedParchmentPanelSprite != null) return cachedParchmentPanelSprite;
            cachedParchmentPanelSprite = CreateFramed9SliceSprite(32, 32, 5, false);
            return cachedParchmentPanelSprite;
        }

        private static Sprite CreateFramed9SliceSprite(int w, int h, int border, bool isButton)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color[] cols = new Color[w * h];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int dx = Mathf.Min(x, w - 1 - x);
                    int dy = Mathf.Min(y, h - 1 - y);

                    // Köşe yumuşatma
                    if ((dx == 0 && dy <= 1) || (dy == 0 && dx <= 1))
                    {
                        cols[y * w + x] = Color.clear;
                        continue;
                    }

                    // Dış koyu çerçeve
                    if (dx == 0 || dy == 0 || (dx == 1 && dy == 1))
                    {
                        cols[y * w + x] = new Color(0.22f, 0.16f, 0.11f, 1f);
                        continue;
                    }

                    // İç vurgu / kabartma çizgisi
                    if (isButton && (y == h - 2 || x == 2))
                    {
                        cols[y * w + x] = new Color(1f, 0.98f, 0.94f, 0.95f);
                        continue;
                    }
                    if (isButton && (y == 1 || x == w - 2))
                    {
                        cols[y * w + x] = new Color(0.68f, 0.63f, 0.56f, 0.95f);
                        continue;
                    }

                    // Hafif kağıt/ahşap dokusu
                    float grain = (Mathf.PerlinNoise(x * 0.25f, y * 0.25f) - 0.5f) * 0.05f;
                    cols[y * w + x] = new Color(1f + grain, 1f + grain, 1f + grain, 1f);
                }
            }

            tex.SetPixels(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }
    }
}
