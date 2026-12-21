using System;
using UnityEngine;

namespace ConquerorOfDimension
{
    [Serializable]
    public struct ResourceBundle
    {
        public int wood;
        public int food;
        public int stone;
        public int iron;
        public int gold;

        public ResourceBundle(int wood, int food, int stone, int iron, int gold)
        {
            this.wood = wood;
            this.food = food;
            this.stone = stone;
            this.iron = iron;
            this.gold = gold;
        }

        public int Get(ResourceType type)
        {
            switch (type)
            {
                case ResourceType.Wood: return wood;
                case ResourceType.Food: return food;
                case ResourceType.Stone: return stone;
                case ResourceType.Iron: return iron;
                case ResourceType.Gold: return gold;
                default: return 0;
            }
        }

        public void Add(ResourceType type, int amount)
        {
            switch (type)
            {
                case ResourceType.Wood: wood += amount; break;
                case ResourceType.Food: food += amount; break;
                case ResourceType.Stone: stone += amount; break;
                case ResourceType.Iron: iron += amount; break;
                case ResourceType.Gold: gold += amount; break;
            }
        }

        public bool CanAfford(ResourceBundle cost, int multiplier = 1)
        {
            return wood >= cost.wood * multiplier
                && food >= cost.food * multiplier
                && stone >= cost.stone * multiplier
                && iron >= cost.iron * multiplier
                && gold >= cost.gold * multiplier;
        }

        public void Add(ResourceBundle other, int multiplier = 1)
        {
            wood += other.wood * multiplier;
            food += other.food * multiplier;
            stone += other.stone * multiplier;
            iron += other.iron * multiplier;
            gold += other.gold * multiplier;
        }

        public bool TrySpend(ResourceBundle cost, int multiplier = 1)
        {
            if (!CanAfford(cost, multiplier))
            {
                return false;
            }

            wood -= cost.wood * multiplier;
            food -= cost.food * multiplier;
            stone -= cost.stone * multiplier;
            iron -= cost.iron * multiplier;
            gold -= cost.gold * multiplier;
            return true;
        }

        public override string ToString()
        {
            return $"Odun: {wood} | Yemek: {food} | Taş: {stone} | Demir: {iron} | Altın: {gold}";
        }

        /// <summary>
        /// Harcanan kaynağın yarısını 5'in katına aşağı yuvarlayarak iade eder.
        /// Örn: 5 -> 0, 15 -> 5, 45 -> 20, 10 -> 5, 20 -> 10.
        /// </summary>
        public static int HalfFloorTo5(int amount)
        {
            return amount >= 10 ? (amount / 10) * 5 : 0;
        }

        public ResourceBundle GetHalfRefundRoundedDownTo5()
        {
            return new ResourceBundle(
                HalfFloorTo5(wood),
                HalfFloorTo5(food),
                HalfFloorTo5(stone),
                HalfFloorTo5(iron),
                HalfFloorTo5(gold));
        }
    }
}
