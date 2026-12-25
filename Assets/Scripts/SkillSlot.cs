using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class SkillSlot : MonoBehaviour
{
    [SerializeField] private Color normalBackground = Color.black;
    [SerializeField] private Color selectedBackground = Color.white;
    [SerializeField] private Color normalText = Color.white;
    [SerializeField] private Color selectedText = Color.black;

    private Image background;
    private TMP_Text[] texts;

    public RectTransform Rect => (RectTransform)transform;

    public void SetSelected(bool selected)
    {
        // Cached here because the skill menu may start inactive.
        if (background == null) background = GetComponent<Image>();
        if (texts == null) texts = GetComponentsInChildren<TMP_Text>(true);

        background.color = selected ? selectedBackground : normalBackground;

        foreach (TMP_Text text in texts)
            text.color = selected ? selectedText : normalText;
    }
}