using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class MainMenuLayout : MonoBehaviour
{
    [SerializeField] private RectTransform safeArea;
    [SerializeField] private RectTransform[] cards;
    [SerializeField] private Button soundButton;
    [SerializeField] private TMP_Text soundLabel;

    private Rect previousArea;
    private Vector2Int previousSize;
    private Vector2 previousCanvasSize;
    private const string MutedKey = "MainMenu.SoundMuted";

    private void OnEnable()
    {
        Fit();
        soundButton.onClick.AddListener(ToggleSound);
    }

    private void Start()
    {
        SetSound(PlayerPrefs.GetInt(MutedKey, 0) == 0);
    }

    private void OnDisable()
    {
        soundButton.onClick.RemoveListener(ToggleSound);
    }

    private void LateUpdate()
    {
        if (previousCanvasSize != ((RectTransform)transform).rect.size ||
            previousArea != UnityEngine.Device.Screen.safeArea || previousSize.x != UnityEngine.Device.Screen.width || previousSize.y != UnityEngine.Device.Screen.height)
            Fit();
    }

    private void Fit()
    {
        if (UnityEngine.Device.Screen.width <= 0 || UnityEngine.Device.Screen.height <= 0) return;
        previousCanvasSize = ((RectTransform)transform).rect.size;
        previousSize = new Vector2Int(UnityEngine.Device.Screen.width, UnityEngine.Device.Screen.height);
        previousArea = UnityEngine.Device.Screen.safeArea;
        if (previousArea.width <= 0 || previousArea.height <= 0) return;
        safeArea.anchorMin = previousArea.min / (Vector2)previousSize;
        safeArea.anchorMax = previousArea.max / (Vector2)previousSize;
        safeArea.offsetMin = safeArea.offsetMax = Vector2.zero;
        foreach (var card in cards)
        {
            float scale = Mathf.Min((safeArea.rect.width - 98) / card.rect.width,
                (safeArea.rect.height - 106) / card.rect.height);
            card.localScale = Vector3.one * Mathf.Clamp(scale, 0.1f, 1.1f);
        }
    }

    private void ToggleSound()
    {
        bool enable = PlayerPrefs.GetInt(MutedKey, 0) != 0;
        PlayerPrefs.SetInt(MutedKey, enable ? 0 : 1);
        SetSound(enable);
    }

    public void OpenStudioInstagram()
    {
        Application.OpenURL("https://www.instagram.com/riftnode_studio/");
    }

    public void OpenStudioLinkedIn()
    {
        Application.OpenURL("https://www.linkedin.com/company/riftnodestudio/");
    }

    private void SetSound(bool enable)
    {
        if (AudioManager.Instance && AudioManager.Instance.PlayerAudio)
            AudioManager.Instance.PlayerAudio.mute = !enable;
        soundLabel.text = enable ? "ON" : "OFF";
        soundButton.image.color = enable ? new Color32(32, 111, 78, 255) : new Color32(111, 75, 64, 255);
    }
}
