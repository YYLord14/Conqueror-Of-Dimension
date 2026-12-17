using UnityEngine;
using ConquerorOfDimension;

namespace ConquerorOfDimension.Data
{
    [CreateAssetMenu(fileName = "BuildingDefinition", menuName = "Conqueror Of Dimension/Building Definition")]
    public class BuildingDefinitionSO : ScriptableObject
    {
        public string buildingId;
        public string displayName;
        public BuildingCategory category;

        [Header("Maliyet ve İşgücü")]
        public ResourceBundle buildCost;
        [Min(0)] public int requiredWorkers = 0;

        [Header("Günlük Üretim ve Kapasite")]
        public ResourceBundle dailyIncome;
        [Min(0)] public int populationBonus = 0;
        [Min(0)] public int shipCapacityBonus = 0;

        [Header("Coğrafi Gereksinimler")]
        public bool requiresRiverAdjacent = false;
        public bool requiresCoastAdjacent = false;

        [Header("Özel Kilitler")]
        public bool unlocksCommanders = false;
        public bool unlocksTrade = false;
        public bool unlocksTreaties = false;
        public bool isResourceConverter = false;
        public ResourceType conversionSource = ResourceType.Wood;
        public bool convertsGoldToOthers = false;
    }
}
