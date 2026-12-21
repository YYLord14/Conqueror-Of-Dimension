#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using ConquerorOfDimension.Data;

namespace ConquerorOfDimension.EditorTools
{
    public static class GDDAssetGenerator
    {
        private const string RootPath = "Assets/Data/GDD";

        [MenuItem("Tools/Conqueror Of Dimension/Generate GDD Assets")]
        public static void GenerateAllAssets()
        {
            EnsureFolder(RootPath);
            EnsureFolder(RootPath + "/Settlements");
            EnsureFolder(RootPath + "/Buildings");
            EnsureFolder(RootPath + "/Units");
            EnsureFolder(RootPath + "/Ships");
            EnsureFolder(RootPath + "/Walls");

            GameCatalogSO catalog = CreateOrLoadAsset<GameCatalogSO>(RootPath + "/GameCatalog.asset");
            catalog.settlements.Clear();
            catalog.buildings.Clear();
            catalog.units.Clear();
            catalog.ships.Clear();
            catalog.walls.Clear();

            PopulateSettlements(catalog);
            PopulateBuildings(catalog);
            PopulateUnits(catalog);
            PopulateShips(catalog);
            PopulateWalls(catalog);

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"GDD Varlıkları başarıyla oluşturuldu: {catalog.settlements.Count} Yerleşke, {catalog.buildings.Count} Bina, {catalog.units.Count} Birim, {catalog.ships.Count} Gemi, {catalog.walls.Count} Sur.");
        }

        private static void PopulateSettlements(GameCatalogSO catalog)
        {
            AddSettlement(catalog, SettlementType.Capital, "Başkent", new ResourceBundle(0, 0, 0, 0, 0), 2, 2, 65, 0, false, false);
            AddSettlement(catalog, SettlementType.Village, "Köy", new ResourceBundle(300, 200, 150, 0, 0), 2, 2, 20, 0, false, true);
            AddSettlement(catalog, SettlementType.Town, "Kasaba", new ResourceBundle(500, 400, 250, 0, 0), 3, 3, 35, 0, false, true);
            AddSettlement(catalog, SettlementType.City, "Şehir", new ResourceBundle(0, 300, 400, 100, 0), 2, 2, 50, 0, false, true);
            AddSettlement(catalog, SettlementType.Fortress, "Kale", new ResourceBundle(0, 0, 300, 50, 0), 1, 2, 10, 0, false, true);
            AddSettlement(catalog, SettlementType.Harbor, "Liman", new ResourceBundle(500, 0, 300, 50, 0), 1, 2, 10, 18, true, true);
        }

