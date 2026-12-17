using System;
using System.Collections.Generic;
using UnityEngine;

namespace ConquerorOfDimension
{
    public enum GameLanguage
    {
        English = 0,
        Turkish = 1
    }

    public static class L
    {
        private const string PrefKey = "COD_Language";
        private static bool loaded = false;
        private static GameLanguage current = GameLanguage.English;

        public static event Action<GameLanguage> OnLanguageChanged;

        public static GameLanguage CurrentLanguage
        {
            get
            {
                if (!loaded)
                {
                    loaded = true;
                    current = (GameLanguage)PlayerPrefs.GetInt(PrefKey, (int)GameLanguage.English);
                }
                return current;
            }
        }

        public static bool IsTurkish => CurrentLanguage == GameLanguage.Turkish;

        public static void SetLanguage(GameLanguage lang)
        {
            loaded = true;
            if (current == lang) return;
            current = lang;
            PlayerPrefs.SetInt(PrefKey, (int)lang);
            PlayerPrefs.Save();
            OnLanguageChanged?.Invoke(current);
        }

        public static string T(string en, string tr)
        {
            return IsTurkish ? tr : en;
        }

        private static readonly Dictionary<string, string> IdToEnglish = new Dictionary<string, string>
        {
            // Settlements
            { "Capital", "Capital" },
            { "Village", "Village" },
            { "Town", "Town" },
            { "City", "City" },
            { "Fortress", "Fortress" },
            { "Harbor", "Harbor" },

            // Economy Buildings
            { "lumber_hut", "Lumber Hut" },
            { "lumber_camp", "Lumber Camp" },
            { "sawmill", "Sawmill" },
            { "stone_gatherer", "Stone Gatherer" },
            { "stone_quarry", "Stone Quarry" },
            { "stone_mine", "Stone Mine" },
            { "berry_gatherer", "Berry Gatherer" },
            { "hunter_hut", "Hunter Hut" },
            { "garden", "Garden" },
            { "farm", "Farm" },
            { "fishing_boat", "Fishing Boat" },
            { "fishing_ship", "Fishing Ship" },
            { "whaling_ship", "Whaling Ship" },
            { "iron_smelter", "Iron Smelter" },
            { "iron_mine", "Iron Mine" },
            { "river_gold", "River Gold Pan" },
            { "gold_mine", "Gold Mine" },

            // Social, Naval, Military, Political, Conversion
            { "house", "House" },
            { "stone_manor", "Stone Manor" },
            { "pier", "Pier" },
            { "dock", "Dock" },
            { "infantry_barracks", "Infantry Barracks" },
            { "archery_barracks", "Archery Range" },
            { "horse_stable", "Horse Stable" },
            { "cavalry_barracks", "Cavalry Barracks" },
            { "siege_workshop", "Siege Workshop" },
            { "trade_guild", "Trade Guild" },
            { "council_hall", "Council Hall" },
            { "commander_guild", "Commander Guild" },
            { "wood_guild", "Wood Guild" },
            { "stone_guild", "Stone Guild" },
            { "food_guild", "Food Guild" },
            { "iron_guild", "Iron Guild" },
            { "gold_guild", "Gold Guild" },

            // Units
            { "swordsman_militia", "Swordsman Militia" },
            { "spearman_militia", "Spearman Militia" },
            { "shield_soldier", "Shieldbearer" },
            { "axeman", "Axeman" },
            { "archer", "Archer" },
            { "composite_archer", "Composite Bow" },
            { "heavy_crossbowman", "Heavy Crossbow" },
            { "light_cavalry", "Light Cavalry" },
            { "heavy_cavalry", "Heavy Cavalry" },
            { "lancer", "Lancer" },
            { "battering_ram", "Battering Ram" },
            { "catapult", "Catapult" },
            { "trebuchet", "Trebuchet" },

            // Walls
            { "WoodenWall", "Wooden Wall" },
            { "WoodenGate", "Wooden Gate" },
            { "StoneWall", "Stone Wall" },
            { "StoneGate", "Stone Gate" },
            { "IronPortcullisGate", "Iron Gate" }
        };

        public static string Name(string id, string turkishFallback)
        {
            if (IsTurkish) return turkishFallback;
            if (!string.IsNullOrEmpty(id) && IdToEnglish.TryGetValue(id, out string en)) return en;
            return turkishFallback;
        }
    }
}
