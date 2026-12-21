using System;
using System.Collections.Generic;
using UnityEngine;
using ConquerorOfDimension.Data;

namespace ConquerorOfDimension.Simulation
{
    public enum BattleOutcome
    {
        Ongoing,
        AttackerWon,
        DefenderWon,
        Draw
    }

    [Serializable]
    public class BattleStepReport
    {
        public int stepNumber;
        public int currentDistance;
        public int attackerDamageDealt;
        public int defenderDamageDealt;
        public int wallDamageDealt;
        public int attackerRemainingSoldiers;
        public int defenderRemainingSoldiers;
        public int remainingWallHealth;
        public BattleOutcome outcome;
        public string summaryLine;
    }

    [Serializable]
    public class BattleState
    {
        public string battleId;
        public string regionId;
        public string settlementId;
        public int attackerPlayerId;
        public int defenderPlayerId;

        public Army attackerArmy;
        public Army defenderArmy;
        public List<WallSegmentInstance> walls;

        public int stepCount;
        public int currentDistance;
        public int initialAttackerSoldiers;
        public int initialDefenderSoldiers;
        public bool isWallSiegeOnly;
        public BattleOutcome outcome = BattleOutcome.Ongoing;

        public BattleState(
            string battleId,
            string regionId,
            string settlementId,
            Army attackerArmy,
            Army defenderArmy,
            List<WallSegmentInstance> walls = null,
            bool isWallSiegeOnly = false)
        {
            this.battleId = battleId;
            this.regionId = regionId;
            this.settlementId = settlementId;
            this.attackerPlayerId = attackerArmy.ownerPlayerId;
            this.defenderPlayerId = defenderArmy != null ? defenderArmy.ownerPlayerId : -1;
            this.attackerArmy = attackerArmy;
            this.defenderArmy = defenderArmy;
            this.walls = walls ?? new List<WallSegmentInstance>();
            this.isWallSiegeOnly = isWallSiegeOnly;
            this.initialAttackerSoldiers = attackerArmy != null ? attackerArmy.GetTotalSoldierCount() : 0;
            this.initialDefenderSoldiers = defenderArmy != null ? defenderArmy.GetTotalSoldierCount() : 0;
            this.currentDistance = BattleSimulator.ComputeInitialDistance(
                attackerArmy.formation,
                defenderArmy != null ? defenderArmy.formation : null);
        }

        public int GetRemainingWallHealth()
        {
            int total = 0;
            for (int i = 0; i < walls.Count; i++)
            {
                if (walls[i].IsStanding)
                    total += walls[i].currentHealth;
            }
            return total;
        }
    }

    public static class BattleSimulator
    {
        private const int MaxBattleSteps = 200;

        public static int ComputeInitialDistance(List<UnitStack> attacker, List<UnitStack> defender)
        {
            int maxRange = 1;
            UpdateMaxRange(attacker, ref maxRange);
            UpdateMaxRange(defender, ref maxRange);
            return Mathf.Max(1, maxRange);
        }

        private static void UpdateMaxRange(List<UnitStack> formation, ref int maxRange)
        {
            if (formation == null) return;
            for (int i = 0; i < formation.Count; i++)
            {
                if (formation[i].IsAlive && formation[i].definition != null)
                {
                    if (formation[i].definition.range > maxRange)
                        maxRange = formation[i].definition.range;
                }
            }
        }