        private static void PopulateBuildings(GameCatalogSO catalog)
        {
            // Ekonomi - Odun
            AddEconomyBuilding(catalog, "lumber_hut", "Oduncu Kulübesi", new ResourceBundle(30, 0, 0, 0, 0), new ResourceBundle(15, 0, 0, 0, 0), 1);
            AddEconomyBuilding(catalog, "lumber_camp", "Oduncu Kampı", new ResourceBundle(100, 0, 0, 0, 0), new ResourceBundle(60, 0, 0, 0, 0), 1);
            AddEconomyBuilding(catalog, "sawmill", "Kereste Tezgahı", new ResourceBundle(200, 0, 0, 10, 0), new ResourceBundle(130, 0, 0, 0, 0), 2);

            // Ekonomi - Taş
            AddEconomyBuilding(catalog, "stone_gatherer", "Taş Toplayıcısı", new ResourceBundle(20, 0, 0, 0, 0), new ResourceBundle(0, 0, 10, 0, 0), 1);
            AddEconomyBuilding(catalog, "stone_quarry", "Taş Ocağı", new ResourceBundle(100, 0, 50, 0, 0), new ResourceBundle(0, 0, 50, 0, 0), 1);
            AddEconomyBuilding(catalog, "stone_mine", "Taş Madeni", new ResourceBundle(200, 0, 0, 30, 0), new ResourceBundle(0, 0, 120, 0, 0), 5);

            // Ekonomi - Yemek
            AddEconomyBuilding(catalog, "berry_gatherer", "Yemiş Toplayıcısı", new ResourceBundle(10, 0, 0, 0, 0), new ResourceBundle(0, 20, 0, 0, 0), 1);
            AddEconomyBuilding(catalog, "hunter_hut", "Avcı Kulübesi", new ResourceBundle(20, 0, 0, 0, 0), new ResourceBundle(0, 30, 0, 0, 0), 1);
            AddEconomyBuilding(catalog, "garden", "Bostan", new ResourceBundle(60, 0, 0, 0, 0), new ResourceBundle(0, 60, 0, 0, 0), 1);
            AddEconomyBuilding(catalog, "farm", "Tarla", new ResourceBundle(140, 0, 20, 0, 0), new ResourceBundle(0, 110, 0, 0, 0), 4);
            AddEconomyBuilding(catalog, "fishing_boat", "Balıkçı Teknesi", new ResourceBundle(120, 0, 0, 10, 0), new ResourceBundle(0, 40, 0, 0, 0), 1, false, true);
            AddEconomyBuilding(catalog, "fishing_ship", "Balıkçı Gemisi", new ResourceBundle(300, 0, 0, 30, 0), new ResourceBundle(0, 150, 0, 0, 0), 3, false, true);
            AddEconomyBuilding(catalog, "whaling_ship", "Balina Gemisi", new ResourceBundle(500, 0, 0, 70, 0), new ResourceBundle(0, 320, 0, 0, 0), 5, false, true);

            // Ekonomi - Demir ve Altın
            AddEconomyBuilding(catalog, "iron_smelter", "Demir Ocağı", new ResourceBundle(100, 0, 40, 0, 0), new ResourceBundle(0, 0, 0, 10, 0), 1);
            AddEconomyBuilding(catalog, "iron_mine", "Demir Madeni", new ResourceBundle(220, 0, 0, 30, 0), new ResourceBundle(0, 0, 0, 40, 0), 3);
            AddEconomyBuilding(catalog, "river_gold", "Nehir Altıncısı", new ResourceBundle(60, 0, 20, 0, 0), new ResourceBundle(0, 0, 0, 0, 10), 1, true, false);
            AddEconomyBuilding(catalog, "gold_mine", "Altın Madeni", new ResourceBundle(250, 0, 0, 40, 0), new ResourceBundle(0, 0, 0, 0, 40), 4);

            // Sosyal (Nüfus)
            AddSpecialBuilding(catalog, "house", "Ev", BuildingCategory.Social, new ResourceBundle(15, 0, 5, 0, 0), popBonus: 5);
            AddSpecialBuilding(catalog, "stone_manor", "Taş Konak", BuildingCategory.Social, new ResourceBundle(40, 0, 30, 0, 0), popBonus: 12);

            // Denizcilik
            AddSpecialBuilding(catalog, "pier", "İskele", BuildingCategory.Naval, new ResourceBundle(100, 0, 0, 0, 0), shipCap: 2, requiresCoast: true);
            AddSpecialBuilding(catalog, "dock", "Rıhtım", BuildingCategory.Naval, new ResourceBundle(200, 0, 100, 0, 0), shipCap: 6, requiresCoast: true);

            // Askeri Üretim
            AddSpecialBuilding(catalog, "infantry_barracks", "Yaya Kışlası", BuildingCategory.Military, new ResourceBundle(100, 0, 0, 0, 0));
            AddSpecialBuilding(catalog, "archery_barracks", "Okçu Kışlası", BuildingCategory.Military, new ResourceBundle(100, 0, 50, 0, 0));
            AddSpecialBuilding(catalog, "horse_stable", "At Ahırı", BuildingCategory.Military, new ResourceBundle(100, 30, 0, 0, 0));
            AddSpecialBuilding(catalog, "cavalry_barracks", "Süvari Kışlası", BuildingCategory.Military, new ResourceBundle(120, 0, 80, 0, 0));
            AddSpecialBuilding(catalog, "siege_workshop", "Kuşatma Atölyesi", BuildingCategory.Military, new ResourceBundle(200, 0, 100, 20, 0));

            // Siyasi & Yönetim
            AddSpecialBuilding(catalog, "trade_guild", "Ticaret Locası", BuildingCategory.Political, new ResourceBundle(100, 0, 0, 0, 20), unlocksTrade: true);
            AddSpecialBuilding(catalog, "council_hall", "Meclis Binası", BuildingCategory.Political, new ResourceBundle(150, 0, 50, 0, 0), unlocksTreaties: true);
            AddSpecialBuilding(catalog, "commander_guild", "Komutan Locası", BuildingCategory.Political, new ResourceBundle(100, 0, 0, 0, 20), unlocksCommanders: true);
            AddSpecialBuilding(catalog, "captain_guild", "Kaptan Locası", BuildingCategory.Political, new ResourceBundle(100, 0, 0, 0, 20));

            // Kaynak Dönüşüm
            AddConverterBuilding(catalog, "wood_guild", "Odun Locası", new ResourceBundle(100, 0, 0, 0, 0), ResourceType.Wood, false);
            AddConverterBuilding(catalog, "stone_guild", "Taş Locası", new ResourceBundle(100, 0, 0, 0, 0), ResourceType.Stone, false);
            AddConverterBuilding(catalog, "food_guild", "Yemek Locası", new ResourceBundle(100, 0, 0, 0, 0), ResourceType.Food, false);
            AddConverterBuilding(catalog, "iron_guild", "Demir Locası", new ResourceBundle(100, 0, 0, 0, 0), ResourceType.Iron, false);
            AddConverterBuilding(catalog, "gold_guild", "Altın Locası", new ResourceBundle(200, 0, 0, 0, 50), ResourceType.Gold, true);
        }

