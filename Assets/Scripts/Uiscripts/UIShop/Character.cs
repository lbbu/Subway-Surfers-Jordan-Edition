using UnityEngine;

public class Character : MonoBehaviour, IGameData
{
    [SerializeField] private bool[] unlockedCharacters;
    [SerializeField] private TMPro.TMP_Text priceText;
    [SerializeField] private int[] characterPrices;

    [SerializeField] private GameObject selectButton;
    [SerializeField] private GameObject buyButton;
    [SerializeField] private string[] characterNames;
    [SerializeField] private Transform characterContainer;
    private GameObject currentCharacterobj;

    [SerializeField] private coins playerCoins;

    public int currentCharacter = 0;

    [SerializeField] private SkinnedMeshRenderer runnerBody;
    [SerializeField] private UnityEngine.UI.Image portrait;
    [SerializeField] private Color[] runnerColors;
    [SerializeField] private string[] styleNames;
    [SerializeField] private TMPro.TMP_Text styleLabel;
    [SerializeField] private TMPro.TMP_Text actionLabel;
    [SerializeField] private UnityEngine.UI.Image[] thumbnails;
    private int equipped;
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    private bool[] defaultUnlocks;

    public void LoadData(GameData data)
    {
        if (!runnerBody || data == null) return;
        defaultUnlocks ??= (bool[])unlockedCharacters.Clone();
        defaultUnlocks.CopyTo(unlockedCharacters, 0);
        if (data.unlockedRunners != null)
        {
            for (int i = 0; i < Mathf.Min(unlockedCharacters.Length, data.unlockedRunners.Length); i++)
                unlockedCharacters[i] |= data.unlockedRunners[i];
        }
        int index = data.equippedRunner;
        equipped = index >= 0 && index < unlockedCharacters.Length && unlockedCharacters[index] ? index : 0;
        currentCharacter = equipped;
        ApplyStyle();
        ShowCharacter();
    }

    public void SaveData(ref GameData data)
    {
        if (!runnerBody || data == null) return;
        data.unlockedRunners = (bool[])unlockedCharacters.Clone();
        data.equippedRunner = equipped;
    }

    public void Equip()
    {
        if (!runnerBody || !unlockedCharacters[currentCharacter] || equipped == currentCharacter) return;
        equipped = currentCharacter;
        ApplyStyle();
        ShowCharacter();
        ManagerGame.instance?.SaveSystem();
    }

    private void ApplyStyle()
    {
        var properties = new MaterialPropertyBlock();
        runnerBody.GetPropertyBlock(properties);
        properties.SetColor(BaseColor, runnerBody.sharedMaterial.GetColor(BaseColor) * runnerColors[equipped]);
        runnerBody.SetPropertyBlock(properties);
    }

    private void Start()
    {
        if (playerCoins == null)
        {
            playerCoins = coins.instance;
        }

        ShowCharacter();
    }

    void spawnercharacter()
    {
        if (characterNames == null || characterNames.Length == 0 || characterContainer == null)
            return;

        if (currentCharacterobj != null)
        {
            Destroy(currentCharacterobj);
        }

        GameObject prefab = Resources.Load<GameObject>(
            "Charactermodels/" + characterNames[currentCharacter]
        );
        if (prefab != null)
        {
            currentCharacterobj = Instantiate(prefab, characterContainer);
        }
        else
        {
            Debug.LogError("Prefab not found for character: " + characterNames[currentCharacter]);
        }
    }

    public void ChangeCharacter(int num)
    {
        if (characterNames == null || characterNames.Length == 0) return;

        currentCharacter += num;

        if (currentCharacter >= characterNames.Length)
            currentCharacter = 0;

        if (currentCharacter < 0)
            currentCharacter = characterNames.Length - 1;

        ShowCharacter();
    }

    public void leftbutton()
    {
        ChangeCharacter(-1);
    }

    public void ShowCharacter()
    {
        if (characterNames == null || characterNames.Length == 0) return;
        currentCharacter = Mathf.Clamp(currentCharacter, 0, characterNames.Length - 1);

        if (!portrait) spawnercharacter();

        bool isUnlocked = unlockedCharacters != null && currentCharacter < unlockedCharacters.Length && unlockedCharacters[currentCharacter];

        if (selectButton != null) selectButton.SetActive(isUnlocked);
        if (buyButton != null) buyButton.SetActive(!isUnlocked);

        if (priceText != null && characterPrices != null && currentCharacter < characterPrices.Length)
        {
            priceText.text = portrait ? (isUnlocked ? "Owned" : characterPrices[currentCharacter] + " coins")
                : characterPrices[currentCharacter].ToString();
        }

        if (portrait)
        {
            RevealSelection();
            portrait.color = runnerColors[currentCharacter];
            styleLabel.text = styleNames[currentCharacter];
            actionLabel.text = equipped == currentCharacter ? "Equipped" : "Equip";
            selectButton.GetComponent<UnityEngine.UI.Button>().interactable = equipped != currentCharacter;
            for (int i = 0; i < thumbnails.Length; i++)
                thumbnails[i].color = i == currentCharacter ? new Color32(255, 199, 74, 255) : new Color32(219, 199, 173, 255);
        }
    }

    public void RevealSelection()
    {
        if (!portrait || !portrait.gameObject.activeInHierarchy) return;

        var tile = thumbnails[currentCharacter].rectTransform;
        var list = tile.GetComponentInParent<UnityEngine.UI.ScrollRect>();
        if (!list) return;

        list.StopMovement();
        var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(list.viewport, tile);
        var view = list.viewport.rect;
        float shift = Mathf.Max(0, view.xMin - bounds.min.x) - Mathf.Max(0, bounds.max.x - view.xMax);
        list.content.anchoredPosition += Vector2.right * shift;
    }

    public void SelectCharacter(int index)
    {
        if (characterNames == null || index < 0 || index >= characterNames.Length)
            return;

        currentCharacter = index;
        ShowCharacter();
    }

    public void BuyCharacter()
    {
        if (unlockedCharacters == null || characterPrices == null) return;
        if (currentCharacter < 0 || currentCharacter >= unlockedCharacters.Length || currentCharacter >= characterPrices.Length) return;
        if (unlockedCharacters[currentCharacter]) return;

        if (playerCoins == null) playerCoins = coins.instance;
        if (playerCoins == null) return;

        int price = characterPrices[currentCharacter];

        if (playerCoins.SpendCoins(price))
        {
            unlockedCharacters[currentCharacter] = true;
            ShowCharacter();

            if (ManagerGame.instance != null)
            {
                ManagerGame.instance.SaveSystem();
            }
        }
    }
}