        public static BattleStepReport ExecuteNextStep(BattleState state)
        {
            BattleStepReport report = new BattleStepReport();
            if (state == null || state.outcome != BattleOutcome.Ongoing)
            {
                if (state != null) report.outcome = state.outcome;
                return report;
            }

            state.stepCount++;
            report.stepNumber = state.stepCount;
            report.currentDistance = state.currentDistance;

            // Eşzamanlı adım: her iki tarafın o adım başındaki canlı birlik sayısı anlık alınır
            List<(UnitDefinitionSO def, int count)> attackerSnapshot = SnapshotAliveStacks(state.attackerArmy.formation);
            List<(UnitDefinitionSO def, int count)> defenderSnapshot = state.defenderArmy != null
                ? SnapshotAliveStacks(state.defenderArmy.formation)
                : new List<(UnitDefinitionSO, int)>();

            bool wallsStandingAtStepStart = state.GetRemainingWallHealth() > 0;
            bool anyUnitNeedsAdvance = false;

            int totalWallDamage = 0;
            int totalAttackerDamageToTroops = 0;
            int totalDefenderDamageToTroops = 0;

            // 1. Saldıran tarafın hamleleri
            for (int i = 0; i < attackerSnapshot.Count; i++)
            {
                UnitDefinitionSO def = attackerSnapshot[i].def;
                int count = attackerSnapshot[i].count;

                if (def.range < state.currentDistance)
                {
                    // Menzil dışındaki birlikler bu adımda hasar vuramaz, yakınlaşmak için hareket eder
                    anyUnitNeedsAdvance = true;
                    continue;
                }

                if (wallsStandingAtStepStart)
                {
                    // Yaya, Okçu ve Süvari duvarlara hasar veremez; yalnızca Makineler duvar/kapı yıkabilir!
                    if (def.unitClass == UnitClass.Machine || def.targetsOnlyWalls || def.siegeWallDamage > 0)
                    {
                        int wallDmgPerUnit = def.siegeWallDamage > 0 ? def.siegeWallDamage : def.baseDamage;
                        totalWallDamage += ApplyDamageToWalls(state.walls, count * wallDmgPerUnit);
                        continue;
                    }

                    if (def.range == 1 || state.isWallSiegeOnly)
                    {
                        // Yakın dövüş birimleri (ve duvar kuşatmasında okçular/süvariler) surlara hasar veremez
                        continue;
                    }
                    // Menzil 2+ okçular yerleşke savaşında sur üzerinden savunmacı askerlere vurabilir
                }
                else if (def.targetsOnlyWalls)
                {
                    // Koçbaşı yalnızca sur ve kapılara vurur; sur yıkıldıysa askere vurmaz
                    continue;
                }

                if (state.defenderArmy == null || defenderSnapshot.Count == 0) continue;

                // Kuşatma makineleri (Mancınık vb.) surlara tam vurur, ancak askerlere karşı ağır yüklenir (2 adımda 1 atış ve %35 etki)
                if (def.unitClass == UnitClass.Machine)
                {
                    if (state.stepCount % 2 == 0) continue;
                    float machineDmg = count * def.baseDamage * 0.35f;
                    totalAttackerDamageToTroops += ApplyRawDamageToFormation(def, machineDmg, state.defenderArmy.formation);
                    continue;
                }

                float rawDamage = count * def.baseDamage;
                totalAttackerDamageToTroops += ApplyRawDamageToFormation(def, rawDamage, state.defenderArmy.formation);
            }

            // 2. Savunan tarafın hamleleri
            for (int i = 0; i < defenderSnapshot.Count; i++)
            {
                UnitDefinitionSO def = defenderSnapshot[i].def;
                int count = defenderSnapshot[i].count;

                if (def.range < state.currentDistance)
                {
                    anyUnitNeedsAdvance = true;
                    continue;
                }

                if (def.targetsOnlyWalls)
                {
                    continue;
                }

                if (def.unitClass == UnitClass.Machine)
                {
                    if (state.stepCount % 2 == 0) continue;
                    float machineDmg = count * def.baseDamage * 0.35f;
                    totalDefenderDamageToTroops += ApplyRawDamageToFormation(def, machineDmg, state.attackerArmy.formation);
                    continue;
                }

                float rawDamage = count * def.baseDamage;
                totalDefenderDamageToTroops += ApplyRawDamageToFormation(def, rawDamage, state.attackerArmy.formation);
            }

            // 3. Yakınlaşma adımı (Menzil 1 vb. birimler ilerlediyse mesafe 1 azalır)
            if (anyUnitNeedsAdvance && state.currentDistance > 1)
            {
                state.currentDistance--;
            }

            report.wallDamageDealt = totalWallDamage;
            report.attackerDamageDealt = totalAttackerDamageToTroops;
            report.defenderDamageDealt = totalDefenderDamageToTroops;
            report.attackerRemainingSoldiers = state.attackerArmy.GetTotalSoldierCount();
            report.defenderRemainingSoldiers = state.defenderArmy != null ? state.defenderArmy.GetTotalSoldierCount() : 0;
            report.remainingWallHealth = state.GetRemainingWallHealth();

            state.outcome = EvaluateOutcome(state, report.attackerRemainingSoldiers, report.defenderRemainingSoldiers);
            report.outcome = state.outcome;
            report.summaryLine = L.T(
                $"Step {report.stepNumber} (Dist {report.currentDistance}): Attacker dealt {totalAttackerDamageToTroops} troop / {totalWallDamage} wall DMG; Defender dealt {totalDefenderDamageToTroops} DMG.",
                $"Adım {report.stepNumber} (Mesafe {report.currentDistance}): Saldıran {totalAttackerDamageToTroops} asker / {totalWallDamage} sur hasarı; Savunan {totalDefenderDamageToTroops} hasar verdi.");
            return report;
        }

        private static List<(UnitDefinitionSO def, int count)> SnapshotAliveStacks(List<UnitStack> formation)
        {
            List<(UnitDefinitionSO def, int count)> snapshot = new List<(UnitDefinitionSO, int)>();
            for (int i = 0; i < formation.Count; i++)
            {
                if (formation[i].IsAlive && formation[i].definition != null)
                {
                    snapshot.Add((formation[i].definition, formation[i].count));
                }
            }
            return snapshot;
        }

