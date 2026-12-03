using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;
using System;



public class Rewards : MonoBehaviour, IGameData
{
    [SerializeField] private Button[] rewardButton;
    [SerializeField] private TextMeshProUGUI[] rewardText;
        public List <Item> itemrewards=new();
       private DateTime startTime;
        bool[] isclaimed;
   [SerializeField] private Image[] imageslocks;

  
  public GameObject panelReward;
  private int hourselapsed=12;
   
   
    
     

    
          
    
    void Start()
    {
         GameData data = ManagerGame.instance.gamedata;
        if(ManagerGame.instance.gamedata.startTicks == 0)
        {
            startTime = DateTime.UtcNow;
            ManagerGame.instance.gamedata.startTicks = startTime.Ticks;
            ManagerGame.instance.SaveSystem();
        }
        else
        {
            startTime = new DateTime(ManagerGame.instance.gamedata.startTicks);
        }
         isclaimed = new bool[rewardButton.Length];
         if(data.rewardClaimed != null)
        {
            for(int i=0; i<isclaimed.Length && i<data.rewardClaimed.Length; i++)
            {
                isclaimed[i] = data.rewardClaimed[i];
            }
        }
           if(panelReward != null)
           {
               panelReward.SetActive(true);
           }
               setupobutton();
        RefreshUI();
    }
 public void setupobutton()
    {
         for(int i=0; i<rewardButton.Length; i++)
           {
               rewardButton[i].onClick.RemoveAllListeners();
               int index = i;
               
               rewardButton[i].onClick.AddListener(()=>ClaimReward(itemrewards[index], index));
           }
    }
    private TimeSpan ElapsedTime()
    {
        TimeSpan elapsed = DateTime.UtcNow - startTime;
            return elapsed < TimeSpan.Zero ? TimeSpan.Zero : elapsed;
    }
    private void RefreshUI()
    {
        TimeSpan elapsed = ElapsedTime();
        if(rewardText.Length > 0)
        {
          rewardText[0].text = string.Format("{0:00}:{1:00}:{2:00}",(int)elapsed.TotalHours, elapsed.Minutes, elapsed.Seconds);
       for(int i=0; i<rewardButton.Length; i++)
        {
           bool Unlocked= elapsed.TotalHours >= (i + 1) * hourselapsed;
           imageslocks[i].enabled = !Unlocked;
           rewardButton[i].interactable = Unlocked && !isclaimed[i];
        }
        }
    }
    void Update()
    {
         RefreshUI();
    }
        
   

    
private void ClaimReward(Item item, int index)
{
    if (ElapsedTime().TotalHours < (index + 1) * hourselapsed) return;
    if (isclaimed[index]) return;

    isclaimed[index] = true;
    rewardButton[index].interactable = false;

    Inventory.instance.additem(item);
    ManagerGame.instance.SaveSystem();  
}
public void SaveData(ref GameData data)
{
    if (isclaimed == null) return;   

    data.rewardClaimed = isclaimed;
    data.startTicks = startTime.Ticks;
}

public void LoadData(GameData data)
{
    isclaimed = new bool[rewardButton.Length];

    if (data.rewardClaimed != null)
    {
        for (int i = 0; i < isclaimed.Length && i < data.rewardClaimed.Length; i++)
        {
            isclaimed[i] = data.rewardClaimed[i];
        }
    }

    if (data.startTicks != 0)
    {
        startTime = new DateTime(data.startTicks);
    }
}
}