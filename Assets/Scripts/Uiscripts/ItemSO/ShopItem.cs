using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ShopItem : MonoBehaviour
{
    public List<Item> items = new();

    [Header("UI")]
    [SerializeField] private List<Button> buyButtons;
    [SerializeField] private TMP_Text[] priceText;

    private GameData data;
    public ShopItem instance;

    void Start()
    {
        data = ManagerGame.instance != null ? ManagerGame.instance.gamedata : null;
        ShowPrices();
        SetupButtons();
    }

    private void ShowPrices()
    {
        if (items == null || priceText == null) return;

        for (int i = 0; i < items.Count && i < priceText.Length; i++)
        {
            if (items[i] != null && priceText[i] != null)
            {
                priceText[i].text = items[i].itemPrice.ToString();
            }
        }
    }

    private void SetupButtons()
    {
        if (items == null || buyButtons == null) return;

        for (int i = 0; i < items.Count && i < buyButtons.Count; i++)
        {
            if (buyButtons[i] != null && items[i] != null)
            {
                Item item = items[i];
                buyButtons[i].onClick.RemoveAllListeners();
                buyButtons[i].onClick.AddListener(() => BuyItem(item));
            }
        }
    }

    public void BuyItem(Item item)
    {
        if (item == null || coins.instance == null || Inventory.instance == null)
            return;

        if (coins.instance.SpendCoins(item.itemPrice))
        {
            Inventory.instance.additem(item);
            if (ManagerGame.instance != null)
            {
                ManagerGame.instance.SaveSystem();
            }
        }
    }
}
