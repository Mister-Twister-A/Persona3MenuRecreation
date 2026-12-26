using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SkillCard : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text costText;

    public void Show(SkillData data)
    {
        icon.sprite = data.icon;
        icon.enabled = data.icon != null;
        nameText.text = data.skillName;
        costText.text = data.cost.ToString();
    }
}