        private static void PopulateUnits(GameCatalogSO catalog)
        {
            // Yaya
            AddUnit(catalog, "swordsman_militia", "Kılıçlı Milis", UnitClass.Infantry, UnitRoleTag.Swordsman, 100, 20, 1,
                new ResourceBundle(0, 20, 0, 10, 5), new[] { "infantry_barracks" }, 1f, false, 0,
                new UnitCounterRule { matchByClass = false, targetRole = UnitRoleTag.Archer, damageMultiplier = 1.5f });

            AddUnit(catalog, "spearman_militia", "Mızraklı Milis", UnitClass.Infantry, UnitRoleTag.Spearman, 120, 20, 1,
                new ResourceBundle(15, 20, 0, 5, 0), new[] { "infantry_barracks" }, 1f, false, 0,
                new UnitCounterRule { matchByClass = true, targetClass = UnitClass.Cavalry, damageMultiplier = 2f });

            AddUnit(catalog, "shield_soldier", "Kalkanlı Asker", UnitClass.Infantry, UnitRoleTag.Shielded, 200, 10, 1,
                new ResourceBundle(15, 25, 0, 15, 10), new[] { "infantry_barracks" }, 0.5f, false, 0);

            AddUnit(catalog, "axeman", "Baltalı Asker", UnitClass.Infantry, UnitRoleTag.Axeman, 100, 30, 1,
                new ResourceBundle(10, 25, 0, 15, 10), new[] { "infantry_barracks" }, 1f, false, 0,
                new UnitCounterRule { matchByClass = true, targetClass = UnitClass.Machine, damageMultiplier = 2f });

            // Menzilli
            AddUnit(catalog, "archer", "Okçu", UnitClass.Ranged, UnitRoleTag.Archer, 80, 30, 2,
                new ResourceBundle(25, 20, 0, 0, 5), new[] { "archery_barracks" }, 1f, false, 0);

            AddUnit(catalog, "composite_archer", "Kompozit Yaycı", UnitClass.Ranged, UnitRoleTag.Archer, 80, 40, 2,
                new ResourceBundle(30, 20, 0, 10, 10), new[] { "archery_barracks" }, 1f, false, 0);

            AddUnit(catalog, "heavy_crossbowman", "Ağır Arbaletçi", UnitClass.Ranged, UnitRoleTag.Archer, 100, 50, 2,
                new ResourceBundle(30, 25, 0, 15, 15), new[] { "archery_barracks" }, 1f, false, 0);

            // Atlı (Süvari Kışlası + At Ahırı şart)
            AddUnit(catalog, "light_cavalry", "Hafif Süvari", UnitClass.Cavalry, UnitRoleTag.Cavalry, 120, 30, 1,
                new ResourceBundle(0, 40, 0, 15, 20), new[] { "cavalry_barracks", "horse_stable" }, 1f, false, 0,
                new UnitCounterRule { matchByClass = false, targetRole = UnitRoleTag.Archer, damageMultiplier = 1.5f });

            AddUnit(catalog, "heavy_cavalry", "Ağır Süvari", UnitClass.Cavalry, UnitRoleTag.Cavalry, 180, 50, 1,
                new ResourceBundle(0, 50, 0, 40, 35), new[] { "cavalry_barracks", "horse_stable" }, 1f, false, 0,
                new UnitCounterRule { matchByClass = false, targetRole = UnitRoleTag.Swordsman, damageMultiplier = 1.5f });

            AddUnit(catalog, "lancer", "Kargıcı", UnitClass.Cavalry, UnitRoleTag.Spearman, 120, 30, 1,
                new ResourceBundle(20, 40, 0, 20, 20), new[] { "cavalry_barracks", "horse_stable" }, 1f, false, 0,
                new UnitCounterRule { matchByClass = true, targetClass = UnitClass.Cavalry, damageMultiplier = 2f });

            // Makineler (Kuşatma)
            AddUnit(catalog, "battering_ram", "Koçbaşı", UnitClass.Machine, UnitRoleTag.Siege, 900, 0, 1,
                new ResourceBundle(120, 0, 0, 40, 20), new[] { "siege_workshop" }, 1f, true, 1000);

            AddUnit(catalog, "catapult", "Katapult", UnitClass.Machine, UnitRoleTag.Siege, 500, 150, 3,
                new ResourceBundle(150, 0, 50, 30, 25), new[] { "siege_workshop" }, 1f, false, 500);

            AddUnit(catalog, "trebuchet", "Mancınık", UnitClass.Machine, UnitRoleTag.Siege, 600, 200, 4,
                new ResourceBundle(220, 0, 80, 50, 40), new[] { "siege_workshop" }, 1f, false, 750);
        }

