using UnityEngine;
using TMPro;
using System.Collections;

public class ManagerUi : MonoBehaviour
{
    [SerializeField] private GameObject textplay;
    [SerializeField] private TextMeshProUGUI textui;

    private float duration = 2f;

    void Start()
    {
        if (textui != null)
        {
            StartCoroutine(fadetext());
        }
    }

    public void ShowPanels(GameObject panel)
    {
        if (panel == null || Trastion.instance == null)
        {
            return;
        }

        if (Trastion.instance.Current == panel)
        {
            hidpanel();
            return;
        }

        Trastion.instance.ShowPanel(panel);
    }

    public void hidpanel()
    {
        if (Trastion.instance != null)
        {
            Trastion.instance.Exit();
        }
    }

    IEnumerator fadetext()
    {
        while (true)
        {
            if (textui == null)
            {
                yield return null;
                continue;
            }

            float time = 0f;
            Color color = textui.color;
            while (time < duration)
            {
                if (textui == null) yield break;
                color.a = Mathf.Lerp(1f, 0.25f, time / duration);
                textui.color = color;
                time += Time.deltaTime;
                yield return null;
            }

            time = 0f;
            while (time < duration)
            {
                if (textui == null) yield break;
                color.a = Mathf.Lerp(0.25f, 1f, time / duration);
                textui.color = color;
                time += Time.deltaTime;
                yield return null;
            }
        }
    }
}
