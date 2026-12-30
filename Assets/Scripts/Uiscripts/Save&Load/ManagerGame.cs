
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[DefaultExecutionOrder(-100)]
public class ManagerGame : MonoBehaviour
{
    [Header("File storage config")]
    [SerializeField] private string fileName;//مكان تخزين ملف الحفض
  public GameData gamedata;
  

    private List<IGameData> datapresistanceObject;
    private FileDatahandle datahandler;

    public static ManagerGame instance { get; private set; }

    private void Awake()
    {
        if (instance != null)
        {
            Debug.Log("Found more than one ManagerGame!");
            Destroy(gameObject);
            return;
        }

        instance = this;
    }

    private void Start()
    {
        this.datahandler = new FileDatahandle(
            Application.persistentDataPath,
            string.IsNullOrWhiteSpace(fileName) ? "savedata.json" : fileName
        );

        this.datapresistanceObject = FindAllDataPersistenceData();

        LoadSystem();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus && datahandler != null && gamedata != null)
        {
            SaveSystem();
        }
    }

    private void OnApplicationQuit()
    {
        if (datahandler != null && gamedata != null)
        {
            SaveSystem();
        }
    }

    public void NewGame()
    {
        Debug.Log("New game initialized");
        this.gamedata = new GameData();
      
        
        
    }

    public void SaveSystem()
    {
        if (datahandler == null || gamedata == null)
        {
            return;
        }

        if (datapresistanceObject == null)
        {
            datapresistanceObject = FindAllDataPersistenceData();
        }

        foreach (IGameData datapersistanceObj in datapresistanceObject)
        {
            if (datapersistanceObj != null)
            {
                datapersistanceObj.SaveData(ref gamedata);
            }
        }

        datahandler.Save(gamedata);
    }

    public void LoadSystem()
    {
        if (datahandler == null)
        {
            return;
        }

        this.gamedata = datahandler.Load();

        if (this.gamedata == null)
        {
            NewGame();
        }

        if (datapresistanceObject == null)
        {
            datapresistanceObject = FindAllDataPersistenceData();
        }

        foreach (IGameData datapersistanceObj in datapresistanceObject)
        {
            if (datapersistanceObj != null)
            {
                datapersistanceObj.LoadData(gamedata);
            }
        }
    }

    private List<IGameData> FindAllDataPersistenceData()
    {
        IEnumerable<IGameData> datapresistanceObject =
            FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None).OfType<IGameData>();

        return new List<IGameData>(datapresistanceObject);
    }
}

