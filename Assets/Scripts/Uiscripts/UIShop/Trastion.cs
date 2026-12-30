using UnityEngine;
using System.Collections.Generic;
using DG.Tweening;

public class Trastion : MonoBehaviour
{
    public static Trastion instance;
    [SerializeField] private List<GameObject> panels = new();
    [SerializeField] private GameObject ActivePanel;
    [SerializeField] private GameObject backdrop;
    [SerializeField] private CanvasGroup menu;
    public RectTransform rectTransform;
    public GameObject Current => ActivePanel;

    private readonly Dictionary<GameObject, Vector2> hiddenPositions = new();
    private Tween transition;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        foreach (var panel in panels)
        {
            if (panel && panel.TryGetComponent(out RectTransform rect))
                hiddenPositions[panel] = rect.anchoredPosition;
        }
    }

    public void ShowPanel(GameObject panel)
    {
        if (!panel || !hiddenPositions.ContainsKey(panel) || panel == ActivePanel) return;
        Exit();
        ActivePanel = panel;
        if (backdrop) backdrop.SetActive(true);
        if (menu)
        {
            menu.alpha = 0;
            menu.interactable = menu.blocksRaycasts = false;
        }

        panel.SetActive(true);
        if (panel.TryGetComponent(out CanvasGroup group) && backdrop)
        {
            group.alpha = 0;
            transition = group.DOFade(1, 0.16f).SetUpdate(true);
        }
        else
        {
            // Older scenes use off-screen positions for their slide animation.
            transition = ((RectTransform)panel.transform).DOAnchorPos(Vector2.zero, 0.5f)
                .SetEase(Ease.OutBack).SetUpdate(true);
        }
    }

    public void Exit()
    {
        transition?.Kill();
        transition = null;
        if (ActivePanel)
        {
            if (!backdrop && hiddenPositions.TryGetValue(ActivePanel, out var position))
                ((RectTransform)ActivePanel.transform).anchoredPosition = position;
            ActivePanel.SetActive(false);
        }
        ActivePanel = null;
        if (backdrop) backdrop.SetActive(false);
        if (menu)
        {
            menu.alpha = 1;
            menu.interactable = menu.blocksRaycasts = true;
        }
    }

    private void OnDestroy()
    {
        transition?.Kill();
        if (instance == this) instance = null;
    }
}
