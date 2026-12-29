using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UI;

public class Inventory : MonoBehaviour, IGameData
{
    public static Inventory instance;

    [SerializeField] private List<Item> allItems;   // كل أغراض اللعبةـ Inspector

    public static List<Item> items = new();          // الأغراض اللي اللاعب ملكها
    public Dictionary<string, Item> itemsown = new();
    [SerializeField] private Button[] itemButtons; // أزرار عرض الأغراض في الـ UI
    [SerializeField] private GameObject GroupItems;
   private bool loaded = false;                     // هل انحمّلت البيانات؟
 
    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
       

    }
    void Update()
    {
        if(PlayerMovementModified.isAllowToMove==true)
        {
               GroupItems.SetActive(true);
             
        }
    }

 public void additem(Item item)
{
    if (!itemsown.ContainsKey(item.itemIDName))
    {
        itemsown[item.itemIDName] = item;
        items.Add(item);

        ShowItems();
    }
}
   public void ShowItems()
{
    for (int i = 0; i < itemButtons.Length; i++)
    {
        itemButtons[i].gameObject.SetActive(false);
    }
   

    foreach (var item in itemsown)
    {
        int index = allItems.FindIndex(
            x => x.itemIDName == item.Key
        );

        if (index != -1 && index < itemButtons.Length)
        {
            itemButtons[index].gameObject.SetActive(true);
        }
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
    ShowItems();
}
}