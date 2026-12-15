using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PowerUpsSystem
{
    public class UpgradeItemUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text statsText;
        [SerializeField] private TMP_Text priceText;
        [SerializeField] private Button upgradeButton;

        private PowerUpUpgradeData upgradeData;
        private bool isSubscribed;

        public PowerUpUpgradeData UpgradeData => upgradeData;

        private void OnEnable()
        {
            SubscribeToManager();
            RefreshUI();
        }

        private void OnDisable()
        {
            UnsubscribeFromManager();
        }

        private void OnDestroy()
        {
            UnsubscribeFromManager();
            if (upgradeButton != null)
            {
                upgradeButton.onClick.RemoveListener(HandleUpgradeClicked);
            }
        }

        public void Setup(PowerUpUpgradeData data)
        {
            upgradeData = data;

            if (upgradeButton != null)
            {
                upgradeButton.onClick.RemoveListener(HandleUpgradeClicked);
                upgradeButton.onClick.AddListener(HandleUpgradeClicked);
            }

            SubscribeToManager();
            RefreshUI();
        }

        public void RefreshUI()
        {
            if (upgradeData == null)
            {
                return;
            }

            int currentLevel = UpgradesManager.Instance != null
                ? UpgradesManager.Instance.GetLevel(upgradeData.upgradeID)
                : 0;

            float duration = upgradeData.GetDuration(currentLevel);
            int multiplier = upgradeData.GetMultiplier(currentLevel);
            bool isMax = upgradeData.IsMaxLevel(currentLevel);
            int price = upgradeData.GetUpgradePrice(currentLevel);

            if (iconImage != null)
            {
                iconImage.sprite = upgradeData.icon;
                iconImage.enabled = upgradeData.icon != null;
            }

            if (nameText != null)
            {
                nameText.text = upgradeData.displayName;
            }

            if (levelText != null)
            {
                levelText.text = $"Lv. {currentLevel} / {upgradeData.maxLevel}";
            }

            if (statsText != null)
            {
                statsText.text = $"{duration:0.#}s | {multiplier}x";
            }

            if (priceText != null)
            {
                priceText.text = isMax ? "MAX" : price.ToString();
            }

            if (upgradeButton != null)
            {
                bool hasEnoughCoins = coins.instance != null && coins.instance.numofcoins >= price;
                upgradeButton.interactable = !isMax && price >= 0 && hasEnoughCoins;
            }
        }

        private void HandleUpgradeClicked()
        {
            if (upgradeData == null || UpgradesManager.Instance == null)
            {
                return;
            }

            UpgradesManager.Instance.TryUpgrade(upgradeData);
            RefreshUI();
        }

        private void HandlePowerUpUpgraded(PowerUpUpgradeData upgradedData, int newLevel)
        {
            // Refresh on any upgrade because spending coins can affect affordability of all items.
            RefreshUI();
        }

        private void SubscribeToManager()
        {
            if (isSubscribed || UpgradesManager.Instance == null)
            {
                return;
            }

            UpgradesManager.Instance.OnPowerUpUpgraded += HandlePowerUpUpgraded;
            isSubscribed = true;
        }

        private void UnsubscribeFromManager()
        {
            if (!isSubscribed)
            {
                return;
            }

            if (UpgradesManager.Instance != null)
            {
                UpgradesManager.Instance.OnPowerUpUpgraded -= HandlePowerUpUpgraded;
            }

            isSubscribed = false;
        }
    }
}
