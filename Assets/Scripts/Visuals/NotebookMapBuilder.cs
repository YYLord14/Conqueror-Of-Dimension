using System.Collections.Generic;
using UnityEngine;
using TMPro;
using ConquerorOfDimension.Managers;
using ConquerorOfDimension.Simulation;

namespace ConquerorOfDimension.Visuals
{
    public class NotebookMapBuilder : MonoBehaviour
    {
        public static NotebookMapBuilder Instance { get; private set; }

        public const int GridWidth = 76;
        public const int GridHeight = 46;
        public const float TileSize = 0.17f;
        public static readonly Vector2 MapOrigin = new Vector2(-GridWidth * TileSize * 0.5f, -GridHeight * TileSize * 0.5f);

        public WorldGridMap GridMap { get; private set; }

        private readonly Dictionary<string, GameObject> settlementVisuals = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, GameObject> bridgeVisuals = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, GameObject> mapWallVisuals = new Dictionary<string, GameObject>();
        private readonly List<GameObject> shipVisuals = new List<GameObject>();
        private GameObject placementGhostObj;
        private SpriteRenderer placementGhostSr;
        private LineRenderer placementGhostBorder;
        private LineRenderer edgeGhostLine;

        public static void EnsureNotebookMap(GamePhaseManager owner)
        {
            if (owner == null) return;
            if (Instance != null && Instance.GridMap != null) return;

            HideLegacySceneObjects();
            ConfigureNotebookCamera();

            GameObject root = new GameObject("NotebookWorldMap");
            NotebookMapBuilder builder = root.AddComponent<NotebookMapBuilder>();
            Instance = builder;
            builder.BuildAll(owner);
        }

        private static void HideLegacySceneObjects()
        {
            string[] legacyNames =
            {
                "maps", "background", "arkaplan2", "aaharita", "Canvas",
                "ResourcePanel", "EndTurnButton", "Militarybutton",
                "Social", "EconomyPanel", "MilitaryPanel", "SocialPanel", "TabButton"
            };

            for (int i = 0; i < legacyNames.Length; i++)
            {
                GameObject go = GameObject.Find(legacyNames[i]);
                if (go != null) go.SetActive(false);
            }
        }

        private static void ConfigureNotebookCamera()
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            cam.backgroundColor = new Color(0.935f, 0.928f, 0.900f, 1f);
            cam.orthographic = true;
            cam.orthographicSize = 5.7f;
            Vector3 pos = cam.transform.position;
            cam.transform.position = new Vector3(0f, 0f, pos.z);
        }

        private void BuildAll(GamePhaseManager phaseManager)
        {
            GridMap = new WorldGridMap(GridWidth, GridHeight, TileSize, MapOrigin);
            MapPreset preset = RoomSettings.Instance != null ? RoomSettings.Instance.selectedMapPreset : MapPreset.TwinContinents16;

            List<Region> regions = PopulateGridForPreset(preset, GridMap, createRegionGameObjects: true);
            GridMap.BuildAdjacencyGraph();

            BuildSeaAndCoastalHaloLayers();
            BuildPixelRiverLayer();
            BuildRegionMeshesAndBorders(regions);
            BuildPlacementGhost();

            phaseManager.allRegions.Clear();
            phaseManager.allRegions.AddRange(regions);
        }

