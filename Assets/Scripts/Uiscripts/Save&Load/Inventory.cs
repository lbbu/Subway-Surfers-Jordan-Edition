using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UI;

public class Inventory : MonoBehaviour, IGameData
{
    public static Inventory instance;

    [SerializeField] private List<Item> allItems = new();   // كل أغراض اللعبة - Inspector

    public static List<Item> items = new();                 // الأغراض اللي اللاعب ملكها
    public Dictionary<string, Item> itemsown = new();
    [SerializeField] private Button[] itemButtons;          // أزرار عرض الأغراض في الـ UI
    [SerializeField] private GameObject GroupItems;
    private bool loaded = false;                            // هل انحمّلت البيانات؟

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
    }

    void Update()
    {
        if (GroupItems != null)
        {
            bool shouldShow = PlayerMovementModified.isAllowToMove;
            if (GroupItems.activeSelf != shouldShow)
            {
                GroupItems.SetActive(shouldShow);
            }
        }
    }

    public bool CanAcquire(Item item)
    {
        return loaded && item && !string.IsNullOrWhiteSpace(item.itemIDName)
            && !itemsown.ContainsKey(item.itemIDName) && allItems.Contains(item);
    }

    public void additem(Item item)
    {
        if (item == null || string.IsNullOrEmpty(item.itemIDName)) return;

        if (!itemsown.ContainsKey(item.itemIDName))
        {
            itemsown[item.itemIDName] = item;
            items.Add(item);

            ShowItems();
        }
    }

    public void ShowItems()
    {
        if (itemButtons == null || itemButtons.Length == 0) return;

        for (int i = 0; i < itemButtons.Length; i++)
        {
            if (itemButtons[i] != null)
            {
                itemButtons[i].gameObject.SetActive(false);
            }
        }

        if (allItems == null) return;

        foreach (var item in itemsown)
        {
            int index = allItems.FindIndex(x => x != null && x.itemIDName == item.Key);

            if (index != -1 && index < itemButtons.Length && itemButtons[index] != null)
            {
                itemButtons[index].gameObject.SetActive(true);
            }
        }
    }

    public void SaveData(ref GameData data)
    {
        if (!loaded || data == null) return;   // لسا ما تحمّل، لا تمسح المحفوظ

        if (data.ownedItems == null) data.ownedItems = new List<string>();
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

        if (data != null && data.ownedItems != null && allItems != null)
        {
            foreach (string id in data.ownedItems)
            {
                Item item = allItems.FirstOrDefault(x => x != null && x.itemIDName == id);

                if (item != null)
                {
                    itemsown[id] = item;
                    items.Add(item);
                }
            }
        }

        loaded = true;
        ShowItems();
    }
}
