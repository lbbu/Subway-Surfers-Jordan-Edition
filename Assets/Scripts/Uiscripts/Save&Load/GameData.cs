using System.Collections.Generic;
using UnityEngine;



[System.Serializable]
public class GameData
{
    public int coins;
    public long startTicks = 0;
    public bool[] rewardClaimed;
    public bool[] unlockedRunners;
    public int equippedRunner;

    public List<string> ownedItems = new();

    public GameData()
    {
        coins = 1000;
        startTicks = 0;
    }
}
