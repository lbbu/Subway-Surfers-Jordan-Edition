using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PowerUpsSystem
{
    public class UpgradesManager : MonoBehaviour
    {
        public static UpgradesManager Instance { get; private set; }

        [Header("Registered Upgrades")]
        [SerializeField] private List<PowerUpUpgradeData> allUpgrades = new();

        [Header("Persistence")]
        [SerializeField] private string saveFileName = "powerup_upgrades.json";

        private readonly Dictionary<string, PowerUpUpgradeData> upgradesById = new();
        private readonly Dictionary<string, int> upgradeLevels = new();

        public IReadOnlyList<PowerUpUpgradeData> AllUpgrades => allUpgrades;

        public event Action<PowerUpUpgradeData, int> OnPowerUpUpgraded;

        private string SaveFilePath => Path.Combine(Application.persistentDataPath, saveFileName);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (transform.parent == null)
            {
                DontDestroyOnLoad(gameObject);
            }

            IndexUpgrades();
            LoadUpgrades();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void IndexUpgrades()
        {
            upgradesById.Clear();

            foreach (PowerUpUpgradeData data in allUpgrades)
            {
                if (data == null || string.IsNullOrWhiteSpace(data.upgradeID))
                {
                    continue;
                }

                upgradesById[data.upgradeID] = data;

                if (!upgradeLevels.ContainsKey(data.upgradeID))
                {
                    upgradeLevels[data.upgradeID] = 0;
                }
            }
        }

        public PowerUpUpgradeData GetUpgradeData(string upgradeID)
        {
            if (string.IsNullOrWhiteSpace(upgradeID))
            {
                return null;
            }

            if (upgradesById.TryGetValue(upgradeID, out PowerUpUpgradeData data))
            {
                return data;
            }

            return null;
        }

        public int GetLevel(string upgradeID)
        {
            if (string.IsNullOrWhiteSpace(upgradeID))
            {
                return 0;
            }

            int level = upgradeLevels.TryGetValue(upgradeID, out int storedLevel) ? storedLevel : 0;
            PowerUpUpgradeData data = GetUpgradeData(upgradeID);
            return data != null ? data.ClampLevel(level) : Mathf.Max(0, level);
        }

        public float GetDuration(string upgradeID, float fallbackDuration = 5f)
        {
            PowerUpUpgradeData data = GetUpgradeData(upgradeID);
            if (data == null)
            {
                return fallbackDuration;
            }

            return data.GetDuration(GetLevel(upgradeID));
        }

        public int GetMultiplier(string upgradeID, int fallbackMultiplier = 2)
        {
            PowerUpUpgradeData data = GetUpgradeData(upgradeID);
            if (data == null)
            {
                return fallbackMultiplier;
            }

            return data.GetMultiplier(GetLevel(upgradeID));
        }

        public int GetUpgradePrice(PowerUpUpgradeData data)
        {
            if (data == null)
            {
                return -1;
            }

            return data.GetUpgradePrice(GetLevel(data.upgradeID));
        }

        public bool CanUpgrade(PowerUpUpgradeData data)
        {
            if (data == null || string.IsNullOrWhiteSpace(data.upgradeID))
            {
                return false;
            }

            int currentLevel = GetLevel(data.upgradeID);
            if (currentLevel >= data.maxLevel)
            {
                return false;
            }

            int price = data.GetUpgradePrice(currentLevel);
            if (price < 0)
            {
                return false;
            }

            return coins.instance != null && coins.instance.numofcoins >= price;
        }

        public bool TryUpgrade(PowerUpUpgradeData data)
        {
            if (data == null || string.IsNullOrWhiteSpace(data.upgradeID))
            {
                return false;
            }

            if (!upgradesById.ContainsKey(data.upgradeID))
            {
                upgradesById[data.upgradeID] = data;
            }

            int currentLevel = GetLevel(data.upgradeID);
            if (currentLevel >= data.maxLevel)
            {
                return false;
            }

            int price = data.GetUpgradePrice(currentLevel);
            if (price < 0)
            {
                return false;
            }

            if (coins.instance == null)
            {
                Debug.LogWarning("[UpgradesManager] coins.instance is missing; cannot spend coins for upgrade.");
                return false;
            }

            if (price > 0 && !coins.instance.SpendCoins(price))
            {
                return false;
            }

            int newLevel = data.ClampLevel(currentLevel + 1);
            upgradeLevels[data.upgradeID] = newLevel;
            SaveUpgrades();

            OnPowerUpUpgraded?.Invoke(data, newLevel);
            return true;
        }

        public void SaveUpgrades()
        {
            try
            {
                var container = new UpgradeSaveContainer();
                foreach (KeyValuePair<string, int> kvp in upgradeLevels)
                {
                    if (string.IsNullOrWhiteSpace(kvp.Key))
                    {
                        continue;
                    }

                    container.entries.Add(new UpgradeSaveEntry
                    {
                        upgradeID = kvp.Key,
                        level = kvp.Value
                    });
                }

                string json = JsonUtility.ToJson(container, true);
                string directory = Path.GetDirectoryName(SaveFilePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllText(SaveFilePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[UpgradesManager] Failed to save upgrades to '{SaveFilePath}': {ex.Message}");
            }
        }

        public void LoadUpgrades()
        {
            upgradeLevels.Clear();
            foreach (KeyValuePair<string, PowerUpUpgradeData> kvp in upgradesById)
            {
                upgradeLevels[kvp.Key] = 0;
            }

            if (!File.Exists(SaveFilePath))
            {
                return;
            }

            try
            {
                string json = File.ReadAllText(SaveFilePath);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return;
                }

                UpgradeSaveContainer container = JsonUtility.FromJson<UpgradeSaveContainer>(json);
                if (container?.entries == null)
                {
                    return;
                }

                foreach (UpgradeSaveEntry entry in container.entries)
                {
                    if (string.IsNullOrWhiteSpace(entry.upgradeID))
                    {
                        continue;
                    }

                    PowerUpUpgradeData data = GetUpgradeData(entry.upgradeID);
                    int clampedLevel = data != null ? data.ClampLevel(entry.level) : Mathf.Max(0, entry.level);
                    upgradeLevels[entry.upgradeID] = clampedLevel;
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[UpgradesManager] Failed to load upgrades from '{SaveFilePath}': {ex.Message}");
            }
        }

        public void ResetAllUpgrades()
        {
            var keys = new List<string>(upgradeLevels.Keys);
            foreach (string key in keys)
            {
                upgradeLevels[key] = 0;
                PowerUpUpgradeData data = GetUpgradeData(key);
                if (data != null)
                {
                    OnPowerUpUpgraded?.Invoke(data, 0);
                }
            }

            SaveUpgrades();
        }

        [Serializable]
        private class UpgradeSaveContainer
        {
            public List<UpgradeSaveEntry> entries = new();
        }

        [Serializable]
        private struct UpgradeSaveEntry
        {
            public string upgradeID;
            public int level;
        }
    }
}
