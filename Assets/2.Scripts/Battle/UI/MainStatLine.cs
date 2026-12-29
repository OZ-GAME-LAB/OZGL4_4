using UnityEngine;

public class MainStatLine : MonoBehaviour
{
    [SerializeField] private MainStatRow strength;
    [SerializeField] private MainStatRow agility;
    [SerializeField] private MainStatRow intelligence;
    [SerializeField] private MainStatRow luck;

    public void Show(OwnedUnit unit)
    {
        strength.SetValue(unit.Strength);
        agility.SetValue(unit.Agility);
        intelligence.SetValue(unit.Intelligence);
        luck.SetValue(unit.Luck);
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
