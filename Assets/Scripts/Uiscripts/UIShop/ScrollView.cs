using UnityEngine;
using UnityEngine.UI;

public class ScrollView : MonoBehaviour
{
    [SerializeField] private Button[] buttons;
    private Character charBT;

    private void OnEnable()
    {
        StartCoroutine(RevealAfterLayout());
    }

    private System.Collections.IEnumerator RevealAfterLayout()
    {
        yield return null;
        if (charBT) charBT.RevealSelection();
    }

    private void Start()
    {
        charBT = FindFirstObjectByType<Character>(FindObjectsInactive.Include);
        if (charBT == null || buttons == null) return;

        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] == null) continue;
            int index = i;
            buttons[i].onClick.AddListener(() => charBT.SelectCharacter(index));
        }
    }
}
