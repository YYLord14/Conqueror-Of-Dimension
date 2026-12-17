using System;
using System.Collections.Generic;
using UnityEngine;
using ConquerorOfDimension;

namespace ConquerorOfDimension.Data
{
    [Serializable]
    public struct UnitCounterRule
    {
        public bool matchByClass;
        public UnitClass targetClass;
        public UnitRoleTag targetRole;
        public float damageMultiplier;
    }

    [CreateAssetMenu(fileName = "UnitDefinition", menuName = "Conqueror Of Dimension/Unit Definition")]
    public class UnitDefinitionSO : ScriptableObject
    {
        public string unitId;
        public string displayName;
        public UnitClass unitClass;
        public UnitRoleTag roleTag;

        [Header("Savaş İstatistikleri")]
        [Min(1)] public int maxHealth = 100;
        [Min(0)] public int baseDamage = 20;
        [Min(1)] public int range = 1;

        [Header("Kuşatma Özellikleri")]
        public bool targetsOnlyWalls = false;
        [Min(0)] public int siegeWallDamage = 0;

        [Header("Üretim ve Gereksinimler")]
        public ResourceBundle buildCost;
        public string[] requiredBuildingIds;

        [Header("Çarpanlar")]
        [Range(0.1f, 2f)] public float incomingArcherDamageMultiplier = 1f;
        public List<UnitCounterRule> counterRules = new List<UnitCounterRule>();

        public float GetAttackMultiplierAgainst(UnitDefinitionSO target)
        {
            if (target == null || counterRules == null) return 1f;

            float best = 1f;
            for (int i = 0; i < counterRules.Count; i++)
            {
                UnitCounterRule rule = counterRules[i];
                bool matches = rule.matchByClass
                    ? rule.targetClass == target.unitClass
                    : rule.targetRole != UnitRoleTag.None && rule.targetRole == target.roleTag;

                if (matches && rule.damageMultiplier > best)
                {
                    best = rule.damageMultiplier;
                }
            }

            // Hedef birimin okçulara karşı özel savunma indirimi (ör. Kalkanlı Asker 0.5x)
            if (roleTag == UnitRoleTag.Archer)
            {
                best *= target.incomingArcherDamageMultiplier;
            }

            return best;
        }
    }
}
