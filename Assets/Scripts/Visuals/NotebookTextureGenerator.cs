using UnityEngine;

namespace ConquerorOfDimension.Visuals
{
    public static class NotebookTextureGenerator
    {
        private static Texture2D cachedPaperTexture;
        private static Texture2D cachedDeepSeaTexture;
        private static Texture2D cachedShallowSeaTexture;
        private static Texture2D cachedCrayonRiverTexture;
        private static Sprite cachedWhiteSquareSprite;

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
    }
}
