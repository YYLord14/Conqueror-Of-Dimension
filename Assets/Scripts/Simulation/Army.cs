using System;
using System.Collections.Generic;
using UnityEngine;
using ConquerorOfDimension.Data;

namespace ConquerorOfDimension.Simulation
{
    [Serializable]
    public class UnitStack
    {
        public UnitDefinitionSO definition;
        public int count;
        public int frontUnitRemainingHp;

        public UnitStack(UnitDefinitionSO definition, int count)
        {
            this.definition = definition;
            this.count = Mathf.Max(0, count);
            this.frontUnitRemainingHp = (definition != null && this.count > 0) ? definition.maxHealth : 0;
        }

        public bool IsAlive => definition != null && count > 0 && frontUnitRemainingHp > 0;

        public int TotalHealth
        {
            get
            {
                if (!IsAlive) return 0;
                return (count - 1) * definition.maxHealth + frontUnitRemainingHp;
            }
        }

        public UnitStack Clone()
        {
            UnitStack copy = new UnitStack(definition, count);
            copy.frontUnitRemainingHp = frontUnitRemainingHp;
            return copy;
        }

        /// <summary>
        /// Gelen efektif hasarı öndeki askerden başlayarak sırayla uygular, artan hasar boşa gitmez.
        /// Dönen değer: Gerçekleşen efektif hasar.
        /// </summary>
        public int ApplyEffectiveDamage(int effectiveDamage)
        {
            if (!IsAlive || effectiveDamage <= 0) return 0;

            int startingHp = TotalHealth;
            int remainingToDeal = effectiveDamage;

            while (remainingToDeal > 0 && count > 0)
            {
                if (remainingToDeal >= frontUnitRemainingHp)
                {
                    remainingToDeal -= frontUnitRemainingHp;
                    count--;
                    frontUnitRemainingHp = count > 0 ? definition.maxHealth : 0;
                }
                else
                {
                    frontUnitRemainingHp -= remainingToDeal;
                    remainingToDeal = 0;
                }
            }

            return startingHp - TotalHealth;
        }
    }

    [Serializable]
    public class Army
    {
        public string armyId;
        public int ownerPlayerId;
        public string commanderName;

        [Header("Konum ve Sefer")]
        public string currentRegionId;
        public string originRegionId;
        public string targetRegionId;
        public string targetSettlementId;
        public string originSettlementId;
        public bool isMarching;
        public int remainingTravelDays;
        public int totalTravelDays;
        public string blockingWallId;
        public bool viaSea;
        public List<string> routeRegionIds = new List<string>();

        [Header("Öncelik Sırasına Göre Dizilmiş Birlikler (0 = En Ön)")]
        public List<UnitStack> formation = new List<UnitStack>();

        public Army(string armyId, int ownerPlayerId, string commanderName, string currentRegionId)
        {
            this.armyId = armyId;
            this.ownerPlayerId = ownerPlayerId;
            this.commanderName = commanderName;
            this.currentRegionId = currentRegionId;
        }

        public void AddUnits(UnitDefinitionSO unit, int amount)
        {
            if (unit == null || amount <= 0) return;

            for (int i = 0; i < formation.Count; i++)
            {
                if (formation[i].definition == unit)
                {
                    if (formation[i].count == 0)
                    {
                        formation[i].frontUnitRemainingHp = unit.maxHealth;
                    }
                    formation[i].count += amount;
                    return;
                }
            }

            formation.Add(new UnitStack(unit, amount));
        }

        public int GetTotalSoldierCount()
        {
            int total = 0;
            for (int i = 0; i < formation.Count; i++)
            {
                if (formation[i].IsAlive) total += formation[i].count;
            }
            return total;
        }

        public bool HasAliveUnits() => GetTotalSoldierCount() > 0;

        public void MoveStack(int index, int delta)
        {
            int target = index + delta;
            if (index < 0 || index >= formation.Count || target < 0 || target >= formation.Count) return;
            UnitStack temp = formation[index];
            formation[index] = formation[target];
            formation[target] = temp;
        }

        public void StartMarch(string destinationRegionId, int travelDays, List<string> route = null)
        {
            originRegionId = currentRegionId;
            targetRegionId = destinationRegionId;
            totalTravelDays = Mathf.Max(1, travelDays);
            remainingTravelDays = totalTravelDays;
            isMarching = true;
            routeRegionIds = route != null ? new List<string>(route) : new List<string>();
        }