        public static Texture2D GenerateMapPreviewTexture(MapPreset preset)
        {
            const int scale = 2;
            int texW = GridWidth * scale;
            int texH = GridHeight * scale;

            WorldGridMap tempGrid = new WorldGridMap(GridWidth, GridHeight, TileSize, MapOrigin);
            PopulateGridForPresetStatic(preset, tempGrid, null, createRegionGameObjects: false);

            Texture2D tex = new Texture2D(texW, texH, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color32[] pixels = new Color32[texW * texH];
            Color32 seaCol = new Color32(68, 114, 164, 255);
            Color32 landCol = new Color32(232, 226, 210, 255);
            Color32 riverCol = new Color32(72, 152, 224, 255);
            Color32 borderCol = new Color32(54, 56, 62, 255);

            for (int y = 0; y < GridHeight; y++)
            {
                for (int x = 0; x < GridWidth; x++)
                {
                    TileTerrain t = tempGrid.GetTerrain(x, y);
                    Color32 c = t == TileTerrain.Ocean ? seaCol : (t == TileTerrain.River ? riverCol : landCol);
                    int rIdx = tempGrid.GetRegionIndex(x, y);

                    for (int dy = 0; dy < scale; dy++)
                    {
                        for (int dx = 0; dx < scale; dx++)
                        {
                            Color32 outCol = c;
                            if (rIdx >= 0 && ((dx == 0 && tempGrid.GetRegionIndex(x - 1, y) != rIdx) ||
                                              (dy == 0 && tempGrid.GetRegionIndex(x, y - 1) != rIdx)))
                            {
                                outCol = borderCol;
                            }
                            pixels[(y * scale + dy) * texW + (x * scale + dx)] = outCol;
                        }
                    }
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false);
            return tex;
        }

        private List<Region> PopulateGridForPreset(MapPreset preset, WorldGridMap targetGrid, bool createRegionGameObjects)
        {
            return PopulateGridForPresetStatic(preset, targetGrid, transform, createRegionGameObjects);
        }

        private static List<Region> PopulateGridForPresetStatic(MapPreset preset, WorldGridMap grid, Transform regionParent, bool createRegionGameObjects)
        {
            string[] regionNames;
            switch (preset)
            {
                case MapPreset.HorizontalIsland8:
                    regionNames = GenerateHorizontalIsland8(grid);
                    break;
                case MapPreset.KidneyCrescent12:
                    regionNames = GenerateKidneyCrescent12(grid);
                    break;
                case MapPreset.LargeLAndIslands24:
                    regionNames = GenerateLargeLAndIslands24(grid);
                    break;
                case MapPreset.TutorialIsland2:
                    regionNames = GenerateTutorialIsland2(grid);
                    break;
                case MapPreset.TwinContinents16:
                default:
                    regionNames = GenerateClassicTwinContinents16(grid);
                    break;
            }

            CleanupSmallFragmentsAndSlivers(grid);

            List<Region> regions = new List<Region>(regionNames.Length);
            if (createRegionGameObjects)
            {
                for (int idx = 0; idx < regionNames.Length; idx++)
                {
                    GameObject go = new GameObject($"Region_{idx + 1}");
                    go.transform.SetParent(regionParent, false);

                    Region r = go.AddComponent<Region>();
                    r.regionId = $"R{idx + 1}";
                    r.regionName = regionNames[idx];
                    r.regionIndex = idx;
                    grid.RegisterRegion(idx, r);
                    regions.Add(r);
                }
            }
            return regions;
        }

        // ==================== ÖĞRETİCİ HARİTASI: 2 BÖLGELİ ADA ====================
        private static string[] GenerateTutorialIsland2(WorldGridMap grid)
        {
            for (int y = 6; y < GridHeight - 6; y++)
            {
                for (int x = 14; x < GridWidth - 14; x++)
                {
                    float noise = (Mathf.PerlinNoise(x * 0.12f + 1.7f, y * 0.12f + 4.3f) - 0.5f) * 0.25f;
                    float westLobe = EllipseDist(x, y, 28f, 23f, 15.5f, 12.5f);
                    float eastLobe = EllipseDist(x, y, 48f, 23f, 15.5f, 12.5f);
                    if (Mathf.Min(westLobe, eastLobe) + noise < 1.0f)
                    {
                        grid.SetTerrain(x, y, TileTerrain.Land);
                    }
                }
            }
            SmoothCoastlineProtrusions(grid);

            Vector2[] seeds =
            {
                new Vector2(26f, 23f),
                new Vector2(50f, 23f)
            };
            AssignBySeeds(grid, seeds, 0);

            return new[]
            {
                L.T("Westvale", "Batı Ovası"),
                L.T("Eastcrest", "Doğu Tepesi")
            };
        }

        // ==================== HARİTA 1: 2-4 KİŞİLİK YATAY TEK ADA (8 PARÇA) ====================
        private static string[] GenerateHorizontalIsland8(WorldGridMap grid)
        {
            for (int y = 3; y < GridHeight - 3; y++)
            {
                for (int x = 5; x < GridWidth - 5; x++)
                {
                    float noise = (Mathf.PerlinNoise(x * 0.14f + 2.3f, y * 0.14f + 6.1f) - 0.5f) * 0.34f;
                    float westLobe = EllipseDist(x, y, 24f, 23f, 16.5f, 11.5f);
                    float midWaist = EllipseDist(x, y, 38f, 23f, 13.5f, 10.5f);
                    float eastLobe = EllipseDist(x, y, 52f, 23f, 16.5f, 11.5f);
                    if (Mathf.Min(westLobe, Mathf.Min(midWaist, eastLobe)) + noise < 1.0f)
                    {
                        grid.SetTerrain(x, y, TileTerrain.Land);
                    }
                }
            }
            SmoothCoastlineProtrusions(grid);

            // Orta dikey nehir + batı kolu
            int rx = 38;
            for (int y = 34; y >= 11; y--)
            {
                if (grid.GetTerrain(rx, y) == TileTerrain.Land) grid.SetTerrain(rx, y, TileTerrain.River);
                if (y % 4 == 0) rx = Mathf.Clamp(rx + (y > 23 ? -1 : 1), 35, 41);
                if (grid.GetTerrain(rx, y) == TileTerrain.Land) grid.SetTerrain(rx, y, TileTerrain.River);
            }
            int ry = 23;
            for (int x = 10; x <= 38; x++)
            {
                if (grid.GetTerrain(x, ry) == TileTerrain.Land) grid.SetTerrain(x, ry, TileTerrain.River);
                if (x % 5 == 0) ry = Mathf.Clamp(ry + (x < 24 ? 1 : -1), 20, 26);
            }

            Vector2[] seeds =
            {
                new Vector2(18f, 28f), new Vector2(31f, 28f), new Vector2(45f, 28f), new Vector2(58f, 28f),
                new Vector2(18f, 18f), new Vector2(31f, 18f), new Vector2(45f, 18f), new Vector2(58f, 18f)
            };
            AssignBySeeds(grid, seeds, 0);

            return new[]
            {
                "Westmoor", "Northford", "Silverbank", "Eastcape",
                "Southbay", "Elmwood", "Bridgeport", "Sunhaven"
            };
        }

        // ==================== HARİTA 2: 2-4 KİŞİLİK HİLAL / BÖBREK (12 PARÇA) ====================
        private static string[] GenerateKidneyCrescent12(WorldGridMap grid)
        {
            for (int y = 3; y < GridHeight - 3; y++)
            {
                for (int x = 6; x < GridWidth - 6; x++)
                {
                    float noise = (Mathf.PerlinNoise(x * 0.14f + 8.1f, y * 0.14f + 4.2f) - 0.5f) * 0.30f;
                    float outer = EllipseDist(x, y, 40f, 23f, 27f, 18.5f);
                    float topHorn = EllipseDist(x, y, 50f, 34f, 11f, 6.2f);
                    float botHorn = EllipseDist(x, y, 50f, 12f, 11f, 6.2f);
                    float innerBay = EllipseDist(x, y, 51f, 23f, 17f, 9.5f);

                    bool insideOuter = Mathf.Min(outer, Mathf.Min(topHorn, botHorn)) + noise < 1.0f;
                    if (insideOuter && innerBay + noise * 0.4f > 0.92f)
                    {
                        grid.SetTerrain(x, y, TileTerrain.Land);
                    }
                }
            }
            SmoothCoastlineProtrusions(grid);

            // İç koya dökülen yatay ve dikey kollar
            int ry = 23;
            for (int x = 14; x <= 36; x++)
            {
                if (grid.GetTerrain(x, ry) == TileTerrain.Land) grid.SetTerrain(x, ry, TileTerrain.River);
                if (x % 5 == 0) ry = Mathf.Clamp(ry + (x < 24 ? 1 : -1), 20, 26);
            }

            Vector2[] seeds =
            {
                new Vector2(52f, 35f), new Vector2(41f, 36f), new Vector2(30f, 35f), new Vector2(21f, 30f),
                new Vector2(18f, 24f), new Vector2(28f, 26f),
                new Vector2(18f, 19f), new Vector2(28f, 18f),
                new Vector2(21f, 14f), new Vector2(30f, 10f), new Vector2(41f, 10f), new Vector2(52f, 11f)
            };
            AssignBySeeds(grid, seeds, 0);

            return new[]
            {
                "Northhorn", "Crescent Peak", "Higharch", "Westbend",
                "Moonridge", "Inner Harbor", "Deepvale", "Baywatch",
                "Southbend", "Lowarch", "Coralcliff", "Southhorn"
            };
        }

        // ==================== HARİTA 3: 4-8 KİŞİLİK İKİ KITA + ORTA ADA (16 PARÇA) ====================
        private static string[] GenerateClassicTwinContinents16(WorldGridMap grid)
        {
            for (int y = 2; y < GridHeight - 2; y++)
            {
                for (int x = 2; x < GridWidth - 2; x++)
                {
                    float n = (Mathf.PerlinNoise(x * 0.14f + 5.1f, y * 0.14f + 2.9f) - 0.5f) * 0.38f;
                    float detail = (Mathf.PerlinNoise(x * 0.28f + 11.4f, y * 0.28f + 7.2f) - 0.5f) * 0.18f;
                    float noise = n + detail;

                    float wMain = EllipseDist(x, y, 17.5f, 22.5f, 13.5f, 17.5f);
                    float wNorth = EllipseDist(x, y, 22.5f, 34.5f, 9.2f, 6.8f);
                    float wMidPen = EllipseDist(x, y, 24.5f, 23.0f, 8.2f, 5.2f);
                    float wSouth = EllipseDist(x, y, 19.5f, 10.0f, 10.5f, 7.2f);
                    float wWestBay = EllipseDist(x, y, 6.5f, 23.0f, 4.5f, 4.0f);
                    bool inWest = Mathf.Min(Mathf.Min(wMain, wNorth), Mathf.Min(wMidPen, wSouth)) + noise < 1.0f;
                    if (wWestBay < 0.72f) inWest = false;

                    float eMain = EllipseDist(x, y, 57.0f, 22.5f, 9.8f, 14.5f);
                    float eNorth = EllipseDist(x, y, 55.0f, 33.5f, 8.8f, 5.5f);
                    float eSouth = EllipseDist(x, y, 58.0f, 11.0f, 9.2f, 5.5f);
                    bool inEast = Mathf.Min(eMain, Mathf.Min(eNorth, eSouth)) + noise < 1.0f;

                    float isl = EllipseDist(x, y, 38.0f, 22.5f, 3.3f, 5.2f);
                    bool inIsland = isl + noise * 0.7f < 1.0f;

                    if (inWest || inEast || inIsland) grid.SetTerrain(x, y, TileTerrain.Land);
                }
            }

            for (int y = 0; y < GridHeight; y++)
            {
                for (int x = 33; x <= 34; x++) grid.SetTerrain(x, y, TileTerrain.Ocean);
                for (int x = 42; x <= 43; x++) grid.SetTerrain(x, y, TileTerrain.Ocean);
            }

            SmoothCoastlineProtrusions(grid);
            CarveHorizontalAndVerticalRivers(grid);

            Vector2[] westSeeds =
            {
                new Vector2(11f, 34f), new Vector2(23f, 35f), new Vector2(12f, 27f), new Vector2(24f, 26f),
                new Vector2(12f, 16f), new Vector2(23f, 16f), new Vector2(14f, 8f),  new Vector2(23f, 9f)
            };
            Vector2[] eastSeeds =
            {
                new Vector2(51f, 32f), new Vector2(62f, 33f), new Vector2(50f, 22f), new Vector2(63f, 24f),
                new Vector2(51f, 12f), new Vector2(62f, 15f), new Vector2(59f, 8f)
            };

            for (int y = 0; y < GridHeight; y++)
            {
                for (int x = 0; x < GridWidth; x++)
                {
                    if (grid.GetTerrain(x, y) != TileTerrain.Land) continue;
                    float warp = (Mathf.PerlinNoise(x * 0.16f + 3.1f, y * 0.16f + 8.7f) - 0.5f) * 2.2f;
                    if (x <= 33) grid.SetRegionIndex(x, y, PickNearestSeed(x, y, westSeeds, warp));
                    else if (x >= 35 && x <= 41) grid.SetRegionIndex(x, y, 8);
                    else if (x >= 44) grid.SetRegionIndex(x, y, 9 + PickNearestSeed(x, y, eastSeeds, warp));
                }
            }

            return new[]
            {
                "Northreach", "Highcrest", "Westvale", "Riverwatch",
                "Ashford", "Ironbay", "Oakhaven", "Southmarch",
                "Central Isle",
                "Frostpeak", "Dawncliff", "Stonebrook", "Midplain",
                "Westport", "Greenmarsh", "Duskshore"
            };
        }

        // ==================== HARİTA 4: BÜYÜK L KITASI + ÜST ADA + 2 KÜÇÜK ADA (24 PARÇA) ====================
        private static string[] GenerateLargeLAndIslands24(WorldGridMap grid)
        {
            for (int y = 2; y < GridHeight - 2; y++)
            {
                for (int x = 2; x < GridWidth - 2; x++)
                {
                    float noise = (Mathf.PerlinNoise(x * 0.14f + 4.4f, y * 0.14f + 9.2f) - 0.5f) * 0.30f;

                    // 1) Sağ üstten sağ alta, oradan sol alta dönen büyük L kıtası
                    float lRightArm = EllipseDist(x, y, 60.5f, 23.0f, 11.5f, 19.5f);
                    float lBottomArm = EllipseDist(x, y, 36.5f, 10.0f, 31.5f, 7.2f);
                    float lWestTip = EllipseDist(x, y, 11.0f, 10.5f, 7.5f, 6.2f);
                    bool inBigL = Mathf.Min(lRightArm, Mathf.Min(lBottomArm, lWestTip)) + noise < 1.0f;

                    // 2) Sol üst & orta üst ada
                    float uMain = EllipseDist(x, y, 20.5f, 34.5f, 15.0f, 7.6f);
                    bool inUpperIsle = uMain + noise < 1.0f;

                    // 3) 2 adet küçük ada
                    float smallA = EllipseDist(x, y, 42.5f, 34.5f, 3.8f, 4.4f);
                    float smallB = EllipseDist(x, y, 27.5f, 22.0f, 4.2f, 3.2f);
                    bool inSmallA = smallA + noise * 0.5f < 1.0f;
                    bool inSmallB = smallB + noise * 0.5f < 1.0f;

                    if (inBigL || inUpperIsle || inSmallA || inSmallB)
                    {
                        grid.SetTerrain(x, y, TileTerrain.Land);
                    }
                }
            }

            // Adalar arası net deniz kanalları
            for (int y = 0; y < GridHeight; y++)
            {
                for (int x = 36; x <= 37; x++) if (y >= 26) grid.SetTerrain(x, y, TileTerrain.Ocean);
                for (int x = 47; x <= 48; x++) if (y >= 20) grid.SetTerrain(x, y, TileTerrain.Ocean);
            }
            for (int x = 0; x < GridWidth; x++)
            {
                if (x <= 48)
                {
                    for (int y = 17; y <= 18; y++) grid.SetTerrain(x, y, TileTerrain.Ocean);
                    for (int y = 26; y <= 27; y++) grid.SetTerrain(x, y, TileTerrain.Ocean);
                }
            }

            SmoothCoastlineProtrusions(grid);

            // Büyük L dikey nehri + alt yatay nehri + Üst ada nehri
            int lrx = 60;
            for (int y = 40; y >= 15; y--)
            {
                if (grid.GetTerrain(lrx, y) == TileTerrain.Land) grid.SetTerrain(lrx, y, TileTerrain.River);
                if (y % 5 == 0) lrx = Mathf.Clamp(lrx + (y > 27 ? -1 : 1), 57, 63);
            }
            int lry = 10;
            for (int x = 8; x <= 52; x++)
            {
                if (grid.GetTerrain(x, lry) == TileTerrain.Land) grid.SetTerrain(x, lry, TileTerrain.River);
                if (x % 6 == 0) lry = Mathf.Clamp(lry + (x < 30 ? 1 : -1), 8, 12);
            }
            int ury = 34;
            for (int x = 7; x <= 34; x++)
            {
                if (grid.GetTerrain(x, ury) == TileTerrain.Land) grid.SetTerrain(x, ury, TileTerrain.River);
                if (x % 5 == 0) ury = Mathf.Clamp(ury + (x < 20 ? 1 : -1), 32, 36);
            }

            // 14 Büyük L bölgesi (0..13) + 8 Üst Ada bölgesi (14..21) + 2 Küçük Ada (22, 23) = 24 Bölge
            Vector2[] lSeeds =
            {
                new Vector2(54f, 38f), new Vector2(66f, 38f),
                new Vector2(54f, 30f), new Vector2(66f, 30f),
                new Vector2(54f, 22f), new Vector2(66f, 22f),
                new Vector2(53f, 13f), new Vector2(65f, 14f), new Vector2(64f, 6f),
                new Vector2(39f, 14f), new Vector2(39f, 7f),
                new Vector2(25f, 13f), new Vector2(25f, 7f),
                new Vector2(12f, 10f)
            };

            Vector2[] upperSeeds =
            {
                new Vector2(10f, 38f), new Vector2(18f, 39f), new Vector2(26f, 39f), new Vector2(33f, 38f),
                new Vector2(10f, 30f), new Vector2(18f, 30f), new Vector2(26f, 30f), new Vector2(33f, 30f)
            };

            for (int y = 0; y < GridHeight; y++)
            {
                for (int x = 0; x < GridWidth; x++)
                {
                    if (grid.GetTerrain(x, y) != TileTerrain.Land) continue;
                    float warp = (Mathf.PerlinNoise(x * 0.16f + 2.1f, y * 0.16f + 7.4f) - 0.5f) * 1.8f;

                    if (x >= 38 && x <= 46 && y >= 28)
                    {
                        grid.SetRegionIndex(x, y, 22); // Küçük Ada 1
                    }
                    else if (x >= 20 && x <= 35 && y >= 19 && y <= 25)
                    {
                        grid.SetRegionIndex(x, y, 23); // Küçük Ada 2
                    }
                    else if (x <= 36 && y >= 27)
                    {
                        grid.SetRegionIndex(x, y, 14 + PickNearestSeed(x, y, upperSeeds, warp)); // 14..21
                    }
                    else
                    {
                        grid.SetRegionIndex(x, y, PickNearestSeed(x, y, lSeeds, warp)); // 0..13
                    }
                }
            }

            return new[]
            {
                "Crownspire", "Goldridge", "Highwall", "Redcliff",
                "Midwatch", "Eastmoor", "Cornerhold", "Sunport", "Southpeak",
                "Lumbervale", "Lowmarsh", "Grainfield", "Stonecoast", "Westtip",
                "Frostbay", "Northwood", "Oakridge", "Windcliff",
                "Westloch", "Clearwater", "Pinehaven", "Eastreach",
                "Twinrock Isle", "Baywatch Isle"
            };
        }

        private static void AssignBySeeds(WorldGridMap grid, Vector2[] seeds, int baseOffset)
        {
            for (int y = 0; y < GridHeight; y++)
            {
                for (int x = 0; x < GridWidth; x++)
                {
                    if (grid.GetTerrain(x, y) != TileTerrain.Land) continue;
                    float warp = (Mathf.PerlinNoise(x * 0.16f + 3.1f, y * 0.16f + 8.7f) - 0.5f) * 2.0f;
                    grid.SetRegionIndex(x, y, baseOffset + PickNearestSeed(x, y, seeds, warp));
                }
            }
        }

        private static void SmoothCoastlineProtrusions(WorldGridMap grid)
        {
            for (int pass = 0; pass < 3; pass++)
            {
                List<Vector2Int> toOcean = new List<Vector2Int>();
                for (int y = 1; y < GridHeight - 1; y++)
                {
                    for (int x = 1; x < GridWidth - 1; x++)
                    {
                        if (grid.GetTerrain(x, y) != TileTerrain.Land) continue;
                        int landNeighbors = CountOrthogonalTerrain(grid, x, y, TileTerrain.Land);
                        if (landNeighbors <= 1) toOcean.Add(new Vector2Int(x, y));
                    }
                }
                for (int i = 0; i < toOcean.Count; i++)
                {
                    grid.SetTerrain(toOcean[i].x, toOcean[i].y, TileTerrain.Ocean);
                }
            }
        }

        private static int CountOrthogonalTerrain(WorldGridMap grid, int x, int y, TileTerrain t)
        {
            int c = 0;
            if (grid.GetTerrain(x + 1, y) == t) c++;
            if (grid.GetTerrain(x - 1, y) == t) c++;
            if (grid.GetTerrain(x, y + 1) == t) c++;
            if (grid.GetTerrain(x, y - 1) == t) c++;
            return c;
        }

        private static float EllipseDist(float x, float y, float cx, float cy, float rx, float ry)
        {
            float dx = (x - cx) / rx;
            float dy = (y - cy) / ry;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static void CarveHorizontalAndVerticalRivers(WorldGridMap grid)
        {
            int ry = 22;
            for (int x = 4; x <= 32; x++)
            {
                if (grid.GetTerrain(x, ry) == TileTerrain.Land) grid.SetTerrain(x, ry, TileTerrain.River);
                int nextRy = ry;
                if (x % 5 == 0) nextRy += (x < 18 ? 1 : -1);
                else if (x % 7 == 0) nextRy -= 1;
                nextRy = Mathf.Clamp(nextRy, 18, 26);

                if (nextRy != ry)
                {
                    if (grid.GetTerrain(x, nextRy) == TileTerrain.Land) grid.SetTerrain(x, nextRy, TileTerrain.River);
                    ry = nextRy;
                }
            }

            int rx = 57;
            for (int y = 40; y >= 5; y--)
            {
                if (grid.GetTerrain(rx, y) == TileTerrain.Land) grid.SetTerrain(rx, y, TileTerrain.River);
                int nextRx = rx;
                if (y % 4 == 0) nextRx += (y > 22 ? -1 : 1);
                else if (y % 6 == 0) nextRx += 1;
                nextRx = Mathf.Clamp(nextRx, 53, 61);

                if (nextRx != rx)
                {
                    if (grid.GetTerrain(nextRx, y) == TileTerrain.Land) grid.SetTerrain(nextRx, y, TileTerrain.River);
                    rx = nextRx;
                }
            }
        }

        private static void CleanupSmallFragmentsAndSlivers(WorldGridMap grid)
        {
            int[] dx = { 1, -1, 0, 0 };
            int[] dy = { 0, 0, 1, -1 };

            for (int pass = 0; pass < 3; pass++)
            {
                List<(int x, int y, int newReg)> changes = new List<(int, int, int)>();
                for (int y = 1; y < GridHeight - 1; y++)
                {
                    for (int x = 1; x < GridWidth - 1; x++)
                    {
                        int reg = grid.GetRegionIndex(x, y);
                        if (reg < 0) continue;

                        int sameCount = 0;
                        Dictionary<int, int> neighborCounts = null;
                        for (int d = 0; d < 4; d++)
                        {
                            int nReg = grid.GetRegionIndex(x + dx[d], y + dy[d]);
                            if (nReg == reg) sameCount++;
                            else if (nReg >= 0)
                            {
                                if (neighborCounts == null) neighborCounts = new Dictionary<int, int>();
                                neighborCounts[nReg] = neighborCounts.ContainsKey(nReg) ? neighborCounts[nReg] + 1 : 1;
                            }
                        }

                        if (sameCount <= 1 && neighborCounts != null)
                        {
                            int bestReg = -1;
                            int bestCnt = 0;
                            foreach (var kvp in neighborCounts)
                            {
                                if (kvp.Value > bestCnt) { bestCnt = kvp.Value; bestReg = kvp.Key; }
                            }
                            if (bestReg >= 0 && bestCnt >= 2)
                            {
                                changes.Add((x, y, bestReg));
                            }
                        }
                    }
                }

                for (int i = 0; i < changes.Count; i++)
                {
                    grid.SetRegionIndex(changes[i].x, changes[i].y, changes[i].newReg);
                }
            }

            for (int pass = 0; pass < 2; pass++)
            {
                bool[,] visited = new bool[GridWidth, GridHeight];

                for (int y = 0; y < GridHeight; y++)
                {
                    for (int x = 0; x < GridWidth; x++)
                    {
                        int reg = grid.GetRegionIndex(x, y);
                        if (reg < 0 || visited[x, y]) continue;

                        List<Vector2Int> component = new List<Vector2Int>();
                        Queue<Vector2Int> q = new Queue<Vector2Int>();
                        q.Enqueue(new Vector2Int(x, y));
                        visited[x, y] = true;

                        while (q.Count > 0)
                        {
                            Vector2Int cur = q.Dequeue();
                            component.Add(cur);
                            for (int d = 0; d < 4; d++)
                            {
                                int nx = cur.x + dx[d];
                                int ny = cur.y + dy[d];
                                if (!grid.InBounds(nx, ny) || visited[nx, ny]) continue;
                                if (grid.GetRegionIndex(nx, ny) == reg)
                                {
                                    visited[nx, ny] = true;
                                    q.Enqueue(new Vector2Int(nx, ny));
                                }
                            }
                        }

                        if (!ComponentHasAtLeast3x2Block(grid, component, reg))
                        {
                            int neighborReg = FindDominantNeighborRegion(grid, component, reg);
                            for (int i = 0; i < component.Count; i++)
                            {
                                if (neighborReg >= 0)
                                {
                                    grid.SetRegionIndex(component[i].x, component[i].y, neighborReg);
                                }
                                else
                                {
                                    grid.SetRegionIndex(component[i].x, component[i].y, -1);
                                    grid.SetTerrain(component[i].x, component[i].y, TileTerrain.Ocean);
                                }
                            }
                        }
                    }
                }
            }
        }

        private static bool ComponentHasAtLeast3x2Block(WorldGridMap grid, List<Vector2Int> component, int reg)
        {
            if (component.Count < 6) return false;
            for (int i = 0; i < component.Count; i++)
            {
                int bx = component[i].x;
                int by = component[i].y;
                if (IsRectOfRegion(grid, bx, by, 3, 2, reg) || IsRectOfRegion(grid, bx, by, 2, 3, reg))
                    return true;
            }
            return false;
        }

        private static bool IsRectOfRegion(WorldGridMap grid, int ox, int oy, int w, int h, int reg)
        {
            for (int dy = 0; dy < h; dy++)
            {
                for (int dx = 0; dx < w; dx++)
                {
                    if (grid.GetRegionIndex(ox + dx, oy + dy) != reg) return false;
                }
            }
            return true;
        }

        private static int FindDominantNeighborRegion(WorldGridMap grid, List<Vector2Int> component, int selfReg)
        {
            int[] dx = { 1, -1, 0, 0 };
            int[] dy = { 0, 0, 1, -1 };
            Dictionary<int, int> counts = new Dictionary<int, int>();

            for (int i = 0; i < component.Count; i++)
            {
                for (int d = 0; d < 4; d++)
                {
                    int nr = grid.GetRegionIndex(component[i].x + dx[d], component[i].y + dy[d]);
                    if (nr >= 0 && nr != selfReg)
                    {
                        counts[nr] = counts.ContainsKey(nr) ? counts[nr] + 1 : 1;
                    }
                }
            }

            int best = -1;
            int bestCount = 0;
            foreach (var kvp in counts)
            {
                if (kvp.Value > bestCount) { bestCount = kvp.Value; best = kvp.Key; }
            }
            return best;
        }

        private static int PickNearestSeed(int x, int y, Vector2[] seeds, float warp)
        {
            int bestIdx = 0;
            float bestDist = float.MaxValue;
            for (int i = 0; i < seeds.Length; i++)
            {
                float d = Vector2.Distance(new Vector2(x, y), seeds[i]) + (i % 2 == 0 ? warp : -warp);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestIdx = i;
                }
            }
            return bestIdx;
        }

        private void BuildSeaAndCoastalHaloLayers()
        {
            // 1. Derin Deniz + Tüm Ekran Kareli Izgarası (Referans görseldeki gibi)
            GameObject oceanGo = new GameObject("DeepSeaGridBackground");
            oceanGo.transform.SetParent(transform, false);
            oceanGo.transform.position = new Vector3(0f, 0f, 5f);

            MeshFilter mf = oceanGo.AddComponent<MeshFilter>();
            MeshRenderer mr = oceanGo.AddComponent<MeshRenderer>();

            // Harita gridiyle birebir hizalanmış geniş okyanus zemini
            int pad = 28;
            float x0 = MapOrigin.x - pad * TileSize;
            float y0 = MapOrigin.y - pad * TileSize;
            float x1 = MapOrigin.x + (GridWidth + pad) * TileSize;
            float y1 = MapOrigin.y + (GridHeight + pad) * TileSize;
            float uCount = GridWidth + pad * 2;
            float vCount = GridHeight + pad * 2;

            Mesh mesh = new Mesh();
            mesh.vertices = new[] { new Vector3(x0, y0, 0f), new Vector3(x1, y0, 0f), new Vector3(x1, y1, 0f), new Vector3(x0, y1, 0f) };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(uCount, 0f), new Vector2(uCount, vCount), new Vector2(0f, vCount) };
            mesh.RecalculateNormals();
            mf.sharedMesh = mesh;

            Material deepMat = new Material(Shader.Find("Unlit/Texture") ?? Shader.Find("Sprites/Default"));
            deepMat.mainTexture = NotebookTextureGenerator.GetDeepSeaTexture();
            mr.sharedMaterial = deepMat;
            mr.sortingOrder = -20;

            // 2. Kıyı Sığ Su Halesi (Karaya <= 2 kare mesafedeki deniz kareleri açık mavi)
            GameObject haloGo = new GameObject("ShallowCoastHalo");
            haloGo.transform.SetParent(transform, false);

            MeshFilter hmf = haloGo.AddComponent<MeshFilter>();
            MeshRenderer hmr = haloGo.AddComponent<MeshRenderer>();
            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            for (int y = 0; y < GridHeight; y++)
            {
                for (int x = 0; x < GridWidth; x++)
                {
                    if (GridMap.GetTerrain(x, y) != TileTerrain.Ocean) continue;
                    if (IsNearLand(x, y, 2))
                    {
                        AddTileAlignedQuad(verts, uvs, tris, x, y, 0f, 2f);
                    }
                }
            }

            Mesh haloMesh = new Mesh();
            haloMesh.vertices = verts.ToArray();
            haloMesh.uv = uvs.ToArray();
            haloMesh.triangles = tris.ToArray();
            haloMesh.RecalculateNormals();
            hmf.sharedMesh = haloMesh;

            Material shallowMat = new Material(Shader.Find("Unlit/Texture") ?? Shader.Find("Sprites/Default"));
            shallowMat.mainTexture = NotebookTextureGenerator.GetShallowSeaTexture();
            hmr.sharedMaterial = shallowMat;
            hmr.sortingOrder = -10;
        }

        private bool IsNearLand(int gx, int gy, int radius)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    if (dx * dx + dy * dy > radius * radius + 1) continue;
                    if (GridMap.GetTerrain(gx + dx, gy + dy) == TileTerrain.Land) return true;
                }
            }
            return false;
        }

        private void BuildPixelRiverLayer()
        {
            GameObject riverGo = new GameObject("PixelRivers");
            riverGo.transform.SetParent(transform, false);

            MeshFilter mf = riverGo.AddComponent<MeshFilter>();
            MeshRenderer mr = riverGo.AddComponent<MeshRenderer>();

            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            for (int y = 0; y < GridHeight; y++)
            {
                for (int x = 0; x < GridWidth; x++)
                {
                    if (GridMap.GetTerrain(x, y) != TileTerrain.River) continue;
                    AddTileAlignedQuad(verts, uvs, tris, x, y, 0f, -0.02f);
                }
            }

            Mesh m = new Mesh();
            m.vertices = verts.ToArray();
            m.uv = uvs.ToArray();
            m.triangles = tris.ToArray();
            m.RecalculateNormals();
            mf.sharedMesh = m;

            Material mat = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Texture"));
            mat.mainTexture = NotebookTextureGenerator.GetCrayonRiverTexture();
            mr.sharedMaterial = mat;
            mr.sortingOrder = 1;
        }

        private void BuildRegionMeshesAndBorders(List<Region> regions)
        {
            Shader paperShader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Texture");
            Texture2D paperTex = NotebookTextureGenerator.GetNotebookPaperTexture();
            Shader lineShader = Shader.Find("Sprites/Default");

            for (int idx = 0; idx < regions.Count; idx++)
            {
                Region reg = regions[idx];
                List<Vector2Int> cells = new List<Vector2Int>();

                for (int y = 0; y < GridHeight; y++)
                {
                    for (int x = 0; x < GridWidth; x++)
                    {
                        if (GridMap.GetRegionIndex(x, y) == idx)
                        {
                            cells.Add(new Vector2Int(x, y));
                        }
                    }
                }

                if (cells.Count == 0) continue;

                MeshFilter mf = reg.gameObject.AddComponent<MeshFilter>();
                MeshRenderer mr = reg.gameObject.AddComponent<MeshRenderer>();
                List<Vector3> verts = new List<Vector3>();
                List<Vector2> uvs = new List<Vector2>();
                List<int> tris = new List<int>();
                Vector2 centroid = Vector2.zero;

                for (int i = 0; i < cells.Count; i++)
                {
                    Vector2Int c = cells[i];
                    AddTileAlignedQuad(verts, uvs, tris, c.x, c.y, 0f, 0f);
                    Vector3 center = GridMap.GridCellCenterToWorld(c.x, c.y);
                    centroid += new Vector2(center.x, center.y);
                }
                centroid /= cells.Count;

                Mesh landMesh = new Mesh();
                landMesh.vertices = verts.ToArray();
                landMesh.uv = uvs.ToArray();
                landMesh.triangles = tris.ToArray();
                landMesh.RecalculateNormals();
                mf.sharedMesh = landMesh;

                Material landMat = new Material(paperShader);
                landMat.mainTexture = paperTex;
                landMat.color = Color.white;
                mr.sharedMaterial = landMat;
                mr.sortingOrder = 0;

                List<LineRenderer> borderRenderers = new List<LineRenderer>();
                List<Region.BorderSegmentBinding> segmentBindings = new List<Region.BorderSegmentBinding>();
                BuildNeighborAwareRegionBorders(idx, cells, reg.transform, lineShader, borderRenderers, segmentBindings);

                GameObject labelGo = new GameObject("MapLabel");
                labelGo.transform.SetParent(reg.transform, false);
                labelGo.transform.position = new Vector3(centroid.x, centroid.y, -0.1f);

                TextMeshPro tmp = labelGo.AddComponent<TextMeshPro>();
                tmp.fontSize = idx == 8 ? 1.65f : 1.95f;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = new Color(0.15f, 0.15f, 0.17f, 0.88f);
                tmp.enableWordWrapping = true;
                tmp.rectTransform.sizeDelta = new Vector2(1.4f, 0.85f);
                tmp.sortingOrder = 5;

                reg.BindBorderVisuals(mr, borderRenderers, tmp, segmentBindings);
            }
        }

        private void BuildNeighborAwareRegionBorders(
            int regionIdx,
            List<Vector2Int> cells,
            Transform parent,
            Shader lineShader,
            List<LineRenderer> outRenderers,
            List<Region.BorderSegmentBinding> outBindings)
        {
            if (GridMap == null || cells == null || cells.Count == 0) return;

            // Kenarları komşu bölge indeksine göre grupla: -1 = deniz/harita dışı, >= 0 = komşu bölge
            var edgesByNeighbor = new Dictionary<int, List<(Vector3 a, Vector3 b)>>();
            float ts = TileSize;
            float inset = 0.018f;
            Vector2 org = MapOrigin;

            void AddSeg(int neighborIdx, Vector3 a, Vector3 b)
            {
                if (!edgesByNeighbor.TryGetValue(neighborIdx, out var list))
                {
                    list = new List<(Vector3 a, Vector3 b)>();
                    edgesByNeighbor[neighborIdx] = list;
                }
                list.Add((a, b));
            }

            int GetRegionAtSafe(int gx, int gy)
            {
                return GridMap.GetRegionIndex(gx, gy);
            }

            for (int i = 0; i < cells.Count; i++)
            {
                int x = cells[i].x;
                int y = cells[i].y;
                float x0 = org.x + x * ts;
                float y0 = org.y + y * ts;
                float x1 = x0 + ts;
                float y1 = y0 + ts;

                int nSouth = GetRegionAtSafe(x, y - 1);
                if (nSouth != regionIdx)
                    AddSeg(nSouth, new Vector3(x0, y0 + inset, -0.05f), new Vector3(x1, y0 + inset, -0.05f));

                int nNorth = GetRegionAtSafe(x, y + 1);
                if (nNorth != regionIdx)
                    AddSeg(nNorth, new Vector3(x0, y1 - inset, -0.05f), new Vector3(x1, y1 - inset, -0.05f));

                int nWest = GetRegionAtSafe(x - 1, y);
                if (nWest != regionIdx)
                    AddSeg(nWest, new Vector3(x0 + inset, y0, -0.05f), new Vector3(x0 + inset, y1, -0.05f));

                int nEast = GetRegionAtSafe(x + 1, y);
                if (nEast != regionIdx)
                    AddSeg(nEast, new Vector3(x1 - inset, y0, -0.05f), new Vector3(x1 - inset, y1, -0.05f));
            }

            Color ink = new Color(0.13f, 0.13f, 0.14f, 1f);
            int segCounter = 0;
            foreach (var kvp in edgesByNeighbor)
            {
                int neighborIdx = kvp.Key;
                List<(Vector3 a, Vector3 b)> segs = kvp.Value;
                for (int s = 0; s < segs.Count; s++)
                {
                    GameObject borderGo = new GameObject($"Border_{neighborIdx}_{segCounter++}");
                    borderGo.transform.SetParent(parent, false);
                    LineRenderer lr = borderGo.AddComponent<LineRenderer>();
                    lr.useWorldSpace = true;
                    lr.loop = false;
                    lr.positionCount = 2;
                    lr.startWidth = 0.032f;
                    lr.endWidth = 0.032f;
                    lr.numCapVertices = 1;
                    lr.sortingOrder = 4;
                    lr.material = new Material(lineShader);
                    lr.startColor = ink;
                    lr.endColor = ink;
                    lr.SetPosition(0, segs[s].a);
                    lr.SetPosition(1, segs[s].b);

                    outRenderers.Add(lr);
                    outBindings.Add(new Region.BorderSegmentBinding
                    {
                        line = lr,
                        neighborRegionIndex = neighborIdx
                    });
                }
            }
        }

        private void AddTileAlignedQuad(List<Vector3> verts, List<Vector2> uvs, List<int> tris, int gx, int gy, float inset, float z)
        {
            float x0 = MapOrigin.x + gx * TileSize + inset;
            float y0 = MapOrigin.y + gy * TileSize + inset;
            float x1 = MapOrigin.x + (gx + 1) * TileSize - inset;
            float y1 = MapOrigin.y + (gy + 1) * TileSize - inset;

            int vStart = verts.Count;
            verts.Add(new Vector3(x0, y0, z));
            verts.Add(new Vector3(x1, y0, z));
            verts.Add(new Vector3(x1, y1, z));
            verts.Add(new Vector3(x0, y1, z));

            // 1x1 UV = 1 harita karesi (bütün kareler birebir örtüşür!)
            uvs.Add(new Vector2(gx, gy));
            uvs.Add(new Vector2(gx + 1, gy));
            uvs.Add(new Vector2(gx + 1, gy + 1));
            uvs.Add(new Vector2(gx, gy + 1));

            tris.Add(vStart + 0);
            tris.Add(vStart + 2);
            tris.Add(vStart + 1);
            tris.Add(vStart + 0);
            tris.Add(vStart + 3);
            tris.Add(vStart + 2);
        }

        private List<List<Vector2>> TraceRegionPerimeterLoops(int regionIdx, float inset)
        {
            Dictionary<Vector2Int, List<Vector2Int>> outgoing = new Dictionary<Vector2Int, List<Vector2Int>>();

            for (int y = 0; y < GridHeight; y++)
            {
                for (int x = 0; x < GridWidth; x++)
                {
                    if (GridMap.GetRegionIndex(x, y) != regionIdx) continue;

                    if (GridMap.GetRegionIndex(x, y - 1) != regionIdx) AddEdge(outgoing, new Vector2Int(x, y), new Vector2Int(x + 1, y));
                    if (GridMap.GetRegionIndex(x + 1, y) != regionIdx) AddEdge(outgoing, new Vector2Int(x + 1, y), new Vector2Int(x + 1, y + 1));
                    if (GridMap.GetRegionIndex(x, y + 1) != regionIdx) AddEdge(outgoing, new Vector2Int(x + 1, y + 1), new Vector2Int(x, y + 1));
                    if (GridMap.GetRegionIndex(x - 1, y) != regionIdx) AddEdge(outgoing, new Vector2Int(x, y + 1), new Vector2Int(x, y));
                }
            }

            List<List<Vector2>> loops = new List<List<Vector2>>();
            while (outgoing.Count > 0)
            {
                Vector2Int start = default;
                foreach (var k in outgoing.Keys) { start = k; break; }

                List<Vector2Int> gridLoop = new List<Vector2Int>();
                Vector2Int curr = start;
                int safety = 0;

                while (safety < 3000)
                {
                    safety++;
                    gridLoop.Add(curr);
                    if (!outgoing.TryGetValue(curr, out List<Vector2Int> nexts) || nexts.Count == 0) break;

                    Vector2Int next = nexts[0];
                    nexts.RemoveAt(0);
                    if (nexts.Count == 0) outgoing.Remove(curr);

                    if (next == start) break;
                    curr = next;
                }

                List<Vector2> worldLoop = new List<Vector2>();
                int count = gridLoop.Count;
                for (int i = 0; i < count; i++)
                {
                    Vector2Int prev = gridLoop[(i - 1 + count) % count];
                    Vector2Int pt = gridLoop[i];
                    Vector2Int next = gridLoop[(i + 1) % count];

                    Vector2Int d1 = pt - prev;
                    Vector2Int d2 = next - pt;
                    if (d1.x * d2.y - d1.y * d2.x == 0) continue;

                    Vector2 n1 = new Vector2(-d1.y, d1.x).normalized;
                    Vector2 n2 = new Vector2(-d2.y, d2.x).normalized;
                    Vector2 offset = (n1 + n2).normalized * inset;

                    Vector2 wp = new Vector2(MapOrigin.x + pt.x * TileSize, MapOrigin.y + pt.y * TileSize) + offset;
                    worldLoop.Add(wp);
                }

                if (worldLoop.Count >= 3) loops.Add(worldLoop);
            }

            return loops;
        }

        private static void AddEdge(Dictionary<Vector2Int, List<Vector2Int>> map, Vector2Int a, Vector2Int b)
        {
            if (!map.TryGetValue(a, out List<Vector2Int> list))
            {
                list = new List<Vector2Int>();
                map[a] = list;
            }
            list.Add(b);
        }

        private void BuildPlacementGhost()
        {
            placementGhostObj = new GameObject("PlacementGhost");
            placementGhostObj.transform.SetParent(transform, false);

            placementGhostSr = placementGhostObj.AddComponent<SpriteRenderer>();
            placementGhostSr.sprite = NotebookTextureGenerator.GetWhiteSquareSprite();
            placementGhostSr.sortingOrder = 50;

            placementGhostBorder = placementGhostObj.AddComponent<LineRenderer>();
            placementGhostBorder.useWorldSpace = false;
            placementGhostBorder.loop = true;
            placementGhostBorder.positionCount = 4;
            placementGhostBorder.startWidth = 0.03f;
            placementGhostBorder.endWidth = 0.03f;
            placementGhostBorder.sortingOrder = 51;
            placementGhostBorder.material = new Material(Shader.Find("Sprites/Default"));

            placementGhostObj.SetActive(false);
        }

        public void ShowPlacementGhost(int gx, int gy, int w, int h, bool isValid)
        {
            if (placementGhostObj == null) return;
            if (edgeGhostLine != null) edgeGhostLine.gameObject.SetActive(false);

            placementGhostObj.SetActive(true);
            placementGhostObj.transform.position = GridMap.GridFootprintCenterToWorld(gx, gy, w, h) + new Vector3(0f, 0f, -0.5f);
            placementGhostObj.transform.localScale = new Vector3(w * TileSize, h * TileSize, 1f);

            placementGhostSr.color = isValid
                ? new Color(0.18f, 0.68f, 0.32f, 0.55f)
                : new Color(0.80f, 0.18f, 0.18f, 0.55f);

            Color borderCol = isValid ? new Color(0.08f, 0.45f, 0.16f, 1f) : new Color(0.60f, 0.10f, 0.10f, 1f);
            placementGhostBorder.startColor = borderCol;
            placementGhostBorder.endColor = borderCol;

            placementGhostBorder.SetPosition(0, new Vector3(-0.5f, -0.5f, -0.02f));
            placementGhostBorder.SetPosition(1, new Vector3(0.5f, -0.5f, -0.02f));
            placementGhostBorder.SetPosition(2, new Vector3(0.5f, 0.5f, -0.02f));
            placementGhostBorder.SetPosition(3, new Vector3(-0.5f, 0.5f, -0.02f));
        }

        public void HidePlacementGhost()
        {
            if (placementGhostObj != null) placementGhostObj.SetActive(false);
            if (edgeGhostLine != null) edgeGhostLine.gameObject.SetActive(false);
        }

        public void ShowWallEdgeGhost(int startX, int startY, EdgeOrientation dir, int length, bool isGate, bool isValid)
        {
            if (GridMap == null) return;
            if (placementGhostObj != null) placementGhostObj.SetActive(false);

            if (edgeGhostLine == null)
            {
                GameObject ego = new GameObject("WallEdgeGhost");
                ego.transform.SetParent(transform, false);
                edgeGhostLine = ego.AddComponent<LineRenderer>();
                edgeGhostLine.useWorldSpace = true;
                edgeGhostLine.positionCount = 2;
                edgeGhostLine.sortingOrder = 52;
                edgeGhostLine.material = new Material(Shader.Find("Sprites/Default"));
            }

            GetEdgeWorldEndpoints(startX, startY, dir, Mathf.Max(1, length), out Vector3 p0, out Vector3 p1);
            p0.z = -0.52f;
            p1.z = -0.52f;

            Color c = isValid
                ? (isGate ? new Color(0.15f, 0.72f, 0.86f, 0.95f) : new Color(0.14f, 0.78f, 0.28f, 0.95f))
                : new Color(0.86f, 0.16f, 0.16f, 0.95f);

            edgeGhostLine.gameObject.SetActive(true);
            edgeGhostLine.startWidth = isGate ? 0.055f : 0.040f;
            edgeGhostLine.endWidth = isGate ? 0.055f : 0.040f;
            edgeGhostLine.startColor = c;
            edgeGhostLine.endColor = c;
            edgeGhostLine.SetPosition(0, p0);
            edgeGhostLine.SetPosition(1, p1);
        }

        private void GetEdgeWorldEndpoints(int startX, int startY, EdgeOrientation dir, int length, out Vector3 p0, out Vector3 p1)
        {
            Vector2 org = GridMap.origin;
            float ts = GridMap.tileSize;
            if (dir == EdgeOrientation.Horizontal)
            {
                p0 = new Vector3(org.x + startX * ts, org.y + startY * ts, -0.32f);
                p1 = new Vector3(org.x + (startX + length) * ts, org.y + startY * ts, -0.32f);
            }
            else
            {
                p0 = new Vector3(org.x + startX * ts, org.y + startY * ts, -0.32f);
                p1 = new Vector3(org.x + startX * ts, org.y + (startY + length) * ts, -0.32f);
            }
        }

        public void CreateOrUpdateBridgeVisual(MapBridgeInstance bridge, Color ownerColor)
        {
            if (bridge == null || GridMap == null) return;

            bool horizontal = bridge.width >= bridge.height;

            if (!bridgeVisuals.TryGetValue(bridge.bridgeId, out GameObject go) || go == null)
            {
                go = new GameObject($"Bridge_{bridge.bridgeId}");
                go.transform.SetParent(transform, false);
                bridgeVisuals[bridge.bridgeId] = go;

                GameObject plankGo = new GameObject("Planks");
                plankGo.transform.SetParent(go.transform, false);
                SpriteRenderer sr = plankGo.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 6;

                LineRenderer lr = go.AddComponent<LineRenderer>();
                lr.useWorldSpace = false;
                lr.loop = true;
                lr.positionCount = 4;
                lr.startWidth = 0.022f;
                lr.endWidth = 0.022f;
                lr.sortingOrder = 7;
                lr.material = new Material(Shader.Find("Sprites/Default"));
            }

            Vector3 center = GridMap.GridFootprintCenterToWorld(bridge.originX, bridge.originY, bridge.width, bridge.height);
            go.transform.position = new Vector3(center.x, center.y, -0.22f);

            Transform plankTf = go.transform.Find("Planks");
            if (plankTf != null)
            {
                SpriteRenderer sr = plankTf.GetComponent<SpriteRenderer>();
                Sprite bSprite = MapPixelSpriteFactory.GetBridgeSprite(horizontal);
                if (sr != null && bSprite != null)
                {
                    sr.sprite = bSprite;
                    sr.color = Color.white;
                    Vector2 spSize = bSprite.bounds.size;
                    float sx = (bridge.width * TileSize) / Mathf.Max(0.01f, spSize.x);
                    float sy = (bridge.height * TileSize * 0.92f) / Mathf.Max(0.01f, spSize.y);
                    plankTf.localScale = new Vector3(sx, sy, 1f);
                }
            }

            LineRenderer borderLr = go.GetComponent<LineRenderer>();
            if (borderLr != null)
            {
                float hw = bridge.width * TileSize * 0.49f;
                float hh = bridge.height * TileSize * 0.46f;
                borderLr.SetPosition(0, new Vector3(-hw, -hh, -0.01f));
                borderLr.SetPosition(1, new Vector3(hw, -hh, -0.01f));
                borderLr.SetPosition(2, new Vector3(hw, hh, -0.01f));
                borderLr.SetPosition(3, new Vector3(-hw, hh, -0.01f));
                borderLr.startColor = ownerColor;
                borderLr.endColor = ownerColor;
            }
        }

        public void CreateOrUpdateMapWallVisual(MapWallEdgeSegment seg, Color ownerColor)
        {
            if (seg == null || seg.definition == null || GridMap == null) return;

            if (!seg.IsStanding)
            {
                RemoveMapWallVisual(seg.wallId);
                return;
            }

            if (!mapWallVisuals.TryGetValue(seg.wallId, out GameObject go) || go == null)
            {
                go = new GameObject($"MapWall_{seg.wallId}");
                go.transform.SetParent(transform, false);
                mapWallVisuals[seg.wallId] = go;

                LineRenderer lr = go.AddComponent<LineRenderer>();
                lr.useWorldSpace = true;
                lr.positionCount = 2;
                lr.sortingOrder = 10;
                lr.material = new Material(Shader.Find("Sprites/Default"));

                if (seg.IsGate)
                {
                    GameObject gateTag = new GameObject("GateMark");
                    gateTag.transform.SetParent(go.transform, false);
                    SpriteRenderer gsr = gateTag.AddComponent<SpriteRenderer>();
                    gsr.sprite = NotebookTextureGenerator.GetWhiteSquareSprite();
                    gsr.sortingOrder = 11;
                    gsr.transform.localScale = new Vector3(0.08f, 0.08f, 1f);
                }
            }

            GetEdgeWorldEndpoints(seg.startX, seg.startY, seg.orientation, seg.length, out Vector3 p0, out Vector3 p1);
            Color baseCol;
            switch (seg.definition.wallType)
            {
                case WallType.WoodenWall: baseCol = new Color(0.55f, 0.34f, 0.16f, 1f); break;
                case WallType.WoodenGate: baseCol = new Color(0.76f, 0.48f, 0.18f, 1f); break;
                case WallType.StoneWall: baseCol = new Color(0.36f, 0.38f, 0.42f, 1f); break;
                case WallType.StoneGate: baseCol = new Color(0.52f, 0.56f, 0.62f, 1f); break;
                case WallType.IronPortcullisGate: baseCol = new Color(0.18f, 0.22f, 0.28f, 1f); break;
                default: baseCol = Color.black; break;
            }

            LineRenderer line = go.GetComponent<LineRenderer>();
            if (line != null)
            {
                line.startWidth = seg.IsGate ? 0.052f : 0.036f;
                line.endWidth = seg.IsGate ? 0.052f : 0.036f;
                line.startColor = Color.Lerp(baseCol, ownerColor, 0.22f);
                line.endColor = Color.Lerp(baseCol, ownerColor, 0.22f);
                line.SetPosition(0, p0);
                line.SetPosition(1, p1);
            }

            Transform mark = go.transform.Find("GateMark");
            if (mark != null)
            {
                mark.position = (p0 + p1) * 0.5f + new Vector3(0f, 0f, -0.02f);
                SpriteRenderer msr = mark.GetComponent<SpriteRenderer>();
                if (msr != null) msr.color = ownerColor;
            }
        }

        public void RemoveMapWallVisual(string wallId)
        {
            if (string.IsNullOrEmpty(wallId)) return;
            if (mapWallVisuals.TryGetValue(wallId, out GameObject go) && go != null)
            {
                Destroy(go);
            }
            mapWallVisuals.Remove(wallId);
        }

        public void CreateOrUpdateSettlementVisual(SettlementInstance settlement, Color ownerColor)
        {
            if (settlement == null || settlement.definition == null) return;

            if (!settlementVisuals.TryGetValue(settlement.settlementId, out GameObject go) || go == null)
            {
                go = new GameObject($"Settlement_{settlement.settlementId}");
                go.transform.SetParent(transform, false);
                settlementVisuals[settlement.settlementId] = go;

                GameObject bodyGo = new GameObject("Body");
                bodyGo.transform.SetParent(go.transform, false);
                SpriteRenderer sr = bodyGo.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 7;
            }

            Vector3 center = GridMap.GridFootprintCenterToWorld(settlement.originX, settlement.originY, settlement.width, settlement.height);
            go.transform.position = new Vector3(center.x, center.y, -0.25f);

            Transform bodyTf = go.transform.Find("Body");
            if (bodyTf != null)
            {
                SpriteRenderer bodySr = bodyTf.GetComponent<SpriteRenderer>();
                bool rotated = settlement.width > settlement.height;
                Sprite sSprite = MapPixelSpriteFactory.GetSettlementSprite(settlement.definition.settlementType, rotated);
                if (bodySr != null && sSprite != null)
                {
                    bodySr.sprite = sSprite;
                    bodySr.color = Color.white;
                    Vector2 spSize = sSprite.bounds.size;
                    float sx = (settlement.width * TileSize * 0.96f) / Mathf.Max(0.01f, spSize.x);
                    float sy = (settlement.height * TileSize * 0.96f) / Mathf.Max(0.01f, spSize.y);
                    bodyTf.localScale = new Vector3(sx, sy, 1f);
                }
            }

            // Mini-bölge sınırı: Yerleşke sahibi bölge sahibinden farklıysa etrafına oyuncu renginde kare sınır çiz
            bool isMiniTerritory = false;
            if (GamePhaseManager.Instance != null)
            {
                Region reg = GamePhaseManager.Instance.GetRegionById(settlement.regionId);
                if (reg != null && reg.ownerPlayerID != settlement.ownerPlayerId)
                {
                    isMiniTerritory = true;
                }
            }

            Transform miniTf = go.transform.Find("MiniBorder");
            if (isMiniTerritory)
            {
                LineRenderer miniLr;
                if (miniTf == null)
                {
                    GameObject miniGo = new GameObject("MiniBorder");
                    miniGo.transform.SetParent(go.transform, false);
                    miniLr = miniGo.AddComponent<LineRenderer>();
                    miniLr.useWorldSpace = false;
                    miniLr.loop = true;
                    miniLr.positionCount = 4;
                    miniLr.startWidth = 0.055f;
                    miniLr.endWidth = 0.055f;
                    miniLr.numCornerVertices = 2;
                    miniLr.sortingOrder = 8;
                    miniLr.material = new Material(Shader.Find("Sprites/Default"));

                    GameObject bgGo = new GameObject("MiniFill");
                    bgGo.transform.SetParent(miniGo.transform, false);
                    SpriteRenderer bgSr = bgGo.AddComponent<SpriteRenderer>();
                    bgSr.sprite = NotebookTextureGenerator.GetWhiteSquareSprite();
                    bgSr.sortingOrder = 5;
                }
                else
                {
                    miniTf.gameObject.SetActive(true);
                    miniLr = miniTf.GetComponent<LineRenderer>();
                }

                float hw = settlement.width * TileSize * 0.54f;
                float hh = settlement.height * TileSize * 0.54f;
                if (miniLr != null)
                {
                    miniLr.startColor = ownerColor;
                    miniLr.endColor = ownerColor;
                    miniLr.SetPosition(0, new Vector3(-hw, -hh, -0.02f));
                    miniLr.SetPosition(1, new Vector3(hw, -hh, -0.02f));
                    miniLr.SetPosition(2, new Vector3(hw, hh, -0.02f));
                    miniLr.SetPosition(3, new Vector3(-hw, hh, -0.02f));
                }

                Transform fillTf = (miniTf != null ? miniTf : go.transform.Find("MiniBorder")).Find("MiniFill");
                if (fillTf != null)
                {
                    fillTf.localScale = new Vector3(hw * 2f, hh * 2f, 1f);
                    SpriteRenderer fillSr = fillTf.GetComponent<SpriteRenderer>();
                    if (fillSr != null) fillSr.color = new Color(ownerColor.r, ownerColor.g, ownerColor.b, 0.22f);
                }
            }
            else if (miniTf != null)
            {
                miniTf.gameObject.SetActive(false);
            }
        }

        public void RefreshPlayerShips(List<PlayerState> players, System.Func<int, Color> getPlayerColor)
        {
            for (int i = 0; i < shipVisuals.Count; i++)
            {
                if (shipVisuals[i] != null) Destroy(shipVisuals[i]);
            }
            shipVisuals.Clear();

            if (players == null || GridMap == null) return;

            HashSet<Vector2Int> usedOceanCells = new HashSet<Vector2Int>();

            for (int p = 0; p < players.Count; p++)
            {
                PlayerState player = players[p];
                if (player == null) continue;

                Color pCol = getPlayerColor != null ? getPlayerColor(player.playerId) : Color.white;

                // 1) Balıkçı tekneleri / gemileri (sade, bağlı oldukları yerleşkenin su kıyısında)
                for (int si = 0; si < player.settlements.Count; si++)
                {
                    SettlementInstance st = player.settlements[si];
                    if (st == null || st.buildings == null) continue;

                    List<string> fishingIds = new List<string>();
                    for (int bi = 0; bi < st.buildings.Count; bi++)
                    {
                        var b = st.buildings[bi];
                        if (b != null && (b.buildingId == "fishing_boat" || b.buildingId == "fishing_ship" || b.buildingId == "whaling_ship"))
                        {
                            fishingIds.Add(b.buildingId);
                        }
                    }
                    if (fishingIds.Count == 0) continue;

                    List<Vector2Int> coastNearSettlement = CollectOceanSpotsNearSettlement(st, usedOceanCells);
                    if (coastNearSettlement.Count == 0) coastNearSettlement = CollectOceanSpotsForPlayer(player, usedOceanCells);
                    if (coastNearSettlement.Count == 0) continue;

                    for (int fi = 0; fi < fishingIds.Count; fi++)
                    {
                        string fid = fishingIds[fi];
                        Vector2Int fCell = coastNearSettlement[fi % coastNearSettlement.Count];
                        usedOceanCells.Add(fCell);

                        Sprite fSprite = MapPixelSpriteFactory.GetFishingVesselSprite(fid);
                        if (fSprite == null) continue;

                        float fScale = fid == "fishing_boat" ? 0.85f : (fid == "fishing_ship" ? 1.15f : 1.38f);
                        SpawnWorldShip($"Fish_{player.playerId}_{fid}_{si}_{fi}", fSprite, Color.white, fCell, fi / coastNearSettlement.Count, fScale);
                    }
                }

                // 2) Askeri ve Taşıma gemileri (üretildikleri limanın yanında, ülke renginde)
                var remainingShips = new Dictionary<ShipType, int>(player.ships);
                int shipIdx = 0;

                for (int si = 0; si < player.settlements.Count; si++)
                {
                    SettlementInstance harbor = player.settlements[si];
                    if (harbor == null || harbor.builtShips == null || harbor.builtShips.Count == 0) continue;

                    List<Vector2Int> harborOcean = CollectOceanSpotsNearSettlement(harbor, usedOceanCells);
                    if (harborOcean.Count == 0) harborOcean = CollectOceanSpotsForPlayer(player, usedOceanCells);
                    if (harborOcean.Count == 0) continue;

                    for (int bi = 0; bi < harbor.builtShips.Count; bi++)
                    {
                        ShipType st = harbor.builtShips[bi];
                        if (!remainingShips.TryGetValue(st, out int rem) || rem <= 0) continue;
                        remainingShips[st] = rem - 1;

                        Vector2Int cell = bi < harborOcean.Count ? harborOcean[bi] : harborOcean[bi % harborOcean.Count];
                        usedOceanCells.Add(cell);

                        Sprite shipSprite = MapPixelSpriteFactory.GetMilitaryShipSprite(st, pCol);
                        if (shipSprite == null) continue;

                        float scaleMult = st == ShipType.TransportShip ? 1.05f : ((st == ShipType.Warship || st == ShipType.Flagship) ? 1.48f : 1.25f);
                        SpawnWorldShip($"Ship_P{player.playerId}_{st}_{shipIdx++}", shipSprite, Color.white, cell, bi / harborOcean.Count, scaleMult);
                    }
                }

                List<ShipType> fallbackShipList = new List<ShipType>();
                foreach (var kvp in remainingShips)
                {
                    for (int c = 0; c < kvp.Value; c++) fallbackShipList.Add(kvp.Key);
                }
                if (fallbackShipList.Count == 0) continue;

                List<Vector2Int> oceanSpots = CollectOceanSpotsForPlayer(player, usedOceanCells);
                if (oceanSpots.Count == 0) continue;

                for (int s = 0; s < fallbackShipList.Count; s++)
                {
                    ShipType st = fallbackShipList[s];
                    Vector2Int cell = s < oceanSpots.Count ? oceanSpots[s] : oceanSpots[s % oceanSpots.Count];
                    usedOceanCells.Add(cell);

                    Sprite shipSprite = MapPixelSpriteFactory.GetMilitaryShipSprite(st, pCol);
                    if (shipSprite == null) continue;

                    float scaleMult = st == ShipType.TransportShip ? 1.05f : ((st == ShipType.Warship || st == ShipType.Flagship) ? 1.48f : 1.25f);
                    SpawnWorldShip($"Ship_P{player.playerId}_{st}_{shipIdx++}", shipSprite, Color.white, cell, s / oceanSpots.Count, scaleMult);
                }
            }
        }

        private void SpawnWorldShip(string objName, Sprite sprite, Color tint, Vector2Int cell, int overlapIdx, float scaleMult)
        {
            GameObject shipGo = new GameObject(objName);
            shipGo.transform.SetParent(transform, false);
            Vector3 worldPos = GridMap.GridCellCenterToWorld(cell.x, cell.y);

            worldPos.x += (overlapIdx % 2) * TileSize * 0.25f;
            worldPos.y -= (overlapIdx / 2) * TileSize * 0.25f;
            shipGo.transform.position = new Vector3(worldPos.x, worldPos.y, -0.18f);

            SpriteRenderer sr = shipGo.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 6;
            sr.color = tint;

            float targetSize = TileSize * scaleMult;
            float spScale = targetSize / Mathf.Max(0.01f, sprite.bounds.size.x);
            shipGo.transform.localScale = new Vector3(spScale, spScale, 1f);
            shipVisuals.Add(shipGo);
        }

        private List<Vector2Int> CollectOceanSpotsNearSettlement(SettlementInstance s, HashSet<Vector2Int> usedCells)
        {
            List<Vector2Int> spots = new List<Vector2Int>();
            HashSet<Vector2Int> seen = new HashSet<Vector2Int>();
            for (int dy = -2; dy <= s.height + 1; dy++)
            {
                for (int dx = -2; dx <= s.width + 1; dx++)
                {
                    TryAddOceanCandidate(s.originX + dx, s.originY + dy, usedCells, seen, spots);
                }
            }
            return spots;
        }

        private List<Vector2Int> CollectOceanSpotsForPlayer(PlayerState player, HashSet<Vector2Int> usedCells)
        {
            List<Vector2Int> spots = new List<Vector2Int>();
            HashSet<Vector2Int> seen = new HashSet<Vector2Int>();

            // 1) Önce Limanların ve kıyı yerleşkelerinin yakını
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < player.settlements.Count; i++)
                {
                    SettlementInstance s = player.settlements[i];
                    if (s == null || s.definition == null) continue;
                    bool isHarbor = s.definition.settlementType == SettlementType.Harbor;
                    if (pass == 0 && !isHarbor) continue;
                    if (pass == 1 && isHarbor) continue;

                    for (int dy = -2; dy <= s.height + 1; dy++)
                    {
                        for (int dx = -2; dx <= s.width + 1; dx++)
                        {
                            int gx = s.originX + dx;
                            int gy = s.originY + dy;
                            TryAddOceanCandidate(gx, gy, usedCells, seen, spots);
                        }
                    }
                }
            }

            // 2) Oyuncunun sahip olduğu tüm kıyı topraklarının çevresi
            for (int gy = 0; gy < GridHeight; gy++)
            {
                for (int gx = 0; gx < GridWidth; gx++)
                {
                    if (!GridMap.InBounds(gx, gy)) continue;
                    Region r = GridMap.GetRegionAt(gx, gy);
                    if (r == null || r.ownerPlayerID != player.playerId) continue;

                    for (int d = 0; d < 4; d++)
                    {
                        int nx = gx + (d == 0 ? 1 : (d == 1 ? -1 : 0));
                        int ny = gy + (d == 2 ? 1 : (d == 3 ? -1 : 0));
                        TryAddOceanCandidate(nx, ny, usedCells, seen, spots);
                    }
                }
            }

            return spots;
        }

        private void TryAddOceanCandidate(int gx, int gy, HashSet<Vector2Int> usedCells, HashSet<Vector2Int> seen, List<Vector2Int> spots)
        {
            if (!GridMap.InBounds(gx, gy)) return;
            if (GridMap.GetTerrain(gx, gy) != TileTerrain.Ocean) return;
            if (GridMap.GetBridgeAt(gx, gy) != null) return;
            if (GridMap.GetSettlementAt(gx, gy) != null) return;
            Vector2Int p = new Vector2Int(gx, gy);
            if (usedCells.Contains(p) || !seen.Add(p)) return;
            spots.Add(p);
        }
    }
}