        private static int ApplyDamageToWalls(List<WallSegmentInstance> walls, int damage)
        {
            if (walls == null || damage <= 0) return 0;

            int remaining = damage;
            int dealt = 0;

            for (int i = 0; i < walls.Count && remaining > 0; i++)
            {
                WallSegmentInstance wall = walls[i];
                if (!wall.IsStanding) continue;

                int hit = Mathf.Min(remaining, wall.currentHealth);
                wall.currentHealth -= hit;
                remaining -= hit;
                dealt += hit;
            }

            return dealt;
        }

        private static int ApplyRawDamageToFormation(UnitDefinitionSO attackerDef, float rawBaseDamage, List<UnitStack> targetFormation)
        {
            if (rawBaseDamage <= 0f || targetFormation == null) return 0;

            int totalEffectiveDealt = 0;

            for (int i = 0; i < targetFormation.Count && rawBaseDamage > 0.0001f; i++)
            {
                UnitStack targetStack = targetFormation[i];
                if (!targetStack.IsAlive) continue;

                float multiplier = Mathf.Max(0.01f, attackerDef.GetAttackMultiplierAgainst(targetStack.definition));
                float possibleEffectiveDamage = rawBaseDamage * multiplier;
                int stackTotalHp = targetStack.TotalHealth;

                if (possibleEffectiveDamage >= stackTotalHp)
                {
                    // Yığın tamamen yok olur; artan ham hasar bir sonraki yığına taşınır
                    targetStack.ApplyEffectiveDamage(stackTotalHp);
                    totalEffectiveDealt += stackTotalHp;
                    rawBaseDamage -= stackTotalHp / multiplier;
                }
                else
                {
                    int roundedDamage = Mathf.Max(1, Mathf.RoundToInt(possibleEffectiveDamage));
                    int actualDealt = targetStack.ApplyEffectiveDamage(roundedDamage);
                    totalEffectiveDealt += actualDealt;
                    rawBaseDamage = 0f;
                }
            }

            return totalEffectiveDealt;
        }

        private static BattleOutcome EvaluateOutcome(BattleState state, int attackerCount, int defenderCount)
        {
            if (state.isWallSiegeOnly)
            {
                if (state.GetRemainingWallHealth() <= 0) return BattleOutcome.AttackerWon;
                if (attackerCount <= 0 || !HasWallDamagingMachine(state.attackerArmy.formation))
                    return BattleOutcome.DefenderWon;
                if (state.stepCount >= MaxBattleSteps) return BattleOutcome.DefenderWon;
                return BattleOutcome.Ongoing;
            }

            if (attackerCount <= 0 && defenderCount <= 0) return BattleOutcome.Draw;
            if (defenderCount <= 0) return BattleOutcome.AttackerWon;
            if (attackerCount <= 0) return BattleOutcome.DefenderWon;

            // Sur ayaktayken saldıranın ne makinesi ne menzilli askeri varsa sur aşılamaz
            if (state.GetRemainingWallHealth() > 0 &&
                !HasWallDamagingMachine(state.attackerArmy.formation) &&
                !HasRangedUnit(state.attackerArmy.formation))
            {
                return BattleOutcome.DefenderWon;
            }

            // Saldıran tarafta yalnızca sura vuran (Koçbaşı vb.) birimler kaldıysa ve sur yoksa savaşamazlar
            if (state.GetRemainingWallHealth() <= 0 && !HasTroopDamagingUnit(state.attackerArmy.formation))
            {
                return BattleOutcome.DefenderWon;
            }

            if (state.stepCount >= MaxBattleSteps)
            {
                return BattleOutcome.Draw;
            }

            return BattleOutcome.Ongoing;
        }

        private static bool HasWallDamagingMachine(List<UnitStack> formation)
        {
            if (formation == null) return false;
            for (int i = 0; i < formation.Count; i++)
            {
                UnitDefinitionSO d = formation[i].definition;
                if (formation[i].IsAlive && d != null && (d.unitClass == UnitClass.Machine || d.targetsOnlyWalls || d.siegeWallDamage > 0))
                    return true;
            }
            return false;
        }

        private static bool HasRangedUnit(List<UnitStack> formation)
        {
            if (formation == null) return false;
            for (int i = 0; i < formation.Count; i++)
            {
                if (formation[i].IsAlive && formation[i].definition != null && formation[i].definition.range >= 2)
                    return true;
            }
            return false;
        }

        private static bool HasTroopDamagingUnit(List<UnitStack> formation)
        {
            for (int i = 0; i < formation.Count; i++)
            {
                if (formation[i].IsAlive && formation[i].definition != null && !formation[i].definition.targetsOnlyWalls)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