        public void RerouteOrRetreat(string newTargetRegionId, int newTravelDays, List<string> newRoute = null)
        {
            StartMarch(newTargetRegionId, newTravelDays, newRoute);
        }

        /// <summary>
        /// Gün sonunda seferi 1 gün ilerletir. Hedefe vardıysa true döner.
        /// </summary>
        public bool AdvanceMarchDay()
        {
            if (!isMarching) return false;

            remainingTravelDays--;
            if (remainingTravelDays <= 0)
            {
                isMarching = false;
                currentRegionId = targetRegionId;
                remainingTravelDays = 0;
                return true;
            }

            return false;
        }
    }

    [Serializable]
    public class ShipStack
    {
        public ShipDefinitionSO definition;
        public int count;
        public int frontShipRemainingHp;

        public ShipStack(ShipDefinitionSO definition, int count)
        {
            this.definition = definition;
            this.count = Mathf.Max(0, count);
            this.frontShipRemainingHp = (definition != null && this.count > 0) ? definition.maxHealth : 0;
        }

        public bool IsAlive => definition != null && count > 0 && frontShipRemainingHp > 0;

        public int ApplyDamage(int damage)
        {
            if (!IsAlive || damage <= 0) return 0;
            int startHp = (count - 1) * definition.maxHealth + frontShipRemainingHp;
            int rem = damage;
            while (rem > 0 && count > 0)
            {
                if (rem >= frontShipRemainingHp)
                {
                    rem -= frontShipRemainingHp;
                    count--;
                    frontShipRemainingHp = count > 0 ? definition.maxHealth : 0;
                }
                else
                {
                    frontShipRemainingHp -= rem;
                    rem = 0;
                }
            }
            int endHp = IsAlive ? (count - 1) * definition.maxHealth + frontShipRemainingHp : 0;
            return startHp - endHp;
        }
    }

    [Serializable]
    public class Fleet
    {
        public string fleetId;
        public int ownerPlayerId;
        public string captainName;
        public string currentRegionId;
        public string originHarborId;
        public string targetRegionId;
        public string targetHarborId;
        public bool isSailing;
        public int remainingTravelDays;
        public int totalTravelDays;
        public List<ShipStack> ships = new List<ShipStack>();

        public Fleet(string fleetId, int ownerPlayerId, string captainName, string currentRegionId, string originHarborId)
        {
            this.fleetId = fleetId;
            this.ownerPlayerId = ownerPlayerId;
            this.captainName = captainName;
            this.currentRegionId = currentRegionId;
            this.originHarborId = originHarborId;
        }

        public void AddShips(ShipDefinitionSO def, int amount)
        {
            if (def == null || amount <= 0) return;
            for (int i = 0; i < ships.Count; i++)
            {
                if (ships[i].definition == def)
                {
                    if (ships[i].count == 0) ships[i].frontShipRemainingHp = def.maxHealth;
                    ships[i].count += amount;
                    return;
                }
            }
            ships.Add(new ShipStack(def, amount));
        }

        public int GetTotalShipCount()
        {
            int total = 0;
            for (int i = 0; i < ships.Count; i++)
            {
                if (ships[i].IsAlive) total += ships[i].count;
            }
            return total;
        }

        public int GetTotalDamage()
        {
            int dmg = 0;
            for (int i = 0; i < ships.Count; i++)
            {
                if (ships[i].IsAlive) dmg += ships[i].count * ships[i].definition.damage;
            }
            return dmg;
        }

        public int GetTotalHealth()
        {
            int hp = 0;
            for (int i = 0; i < ships.Count; i++)
            {
                if (ships[i].IsAlive)
                    hp += (ships[i].count - 1) * ships[i].definition.maxHealth + ships[i].frontShipRemainingHp;
            }
            return hp;
        }

        public bool HasAliveShips() => GetTotalShipCount() > 0;

        public void StartSail(string destRegionId, string destHarborId, int travelDays)
        {
            targetRegionId = destRegionId;
            targetHarborId = destHarborId;
            totalTravelDays = Mathf.Max(1, travelDays);
            remainingTravelDays = totalTravelDays;
            isSailing = true;
        }

        public bool AdvanceSailDay()
        {
            if (!isSailing) return false;
            remainingTravelDays--;
            if (remainingTravelDays <= 0)
            {
                isSailing = false;
                currentRegionId = targetRegionId;
                remainingTravelDays = 0;
                return true;
            }
            return false;
        }
    }
}
