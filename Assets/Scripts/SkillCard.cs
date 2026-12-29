using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SkillCard : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text costText;
    [SerializeField] private string costFormat = "{0}"; // "x{0}" on the item prefab

    public void Show(SkillData data)
    {
        icon.sprite = data.icon;
        icon.enabled = data.icon != null;
        nameText.text = data.skillName;
        costText.text = string.Format(costFormat, data.cost);
    }
}
