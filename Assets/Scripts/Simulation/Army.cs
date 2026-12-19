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
        public string targetRegionId;
        public bool isMarching;
        public int remainingTravelDays;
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
            targetRegionId = destinationRegionId;
            remainingTravelDays = Mathf.Max(1, travelDays);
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
}
