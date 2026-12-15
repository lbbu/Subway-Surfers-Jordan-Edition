using UnityEngine;

namespace PowerUpsSystem
{
    [CreateAssetMenu(fileName = "NewPowerUpUpgradeData", menuName = "PowerUps/Upgrade Data")]
    public class PowerUpUpgradeData : ScriptableObject
    {
        [Header("Identity")]
        public string upgradeID = "coffee_pot";
        public string displayName = "Coffee Pot";
        public Sprite icon;

        [Header("Progression")]
        [Min(1)] public int maxLevel = 20;
        [Min(0.1f)] public float baseDuration = 5f;
        [Min(0f)] public float durationPerLevel = 1f;

        [Header("Pricing")]
        [Min(0)] public int basePrice = 100;
        [Min(0)] public int priceIncrementPerLevel = 50;

        public int ClampLevel(int level)
        {
            return Mathf.Clamp(level, 0, Mathf.Max(1, maxLevel));
        }

        public bool IsMaxLevel(int currentLevel)
        {
            return currentLevel >= maxLevel;
        }

        public float GetDuration(int level)
        {
            int clampedLevel = ClampLevel(level);
            return baseDuration + clampedLevel * durationPerLevel;
        }

        public int GetMultiplier(int level)
        {
            int clampedLevel = ClampLevel(level);
            return 2 + (clampedLevel / 5);
        }

        public int GetUpgradePrice(int currentLevel)
        {
            if (currentLevel >= maxLevel)
            {
                return -1;
            }

            int clampedLevel = Mathf.Max(0, currentLevel);
            return basePrice + clampedLevel * priceIncrementPerLevel;
        }
    }
}
