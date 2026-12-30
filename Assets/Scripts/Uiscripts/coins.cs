using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class coins : MonoBehaviour, IGameData
{
    public static coins instance;

    [SerializeField] private TextMeshProUGUI coinText;
    [SerializeField] private List<TextMeshProUGUI> extraCoinTexts = new();
    public int numofcoins = 0;

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else if (instance != this)
        {
            enabled = false;
            return;
        }
    }

    private void Start()
    {
        RefreshCoinUI();
    }

    public void addcoin()
    {
        numofcoins++;
        RefreshCoinUI();
    }

    public void AddCoins(int amount)
    {
        if (amount <= 0) return;
        numofcoins += amount;
        RefreshCoinUI();
    }

    public int GetCoins()
    {
        return numofcoins;
    }

    public bool SpendCoins(int amount)
    {
        if (amount <= 0 || numofcoins < amount)
        {
            return false;
        }

        numofcoins -= amount;
        RefreshCoinUI();
        return true;
    }

    public void RefreshCoinUI()
    {
        string value = numofcoins.ToString();

        if (coinText != null)
        {
            coinText.text = value;
        }

        if (extraCoinTexts != null)
        {
            for (int i = 0; i < extraCoinTexts.Count; i++)
            {
                if (extraCoinTexts[i] != null)
                {
                    extraCoinTexts[i].text = value;
                }
            }
        }
    }

    public void LoadData(GameData data)
    {
        if (data == null) return;
        numofcoins = data.coins;
        RefreshCoinUI();
    }

    public void SaveData(ref GameData data)
    {
        if (data == null) return;
        data.coins = numofcoins;
    }
}
