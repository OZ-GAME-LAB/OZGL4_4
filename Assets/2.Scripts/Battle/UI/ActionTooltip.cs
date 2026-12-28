using TMPro;
using UnityEngine;

public class ActionTooltip : MonoBehaviour
{
    [SerializeField] private TMP_Text titleLabel;
    [SerializeField] private TMP_Text bodyLabel;

    public bool IsShown { get { return gameObject.activeInHierarchy; } }

    public void Show(string title, string body)
    {
        titleLabel.SetText(title);
        bodyLabel.SetText(body);
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
