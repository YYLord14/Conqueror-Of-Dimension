using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ConquerorOfDimension.UI
{
    /// <summary>
    /// Ana menüde 3 kuleli Saray etrafında son derece canlı ve kalabalık bir piksel dünya kurar:
    /// - Sallanan çimen ve ağaçlar
    /// - Pencereden çıkıp bakan Kral
    /// - 2 adet animasyonlu çeşme
    /// - Kuyuya düşüp sürekli çırpınan insan
    /// - Oduncular, yemiş toplayıcıları, kıvılcımlı demirciler, uyuyan köylüler (zZz)
    /// - Çok sayıda ev ve iş yeri + tüten bacalar + taş/toprak yollar
    /// - 18 gezinen köylü + 14 kişilik zırhlı devriye ordusu + gökyüzünde uçan kuşlar
    /// </summary>
    public class MainMenuDioramaAnimator : MonoBehaviour
    {
        private struct ChimneyOrigin { public Vector2 anchorPos; public float timer; }
        private struct SmokePuff { public RectTransform rt; public Image img; public float age, lifetime, driftX; }
        private struct WalkingVillager { public RectTransform rt; public Image img; public float anchorY, speed, dir, animTimer; public int frame; }
        private struct PatrolSoldier { public RectTransform rt; public Image img; public bool isSpearman; public float offsetX, offsetY; }
        private struct FlyingBird { public RectTransform rt; public Image img; public float x, y, speed, animTimer; public int frame; }
        private struct SwayProp { public RectTransform rt; public float phase, amp; }
        private struct WorkerSpot { public RectTransform rt; public Image img; public Sprite[] frames; public float timer, phase; }
        private struct SparkPuff { public RectTransform rt; public Image img; public float age, life, vx, vy; }

        private RectTransform dioramaRoot;
        private readonly List<ChimneyOrigin> chimneys = new List<ChimneyOrigin>();
        private readonly List<SmokePuff> smokes = new List<SmokePuff>();
        private readonly List<WalkingVillager> villagers = new List<WalkingVillager>();
        private readonly List<PatrolSoldier> patrolSquad = new List<PatrolSoldier>();
        private readonly List<FlyingBird> birds = new List<FlyingBird>();
        private readonly List<SwayProp> swayProps = new List<SwayProp>();
        private readonly List<WorkerSpot> workers = new List<WorkerSpot>();
        private readonly List<SparkPuff> sparks = new List<SparkPuff>();
        private readonly List<Vector2> forgeSparkOrigins = new List<Vector2>();
        private readonly List<Image> fountainImages = new List<Image>();
        private readonly List<TextMeshProUGUI> sleeperZs = new List<TextMeshProUGUI>();

        private Sprite houseSprite, hunterHutSprite, berryHutSprite, forgeSprite, treeSprite, grassSprite, berryBushSprite, logSprite;
        private Sprite[] fountainFrames, birdFrames, villagerFrames, woodcutterFrames, gathererFrames, blacksmithFrames;
        private Sprite[] armoredSwordFrames, armoredSpearFrames, splasherFrames;
        private Sprite wellSprite, smokeSprite, sparkSprite, sleeperSprite, kingSprite;

        private RectTransform kingRt;
        private float kingTimer = 0f;

        private RectTransform wellVictimRt;
        private Image wellVictimImg;
        private Vector2 wellAnchor = new Vector2(0.71f, 0.56f);
        private float wellVictimTimer = 0f;
        private int wellVictimState = 0; // 0: walking to well, 1: splashing inside
        private int wellSplashFrame = 0;
        private float wellSplashAnim = 0f;
        private float wellSplashEmit = 0f;

        private float fountainAnimTimer = 0f;
        private int fountainFrame = 0;
        private float sparkEmitTimer = 0f;
        private float sleeperZTimer = 0f;

        private bool patrolActive = true;
        private float patrolX = 0.08f;
        private float patrolCooldown = 5f;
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

            BuildAllSprites();
            BuildRoadsAndGrass();
            BuildBuildingsAndWorkshops();
            BuildFountainsAndWellEvent();
            BuildWorkingVillagers();
            BuildSleepers();
            BuildWanderingVillagers();
            BuildArmoredPatrol();
            BuildBirds();
            BuildPeekingKing(homePanel);
        }

        private void Update()
        {
            if (dioramaRoot == null || !dioramaRoot.gameObject.activeInHierarchy) return;
            float dt = Time.unscaledDeltaTime;

            UpdateSwayProps(dt);
            UpdateFountains(dt);
            UpdateChimneySmoke(dt);
            UpdateWorkers(dt);
            UpdateSparksAndSplashes(dt);
            UpdateWellVictim(dt);
            UpdateSleepers(dt);
            UpdateVillagers(dt);
            UpdateArmoredPatrol(dt);
            UpdateBirds(dt);
            UpdatePeekingKing(dt);
        }

        private void BuildRoadsAndGrass()
        {
            // Geniş piksel yollar
            Sprite roadTile = BuildRoadTileSprite();
            SpawnTiledRect(roadTile, new Vector2(0.01f, 0.21f), new Vector2(0.76f, 0.238f));  // Ana alt cadde
            SpawnTiledRect(roadTile, new Vector2(0.04f, 0.42f), new Vector2(0.34f, 0.442f));  // Sol köy yolu
            SpawnTiledRect(roadTile, new Vector2(0.49f, 0.08f), new Vector2(0.51f, 0.25f));   // Saray kapı yolu
            SpawnTiledRect(roadTile, new Vector2(0.28f, 0.23f), new Vector2(0.30f, 0.68f));   // Sol dikey cadde
            SpawnTiledRect(roadTile, new Vector2(0.67f, 0.23f), new Vector2(0.69f, 0.72f));   // Sağ dikey cadde
            SpawnTiledRect(roadTile, new Vector2(0.67f, 0.59f), new Vector2(0.97f, 0.612f));  // Sağ üst yol

            // Sallanan çimen kümeleri (28 adet)
            Vector2[] grassSpots =
            {
                new Vector2(0.03f, 0.27f), new Vector2(0.11f, 0.26f), new Vector2(0.22f, 0.28f), new Vector2(0.34f, 0.16f),
                new Vector2(0.40f, 0.19f), new Vector2(0.44f, 0.13f), new Vector2(0.56f, 0.15f), new Vector2(0.62f, 0.18f),
                new Vector2(0.72f, 0.27f), new Vector2(0.74f, 0.36f), new Vector2(0.73f, 0.48f), new Vector2(0.06f, 0.49f),
                new Vector2(0.14f, 0.51f), new Vector2(0.21f, 0.55f), new Vector2(0.26f, 0.61f), new Vector2(0.04f, 0.65f),
                new Vector2(0.15f, 0.69f), new Vector2(0.25f, 0.72f), new Vector2(0.32f, 0.68f), new Vector2(0.64f, 0.68f),
                new Vector2(0.72f, 0.73f), new Vector2(0.81f, 0.74f), new Vector2(0.90f, 0.74f), new Vector2(0.95f, 0.66f),
                new Vector2(0.85f, 0.54f), new Vector2(0.76f, 0.54f), new Vector2(0.92f, 0.53f), new Vector2(0.38f, 0.28f)
            };
            for (int i = 0; i < grassSpots.Length; i++)
            {
                RectTransform g = SpawnProp(grassSprite, grassSpots[i], 26f);
                swayProps.Add(new SwayProp { rt = g, phase = Random.Range(0f, 6.28f), amp = 7f });
            }

            // Sallanan ağaçlar (14 adet)
            Vector2[] treeSpots =
            {
                new Vector2(0.03f, 0.54f), new Vector2(0.04f, 0.74f), new Vector2(0.13f, 0.75f), new Vector2(0.23f, 0.74f),
                new Vector2(0.25f, 0.34f), new Vector2(0.25f, 0.56f), new Vector2(0.32f, 0.74f), new Vector2(0.65f, 0.74f),
                new Vector2(0.75f, 0.77f), new Vector2(0.85f, 0.77f), new Vector2(0.95f, 0.75f), new Vector2(0.96f, 0.55f),
                new Vector2(0.36f, 0.13f), new Vector2(0.60f, 0.13f)
            };
            for (int i = 0; i < treeSpots.Length; i++)
            {
                RectTransform t = SpawnProp(treeSprite, treeSpots[i], 58f);
                swayProps.Add(new SwayProp { rt = t, phase = Random.Range(0f, 6.28f), amp = 3.5f });
            }
        }

        private void BuildBuildingsAndWorkshops()
        {
            // Sol mahalle (evler, avcı, yemiş, demirci atölyeleri)
            SpawnBuilding(houseSprite, new Vector2(0.06f, 0.33f), 78f, true, new Vector2(0.018f, 0.038f));
            SpawnBuilding(hunterHutSprite, new Vector2(0.14f, 0.34f), 80f, true, new Vector2(-0.014f, 0.038f));
            SpawnBuilding(houseSprite, new Vector2(0.21f, 0.34f), 74f, true, new Vector2(0.018f, 0.036f));
            SpawnBuilding(berryHutSprite, new Vector2(0.08f, 0.48f), 80f, true, new Vector2(0.015f, 0.038f));
            SpawnBuilding(forgeSprite, new Vector2(0.17f, 0.49f), 82f, true, new Vector2(0.016f, 0.038f));
            SpawnBuilding(houseSprite, new Vector2(0.09f, 0.62f), 76f, true, new Vector2(0.018f, 0.036f));
            SpawnBuilding(hunterHutSprite, new Vector2(0.19f, 0.63f), 78f, true, new Vector2(-0.014f, 0.036f));
            SpawnBuilding(houseSprite, new Vector2(0.25f, 0.66f), 72f, true, new Vector2(0.016f, 0.034f));
            SpawnBuilding(houseSprite, new Vector2(0.12f, 0.17f), 76f, true, new Vector2(0.018f, 0.036f));
            SpawnBuilding(berryHutSprite, new Vector2(0.22f, 0.17f), 74f, true, new Vector2(0.015f, 0.035f));

            // Sağ üst mahalle (menünün üstü ve sağı)
            SpawnBuilding(houseSprite, new Vector2(0.71f, 0.66f), 76f, true, new Vector2(0.018f, 0.036f));
            SpawnBuilding(forgeSprite, new Vector2(0.79f, 0.66f), 80f, true, new Vector2(0.016f, 0.038f));
            SpawnBuilding(berryHutSprite, new Vector2(0.87f, 0.65f), 78f, true, new Vector2(0.015f, 0.036f));
            SpawnBuilding(houseSprite, new Vector2(0.94f, 0.66f), 74f, true, new Vector2(0.016f, 0.035f));
            SpawnBuilding(hunterHutSprite, new Vector2(0.74f, 0.54f), 76f, true, new Vector2(-0.014f, 0.035f));
            SpawnBuilding(houseSprite, new Vector2(0.82f, 0.54f), 72f, true, new Vector2(0.016f, 0.034f));

            // Ön / Saray çevresi evler
            SpawnBuilding(houseSprite, new Vector2(0.32f, 0.18f), 72f, true, new Vector2(0.016f, 0.034f));
            SpawnBuilding(houseSprite, new Vector2(0.67f, 0.18f), 72f, true, new Vector2(0.016f, 0.034f));
        }

        private void BuildFountainsAndWellEvent()
        {
            // 2 adet animasyonlu çeşme (Saray kapısının sol ve sağ tarafı)
            RectTransform f1 = SpawnProp(fountainFrames[0], new Vector2(0.39f, 0.25f), 50f);
            RectTransform f2 = SpawnProp(fountainFrames[0], new Vector2(0.61f, 0.25f), 50f);
            fountainImages.Add(f1.GetComponent<Image>());
            fountainImages.Add(f2.GetComponent<Image>());

            // Kuyu (sağ tarafta belirgin açık alanda)
            SpawnProp(wellSprite, wellAnchor, 52f);

            // Kuyuya düşüp çırpınan adam
            GameObject vGo = new GameObject("WellSplasher", typeof(RectTransform), typeof(Image));
            vGo.transform.SetParent(dioramaRoot, false);
            wellVictimRt = vGo.GetComponent<RectTransform>();
            wellVictimRt.sizeDelta = new Vector2(30f, 30f);
            wellVictimRt.anchorMin = wellAnchor + new Vector2(-0.05f, 0f);
            wellVictimRt.anchorMax = wellAnchor + new Vector2(-0.05f, 0f);
            wellVictimImg = vGo.GetComponent<Image>();
            wellVictimImg.sprite = villagerFrames[0];
            wellVictimImg.preserveAspect = true;
            wellVictimImg.raycastTarget = false;
        }

        private void BuildWorkingVillagers()
        {
            // 2 Oduncu (kütük yanında odun keser)
            SpawnProp(logSprite, new Vector2(0.05f, 0.40f), 32f);
            AddWorker(new Vector2(0.072f, 0.40f), woodcutterFrames, 34f);

            SpawnProp(logSprite, new Vector2(0.31f, 0.62f), 32f);
            AddWorker(new Vector2(0.332f, 0.62f), woodcutterFrames, 34f);

            // 2 Yemiş toplayıcı (kırmızı çalı başında)
            SpawnProp(berryBushSprite, new Vector2(0.11f, 0.54f), 32f);
            AddWorker(new Vector2(0.132f, 0.54f), gathererFrames, 32f);

            SpawnProp(berryBushSprite, new Vector2(0.90f, 0.56f), 32f);
            AddWorker(new Vector2(0.878f, 0.56f), gathererFrames, 32f);

            // 2 Demirci (kıvılcım çıkartarak kılıç döver)
            AddWorker(new Vector2(0.19f, 0.46f), blacksmithFrames, 34f);
            forgeSparkOrigins.Add(new Vector2(0.195f, 0.465f));

            AddWorker(new Vector2(0.81f, 0.62f), blacksmithFrames, 34f);
            forgeSparkOrigins.Add(new Vector2(0.815f, 0.625f));
        }

        private void AddWorker(Vector2 pos, Sprite[] frames, float size)
        {
            RectTransform rt = SpawnProp(frames[0], pos, size);
            workers.Add(new WorkerSpot
            {
                rt = rt,
                img = rt.GetComponent<Image>(),
                frames = frames,
                timer = Random.Range(0f, 0.4f),
                phase = Random.Range(0f, 6.28f)
            });
        }

        private void BuildSleepers()
        {
            Vector2[] sleepSpots = { new Vector2(0.24f, 0.29f), new Vector2(0.64f, 0.63f) };
            for (int i = 0; i < sleepSpots.Length; i++)
            {
                SpawnProp(sleeperSprite, sleepSpots[i], 40f);
                GameObject zGo = new GameObject($"SleeperZ_{i}", typeof(RectTransform), typeof(TextMeshProUGUI));
                zGo.transform.SetParent(dioramaRoot, false);
                RectTransform zRt = zGo.GetComponent<RectTransform>();
                zRt.anchorMin = sleepSpots[i] + new Vector2(0.01f, 0.025f);
                zRt.anchorMax = sleepSpots[i] + new Vector2(0.01f, 0.025f);
                zRt.sizeDelta = new Vector2(64f, 24f);
                TextMeshProUGUI zt = zGo.GetComponent<TextMeshProUGUI>();
                zt.text = "zZz";
                zt.fontSize = 13f;
                zt.fontStyle = FontStyles.Bold;
                zt.color = NotebookUITheme.InkBlack;
                zt.alignment = TextAlignmentOptions.Center;
                zt.raycastTarget = false;
                sleeperZs.Add(zt);
            }
        }

        private void BuildWanderingVillagers()
        {
            // 18 kalabalık köylü
            for (int i = 0; i < 18; i++)
            {
                float y = (i % 3 == 0) ? Random.Range(0.21f, 0.24f)
                        : ((i % 3 == 1) ? Random.Range(0.41f, 0.45f)
                        : Random.Range(0.58f, 0.63f));
                float startX = Random.Range(0.02f, 0.98f);
                float dir = (i % 2 == 0) ? 1f : -1f;

                RectTransform rt = SpawnProp(villagerFrames[0], new Vector2(startX, y), 28f);
                rt.localScale = new Vector3(dir, 1f, 1f);
                villagers.Add(new WalkingVillager
                {
                    rt = rt,
                    img = rt.GetComponent<Image>(),
                    anchorY = y,
                    speed = Random.Range(0.022f, 0.052f),
                    dir = dir,
                    animTimer = Random.Range(0f, 0.2f),
                    frame = i % 2
                });
            }
        }

        private void BuildArmoredPatrol()
        {
            // 14 kişilik zırhlı ordu (2 sıra x 7 asker, soldan sağa geçer)
            for (int i = 0; i < 14; i++)
            {
                bool spear = (i % 2 == 1);
                RectTransform rt = SpawnProp(spear ? armoredSpearFrames[0] : armoredSwordFrames[0], Vector2.zero, 36f);
                int row = i / 7;
                int col = i % 7;
                patrolSquad.Add(new PatrolSoldier
                {
                    rt = rt,
                    img = rt.GetComponent<Image>(),
                    isSpearman = spear,
                    offsetX = -col * 0.026f,
                    offsetY = 0.095f + row * 0.032f
                });
            }
        }

        private void BuildBirds()
        {
            // 5 adet sağdan sola uçan kuş
            for (int i = 0; i < 5; i++)
            {
                float bx = Random.Range(0.1f, 1.1f);
                float by = Random.Range(0.75f, 0.86f);
                RectTransform rt = SpawnProp(birdFrames[0], new Vector2(bx, by), 28f);
                birds.Add(new FlyingBird
                {
                    rt = rt,
                    img = rt.GetComponent<Image>(),
                    x = bx,
                    y = by,
                    speed = Random.Range(0.055f, 0.095f),
                    animTimer = Random.Range(0f, 0.2f),
                    frame = i % 2
                });
            }
        }

        private void BuildPeekingKing(RectTransform homePanel)
        {
            // Saray'ın üst merkez penceresinde (yaklaşık x=0.5, y=0.51) arada çıkıp bakan Kral
            GameObject kGo = new GameObject("PeekingKing", typeof(RectTransform), typeof(Image));
            kGo.transform.SetParent(homePanel, false);
            kingRt = kGo.GetComponent<RectTransform>();
            kingRt.anchorMin = new Vector2(0.50f, 0.508f);
            kingRt.anchorMax = new Vector2(0.50f, 0.508f);
            kingRt.pivot = new Vector2(0.5f, 0.5f);
            kingRt.sizeDelta = new Vector2(28f, 34f);
            kingRt.anchoredPosition = Vector2.zero;

            Image kImg = kGo.GetComponent<Image>();
            kImg.sprite = kingSprite;
            kImg.preserveAspect = true;
            kImg.raycastTarget = false;
            kGo.SetActive(false);
        }

        private void UpdateSwayProps(float dt)
        {
            float t = Time.unscaledTime;
            for (int i = 0; i < swayProps.Count; i++)
            {
                SwayProp s = swayProps[i];
                if (s.rt == null) continue;
                float angle = Mathf.Sin(t * 2.2f + s.phase) * s.amp;
                s.rt.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        private void UpdateFountains(float dt)
        {
            fountainAnimTimer += dt;
            if (fountainAnimTimer < 0.22f) return;
            fountainAnimTimer = 0f;
            fountainFrame = (fountainFrame + 1) % fountainFrames.Length;
            for (int i = 0; i < fountainImages.Count; i++)
            {
                if (fountainImages[i] != null) fountainImages[i].sprite = fountainFrames[fountainFrame];
            }
        }

        private void UpdateWorkers(float dt)
        {
            for (int i = 0; i < workers.Count; i++)
            {
                WorkerSpot w = workers[i];
                w.timer += dt;
                if (w.timer >= 0.26f)
                {
                    w.timer = 0f;
                    bool alt = (Mathf.FloorToInt(Time.unscaledTime * 3.8f + w.phase) % 2) == 1;
                    w.img.sprite = w.frames[alt ? 1 : 0];
                }
                workers[i] = w;
            }

            sparkEmitTimer -= dt;
            if (sparkEmitTimer <= 0f)
            {
                sparkEmitTimer = 0.28f;
                for (int i = 0; i < forgeSparkOrigins.Count; i++)
                {
                    EmitSpark(forgeSparkOrigins[i], new Color(1f, 0.78f, 0.22f, 1f), 7f);
                }
            }
        }

        private void UpdateWellVictim(float dt)
        {
            if (wellVictimRt == null) return;
            wellVictimTimer += dt;

            if (wellVictimState == 0)
            {
                // Kuyuya doğru yürüyüp içine düşer
                float nx = Mathf.Lerp(wellAnchor.x - 0.055f, wellAnchor.x, Mathf.Clamp01(wellVictimTimer / 2.2f));
                float ny = wellAnchor.y + Mathf.Sin(Mathf.Clamp01(wellVictimTimer / 2.2f) * Mathf.PI) * 0.015f;
                wellVictimRt.anchorMin = new Vector2(nx, ny);
                wellVictimRt.anchorMax = new Vector2(nx, ny);
                if (wellVictimTimer >= 2.2f)
                {
                    wellVictimState = 1;
                    wellVictimRt.anchorMin = wellAnchor + new Vector2(0f, 0.012f);
                    wellVictimRt.anchorMax = wellAnchor + new Vector2(0f, 0.012f);
                }
                return;
            }

            // Sürekli kuyuda çırpınıp su sıçratır
            wellSplashAnim += dt;
            if (wellSplashAnim >= 0.16f)
            {
                wellSplashAnim = 0f;
                wellSplashFrame = (wellSplashFrame + 1) % 2;
                wellVictimImg.sprite = splasherFrames[wellSplashFrame];
            }
            wellSplashEmit -= dt;
            if (wellSplashEmit <= 0f)
            {
                wellSplashEmit = 0.22f;
                EmitSpark(wellAnchor + new Vector2(0f, 0.015f), new Color(0.38f, 0.74f, 0.98f, 0.95f), 8f);
            }
        }

        private void EmitSpark(Vector2 origin, Color col, float size)
        {
            if (sparks.Count > 40) return;
            GameObject go = new GameObject("Spark", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(dioramaRoot, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = origin;
            rt.anchorMax = origin;
            rt.sizeDelta = new Vector2(size, size);
            Image img = go.GetComponent<Image>();
            img.sprite = sparkSprite;
            img.color = col;
            img.raycastTarget = false;

            sparks.Add(new SparkPuff
            {
                rt = rt,
                img = img,
                age = 0f,
                life = Random.Range(0.35f, 0.6f),
                vx = Random.Range(-0.025f, 0.025f),
                vy = Random.Range(0.025f, 0.055f)
            });
        }

        private void UpdateSparksAndSplashes(float dt)
        {
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                SparkPuff s = sparks[i];
                s.age += dt;
                if (s.age >= s.life || s.rt == null)
                {
                    if (s.rt != null) Destroy(s.rt.gameObject);
                    sparks.RemoveAt(i);
                    continue;
                }
                s.vy -= dt * 0.10f;
                Vector2 p = s.rt.anchorMin + new Vector2(s.vx * dt, s.vy * dt);
                s.rt.anchorMin = p;
                s.rt.anchorMax = p;
                Color c = s.img.color;
                c.a = 1f - (s.age / s.life);
                s.img.color = c;
                sparks[i] = s;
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
                    ch.timer = Random.Range(0.45f, 0.90f);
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
                cur.y += dt * 0.030f;
                cur.x += dt * p.driftX;
                p.rt.anchorMin = cur;
                p.rt.anchorMax = cur;
                float s = Mathf.Lerp(10f, 22f, t);
                p.rt.sizeDelta = new Vector2(s, s);
                p.img.color = new Color(0.75f, 0.75f, 0.78f, (1f - t) * 0.55f);
                smokes[i] = p;
            }
        }

        private void SpawnSmokePuff(Vector2 origin)
        {
            if (smokes.Count > 55) return;
            GameObject go = new GameObject("SmokePuff", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(dioramaRoot, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = origin;
            rt.anchorMax = origin;
            rt.sizeDelta = new Vector2(10f, 10f);
            Image img = go.GetComponent<Image>();
            img.sprite = smokeSprite;
            img.color = new Color(0.75f, 0.75f, 0.78f, 0.55f);
            img.raycastTarget = false;
            smokes.Add(new SmokePuff { rt = rt, img = img, age = 0f, lifetime = Random.Range(1.3f, 2.0f), driftX = Random.Range(-0.005f, 0.009f) });
        }

        private void UpdateSleepers(float dt)
        {
            sleeperZTimer += dt;
            for (int i = 0; i < sleeperZs.Count; i++)
            {
                if (sleeperZs[i] == null) continue;
                float ph = ((sleeperZTimer + i * 0.8f) % 1.8f) / 1.8f;
                sleeperZs[i].rectTransform.anchoredPosition = new Vector2(Mathf.Sin(ph * Mathf.PI * 2f) * 3.5f, ph * 16f);
                sleeperZs[i].color = new Color(0.14f, 0.10f, 0.08f, Mathf.Sin(ph * Mathf.PI));
                sleeperZs[i].text = ph < 0.33f ? "z" : (ph < 0.66f ? "zZ" : "zZZ");
            }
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
                if (v.animTimer >= 0.22f)
                {
                    v.animTimer = 0f;
                    v.frame = (v.frame + 1) % 2;
                    v.img.sprite = villagerFrames[v.frame];
                }
                villagers[i] = v;
            }
        }

        private void UpdateArmoredPatrol(float dt)
        {
            if (!patrolActive)
            {
                patrolCooldown -= dt;
                if (patrolCooldown <= 0f)
                {
                    patrolActive = true;
                    patrolX = -0.04f;
                    for (int i = 0; i < patrolSquad.Count; i++) patrolSquad[i].rt.gameObject.SetActive(true);
                }
                return;
            }

            patrolX += dt * 0.058f;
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
                s.img.sprite = s.isSpearman ? armoredSpearFrames[patrolFrame] : armoredSwordFrames[patrolFrame];
            }
            if (allExited)
            {
                patrolActive = false;
                patrolCooldown = Random.Range(4f, 7f);
                for (int i = 0; i < patrolSquad.Count; i++) patrolSquad[i].rt.gameObject.SetActive(false);
            }
        }

        private void UpdateBirds(float dt)
        {
            for (int i = 0; i < birds.Count; i++)
            {
                FlyingBird b = birds[i];
                b.x -= b.speed * dt;
                if (b.x < -0.06f)
                {
                    b.x = 1.06f;
                    b.y = Random.Range(0.75f, 0.87f);
                }
                b.rt.anchorMin = new Vector2(b.x, b.y);
                b.rt.anchorMax = new Vector2(b.x, b.y);
                b.animTimer += dt;
                if (b.animTimer >= 0.22f)
                {
                    b.animTimer = 0f;
                    b.frame = (b.frame + 1) % 2;
                    b.img.sprite = birdFrames[b.frame];
                }
                birds[i] = b;
            }
        }

        private void UpdatePeekingKing(float dt)
        {
            if (kingRt == null) return;
            kingTimer = (kingTimer + dt) % 6.5f;
            if (kingTimer < 3.0f)
            {
                kingRt.gameObject.SetActive(true);
                float lookX = (kingTimer > 0.9f && kingTimer < 1.9f) ? -1f : 1f;
                kingRt.localScale = new Vector3(lookX, 1f, 1f);
                float bob = Mathf.Sin(kingTimer * 3f) * 2f;
                kingRt.anchoredPosition = new Vector2(0f, bob);
            }
            else
            {
                kingRt.gameObject.SetActive(false);
            }
        }

        private void SpawnBuilding(Sprite sp, Vector2 anchor, float size, bool hasChimney, Vector2 chimneyOffset)
        {
            SpawnProp(sp, anchor, size);
            if (hasChimney)
                chimneys.Add(new ChimneyOrigin { anchorPos = anchor + chimneyOffset, timer = Random.Range(0f, 0.6f) });
        }

        private RectTransform SpawnProp(Sprite sp, Vector2 anchor, float size)
        {
            GameObject go = new GameObject("DioramaProp", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(dioramaRoot, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor; rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            Image img = go.GetComponent<Image>();
            img.sprite = sp; img.preserveAspect = true; img.raycastTarget = false;
            return rt;
        }

        private void SpawnTiledRect(Sprite sp, Vector2 minA, Vector2 maxA)
        {
            GameObject go = new GameObject("RoadStrip", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(dioramaRoot, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = minA; rt.anchorMax = maxA;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            Image img = go.GetComponent<Image>();
            img.sprite = sp; img.type = Image.Type.Tiled; img.raycastTarget = false;
        }

        private void BuildAllSprites()
        {
            houseSprite = BuildHouse(new Color32(178, 66, 48, 255), new Color32(226, 212, 184, 255), false);
            hunterHutSprite = BuildHouse(new Color32(92, 116, 56, 255), new Color32(138, 88, 48, 255), false);
            berryHutSprite = BuildHouse(new Color32(64, 136, 68, 255), new Color32(174, 134, 88, 255), true);
            forgeSprite = BuildHouse(new Color32(72, 74, 86, 255), new Color32(142, 138, 134, 255), false);
            treeSprite = BuildTree();
            grassSprite = BuildGrassTuft();
            berryBushSprite = BuildBerryBush();
            logSprite = BuildLogPile();
            wellSprite = BuildWell();
            smokeSprite = BuildSmoke();
            sparkSprite = BuildSpark();
            sleeperSprite = BuildSleeper();
            kingSprite = BuildKing();
            fountainFrames = new[] { BuildFountain(0), BuildFountain(1) };
            birdFrames = new[] { BuildBird(0), BuildBird(1) };
            villagerFrames = new[] { BuildPerson(new Color32(68, 122, 178, 255), false, false, false, 0), BuildPerson(new Color32(68, 122, 178, 255), false, false, false, 1) };
            woodcutterFrames = new[] { BuildPerson(new Color32(132, 82, 42, 255), false, false, true, 0), BuildPerson(new Color32(132, 82, 42, 255), false, false, true, 1) };
            gathererFrames = new[] { BuildPerson(new Color32(182, 92, 108, 255), false, false, false, 0), BuildPerson(new Color32(182, 92, 108, 255), false, false, false, 1) };
            blacksmithFrames = new[] { BuildPerson(new Color32(62, 62, 68, 255), false, false, true, 0), BuildPerson(new Color32(62, 62, 68, 255), false, false, true, 1) };
            armoredSwordFrames = new[] { BuildPerson(new Color32(132, 34, 38, 255), true, false, false, 0), BuildPerson(new Color32(132, 34, 38, 255), true, false, false, 1) };
            armoredSpearFrames = new[] { BuildPerson(new Color32(132, 34, 38, 255), false, true, false, 0), BuildPerson(new Color32(132, 34, 38, 255), false, true, false, 1) };
            splasherFrames = new[] { BuildSplasher(0), BuildSplasher(1) };
        }

        private static Sprite BuildHouse(Color32 roof, Color32 wall, bool berries)
        {
            const int s = 24; Color32[] b = new Color32[s * s];
            Color32 o = new Color32(28, 22, 18, 255);
            Rect(b, s, 15, 14, 4, 8, o); Rect(b, s, 16, 15, 2, 6, new Color32(120, 114, 110, 255));
            Rect(b, s, 4, 2, 16, 11, o); Rect(b, s, 5, 3, 14, 9, wall);
            Rect(b, s, 10, 3, 4, 6, o); Rect(b, s, 11, 3, 2, 5, new Color32(114, 72, 38, 255));
            Rect(b, s, 6, 6, 3, 3, new Color32(72, 118, 158, 255));
            Rect(b, s, 15, 6, 3, 3, new Color32(72, 118, 158, 255));
            if (berries) { Rect(b, s, 2, 2, 3, 3, new Color32(212, 46, 72, 255)); Rect(b, s, 19, 2, 3, 3, new Color32(212, 46, 72, 255)); }
            for (int ry = 0; ry < 8; ry++) { int hw = 9 - ry; Rect(b, s, 12 - hw - 1, 13 + ry, hw * 2 + 2, 1, o); Rect(b, s, 12 - hw, 13 + ry, hw * 2, 1, roof); }
            return ToSprite(b, s, s);
        }

        private static Sprite BuildTree()
        {
            const int s = 20; Color32[] b = new Color32[s * s]; Color32 o = new Color32(26, 22, 18, 255);
            Rect(b, s, 8, 1, 4, 7, o); Rect(b, s, 9, 2, 2, 5, new Color32(106, 66, 36, 255));
            for (int y = 6; y < 18; y++) { int hw = Mathf.Max(1, 7 - Mathf.Abs(y - 11)); Rect(b, s, 10 - hw - 1, y, hw * 2 + 2, 1, o); Rect(b, s, 10 - hw, y, hw * 2, 1, y > 12 ? new Color32(76, 152, 68, 255) : new Color32(46, 108, 48, 255)); }
            return ToSprite(b, s, s);
        }

        private static Sprite BuildGrassTuft()
        {
            const int s = 12; Color32[] b = new Color32[s * s];
            Color32 g1 = new Color32(68, 138, 56, 255), g2 = new Color32(102, 174, 74, 255);
            Rect(b, s, 2, 1, 2, 5, g1); Rect(b, s, 5, 1, 2, 7, g2); Rect(b, s, 8, 1, 2, 5, g1);
            return ToSprite(b, s, s);
        }

        private static Sprite BuildBerryBush()
        {
            const int s = 16; Color32[] b = new Color32[s * s];
            Rect(b, s, 2, 2, 12, 8, new Color32(48, 118, 46, 255));
            Rect(b, s, 4, 5, 2, 2, new Color32(218, 42, 62, 255));
            Rect(b, s, 9, 6, 2, 2, new Color32(218, 42, 62, 255));
            Rect(b, s, 7, 3, 2, 2, new Color32(218, 42, 62, 255));
            return ToSprite(b, s, s);
        }

        private static Sprite BuildLogPile()
        {
            const int s = 16; Color32[] b = new Color32[s * s];
            Color32 bark = new Color32(118, 72, 36, 255), cut = new Color32(198, 152, 98, 255);
            Rect(b, s, 2, 2, 12, 4, bark); Rect(b, s, 2, 3, 2, 2, cut);
            Rect(b, s, 4, 6, 10, 4, bark); Rect(b, s, 4, 7, 2, 2, cut);
            return ToSprite(b, s, s);
        }

        private static Sprite BuildFountain(int f)
        {
            const int s = 20; Color32[] b = new Color32[s * s];
            Color32 o = new Color32(28, 28, 32, 255), st = new Color32(174, 178, 186, 255), w = new Color32(72, 164, 232, 255);
            Rect(b, s, 2, 2, 16, 6, o); Rect(b, s, 3, 3, 14, 4, st); Rect(b, s, 4, 5, 12, 2, w);
            Rect(b, s, 8, 5, 4, 9, o); Rect(b, s, 9, 6, 2, 7, st);
            int top = 15 + f;
            Rect(b, s, 9, 13, 2, top - 12, w);
            Rect(b, s, 7, top, 6, 2, new Color32(218, 244, 255, 255));
            Rect(b, s, 6, 12 + f, 2, 2, w); Rect(b, s, 12, 12 + f, 2, 2, w);
            return ToSprite(b, s, s);
        }

        private static Sprite BuildWell()
        {
            const int s = 20; Color32[] b = new Color32[s * s];
            Color32 o = new Color32(28, 24, 20, 255);
            Rect(b, s, 5, 2, 10, 7, o); Rect(b, s, 6, 3, 8, 5, new Color32(158, 160, 168, 255));
            Rect(b, s, 7, 6, 6, 2, new Color32(58, 128, 198, 255));
            Rect(b, s, 6, 8, 2, 6, new Color32(126, 78, 42, 255)); Rect(b, s, 12, 8, 2, 6, new Color32(126, 78, 42, 255));
            for (int ry = 0; ry < 4; ry++) { int hw = 6 - ry; Rect(b, s, 10 - hw, 14 + ry, hw * 2, 1, new Color32(168, 58, 44, 255)); }
            return ToSprite(b, s, s);
        }

        private static Sprite BuildRoadTileSprite()
        {
            const int s = 16; Color32[] b = new Color32[s * s];
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
                b[y * s + x] = (y == 0 || y == s - 1) ? new Color32(138, 116, 84, 235) : ((x + y * 3) % 7 == 0 ? new Color32(158, 134, 98, 230) : new Color32(192, 166, 124, 230));
            return ToSprite(b, s, s);
        }

        private static Sprite BuildSmoke()
        {
            const int s = 12; Color32[] b = new Color32[s * s];
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(5.5f, 5.5f));
                if (d <= 4.8f) b[y * s + x] = new Color32(238, 238, 244, (byte)Mathf.Clamp(220 - d * 32, 40, 220));
            }
            return ToSprite(b, s, s);
        }

        private static Sprite BuildSpark()
        {
            const int s = 6; Color32[] b = new Color32[s * s];
            Rect(b, s, 1, 1, 4, 4, Color.white);
            return ToSprite(b, s, s);
        }

        private static Sprite BuildBird(int f)
        {
            const int s = 14; Color32[] b = new Color32[s * s]; Color32 c = new Color32(36, 36, 42, 255);
            Rect(b, s, 5, 6, 4, 2, c);
            if (f == 0) { Rect(b, s, 2, 8, 4, 2, c); Rect(b, s, 8, 8, 4, 2, c); }
            else { Rect(b, s, 2, 4, 4, 2, c); Rect(b, s, 8, 4, 4, 2, c); }
            return ToSprite(b, s, s);
        }

        private static Sprite BuildKing()
        {
            const int s = 16; Color32[] b = new Color32[s * s];
            Color32 o = new Color32(26, 22, 18, 255), gold = new Color32(246, 198, 46, 255);
            Color32 skin = new Color32(238, 196, 158, 255), robe = new Color32(178, 32, 42, 255);
            // Altın taç
            Rect(b, s, 4, 12, 8, 2, gold); Rect(b, s, 4, 14, 2, 2, gold); Rect(b, s, 7, 14, 2, 2, gold); Rect(b, s, 10, 14, 2, 2, gold);
            // Yüz ve sakal
            Rect(b, s, 5, 8, 6, 4, skin); Rect(b, s, 5, 6, 6, 2, new Color32(226, 226, 232, 255));
            // Kırmızı kral pelerini
            Rect(b, s, 4, 1, 8, 5, o); Rect(b, s, 5, 2, 6, 4, robe); Rect(b, s, 7, 2, 2, 4, gold);
            return ToSprite(b, s, s);
        }

        private static Sprite BuildPerson(Color32 tunic, bool sword, bool spear, bool tool, int frame)
        {
            const int s = 16; Color32[] b = new Color32[s * s];
            Color32 o = new Color32(24, 20, 18, 255), skin = new Color32(236, 194, 156, 255);
            Color32 metal = new Color32(210, 214, 226, 255), wood = new Color32(124, 78, 42, 255);
            bool armored = sword || spear;
            Rect(b, s, 6, 10, 4, 4, o);
            Rect(b, s, 7, 11, 2, 2, armored ? metal : skin);
            Rect(b, s, 5, 5, 6, 5, o);
            Rect(b, s, 6, 6, 4, 3, armored ? metal : tunic);
            if (armored) Rect(b, s, 4, 6, 2, 4, tunic); // Kalkan
            int lo = frame == 0 ? 0 : 1;
            Rect(b, s, 5 + lo, 2, 2, 3, o); Rect(b, s, 9 - lo, 2, 2, 3, o);
            if (sword) { Rect(b, s, 11, 7, 2, 6, metal); Rect(b, s, 10, 6, 4, 1, wood); }
            else if (spear) { Rect(b, s, 12, 2, 1, 11, wood); Rect(b, s, 11, 12, 3, 3, metal); }
            else if (tool) { Rect(b, s, 11, frame == 0 ? 7 : 4, 2, 5, wood); Rect(b, s, 11, frame == 0 ? 11 : 3, 3, 2, metal); }
            return ToSprite(b, s, s);
        }

        private static Sprite BuildSplasher(int frame)
        {
            const int s = 16; Color32[] b = new Color32[s * s];
            Color32 o = new Color32(24, 20, 18, 255), skin = new Color32(236, 194, 156, 255);
            Rect(b, s, 6, 6, 4, 4, o); Rect(b, s, 7, 7, 2, 2, skin);
            int ay = frame == 0 ? 10 : 7;
            Rect(b, s, 3, ay, 3, 2, skin); Rect(b, s, 10, frame == 0 ? 7 : 10, 3, 2, skin);
            return ToSprite(b, s, s);
        }

        private static Sprite BuildSleeper()
        {
            const int s = 18; Color32[] b = new Color32[s * s]; Color32 o = new Color32(24, 20, 18, 255);
            Rect(b, s, 2, 3, 4, 4, o); Rect(b, s, 3, 4, 2, 2, new Color32(236, 194, 156, 255));
            Rect(b, s, 6, 3, 7, 4, o); Rect(b, s, 7, 4, 5, 2, new Color32(84, 134, 88, 255));
            Rect(b, s, 13, 3, 3, 2, o);
            return ToSprite(b, s, s);
        }

        private static void Rect(Color32[] buf, int w, int x0, int y0, int rw, int rh, Color32 c)
        {
            for (int y = y0; y < y0 + rh; y++)
            {
                if (y < 0 || y >= w) continue;
                for (int x = x0; x < x0 + rw; x++) { if (x < 0 || x >= w) continue; buf[y * w + x] = c; }
            }
        }

        private static Sprite ToSprite(Color32[] buf, int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point; tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels32(buf); tex.Apply(false);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
        }
    }
}
