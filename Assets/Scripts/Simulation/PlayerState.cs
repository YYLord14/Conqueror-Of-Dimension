using System;
using System.Collections.Generic;
using UnityEngine;
using ConquerorOfDimension.Data;

namespace ConquerorOfDimension.Simulation
{
    [Serializable]
    public struct DailyStatSnapshot
    {
        public int day;
        public int score;
        public int soldierCount;
        public int workerCount;
        public int battlesWon;
        public int producedWood;
        public int producedFood;
        public int producedStone;
        public int producedIron;
        public int producedGold;
    }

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
        public int unlockedCaptainSlots = 1;
        public int domesticConversionCount = 0;
        public Dictionary<string, int> conversionCountByKey = new Dictionary<string, int>();
        public int battlesWon = 0;
        public ResourceBundle totalProducedResources;
        public List<DailyStatSnapshot> dailyStats = new List<DailyStatSnapshot>();

        public int GetInflationPercent() => domesticConversionCount * 10;

        public int GetAdjustedConversionCost(int baseAmount)
        {
            if (baseAmount <= 0) return 0;
            return Mathf.RoundToInt(baseAmount * (1f + domesticConversionCount * 0.10f));
        }

        private static string ConversionKey(ResourceType src, ResourceType dst) => $"{(int)src}_{(int)dst}";

        public int GetConversionCount(ResourceType src, ResourceType dst)
        {
            string key = ConversionKey(src, dst);
            return conversionCountByKey.TryGetValue(key, out int c) ? c : 0;
        }

        public int GetConversionInflationTier(ResourceType src, ResourceType dst) => GetConversionCount(src, dst) / 3;

        public int GetConversionInflationPercent(ResourceType src, ResourceType dst) => GetConversionInflationTier(src, dst) * 10;

        public int GetInflatedOutputAmount(ResourceType src, ResourceType dst, int baseOutput)
        {
            if (baseOutput <= 0) return 0;
            int tier = GetConversionInflationTier(src, dst);
            return Mathf.Max(1, Mathf.RoundToInt(baseOutput * Mathf.Pow(0.90f, tier)));
        }

        public void IncrementConversionCount(ResourceType src, ResourceType dst)
        {
            string key = ConversionKey(src, dst);
            conversionCountByKey[key] = GetConversionCount(src, dst) + 1;
        }

        public List<SettlementInstance> settlements = new List<SettlementInstance>();
        public List<Army> armies = new List<Army>();
        public List<Fleet> fleets = new List<Fleet>();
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

        public bool TryBuildShip(ShipDefinitionSO shipDef, Data.GameCatalogSO catalog, out string reason, SettlementInstance preferredHarbor = null)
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

            if (!resources.CanAfford(shipDef.buildCost))
            {
                reason = L.T("Insufficient resources for ship.", "Gemi için kaynak yetersiz.");
                return false;
            }

            SettlementInstance targetHarbor = (preferredHarbor != null && preferredHarbor.ownerPlayerId == playerId && preferredHarbor.GetShipCapacityBonus() > 0)
                ? preferredHarbor
                : null;

            if (targetHarbor == null)
            {
                int bestCount = int.MaxValue;
                for (int i = 0; i < settlements.Count; i++)
                {
                    SettlementInstance st = settlements[i];
                    if (st != null && st.GetShipCapacityBonus() > 0 && st.builtShips.Count < bestCount)
                    {
                        bestCount = st.builtShips.Count;
                        targetHarbor = st;
                    }
                }
            }

            bool isWarship = shipDef.damage > 0 && shipDef.troopCapacity == 0;
            if (isWarship && targetHarbor != null)
            {
                fleets.RemoveAll(f => f == null || !f.HasAliveShips());
                Fleet existingFleet = GetStationedFleetAtHarbor(targetHarbor.settlementId);
                if (existingFleet == null && fleets.Count >= unlockedCaptainSlots)
                {
                    reason = L.T(
                        $"Insufficient captains! ({fleets.Count}/{unlockedCaptainSlots}). Hire a Captain at Captain Guild to form another fleet.",
                        $"Yetersiz kaptan! ({fleets.Count}/{unlockedCaptainSlots}). Başka limanda donanma kurmak için Kaptan Locası'ndan kaptan alın.");
                    return false;
                }
            }

            resources.TrySpend(shipDef.buildCost);
            ships[shipDef.shipType] = GetShipCount(shipDef.shipType) + 1;

