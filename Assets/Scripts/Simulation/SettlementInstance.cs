using System;
using System.Collections.Generic;
using UnityEngine;
using ConquerorOfDimension.Data;

namespace ConquerorOfDimension.Simulation
{
    [Serializable]
    public class WallSegmentInstance
    {
        public WallDefinitionSO definition;
        public int currentHealth;
        public Vector2Int gridStart;
        public Vector2Int gridEnd;

        public WallSegmentInstance(WallDefinitionSO definition, Vector2Int gridStart, Vector2Int gridEnd)
        {
            this.definition = definition;
            this.currentHealth = definition != null ? definition.maxHealth : 0;
            this.gridStart = gridStart;
            this.gridEnd = gridEnd;
        }

        public bool IsStanding => definition != null && currentHealth > 0;
    }

    [Serializable]
    public class SettlementInstance
    {
        public string settlementId;
        public int ownerPlayerId;
        public string regionId;
        public SettlementDefinitionSO definition;

        [Header("Bölge Izgara Konumu")]
        public int originX;
        public int originY;
        public int width;
        public int height;

        [Header("Coğrafi Erişim")]
        public bool hasRiverAccess;
        public bool hasCoastAccess;

        [Header("İç Binalar, Surlar ve Garnizon")]
        public List<BuildingDefinitionSO> buildings = new List<BuildingDefinitionSO>();
        public List<WallSegmentInstance> walls = new List<WallSegmentInstance>();
        public List<ShipType> builtShips = new List<ShipType>();
        public Army garrison;
        public int dailyMilitiaProduction = 0;

        public static readonly ResourceBundle MilitiaCost = new ResourceBundle(20, 30, 20, 0, 0);

        public bool CanProduceMilitia()
        {
            if (definition == null) return false;
            return definition.settlementType == SettlementType.Capital
                || definition.settlementType == SettlementType.City
                || definition.settlementType == SettlementType.Fortress;
        }

        public SettlementInstance(
            string settlementId,
            int ownerPlayerId,
            string regionId,
            SettlementDefinitionSO definition,
            int originX,
            int originY,
            bool hasRiverAccess,
            bool hasCoastAccess,
            int overrideWidth = -1,
            int overrideHeight = -1)
        {
            this.settlementId = settlementId;
            this.ownerPlayerId = ownerPlayerId;
            this.regionId = regionId;
            this.definition = definition;
            this.originX = originX;
            this.originY = originY;
            this.width = overrideWidth > 0 ? overrideWidth : (definition != null ? definition.gridWidth : 2);
            this.height = overrideHeight > 0 ? overrideHeight : (definition != null ? definition.gridHeight : 2);
            this.hasRiverAccess = hasRiverAccess;
            this.hasCoastAccess = hasCoastAccess;
            this.garrison = new Army($"garrison_{settlementId}", ownerPlayerId, "Garnizon", regionId);
        }

        public int MaxBuildingSlots => definition != null ? definition.buildingSlotCapacity : 0;
        public int UsedBuildingSlots => buildings.Count;
        public int RemainingBuildingSlots => Mathf.Max(0, MaxBuildingSlots - UsedBuildingSlots);

