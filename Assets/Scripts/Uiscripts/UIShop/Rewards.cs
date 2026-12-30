using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;
using System;

public class Rewards : MonoBehaviour, IGameData
{
    [SerializeField] private Button[] rewardButton;
    [SerializeField] private TextMeshProUGUI[] rewardText;
    public List<Item> itemrewards = new();
    private DateTime startTime;
    private bool[] isclaimed;
    [SerializeField] private Image[] imageslocks;

    public GameObject panelReward;
    private const int hourselapsed = 12;
    [SerializeField] private TMP_Text[] statusLabels;
    private long lastSecond = -1;

    void Start()
    {
        if (ManagerGame.instance != null && ManagerGame.instance.gamedata != null)
        {
            GameData data = ManagerGame.instance.gamedata;
            if (data.startTicks == 0)
            {
                startTime = DateTime.UtcNow;
                data.startTicks = startTime.Ticks;
                ManagerGame.instance.SaveSystem();
            }
            else
            {
                startTime = new DateTime(data.startTicks);
            }

            isclaimed = new bool[rewardButton != null ? rewardButton.Length : 0];
            if (data.rewardClaimed != null)
            {
                for (int i = 0; i < isclaimed.Length && i < data.rewardClaimed.Length; i++)
                {
                    isclaimed[i] = data.rewardClaimed[i];
                }
            }
        }
        else
        {
            startTime = DateTime.UtcNow;
            isclaimed = new bool[rewardButton != null ? rewardButton.Length : 0];
        }

        setupobutton();
        RefreshUI();
    }

    public void setupobutton()
    {
        if (rewardButton == null) return;

        for (int i = 0; i < rewardButton.Length; i++)
        {
            if (rewardButton[i] == null) continue;
            rewardButton[i].onClick.RemoveAllListeners();
            int index = i;
            if (itemrewards != null && index < itemrewards.Count)
            {
                Item rewardItem = itemrewards[index];
                rewardButton[i].onClick.AddListener(() => ClaimReward(rewardItem, index));
            }
        }
    }

    private TimeSpan ElapsedTime()
    {
        TimeSpan elapsed = DateTime.UtcNow - startTime;
        return elapsed < TimeSpan.Zero ? TimeSpan.Zero : elapsed;
    }

    private void RefreshUI()
    {
        if (rewardButton == null || isclaimed == null) return;

        TimeSpan elapsed = ElapsedTime();
        long second = (long)elapsed.TotalSeconds;
        if (second == lastSecond) return;
        lastSecond = second;
        if (rewardText != null && rewardText.Length > 0 && rewardText[0] != null)
        {
            rewardText[0].text = string.Format("Elapsed   {0:00}:{1:00}:{2:00}", (int)elapsed.TotalHours, elapsed.Minutes, elapsed.Seconds);
        }

        for (int i = 0; i < rewardButton.Length; i++)
        {
            bool unlocked = elapsed.TotalHours >= (i + 1) * hourselapsed;
            if (imageslocks != null && i < imageslocks.Length && imageslocks[i] != null)
            {
                imageslocks[i].enabled = !unlocked;
            }
            if (rewardButton[i] != null && i < isclaimed.Length)
            {
                rewardButton[i].interactable = unlocked && !isclaimed[i];
                if (statusLabels != null && i < statusLabels.Length && statusLabels[i])
                {
                    statusLabels[i].text = isclaimed[i] ? "Claimed" : unlocked ? "Claim" : "Locked";
                    rewardButton[i].image.color = isclaimed[i] ? new Color32(97, 77, 67, 255)
                        : unlocked ? new Color32(23, 114, 77, 255) : new Color32(73, 77, 93, 255);
                }
            }
        }
    }

    void Update()
    {
        if (panelReward == null || panelReward.activeInHierarchy)
        {
            RefreshUI();
        }
    }

    private void ClaimReward(Item item, int index)
    {
        if (isclaimed == null || index < 0 || index >= isclaimed.Length) return;
        if (ElapsedTime().TotalHours < (index + 1) * hourselapsed) return;
        if (isclaimed[index]) return;

        if (!item || !Inventory.instance) return;
        isclaimed[index] = true;
        lastSecond = -1;
        RefreshUI();
        if (rewardButton != null && index < rewardButton.Length && rewardButton[index] != null)
        {
            rewardButton[index].interactable = false;
        }

        if (item != null && Inventory.instance != null)
        {
            Inventory.instance.additem(item);
        }

        if (ManagerGame.instance != null)
        {
            ManagerGame.instance.SaveSystem();
        }
    }

    public void SaveData(ref GameData data)
    {
        if (data == null || isclaimed == null) return;
        data.rewardClaimed = isclaimed;
        data.startTicks = startTime.Ticks;
    }

    public void LoadData(GameData data)
    {
        if (data == null) return;

        isclaimed = new bool[rewardButton != null ? rewardButton.Length : 0];
        if (data.rewardClaimed != null)
        {
            for (int i = 0; i < isclaimed.Length && i < data.rewardClaimed.Length; i++)
            {
                isclaimed[i] = data.rewardClaimed[i];
            }
        }

        if (data.startTicks > 0)
        {
            startTime = new DateTime(data.startTicks);
        }
    }
}
