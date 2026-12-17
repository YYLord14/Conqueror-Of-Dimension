using UnityEngine;
using ConquerorOfDimension;

namespace ConquerorOfDimension.Data
{
    [CreateAssetMenu(fileName = "SettlementDefinition", menuName = "Conqueror Of Dimension/Settlement Definition")]
    public class SettlementDefinitionSO : ScriptableObject
    {
        public SettlementType settlementType;
        public string displayName;
        public ResourceBundle buildCost;

        [Header("Harita Izgara Boyutu")]
        [Min(1)] public int gridWidth = 2;
        [Min(1)] public int gridHeight = 2;

        [Header("Kapasiteler")]
        [Min(1)] public int buildingSlotCapacity = 20;
        [Min(0)] public int shipCapacityBonus = 0;

        [Header("Yerleşim Kuralları")]
        public bool requiresCoast = false;
        public bool canBeBuiltManually = true;
    }
}
