using UnityEngine;
using ConquerorOfDimension;

namespace ConquerorOfDimension.Data
{
    [CreateAssetMenu(fileName = "ShipDefinition", menuName = "Conqueror Of Dimension/Ship Definition")]
    public class ShipDefinitionSO : ScriptableObject
    {
        public ShipType shipType;
        public string displayName;
        public ResourceBundle buildCost;

        [Header("İstatistikler")]
        [Min(1)] public int maxHealth = 600;
        [Min(0)] public int damage = 0;
        [Min(1)] public int shipSlotCost = 1;
        [Min(0)] public int troopCapacity = 0;
    }
}
