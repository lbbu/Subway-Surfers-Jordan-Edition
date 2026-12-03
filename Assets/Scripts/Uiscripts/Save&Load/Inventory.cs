using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class Inventory : MonoBehaviour, IGameData
{
    public static Inventory instance;

    [SerializeField] private List<Item> allItems;   // كل أغراض اللعبةـ Inspector

    public static List<Item> items = new();          // الأغراض اللي اللاعب ملكها
    public Dictionary<string, Item> itemsown = new();

    private bool loaded = false;                     // هل انحمّلت البيانات؟

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
    }

    public void additem(Item item)
    {
        if (!itemsown.ContainsKey(item.itemIDName))
        {
            itemsown[item.itemIDName] = item;
            items.Add(item);
        }
    }

    public void SaveData(ref GameData data)
    {
        if (!loaded) return;   // لسا ما تحمّل، لا تمسح المحفوظ

        data.ownedItems.Clear();

        foreach (var item in itemsown)
        {
            data.ownedItems.Add(item.Key);
        }
    }

    public void LoadData(GameData data)
    {
        itemsown.Clear();
        items.Clear();

        foreach (string id in data.ownedItems)
        {
            Item item = allItems.FirstOrDefault(x => x.itemIDName == id);

            if (item != null)
            {
                itemsown[id] = item;
                items.Add(item);
            }
        }

        loaded = true;
    }
}