using System;
using System.Collections.Generic;
using UnityEngine;
using ConquerorOfDimension.Data;

namespace ConquerorOfDimension.Simulation
{
    [Serializable]
    public class PlayerState
    {
        public int playerId;
        public int teamId;
        public string displayName;
        public bool isReady;
        public bool isAlive = true;

        public ResourceBundle resources;
        public int basePopulation;
        public int unlockedCommanderSlots = 1;

        public List<SettlementInstance> settlements = new List<SettlementInstance>();
        public List<Army> armies = new List<Army>();
        public Dictionary<ShipType, int> ships = new Dictionary<ShipType, int>();
        public Dictionary<int, HashSet<TreatyType>> treatiesByPlayer = new Dictionary<int, HashSet<TreatyType>>();
        public HashSet<string> approvedBridgeIds = new HashSet<string>();
        public HashSet<string> approvedGateIds = new HashSet<string>();

        public PlayerState(int playerId, int teamId, string displayName, ResourceBundle startingResources, int basePopulation)
        {
            this.playerId = playerId;
            this.teamId = teamId;
            this.displayName = displayName;
            this.resources = startingResources;
            this.basePopulation = basePopulation;
        }

        public int GetTotalPopulation()
        {
            int total = basePopulation;
            for (int i = 0; i < settlements.Count; i++)
            {
                total += settlements[i].GetLocalPopulation();
            }
            return total;
        }

        public int GetUsedWorkers()
        {
            int total = 0;
            for (int i = 0; i < settlements.Count; i++)
            {
                total += settlements[i].GetTotalRequiredWorkers();
            }
            return total;
        }

        public int GetAvailableWorkers()
        {
            int total = basePopulation;
            for (int i = 0; i < settlements.Count; i++)
            {
                total += settlements[i].GetAvailableLocalWorkers();
            }
            return Mathf.Max(0, total);
        }

        public int GetTotalShipCapacity()
        {
            int total = 0;
            for (int i = 0; i < settlements.Count; i++)
            {
                total += settlements[i].GetShipCapacityBonus();
            }
            return total;
        }

        public int GetShipCount(ShipType type)
        {
            return ships.TryGetValue(type, out int c) ? c : 0;
        }

        public int GetUsedShipSlots(Data.GameCatalogSO catalog)
        {
            if (catalog == null) return 0;
            int used = 0;
            foreach (var kvp in ships)
            {
                ShipDefinitionSO def = catalog.GetShip(kvp.Key);
                if (def != null) used += def.shipSlotCost * kvp.Value;
            }
            return used;
        }

        public int GetTotalTroopTransportCapacity(Data.GameCatalogSO catalog)
        {
            if (catalog == null) return 0;
            int cap = 0;
            foreach (var kvp in ships)
            {
                ShipDefinitionSO def = catalog.GetShip(kvp.Key);
                if (def != null) cap += def.troopCapacity * kvp.Value;
            }
            return cap;
        }

        public bool TryBuildShip(ShipDefinitionSO shipDef, Data.GameCatalogSO catalog, out string reason)
        {
            if (shipDef == null)
            {
                reason = L.T("Invalid ship definition.", "Geçersiz gemi tanımı.");
                return false;
            }

            int totalCap = GetTotalShipCapacity();
            int usedCap = GetUsedShipSlots(catalog);
            if (totalCap <= 0)
            {
                reason = L.T("Build a Harbor, Pier, or Dock first.", "Önce Liman, İskele veya Rıhtım kurmalısınız.");
                return false;
            }

            if (usedCap + shipDef.shipSlotCost > totalCap)
            {
                reason = L.T($"Not enough ship slots ({usedCap}/{totalCap}).", $"Yetersiz gemi kapasitesi ({usedCap}/{totalCap}).");
                return false;
            }

            if (!resources.TrySpend(shipDef.buildCost))
            {
                reason = L.T("Insufficient resources for ship.", "Gemi için kaynak yetersiz.");
                return false;
            }

            ships[shipDef.shipType] = GetShipCount(shipDef.shipType) + 1;
            reason = string.Empty;
            return true;
        }

        public bool TryRecruitCommander(int goldCost, out string reason)
        {
            if (!HasBuildingAnywhere("commander_guild"))
            {
                reason = L.T("Build a Commander Guild first.", "Önce Komutan Locası inşa etmelisiniz.");
                return false;
            }

            if (!resources.TrySpend(new ResourceBundle(0, 0, 0, 0, goldCost)))
            {
                reason = L.T($"Need {goldCost} Gold to hire a Commander.", $"Komutan için {goldCost} Altın gerekli.");
                return false;
            }

            unlockedCommanderSlots++;
            reason = string.Empty;
            return true;
        }