            if (targetHarbor != null)
            {
                targetHarbor.builtShips.Add(shipDef.shipType);
                if (isWarship)
                {
                    Fleet fleet = GetStationedFleetAtHarbor(targetHarbor.settlementId);
                    if (fleet == null)
                    {
                        fleet = new Fleet(
                            $"fleet_{playerId}_{targetHarbor.settlementId}_{fleets.Count + 1}",
                            playerId,
                            $"{displayName} Fleet #{fleets.Count + 1}",
                            targetHarbor.regionId,
                            targetHarbor.settlementId);
                        fleets.Add(fleet);
                    }
                    fleet.AddShips(shipDef, 1);
                }
            }

            reason = string.Empty;
            return true;
        }

        public Fleet GetStationedFleetAtHarbor(string harborId)
        {
            if (string.IsNullOrEmpty(harborId)) return null;
            for (int i = 0; i < fleets.Count; i++)
            {
                Fleet f = fleets[i];
                if (f != null && !f.isSailing && f.HasAliveShips() && f.originHarborId == harborId)
                    return f;
            }
            return null;
        }

        public bool TryRecruitCaptain(int goldCost, out string reason)
        {
            if (!HasBuildingAnywhere("captain_guild"))
            {
                reason = L.T("Build a Captain Guild first.", "Önce Kaptan Locası inşa etmelisiniz.");
                return false;
            }

            if (!resources.TrySpend(new ResourceBundle(0, 0, 0, 0, goldCost)))
            {
                reason = L.T($"Need {goldCost} Gold to hire a Captain.", $"Kaptan için {goldCost} Altın gerekli.");
                return false;
            }

            unlockedCaptainSlots++;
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

        public static bool IsUniqueEmpireBuilding(string buildingId)
        {
            if (string.IsNullOrEmpty(buildingId)) return false;
            return buildingId.EndsWith("_barracks") || buildingId.EndsWith("_guild");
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

        public string FormatMissingResources(ResourceBundle cost, int multiplier = 1)
        {
            var missing = new List<string>();
            if (resources.wood < cost.wood * multiplier) missing.Add($"{L.T("Wood", "Odun")} ({cost.wood * multiplier - resources.wood})");
            if (resources.food < cost.food * multiplier) missing.Add($"{L.T("Food", "Yemek")} ({cost.food * multiplier - resources.food})");
            if (resources.stone < cost.stone * multiplier) missing.Add($"{L.T("Stone", "Taş")} ({cost.stone * multiplier - resources.stone})");
            if (resources.iron < cost.iron * multiplier) missing.Add($"{L.T("Iron", "Demir")} ({cost.iron * multiplier - resources.iron})");
            if (resources.gold < cost.gold * multiplier) missing.Add($"{L.T("Gold", "Altın")} ({cost.gold * multiplier - resources.gold})");
            return string.Join(", ", missing);
        }

        public bool CanConstructBuilding(SettlementInstance settlement, BuildingDefinitionSO building, out string reason)
        {
            if (settlement == null || settlement.ownerPlayerId != playerId)
            {
                reason = L.T("You do not own this settlement.", "Bu yerleşke size ait değil.");
                return false;
            }

            if (building == null)
            {
                reason = L.T("Invalid building definition.", "Geçersiz bina tanımı.");
                return false;
            }

            if (IsUniqueEmpireBuilding(building.buildingId) && HasBuildingAnywhere(building.buildingId))
            {
                reason = L.T("Already owned.", "Zaten sahipsin.");
                return false;
            }

            if (!resources.CanAfford(building.buildCost))
            {
                string miss = FormatMissingResources(building.buildCost);
                reason = L.T($"Insufficient resources! Missing: {miss}.", $"Yetersiz kaynak! Eksik: {miss}.");
                return false;
            }

            if (!settlement.CanAddBuilding(building, settlement.GetAvailableLocalWorkers(), out reason))
            {
                return false;
            }

            reason = string.Empty;
            return true;
        }

        public bool TryConstructBuilding(SettlementInstance settlement, BuildingDefinitionSO building, out string reason)
        {
            if (!CanConstructBuilding(settlement, building, out reason))
                return false;

            resources.TrySpend(building.buildCost);
            settlement.AddBuilding(building);
            reason = string.Empty;
            return true;
        }

        public Army GetStationedArmyInRegion(string regionId)
        {
            if (string.IsNullOrEmpty(regionId)) return null;
            for (int i = 0; i < armies.Count; i++)
            {
                Army a = armies[i];
                if (a != null && !a.isMarching && a.HasAliveUnits() && a.currentRegionId == regionId)
                    return a;
            }
            return null;
        }

        public bool CanRecruitUnits(SettlementInstance settlement, UnitDefinitionSO unit, int count, out string reason)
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

            // Bölgede zaten bir ordu yoksa yeni ordu kurmak için komutan kontrolü
            armies.RemoveAll(a => a == null || !a.HasAliveUnits());
            Army existingRegionArmy = GetStationedArmyInRegion(settlement.regionId);
            if (existingRegionArmy == null && armies.Count >= unlockedCommanderSlots)
            {
                reason = L.T(
                    $"Insufficient commanders! ({armies.Count}/{unlockedCommanderSlots}). Hire a Commander at Commander Guild to form another army.",
                    $"Yetersiz komutan! ({armies.Count}/{unlockedCommanderSlots}). Başka bölgede ordu kurmak için Komutan Locası'ndan komutan alın.");
                return false;
            }

            if (!resources.CanAfford(unit.buildCost, count))
            {
                string miss = FormatMissingResources(unit.buildCost, count);
                reason = L.T($"Insufficient resources for {uName} (x{count})! Missing: {miss}.",
                    $"{uName} (x{count}) için yetersiz kaynak! Eksik: {miss}.");
                return false;
            }

            reason = string.Empty;
            return true;
        }

        public bool TryRecruitUnits(SettlementInstance settlement, UnitDefinitionSO unit, int count, out string reason)
        {
            if (!CanRecruitUnits(settlement, unit, count, out reason))
                return false;

            resources.TrySpend(unit.buildCost, count);

            Army regionArmy = GetStationedArmyInRegion(settlement.regionId);
            if (regionArmy == null)
            {
                regionArmy = new Army(
                    $"army_{playerId}_{settlement.regionId}_{armies.Count + 1}",
                    playerId,
                    $"{displayName} #{armies.Count + 1}",
                    settlement.regionId
                );
                regionArmy.originSettlementId = settlement.settlementId;
                armies.Add(regionArmy);
            }

            regionArmy.AddUnits(unit, count);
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

        public bool IsAtWarWith(PlayerState other)
        {
            if (other == null || other.playerId == playerId) return false;
            if (IsAlliedWith(other)) return false;
            return treatiesByPlayer.TryGetValue(other.playerId, out HashSet<TreatyType> treaties)
                && treaties.Contains(TreatyType.War);
        }

        public bool HasTradeAgreementWith(PlayerState other)
        {
            if (other == null) return false;
            if (other.playerId == playerId) return true;
            return treatiesByPlayer.TryGetValue(other.playerId, out HashSet<TreatyType> treaties)
                && treaties.Contains(TreatyType.Trade);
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
            totalProducedResources.Add(produced);
            resources.food -= foodConsumed;
            domesticConversionCount = Mathf.Max(0, domesticConversionCount - 2);
            var keys = new List<string>(conversionCountByKey.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                string k = keys[i];
                int next = Mathf.Max(0, conversionCountByKey[k] - 3);
                if (next <= 0) conversionCountByKey.Remove(k);
                else conversionCountByKey[k] = next;
            }
            isReady = false;
        }

        public int CalculateScore()
        {
            int soldiers = GetTotalSoldierCount();
            int workers = GetUsedWorkers();
            int totalProducedSum = totalProducedResources.wood + totalProducedResources.food +
                                   totalProducedResources.stone + totalProducedResources.iron + totalProducedResources.gold;
            return (soldiers * 10) + (workers * 15) + (battlesWon * 100) + (totalProducedSum / 5);
        }

        public void RecordDailySnapshot(int day)
        {
            DailyStatSnapshot snap = new DailyStatSnapshot
            {
                day = day,
                score = CalculateScore(),
                soldierCount = GetTotalSoldierCount(),
                workerCount = GetUsedWorkers(),
                battlesWon = battlesWon,
                producedWood = totalProducedResources.wood,
                producedFood = totalProducedResources.food,
                producedStone = totalProducedResources.stone,
                producedIron = totalProducedResources.iron,
                producedGold = totalProducedResources.gold
            };

            for (int i = 0; i < dailyStats.Count; i++)
            {
                if (dailyStats[i].day == day)
                {
                    dailyStats[i] = snap;
                    return;
                }
            }
            dailyStats.Add(snap);
        }
    }
}
