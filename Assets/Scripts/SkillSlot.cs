using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class SkillSlot : MonoBehaviour
{
    [SerializeField] private Color normalBackground = Color.black;
    [SerializeField] private Color selectedBackground = Color.white;
    [SerializeField] private Color selectedText = Color.black;

    public SkillData[] skills = new SkillData[2];


    private Image background;
    private TMP_Text[] texts;
    
    private Color[] originalTextColors;

    public RectTransform Rect => (RectTransform)transform;

    public void SetSelected(bool selected)
    {
        if (texts == null) Cache();

        background.color = selected ? selectedBackground : normalBackground;

        for (int i = 0; i < texts.Length; i++){
            if (texts[i].gameObject.name == "cost") continue;
            texts[i].color = selected ? selectedText : originalTextColors[i];
        }
    }

    private void Cache()
    {
        background = GetComponent<Image>();
        texts = GetComponentsInChildren<TMP_Text>(true);
        originalTextColors = new Color[texts.Length];

        for (int i = 0; i < texts.Length; i++)
            originalTextColors[i] = texts[i].color;
    }
}