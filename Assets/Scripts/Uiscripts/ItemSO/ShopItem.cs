using System.Collections.Generic;
using TMPro;
using PowerUpsSystem;
using UnityEngine;
using UnityEngine.UI;

public class ShopItem : MonoBehaviour
{
    public List<Item> items = new();
    [SerializeField] private List<Button> buyButtons = new();
    [SerializeField] private TMP_Text[] priceText = System.Array.Empty<TMP_Text>();

    private void Start()
    {
        for (int i = 0; i < items.Count && i < buyButtons.Count; i++)
        {
            Item item = items[i];
            if (item && buyButtons[i])
                buyButtons[i].onClick.AddListener(() => BuyItem(item));
        }
        RefreshItems();
    }

    private void OnEnable()
    {
        if (UpgradesManager.Instance)
            UpgradesManager.Instance.OnPowerUpUpgraded += OnUpgradePurchased;
        RefreshItems();
    }

    private void OnDisable()
    {
        if (UpgradesManager.Instance)
            UpgradesManager.Instance.OnPowerUpUpgraded -= OnUpgradePurchased;
    }

    private void OnUpgradePurchased(PowerUpUpgradeData upgrade, int level)
    {
        // Persist the wallet alongside the upgrade and update item affordability.
        if (ManagerGame.instance) ManagerGame.instance.SaveSystem();
        RefreshItems();
    }

    private void RefreshItems()
    {
        if (!Inventory.instance || !coins.instance) return;

        for (int i = 0; i < items.Count && i < buyButtons.Count; i++)
        {
            Item item = items[i];
            if (!item || !buyButtons[i]) continue;

            bool owned = !string.IsNullOrWhiteSpace(item.itemIDName)
                && Inventory.instance.itemsown.ContainsKey(item.itemIDName);
            buyButtons[i].interactable = Inventory.instance.CanAcquire(item)
                && item.itemPrice > 0 && coins.instance.GetCoins() >= item.itemPrice;
            if (i < priceText.Length && priceText[i])
                priceText[i].text = owned ? "Owned" : item.itemPrice.ToString();
        }
    }

    public void BuyItem(Item item)
    {
        if (!item || !items.Contains(item) || item.itemPrice <= 0) return;
        if (!Inventory.instance || !coins.instance || !ManagerGame.instance) return;
        if (!Inventory.instance.CanAcquire(item) || !coins.instance.SpendCoins(item.itemPrice)) return;

        Inventory.instance.additem(item);
        ManagerGame.instance.SaveSystem();
        RefreshItems();
        var upgrades = GetComponentInChildren<UpgradeShopUI>();
        if (upgrades) upgrades.RefreshAll();
    }
}
