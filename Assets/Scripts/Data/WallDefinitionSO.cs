using UnityEngine;
using ConquerorOfDimension;

namespace ConquerorOfDimension.Data
{
    [CreateAssetMenu(fileName = "WallDefinition", menuName = "Conqueror Of Dimension/Wall Definition")]
    public class WallDefinitionSO : ScriptableObject
    {
        public WallType wallType;
        public string displayName;
        public ResourceBundle buildCost;

        [Header("Savunma İstatistikleri")]
        [Min(1)] public int maxHealth = 2000;
        [Min(1)] public int gridLengthUnits = 1;
        public bool isGate = false;
    }
}