        public bool CanAddBuilding(BuildingDefinitionSO building, int availableWorkers, out string reason)
        {
            if (building == null)
            {
                reason = L.T("Invalid building definition.", "Geçersiz bina tanımı.");
                return false;
            }

            string bName = L.Name(building.buildingId, building.displayName);
            string sName = definition != null ? L.Name(definition.settlementType.ToString(), definition.displayName) : "Settlement";

            if (RemainingBuildingSlots <= 0)
            {
                reason = L.T($"No empty building slots left in {sName} ({UsedBuildingSlots}/{MaxBuildingSlots}).",
                    $"{sName} içinde boş bina slotu kalmadı ({UsedBuildingSlots}/{MaxBuildingSlots}).");
                return false;
            }

            if (building.requiresRiverAdjacent && !hasRiverAccess)
            {
                reason = L.T($"{bName} requires this settlement to touch a river.",
                    $"{bName} yalnızca nehre bitişik kurulan yerleşkelere inşa edilebilir.");
                return false;
            }

            if (building.requiresCoastAdjacent && !hasCoastAccess)
            {
                reason = L.T($"{bName} requires this settlement to touch sea/water.",
                    $"{bName} yalnızca denize/suya bitişik kurulan yerleşkelere inşa edilebilir.");
                return false;
            }

            if ((building.buildingId == "fishing_ship" || building.buildingId == "whaling_ship") &&
                (definition == null || definition.settlementType != SettlementType.Harbor))
            {
                reason = L.T($"{bName} can only be built inside a Harbor!",
                    $"{bName} yalnızca Liman yerleşkesinde üretilebilir!");
                return false;
            }

            if (availableWorkers < building.requiredWorkers)
            {
                reason = L.T($"Not enough workers in {sName}! Need: {building.requiredWorkers}, Idle: {availableWorkers}.",
                    $"{sName} yerleşkesinde yeterli işçi yok! Gereken: {building.requiredWorkers}, Boşta: {availableWorkers}.");
                return false;
            }

            reason = string.Empty;
            return true;
        }

        public void AddBuilding(BuildingDefinitionSO building)
        {
            if (building != null)
            {
                buildings.Add(building);
            }
        }

        public void AddWall(WallDefinitionSO wallDef, Vector2Int start, Vector2Int end)
        {
            if (wallDef != null)
            {
                walls.Add(new WallSegmentInstance(wallDef, start, end));
            }
        }

        public bool HasBuilding(string buildingId)
        {
            for (int i = 0; i < buildings.Count; i++)
            {
                if (buildings[i] != null && buildings[i].buildingId == buildingId)
                    return true;
            }
            return false;
        }

        public ResourceBundle GetDailyIncome()
        {
            ResourceBundle total = default;
            for (int i = 0; i < buildings.Count; i++)
            {
                if (buildings[i] != null)
                    total.Add(buildings[i].dailyIncome);
            }
            return total;
        }

        public int GetTotalRequiredWorkers()
        {
            int total = 0;
            for (int i = 0; i < buildings.Count; i++)
            {
                if (buildings[i] != null)
                    total += buildings[i].requiredWorkers;
            }
            return total;
        }

        public int GetPopulationBonus()
        {
            int total = 0;
            for (int i = 0; i < buildings.Count; i++)
            {
                if (buildings[i] != null)
                    total += buildings[i].populationBonus;
            }
            return total;
        }

        public int GetLocalPopulation() => GetPopulationBonus();

        public int GetAvailableLocalWorkers() => Mathf.Max(0, GetLocalPopulation() - GetTotalRequiredWorkers());

        public int GetShipCapacityBonus()
        {
            int total = definition != null ? definition.shipCapacityBonus : 0;
            for (int i = 0; i < buildings.Count; i++)
            {
                if (buildings[i] != null)
                    total += buildings[i].shipCapacityBonus;
            }
            return total;
        }

        public int GetTotalStandingWallHealth()
        {
            int total = 0;
            for (int i = 0; i < walls.Count; i++)
            {
                if (walls[i].IsStanding)
                    total += walls[i].currentHealth;
            }
            return total;
        }

        public void TransferOwnership(int newOwnerPlayerId)
        {
            ownerPlayerId = newOwnerPlayerId;
            dailyMilitiaProduction = 0;
            if (garrison != null)
            {
                garrison.ownerPlayerId = newOwnerPlayerId;
            }
        }

        public bool RemoveBuildingAt(int index, out BuildingDefinitionSO removed)
        {
            removed = null;
            if (index < 0 || index >= buildings.Count) return false;
            removed = buildings[index];
            buildings.RemoveAt(index);
            return removed != null;
        }

        public bool RemoveWallAt(int index, out WallSegmentInstance removed)
        {
            removed = null;
            if (index < 0 || index >= walls.Count) return false;
            removed = walls[index];
            walls.RemoveAt(index);
            return removed != null;
        }
    }
}