        private static void PopulateShips(GameCatalogSO catalog)
        {
            AddShip(catalog, ShipType.TransportShip, "Taşıma Gemisi", new ResourceBundle(150, 0, 0, 0, 0), 600, 0, 1, 30);
            AddShip(catalog, ShipType.LargeCargoShip, "Büyük Yük Gemisi", new ResourceBundle(350, 0, 0, 20, 0), 1200, 0, 2, 70);
            AddShip(catalog, ShipType.PatrolShip, "Askeri Gemi", new ResourceBundle(250, 0, 0, 40, 20), 2000, 400, 3, 0);
            AddShip(catalog, ShipType.Warship, "Savaş Gemisi", new ResourceBundle(450, 0, 0, 80, 50), 3000, 800, 5, 0);
            AddShip(catalog, ShipType.Flagship, "Büyük Gemi", new ResourceBundle(600, 0, 0, 120, 80), 3800, 600, 5, 0);
        }

        private static void PopulateWalls(GameCatalogSO catalog)
        {
            AddWall(catalog, WallType.WoodenWall, "Tahta Sur", new ResourceBundle(50, 0, 0, 0, 0), 2000, 1, false);
            AddWall(catalog, WallType.WoodenGate, "Tahta Kapı", new ResourceBundle(150, 0, 0, 0, 0), 5000, 3, true);
            AddWall(catalog, WallType.StoneWall, "Taş Sur", new ResourceBundle(0, 0, 50, 0, 0), 4500, 2, false);
            AddWall(catalog, WallType.StoneGate, "Taş Sur Kapısı", new ResourceBundle(200, 0, 100, 0, 0), 7500, 3, true);
            AddWall(catalog, WallType.IronPortcullisGate, "Demir Sürgülü Kapı", new ResourceBundle(0, 0, 0, 100, 0), 10000, 3, true);
        }

        private static void AddSettlement(GameCatalogSO catalog, SettlementType type, string name, ResourceBundle cost,
            int w, int h, int slots, int shipCap, bool requiresCoast, bool manual)
        {
            SettlementDefinitionSO asset = CreateOrLoadAsset<SettlementDefinitionSO>($"{RootPath}/Settlements/{type}.asset");
            asset.settlementType = type;
            asset.displayName = name;
            asset.buildCost = cost;
            asset.gridWidth = w;
            asset.gridHeight = h;
            asset.buildingSlotCapacity = slots;
            asset.shipCapacityBonus = shipCap;
            asset.requiresCoast = requiresCoast;
            asset.canBeBuiltManually = manual;
            EditorUtility.SetDirty(asset);
            catalog.settlements.Add(asset);
        }

        private static void AddEconomyBuilding(GameCatalogSO catalog, string id, string name, ResourceBundle cost,
            ResourceBundle income, int workers, bool requiresRiver = false, bool requiresCoast = false)
        {
            BuildingDefinitionSO asset = CreateOrLoadAsset<BuildingDefinitionSO>($"{RootPath}/Buildings/{id}.asset");
            asset.buildingId = id;
            asset.displayName = name;
            asset.category = BuildingCategory.Economy;
            asset.buildCost = cost;
            asset.dailyIncome = income;
            asset.requiredWorkers = workers;
            asset.populationBonus = 0;
            asset.shipCapacityBonus = 0;
            asset.requiresRiverAdjacent = requiresRiver;
            asset.requiresCoastAdjacent = requiresCoast;
            asset.unlocksCommanders = false;
            asset.unlocksTrade = false;
            asset.unlocksTreaties = false;
            asset.isResourceConverter = false;
            asset.convertsGoldToOthers = false;
            EditorUtility.SetDirty(asset);
            catalog.buildings.Add(asset);
        }

