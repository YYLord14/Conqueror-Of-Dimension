using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ConquerorOfDimension.UI
{
    /// <summary>
    /// Ana menüde Başkent etrafında evler, avcı/yemiş kulübeleri, tüten bacalar,
    /// etrafta gezinen piksel köylüler, uyuyan bir köylü ve arada bir soldan sağa
    /// geçen 6-7 kişilik kılıçlı/mızraklı devriye birliği oluşturur.
    /// </summary>
    public class MainMenuDioramaAnimator : MonoBehaviour
    {
        private struct ChimneyOrigin
        {
            public Vector2 anchorPos;
            public float timer;
        }

        private struct SmokePuff
        {
            public RectTransform rt;
            public Image img;
            public float age;
            public float lifetime;
            public float driftX;
        }

        private struct WalkingVillager
        {
            public RectTransform rt;
            public Image img;
            public float anchorY;
            public float speed;
            public float dir;
            public float animTimer;
            public int frame;
        }

        private struct PatrolSoldier
        {
            public RectTransform rt;
            public Image img;
            public bool isSpearman;
            public float offsetX;
            public float offsetY;
        }

        private RectTransform dioramaRoot;
        private readonly List<ChimneyOrigin> chimneys = new List<ChimneyOrigin>();
        private readonly List<SmokePuff> smokes = new List<SmokePuff>();
        private readonly List<WalkingVillager> villagers = new List<WalkingVillager>();
        private readonly List<PatrolSoldier> patrolSquad = new List<PatrolSoldier>();

        private Sprite houseSprite;
        private Sprite hunterHutSprite;
        private Sprite berryHutSprite;
        private Sprite treeSprite;
        private Sprite[] fountainFrames;
        private Sprite wellSprite;
        private Sprite roadTileSprite;
        private Sprite smokeSprite;
        private Sprite[] villagerFrames;
        private Sprite sleeperSprite;
        private Sprite[] swordsmanFrames;
        private Sprite[] spearmanFrames;

        private Image fountainImage;
        private float fountainAnimTimer = 0f;
        private int fountainFrame = 0;

        private TextMeshProUGUI sleeperZText;
        private float sleeperZTimer = 0f;

        private bool patrolActive = false;
        private float patrolX = -0.15f;
        private float patrolCooldown = 2.5f;
        private float patrolAnimTimer = 0f;
        private int patrolFrame = 0;

        public void Initialize(RectTransform homePanel)
        {
            if (homePanel == null) return;

            GameObject rootGo = new GameObject("LiveDioramaLayer", typeof(RectTransform));
            dioramaRoot = rootGo.GetComponent<RectTransform>();
            dioramaRoot.SetParent(homePanel, false);
            dioramaRoot.anchorMin = Vector2.zero;
            dioramaRoot.anchorMax = Vector2.one;
            dioramaRoot.offsetMin = Vector2.zero;
            dioramaRoot.offsetMax = Vector2.zero;
            dioramaRoot.SetAsFirstSibling();

            BuildSprites();
            BuildStaticScenery();
            BuildVillagers();
            BuildSleeper();
            BuildPatrolSquad();
        }

        private void Update()
        {
            if (dioramaRoot == null || !dioramaRoot.gameObject.activeInHierarchy) return;

            float dt = Time.unscaledDeltaTime;
            UpdateChimneySmoke(dt);
            UpdateVillagers(dt);
            UpdateSleeperZ(dt);
            UpdatePatrolSquad(dt);

            if (fountainImage != null && fountainFrames != null && fountainFrames.Length > 0)
            {
                fountainAnimTimer += dt;
                if (fountainAnimTimer >= 0.25f)
                {
                    fountainAnimTimer = 0f;
                    fountainFrame = (fountainFrame + 1) % fountainFrames.Length;
                    fountainImage.sprite = fountainFrames[fountainFrame];
                }
            }
        }

        private void BuildStaticScenery()
        {
            // 1) Piksel Yollar (Başkent kapısından köy ve kulübelere uzanan taş/toprak patikalar)
            SpawnRoadStrip(new Vector2(0.02f, 0.22f), new Vector2(0.72f, 0.245f));  // Alt ana yol
            SpawnRoadStrip(new Vector2(0.06f, 0.41f), new Vector2(0.32f, 0.432f));  // Sol köy yolu
            SpawnRoadStrip(new Vector2(0.49f, 0.12f), new Vector2(0.51f, 0.25f));   // Başkent kapı yolu
            SpawnRoadStrip(new Vector2(0.26f, 0.24f), new Vector2(0.28f, 0.65f));   // Sol dikey yol
            SpawnRoadStrip(new Vector2(0.66f, 0.24f), new Vector2(0.68f, 0.70f));   // Sağ dikey yol
            SpawnRoadStrip(new Vector2(0.66f, 0.62f), new Vector2(0.96f, 0.642f));  // Sağ üst yol

            // 2) Çeşme ve Kuyu
            RectTransform fRt = SpawnProp(fountainFrames[0], new Vector2(0.36f, 0.27f), 58f);
            fountainImage = fRt.GetComponent<Image>();
            SpawnProp(wellSprite, new Vector2(0.65f, 0.56f), 54f);

            // 3) Daha Fazla Ev, Avcı Kulübesi ve Yemiş Kulübesi
            SpawnBuilding(houseSprite, new Vector2(0.07f, 0.34f), 90f, true, new Vector2(0.022f, 0.045f));
            SpawnBuilding(hunterHutSprite, new Vector2(0.16f, 0.46f), 96f, true, new Vector2(-0.015f, 0.046f));
            SpawnBuilding(berryHutSprite, new Vector2(0.10f, 0.58f), 92f, true, new Vector2(0.018f, 0.044f));
            SpawnBuilding(houseSprite, new Vector2(0.21f, 0.66f), 84f, true, new Vector2(0.020f, 0.042f));
            SpawnBuilding(houseSprite, new Vector2(0.18f, 0.28f), 86f, true, new Vector2(0.020f, 0.042f));
            SpawnBuilding(berryHutSprite, new Vector2(0.06f, 0.71f), 84f, true, new Vector2(0.016f, 0.040f));

            // Sağ ve üst-sağ evler
            SpawnBuilding(houseSprite, new Vector2(0.79f, 0.68f), 90f, true, new Vector2(0.022f, 0.045f));
            SpawnBuilding(berryHutSprite, new Vector2(0.89f, 0.66f), 92f, true, new Vector2(0.018f, 0.044f));
            SpawnBuilding(hunterHutSprite, new Vector2(0.69f, 0.71f), 86f, true, new Vector2(-0.014f, 0.042f));
            SpawnBuilding(houseSprite, new Vector2(0.93f, 0.75f), 82f, true, new Vector2(0.018f, 0.040f));
            SpawnBuilding(houseSprite, new Vector2(0.65f, 0.20f), 86f, true, new Vector2(0.020f, 0.042f));
            SpawnBuilding(houseSprite, new Vector2(0.32f, 0.18f), 86f, true, new Vector2(0.020f, 0.042f));
            SpawnBuilding(hunterHutSprite, new Vector2(0.57f, 0.16f), 84f, true, new Vector2(-0.014f, 0.040f));

            // 4) Ağaçlar
            Vector2[] treePos =
            {
                new Vector2(0.04f, 0.50f), new Vector2(0.24f, 0.34f), new Vector2(0.25f, 0.55f),
                new Vector2(0.74f, 0.76f), new Vector2(0.95f, 0.60f), new Vector2(0.84f, 0.77f),
                new Vector2(0.42f, 0.14f), new Vector2(0.60f, 0.74f), new Vector2(0.14f, 0.76f)
            };
            for (int i = 0; i < treePos.Length; i++)
            {
                SpawnProp(treeSprite, treePos[i], 64f);
            }
        }

        private void SpawnRoadStrip(Vector2 minAnchor, Vector2 maxAnchor)
        {
            GameObject go = new GameObject("RoadStrip", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(dioramaRoot, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = minAnchor;
            rt.anchorMax = maxAnchor;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = go.GetComponent<Image>();
            img.sprite = roadTileSprite;
            img.type = Image.Type.Tiled;
            img.raycastTarget = false;
        }

        private void SpawnBuilding(Sprite sp, Vector2 anchor, float size, bool hasChimney, Vector2 chimneyOffset)
        {
            SpawnProp(sp, anchor, size);
            if (hasChimney)
            {
                chimneys.Add(new ChimneyOrigin
                {
                    anchorPos = anchor + chimneyOffset,
                    timer = Random.Range(0f, 0.6f)
                });
            }
        }

        private RectTransform SpawnProp(Sprite sp, Vector2 anchor, float size)
        {
            GameObject go = new GameObject("DioramaProp", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(dioramaRoot, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = Vector2.zero;

            Image img = go.GetComponent<Image>();
            img.sprite = sp;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return rt;
        }

        private void BuildVillagers()
        {
            float[] yRows = { 0.15f, 0.22f, 0.23f, 0.29f, 0.38f, 0.42f, 0.49f, 0.54f, 0.62f, 0.63f, 0.69f, 0.74f };
            for (int i = 0; i < yRows.Length; i++)
            {
                GameObject go = new GameObject($"Villager_{i}", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(dioramaRoot, false);
                RectTransform rt = go.GetComponent<RectTransform>();
                float startX = Random.Range(0.05f, 0.95f);
                rt.anchorMin = new Vector2(startX, yRows[i]);
                rt.anchorMax = new Vector2(startX, yRows[i]);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(36f, 36f);

                Image img = go.GetComponent<Image>();
                img.sprite = villagerFrames[0];
                img.preserveAspect = true;
                img.raycastTarget = false;

                float dir = (i % 2 == 0) ? 1f : -1f;
                rt.localScale = new Vector3(dir, 1f, 1f);

                villagers.Add(new WalkingVillager
                {
                    rt = rt,
                    img = img,
                    anchorY = yRows[i],
                    speed = Random.Range(0.025f, 0.048f),
                    dir = dir,
                    animTimer = Random.Range(0f, 0.3f),
                    frame = 0
                });
            }
        }

        private void BuildSleeper()
        {
            // Sol taraftaki ağacın dibinde uyuyan köylü
            Vector2 sleepPos = new Vector2(0.24f, 0.27f);
            SpawnProp(sleeperSprite, sleepPos, 46f);

            GameObject zGo = new GameObject("SleeperZzz", typeof(RectTransform), typeof(TextMeshProUGUI));
            zGo.transform.SetParent(dioramaRoot, false);
            RectTransform zRt = zGo.GetComponent<RectTransform>();
            zRt.anchorMin = sleepPos + new Vector2(0.015f, 0.025f);
            zRt.anchorMax = sleepPos + new Vector2(0.015f, 0.025f);
            zRt.sizeDelta = new Vector2(80f, 30f);

            sleeperZText = zGo.GetComponent<TextMeshProUGUI>();
            sleeperZText.text = "Zzz";
            sleeperZText.fontSize = 15f;
            sleeperZText.fontStyle = FontStyles.Bold;
            sleeperZText.color = Color.white;
            sleeperZText.alignment = TextAlignmentOptions.Center;
            sleeperZText.raycastTarget = false;
        }

        private void BuildPatrolSquad()
        {
            // 7 kişilik kılıçlı & mızraklı birlik (soldan sağa devriye)
            for (int i = 0; i < 7; i++)
            {
                bool spear = (i % 2 == 1);
                GameObject go = new GameObject($"Patrol_{i}", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(dioramaRoot, false);
                RectTransform rt = go.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(40f, 40f);

                Image img = go.GetComponent<Image>();
                img.sprite = spear ? spearmanFrames[0] : swordsmanFrames[0];
                img.preserveAspect = true;
                img.raycastTarget = false;

                int row = i / 4;
                int col = i % 4;
                patrolSquad.Add(new PatrolSoldier
                {
                    rt = rt,
                    img = img,
                    isSpearman = spear,
                    offsetX = -col * 0.026f,
                    offsetY = 0.11f + row * 0.028f
                });
                go.SetActive(false);
            }
        }

        private void UpdateChimneySmoke(float dt)
        {
            for (int i = 0; i < chimneys.Count; i++)
            {
                ChimneyOrigin ch = chimneys[i];
                ch.timer -= dt;
                if (ch.timer <= 0f)
                {
                    ch.timer = Random.Range(0.45f, 0.85f);
                    SpawnSmokePuff(ch.anchorPos);
                }
                chimneys[i] = ch;
            }

            for (int i = smokes.Count - 1; i >= 0; i--)
            {
                SmokePuff p = smokes[i];
                p.age += dt;
                if (p.age >= p.lifetime || p.rt == null)
                {
                    if (p.rt != null) Destroy(p.rt.gameObject);
                    smokes.RemoveAt(i);
                    continue;
                }

                float t = p.age / p.lifetime;
                Vector2 cur = p.rt.anchorMin;
                cur.y += dt * 0.032f;
                cur.x += dt * p.driftX;
                p.rt.anchorMin = cur;
                p.rt.anchorMax = cur;
                float s = Mathf.Lerp(12f, 26f, t);
                p.rt.sizeDelta = new Vector2(s, s);
                p.img.color = new Color(0.88f, 0.88f, 0.90f, (1f - t) * 0.65f);
                smokes[i] = p;
            }
        }

        private void SpawnSmokePuff(Vector2 origin)
        {
            if (smokes.Count > 45) return;
            GameObject go = new GameObject("SmokePuff", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(dioramaRoot, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = origin;
            rt.anchorMax = origin;
            rt.sizeDelta = new Vector2(12f, 12f);

            Image img = go.GetComponent<Image>();
            img.sprite = smokeSprite;
            img.color = new Color(0.88f, 0.88f, 0.90f, 0.65f);
            img.raycastTarget = false;

            smokes.Add(new SmokePuff
            {
                rt = rt,
                img = img,
                age = 0f,
                lifetime = Random.Range(1.4f, 2.2f),
                driftX = Random.Range(-0.006f, 0.010f)
            });
        }

        private void UpdateVillagers(float dt)
        {
            for (int i = 0; i < villagers.Count; i++)
            {
                WalkingVillager v = villagers[i];
                float x = v.rt.anchorMin.x + v.dir * v.speed * dt;
                if (x > 1.04f) x = -0.04f;
                else if (x < -0.04f) x = 1.04f;

                v.rt.anchorMin = new Vector2(x, v.anchorY);
                v.rt.anchorMax = new Vector2(x, v.anchorY);

                v.animTimer += dt;
                if (v.animTimer >= 0.24f)
                {
                    v.animTimer = 0f;
                    v.frame = (v.frame + 1) % villagerFrames.Length;
                    v.img.sprite = villagerFrames[v.frame];
                }
                villagers[i] = v;
            }
        }

        private void UpdateSleeperZ(float dt)
        {
            if (sleeperZText == null) return;
            sleeperZTimer += dt;
            float phase = (sleeperZTimer % 1.8f) / 1.8f;
            sleeperZText.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(phase * Mathf.PI * 2f) * 4f, phase * 18f);
            sleeperZText.color = new Color(1f, 1f, 1f, Mathf.Sin(phase * Mathf.PI));
            sleeperZText.text = phase < 0.33f ? "z" : (phase < 0.66f ? "zZ" : "zZZ");
        }

        private void UpdatePatrolSquad(float dt)
        {
            if (!patrolActive)
            {
                patrolCooldown -= dt;
                if (patrolCooldown <= 0f)
                {
                    patrolActive = true;
                    patrolX = -0.06f;
                    for (int i = 0; i < patrolSquad.Count; i++)
                    {
                        patrolSquad[i].rt.gameObject.SetActive(true);
                    }
                }
                return;
            }

            patrolX += dt * 0.065f;
            patrolAnimTimer += dt;
            if (patrolAnimTimer >= 0.18f)
            {
                patrolAnimTimer = 0f;
                patrolFrame = (patrolFrame + 1) % 2;
            }

            bool allExited = true;
            for (int i = 0; i < patrolSquad.Count; i++)
            {
                PatrolSoldier s = patrolSquad[i];
                float sx = patrolX + s.offsetX;
                if (sx <= 1.08f) allExited = false;
                s.rt.anchorMin = new Vector2(sx, s.offsetY);
                s.rt.anchorMax = new Vector2(sx, s.offsetY);
                s.img.sprite = s.isSpearman ? spearmanFrames[patrolFrame] : swordsmanFrames[patrolFrame];
            }

            if (allExited)
            {
                patrolActive = false;
                patrolCooldown = Random.Range(7f, 12f);
                for (int i = 0; i < patrolSquad.Count; i++)
                {
                    patrolSquad[i].rt.gameObject.SetActive(false);
                }
            }
        }

        private void BuildSprites()
        {
            houseSprite = BuildDetailedHouseSprite();
            hunterHutSprite = BuildHunterHutSprite();
            berryHutSprite = BuildBerryHutSprite();
            treeSprite = BuildTreeSprite();
            fountainFrames = new[] { BuildFountainSprite(0), BuildFountainSprite(1) };
            wellSprite = BuildWellSprite();
            roadTileSprite = BuildRoadTileSprite();
            smokeSprite = BuildSmokeSprite();
            villagerFrames = new[] { BuildPersonSprite(false, false, false, 0), BuildPersonSprite(false, false, false, 1) };
            sleeperSprite = BuildSleeperSprite();
            swordsmanFrames = new[] { BuildPersonSprite(true, false, false, 0), BuildPersonSprite(true, false, false, 1) };
            spearmanFrames = new[] { BuildPersonSprite(false, true, false, 0), BuildPersonSprite(false, true, false, 1) };
        }

        private static Sprite BuildDetailedHouseSprite()
        {
            const int s = 24;
            Color32[] b = new Color32[s * s];
            Color32 outl = new Color32(28, 22, 18, 255);
            Color32 wall = new Color32(226, 212, 184, 255);
            Color32 roof = new Color32(178, 66, 48, 255);
            Color32 wood = new Color32(114, 72, 38, 255);
            Color32 win = new Color32(72, 118, 158, 255);
            Color32 chim = new Color32(124, 118, 114, 255);

            // Baca
            Rect(b, s, 15, 14, 4, 8, outl);
            Rect(b, s, 16, 15, 2, 6, chim);

            // Duvar
            Rect(b, s, 4, 2, 16, 11, outl);
            Rect(b, s, 5, 3, 14, 9, wall);
            // Kapı & Pencere
            Rect(b, s, 10, 3, 4, 6, outl);
            Rect(b, s, 11, 3, 2, 5, wood);
            Rect(b, s, 6, 6, 3, 3, win);
            Rect(b, s, 15, 6, 3, 3, win);

            // Üçgen Çatı
            for (int ry = 0; ry < 8; ry++)
            {
                int hw = 9 - ry;
                Rect(b, s, 12 - hw - 1, 13 + ry, hw * 2 + 2, 1, outl);
                Rect(b, s, 12 - hw, 13 + ry, hw * 2, 1, roof);
            }
            return ToSprite(b, s, s);
        }

        private static Sprite BuildHunterHutSprite()
        {
            const int s = 24;
            Color32[] b = new Color32[s * s];
            Color32 outl = new Color32(28, 22, 18, 255);
            Color32 log = new Color32(138, 88, 48, 255);
            Color32 roof = new Color32(92, 116, 56, 255);
            Color32 pelt = new Color32(188, 142, 92, 255);
            Color32 chim = new Color32(110, 104, 100, 255);

            Rect(b, s, 5, 14, 4, 8, outl);
            Rect(b, s, 6, 15, 2, 6, chim);

            Rect(b, s, 4, 2, 16, 10, outl);
            Rect(b, s, 5, 3, 14, 8, log);
            Rect(b, s, 10, 3, 4, 6, outl);
            // Asılı kürk/yay detayı
            Rect(b, s, 6, 5, 3, 4, pelt);
            Rect(b, s, 16, 5, 2, 5, new Color32(210, 180, 110, 255));

            for (int ry = 0; ry < 8; ry++)
            {
                int hw = 9 - ry;
                Rect(b, s, 12 - hw - 1, 12 + ry, hw * 2 + 2, 1, outl);
                Rect(b, s, 12 - hw, 12 + ry, hw * 2, 1, roof);
            }
            return ToSprite(b, s, s);
        }

        private static Sprite BuildBerryHutSprite()
        {
            const int s = 24;
            Color32[] b = new Color32[s * s];
            Color32 outl = new Color32(28, 22, 18, 255);
            Color32 wall = new Color32(174, 134, 88, 255);
            Color32 roof = new Color32(64, 136, 68, 255);
            Color32 berry = new Color32(212, 46, 72, 255);
            Color32 chim = new Color32(118, 112, 108, 255);

            Rect(b, s, 15, 14, 4, 7, outl);
            Rect(b, s, 16, 15, 2, 5, chim);

            Rect(b, s, 4, 2, 16, 10, outl);
            Rect(b, s, 5, 3, 14, 8, wall);
            Rect(b, s, 10, 3, 4, 6, outl);
            // Yemiş sepetleri
            Rect(b, s, 2, 2, 4, 4, outl);
            Rect(b, s, 3, 4, 2, 2, berry);
            Rect(b, s, 19, 2, 4, 4, outl);
            Rect(b, s, 20, 4, 2, 2, berry);

            for (int ry = 0; ry < 8; ry++)
            {
                int hw = 9 - ry;
                Rect(b, s, 12 - hw - 1, 12 + ry, hw * 2 + 2, 1, outl);
                Rect(b, s, 12 - hw, 12 + ry, hw * 2, 1, roof);
            }
            return ToSprite(b, s, s);
        }

        private static Sprite BuildTreeSprite()
        {
            const int s = 20;
            Color32[] b = new Color32[s * s];
            Color32 outl = new Color32(26, 22, 18, 255);
            Color32 trunk = new Color32(106, 66, 36, 255);
            Color32 leafDk = new Color32(46, 108, 48, 255);
            Color32 leafHi = new Color32(76, 148, 68, 255);

            Rect(b, s, 8, 1, 4, 7, outl);
            Rect(b, s, 9, 2, 2, 5, trunk);
            for (int y = 6; y < 18; y++)
            {
                int hw = Mathf.Max(1, 7 - Mathf.Abs(y - 11));
                Rect(b, s, 10 - hw - 1, y, hw * 2 + 2, 1, outl);
                Rect(b, s, 10 - hw, y, hw * 2, 1, y > 12 ? leafHi : leafDk);
            }
            return ToSprite(b, s, s);
        }

        private static Sprite BuildSmokeSprite()
        {
            const int s = 12;
            Color32[] b = new Color32[s * s];
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(5.5f, 5.5f));
                    if (d <= 4.8f) b[y * s + x] = new Color32(245, 245, 248, (byte)Mathf.Clamp(220 - d * 32, 40, 220));
                }
            }
            return ToSprite(b, s, s);
        }

        private static Sprite BuildPersonSprite(bool sword, bool spear, bool sleeping, int frame)
        {
            const int s = 16;
            Color32[] b = new Color32[s * s];
            Color32 outl = new Color32(24, 20, 18, 255);
            Color32 skin = new Color32(236, 194, 156, 255);
            Color32 tunic = sword || spear ? new Color32(168, 44, 44, 255) : new Color32(68, 122, 178, 255);
            Color32 metal = new Color32(210, 214, 222, 255);
            Color32 wood = new Color32(124, 78, 42, 255);

            // Kafa & miğfer
            Rect(b, s, 6, 10, 4, 4, outl);
            Rect(b, s, 7, 11, 2, 2, (sword || spear) ? metal : skin);
            // Gövde
            Rect(b, s, 5, 5, 6, 5, outl);
            Rect(b, s, 6, 6, 4, 3, tunic);
            // Yürüyen bacaklar
            int legOffset = frame == 0 ? 0 : 1;
            Rect(b, s, 5 + legOffset, 2, 2, 3, outl);
            Rect(b, s, 9 - legOffset, 2, 2, 3, outl);

            if (sword)
            {
                Rect(b, s, 11, 7, 2, 6, metal);
                Rect(b, s, 10, 6, 4, 1, wood);
            }
            else if (spear)
            {
                Rect(b, s, 12, 2, 1, 11, wood);
                Rect(b, s, 11, 12, 3, 3, metal);
            }

            return ToSprite(b, s, s);
        }

        private static Sprite BuildSleeperSprite()
        {
            const int s = 18;
            Color32[] b = new Color32[s * s];
            Color32 outl = new Color32(24, 20, 18, 255);
            Color32 skin = new Color32(236, 194, 156, 255);
            Color32 tunic = new Color32(84, 134, 88, 255);

            // Yatay uzanan köylü
            Rect(b, s, 2, 3, 4, 4, outl);
            Rect(b, s, 3, 4, 2, 2, skin);
            Rect(b, s, 6, 3, 7, 4, outl);
            Rect(b, s, 7, 4, 5, 2, tunic);
            Rect(b, s, 13, 3, 3, 2, outl);
            return ToSprite(b, s, s);
        }

        private static Sprite BuildFountainSprite(int frame)
        {
            const int s = 20;
            Color32[] b = new Color32[s * s];
            Color32 outl = new Color32(28, 28, 32, 255);
            Color32 stone = new Color32(174, 178, 186, 255);
            Color32 water = new Color32(72, 164, 232, 255);
            Color32 foam = new Color32(215, 242, 255, 255);

            // Havuz tabanı
            Rect(b, s, 2, 2, 16, 6, outl);
            Rect(b, s, 3, 3, 14, 4, stone);
            Rect(b, s, 4, 5, 12, 2, water);
            // Orta sütun
            Rect(b, s, 8, 5, 4, 9, outl);
            Rect(b, s, 9, 6, 2, 7, stone);
            // Fışkıran su animasyonu
            int topY = frame == 0 ? 15 : 16;
            Rect(b, s, 9, 13, 2, topY - 12, water);
            Rect(b, s, 7, topY, 6, 2, foam);
            Rect(b, s, 6, 12 + frame, 2, 2, water);
            Rect(b, s, 12, 12 + frame, 2, 2, water);
            return ToSprite(b, s, s);
        }

        private static Sprite BuildWellSprite()
        {
            const int s = 20;
            Color32[] b = new Color32[s * s];
            Color32 outl = new Color32(28, 24, 20, 255);
            Color32 stone = new Color32(158, 160, 168, 255);
            Color32 wood = new Color32(126, 78, 42, 255);
            Color32 roof = new Color32(168, 58, 44, 255);
            Color32 water = new Color32(58, 128, 198, 255);

            // Taş kuyu gövdesi
            Rect(b, s, 5, 2, 10, 7, outl);
            Rect(b, s, 6, 3, 8, 5, stone);
            Rect(b, s, 7, 6, 6, 2, water);
            // Ahşap direkler
            Rect(b, s, 6, 8, 2, 6, wood);
            Rect(b, s, 12, 8, 2, 6, wood);
            // Kova
            Rect(b, s, 9, 9, 2, 3, outl);
            // Küçük çatı
            for (int ry = 0; ry < 4; ry++)
            {
                int hw = 6 - ry;
                Rect(b, s, 10 - hw, 14 + ry, hw * 2, 1, roof);
            }
            return ToSprite(b, s, s);
        }

        private static Sprite BuildRoadTileSprite()
        {
            const int s = 16;
            Color32[] b = new Color32[s * s];
            Color32 dirt = new Color32(192, 166, 124, 230);
            Color32 pebble = new Color32(158, 134, 98, 230);
            Color32 edge = new Color32(138, 116, 84, 235);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    if (y == 0 || y == s - 1) b[y * s + x] = edge;
                    else if ((x + y * 3) % 7 == 0) b[y * s + x] = pebble;
                    else b[y * s + x] = dirt;
                }
            }
            return ToSprite(b, s, s);
        }

        private static void Rect(Color32[] buf, int w, int x0, int y0, int rw, int rh, Color32 c)
        {
            for (int y = y0; y < y0 + rh; y++)
            {
                if (y < 0 || y >= w) continue;
                for (int x = x0; x < x0 + rw; x++)
                {
                    if (x < 0 || x >= w) continue;
                    buf[y * w + x] = c;
                }
            }
        }

        private static Sprite ToSprite(Color32[] buf, int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels32(buf);
            tex.Apply(false);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
        }
    }
}