        public int GetTotalSoldierCount()
        {
            int total = 0;
            for (int i = 0; i < armies.Count; i++)
            {
                total += armies[i].GetTotalSoldierCount();
            }
            for (int i = 0; i < settlements.Count; i++)
            {
                if (settlements[i].garrison != null)
                    total += settlements[i].garrison.GetTotalSoldierCount();
            }
            return total;
        }

        public bool HasBuildingAnywhere(string buildingId)
        {
            for (int i = 0; i < settlements.Count; i++)
            {
                if (settlements[i].HasBuilding(buildingId))
                    return true;
            }
            return false;
        }

        public bool HasAllRequiredBuildingsInEmpire(string[] requiredBuildingIds)
        {
            if (requiredBuildingIds == null || requiredBuildingIds.Length == 0) return true;
            for (int i = 0; i < requiredBuildingIds.Length; i++)
            {
                if (!HasBuildingAnywhere(requiredBuildingIds[i]))
                    return false;
            }
            return true;
        }

        public bool TryConstructBuilding(SettlementInstance settlement, BuildingDefinitionSO building, out string reason)
        {
            if (settlement == null || settlement.ownerPlayerId != playerId)
            {
                reason = L.T("You do not own this settlement.", "Bu yerleşke size ait değil.");
                return false;
            }

            if (!resources.CanAfford(building.buildCost))
            {
                reason = L.T("Insufficient resources.", "Kaynak yetersiz.");
                return false;
            }

            if (!settlement.CanAddBuilding(building, settlement.GetAvailableLocalWorkers(), out reason))
            {
                return false;
            }

            resources.TrySpend(building.buildCost);
            settlement.AddBuilding(building);
            reason = string.Empty;
            return true;
        }

        public bool TryRecruitUnits(SettlementInstance settlement, UnitDefinitionSO unit, int count, out string reason)
        {
            if (settlement == null || settlement.ownerPlayerId != playerId || unit == null || count <= 0)
            {
                reason = L.T("Invalid unit recruitment request.", "Geçersiz asker üretim isteği.");
                return false;
            }

            string uName = L.Name(unit.unitId, unit.displayName);
            if (!HasAllRequiredBuildingsInEmpire(unit.requiredBuildingIds))
            {
                reason = L.T($"Required military building(s) missing for {uName}.",
                    $"{uName} için gerekli askeri bina(lar) inşa edilmemiş.");
                return false;
            }

            if (!resources.TrySpend(unit.buildCost, count))
            {
                reason = L.T($"Insufficient resources for {uName} (x{count}).",
                    $"{uName} (x{count}) için kaynak yetersiz.");
                return false;
            }

            settlement.garrison.AddUnits(unit, count);
            reason = string.Empty;
            return true;
        }

        public bool IsAlliedWith(PlayerState other)
        {
            if (other == null) return false;
            if (other.playerId == playerId) return true;
            if (teamId == other.teamId) return true;
            return treatiesByPlayer.TryGetValue(other.playerId, out HashSet<TreatyType> treaties)
                && treaties.Contains(TreatyType.Alliance);
        }

        public bool HasCeasefireWith(PlayerState other)
        {
            if (other == null) return false;
            return treatiesByPlayer.TryGetValue(other.playerId, out HashSet<TreatyType> treaties)
                && treaties.Contains(TreatyType.Ceasefire);
        }

        public bool HasMilitaryAccessTo(PlayerState other)
        {
            if (other == null) return false;
            if (IsAlliedWith(other)) return true;
            return treatiesByPlayer.TryGetValue(other.playerId, out HashSet<TreatyType> treaties)
                && treaties.Contains(TreatyType.MilitaryAccess);
        }

        public void SetTreaty(int otherPlayerId, TreatyType treaty, bool active)
        {
            if (!treatiesByPlayer.TryGetValue(otherPlayerId, out HashSet<TreatyType> set))
            {
                set = new HashSet<TreatyType>();
                treatiesByPlayer[otherPlayerId] = set;
            }

            if (active) set.Add(treaty);
            else set.Remove(treaty);
        }

        public ResourceBundle CalculateDailyIncome()
        {
            ResourceBundle income = default;
            for (int i = 0; i < settlements.Count; i++)
            {
                income.Add(settlements[i].GetDailyIncome());
            }
            return income;
        }

        public int CalculateDailyFoodConsumption(int workerFoodPerDay, int soldierFoodPerDay)
        {
            return (GetUsedWorkers() * workerFoodPerDay) + (GetTotalSoldierCount() * soldierFoodPerDay);
        }

        public void ProcessEndOfDay(int workerFoodPerDay, int soldierFoodPerDay, out ResourceBundle produced, out int foodConsumed)
        {
            produced = CalculateDailyIncome();
            foodConsumed = CalculateDailyFoodConsumption(workerFoodPerDay, soldierFoodPerDay);

            resources.Add(produced);
            resources.food -= foodConsumed;
            isReady = false;
        }
    }
}
