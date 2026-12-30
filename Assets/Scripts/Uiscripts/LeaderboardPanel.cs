using System;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class LeaderboardPanel : MonoBehaviour
{
    [SerializeField] private TMP_Text providerLabel;
    [SerializeField] private TMP_Text status;
    [SerializeField] private ScrollRect scroll;
    [SerializeField] private RectTransform rowTemplate;
    [SerializeField] private Button refreshButton;
    private int requestVersion;

    private void OnEnable()
    {
        Refresh();
    }

    private void OnDisable()
    {
        requestVersion++;
    }

    public void Refresh()
    {
        if (isActiveAndEnabled)
            _ = RefreshAsync(++requestVersion);
    }

    private async Task RefreshAsync(int version)
    {
        providerLabel.text = LeaderboardService.Label;
        status.text = "Loading scores…";
        refreshButton.interactable = false;
        scroll.gameObject.SetActive(false);
        foreach (Transform child in scroll.content)
        {
            if (child != rowTemplate)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }

        try
        {
            var scores = await LeaderboardService.FetchAsync();
            if (!this || requestVersion != version) return;

            foreach (var entry in scores)
            {
                RectTransform row = Instantiate(rowTemplate, scroll.content, false);
                row.Find("Rank").GetComponent<TMP_Text>().text = entry.Rank.ToString();
                row.Find("Player").GetComponent<TMP_Text>().text = entry.DisplayName;
                row.Find("Score").GetComponent<TMP_Text>().text = entry.Score.ToString("N0");
                if (entry.IsCurrentPlayer)
                    row.GetComponent<Image>().color = new Color32(24, 98, 73, 255);
                row.gameObject.SetActive(true);
            }
            status.text = scores.Count == 0 ? "No scores yet. Finish a run to set your best." : "";
            scroll.gameObject.SetActive(scores.Count > 0);
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = 1f;
        }
        catch (Exception)
        {
            if (this && requestVersion == version)
                status.text = "Scores unavailable. Check your connection and try again.";
        }
        finally
        {
            if (this && requestVersion == version)
                refreshButton.interactable = true;
        }
    }
}
