using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    public GameObject deathMenu;
    public GameObject mainMenu;
    public GameObject gameplayHud;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void ShowDeathMenu()
    {
        if (ScoreManagerModified.instance) ScoreManagerModified.instance.AwaitRunDecision();
        if (deathMenu != null)
        {
            deathMenu.SetActive(true);
        }

        if (mainMenu != null)
        {
            mainMenu.SetActive(false);
        }

        CloseOpenPopupPanels();
    }

    public void ShowMainMenu()
    {
        if (mainMenu != null)
        {
            mainMenu.SetActive(true);
        }

        HideDeathMenu();

        if (gameplayHud != null)
        {
            gameplayHud.SetActive(false);
        }

        CloseOpenPopupPanels();
    }

    public void HideDeathMenu()
    {
        if (deathMenu != null)
        {
            deathMenu.SetActive(false);
        }
    }

    public void HideMainMenu()
    {
        if (mainMenu != null)
        {
            mainMenu.SetActive(false);
        }

        if (gameplayHud != null)
        {
            gameplayHud.SetActive(true);
        }

        CloseOpenPopupPanels();
    }

    private static void CloseOpenPopupPanels()
    {
        if (Trastion.instance != null)
        {
            Trastion.instance.Exit();
        }
    }
}