        private static void AddSpecialBuilding(GameCatalogSO catalog, string id, string name, BuildingCategory category,
            ResourceBundle cost, int popBonus = 0, int shipCap = 0, bool requiresCoast = false,
            bool unlocksCommanders = false, bool unlocksTrade = false, bool unlocksTreaties = false)
        {
            BuildingDefinitionSO asset = CreateOrLoadAsset<BuildingDefinitionSO>($"{RootPath}/Buildings/{id}.asset");
            asset.buildingId = id;
            asset.displayName = name;
            asset.category = category;
            asset.buildCost = cost;
            asset.dailyIncome = default;
            asset.requiredWorkers = 0;
            asset.populationBonus = popBonus;
            asset.shipCapacityBonus = shipCap;
            asset.requiresRiverAdjacent = false;
            asset.requiresCoastAdjacent = requiresCoast;
            asset.unlocksCommanders = unlocksCommanders;
            asset.unlocksTrade = unlocksTrade;
            asset.unlocksTreaties = unlocksTreaties;
            asset.isResourceConverter = false;
            asset.convertsGoldToOthers = false;
            EditorUtility.SetDirty(asset);
            catalog.buildings.Add(asset);
        }

        private static void AddConverterBuilding(GameCatalogSO catalog, string id, string name, ResourceBundle cost,
            ResourceType source, bool goldToOthers)
        {
            BuildingDefinitionSO asset = CreateOrLoadAsset<BuildingDefinitionSO>($"{RootPath}/Buildings/{id}.asset");
            asset.buildingId = id;
            asset.displayName = name;
            asset.category = BuildingCategory.ResourceConversion;
            asset.buildCost = cost;
            asset.dailyIncome = default;
            asset.requiredWorkers = 0;
            asset.populationBonus = 0;
            asset.shipCapacityBonus = 0;
            asset.requiresRiverAdjacent = false;
            asset.requiresCoastAdjacent = false;
            asset.isResourceConverter = true;
            asset.conversionSource = source;
            asset.convertsGoldToOthers = goldToOthers;
            EditorUtility.SetDirty(asset);
            catalog.buildings.Add(asset);
        }

        private static void AddUnit(GameCatalogSO catalog, string id, string name, UnitClass unitClass, UnitRoleTag role,
            int hp, int dmg, int range, ResourceBundle cost, string[] reqBuildings, float archerDmgMult,
            bool onlyWalls, int siegeDmg, params UnitCounterRule[] counters)
        {
            UnitDefinitionSO asset = CreateOrLoadAsset<UnitDefinitionSO>($"{RootPath}/Units/{id}.asset");
            asset.unitId = id;
            asset.displayName = name;
            asset.unitClass = unitClass;
            asset.roleTag = role;
            asset.maxHealth = hp;
            asset.baseDamage = dmg;
            asset.range = range;
            asset.buildCost = cost;
            asset.requiredBuildingIds = reqBuildings;
            asset.incomingArcherDamageMultiplier = archerDmgMult;
            asset.targetsOnlyWalls = onlyWalls;
            asset.siegeWallDamage = siegeDmg;
            asset.counterRules.Clear();
            if (counters != null) asset.counterRules.AddRange(counters);
            EditorUtility.SetDirty(asset);
            catalog.units.Add(asset);
        }

        private static void AddShip(GameCatalogSO catalog, ShipType type, string name, ResourceBundle cost,
            int hp, int dmg, int slotCost, int troopCap)
        {
            ShipDefinitionSO asset = CreateOrLoadAsset<ShipDefinitionSO>($"{RootPath}/Ships/{type}.asset");
            asset.shipType = type;
            asset.displayName = name;
            asset.buildCost = cost;
            asset.maxHealth = hp;
            asset.damage = dmg;
            asset.shipSlotCost = slotCost;
            asset.troopCapacity = troopCap;
            EditorUtility.SetDirty(asset);
            catalog.ships.Add(asset);
        }

        private static void AddWall(GameCatalogSO catalog, WallType type, string name, ResourceBundle cost,
            int hp, int lengthUnits, bool isGate)
        {
            WallDefinitionSO asset = CreateOrLoadAsset<WallDefinitionSO>($"{RootPath}/Walls/{type}.asset");
            asset.wallType = type;
            asset.displayName = name;
            asset.buildCost = cost;
            asset.maxHealth = hp;
            asset.gridLengthUnits = lengthUnits;
            asset.isGate = isGate;
            EditorUtility.SetDirty(asset);
            catalog.walls.Add(asset);
        }

        private static T CreateOrLoadAsset<T>(string path) where T : ScriptableObject
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;

            T instance = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(instance, path);
            return instance;
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath).Replace("\\", "/");
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }
            string folderName = Path.GetFileName(assetPath);
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}
#endif
