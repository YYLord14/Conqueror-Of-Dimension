using System.Collections.Generic;
using UnityEngine;
using ConquerorOfDimension;

namespace ConquerorOfDimension.Data
{
    [CreateAssetMenu(fileName = "GameCatalog", menuName = "Conqueror Of Dimension/Game Catalog")]
    public class GameCatalogSO : ScriptableObject
    {
        public List<SettlementDefinitionSO> settlements = new List<SettlementDefinitionSO>();
        public List<BuildingDefinitionSO> buildings = new List<BuildingDefinitionSO>();
        public List<UnitDefinitionSO> units = new List<UnitDefinitionSO>();
        public List<ShipDefinitionSO> ships = new List<ShipDefinitionSO>();
        public List<WallDefinitionSO> walls = new List<WallDefinitionSO>();

        public SettlementDefinitionSO GetSettlement(SettlementType type)
        {
            for (int i = 0; i < settlements.Count; i++)
            {
                if (settlements[i] != null && settlements[i].settlementType == type)
                    return settlements[i];
            }
            return null;
        }

        public BuildingDefinitionSO GetBuilding(string buildingId)
        {
            for (int i = 0; i < buildings.Count; i++)
            {
                if (buildings[i] != null && buildings[i].buildingId == buildingId)
                    return buildings[i];
            }
            return null;
        }

        public UnitDefinitionSO GetUnit(string unitId)
        {
            for (int i = 0; i < units.Count; i++)
            {
                if (units[i] != null && units[i].unitId == unitId)
                    return units[i];
            }
            return null;
        }

        public ShipDefinitionSO GetShip(ShipType type)
        {
            for (int i = 0; i < ships.Count; i++)
            {
                if (ships[i] != null && ships[i].shipType == type)
                    return ships[i];
            }
            return null;
        }

        public WallDefinitionSO GetWall(WallType type)
        {
            for (int i = 0; i < walls.Count; i++)
            {
                if (walls[i] != null && walls[i].wallType == type)
                    return walls[i];
            }
            return null;
        }
    }
}
