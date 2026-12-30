using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ItemMenu : MonoBehaviour
{
    private const int SectionCount = 5;

    [Header("Items")]
    [SerializeField] private SkillData[] items;          // set section (0-4) on each
    [SerializeField] private SkillCard itemPrefab;       // needs SkillSlot too
    [SerializeField] private ScrollRect scroll;
    [SerializeField] private SkillSelector itemSelector; // child of the scroll Content
    [SerializeField] private TMP_Text itemsInfoBox;

    [Header("Characters")]
    [SerializeField] private SkillSlot[] characters;
    [SerializeField] private SkillSelector characterSelector;

    [Header("Sections")]
    [SerializeField] private RectTransform[] sectionDots;
    [SerializeField] private RectTransform sectionMarker; // the gray O
    [SerializeField] private Vector3 sectionMarkerOffset;
    [SerializeField] private TMP_Text sectionTitle;       // optional
    [SerializeField] private string[] sectionNames = new string[SectionCount];
    [SerializeField] private KeyCode previousKey = KeyCode.L;
    [SerializeField] private KeyCode nextKey = KeyCode.R;

    [Header("Hold to scroll")]
    [SerializeField] private float repeatDelay = 0.35f;    // wait before repeating
    [SerializeField] private float repeatInterval = 0.08f; // time between steps

    private int heldDirection;
    private float nextRepeat;

    private class Entry
    {
        public SkillData data;
        public SkillSlot slot;
    }

    private readonly List<Entry> all = new List<Entry>();
    private readonly List<Entry> visible = new List<Entry>(); // current section only

    private int section;
    private int itemIndex;
    private int characterIndex;
    private bool pickingCharacter;

    public void Open()
    {
        Build();
        CloseCharacters();
        SetSection(0);
    }

    // Returns false when the player wants to leave the screen.
    public bool Tick()
    {
        sectionMarker.position = sectionDots[section].position + sectionMarkerOffset;

        int step = 0;
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) step = 1;
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) step = -1;

        bool confirm = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
        bool escape = Input.GetKeyDown(KeyCode.Escape);

        if (pickingCharacter)
        {
            // Section keys are deliberately not read here.
            if (escape || Input.GetKeyDown(KeyCode.Backspace)) CloseCharacters();
            else if (step != 0) SetCharacter(Wrap(characterIndex + step, characters.Length));
            else if (confirm) UseItem();
            return true;
        }

        if (escape) return false;

        int repeat = HeldStep();

        if (Input.GetKeyDown(previousKey)) SetSection(Wrap(section - 1, SectionCount));
        else if (Input.GetKeyDown(nextKey)) SetSection(Wrap(section + 1, SectionCount));
        else if (repeat != 0 && visible.Count > 0) SetItem(Wrap(itemIndex + repeat, visible.Count));
        else if (confirm && visible.Count > 0 && visible[itemIndex].data.useable) OpenCharacters();

        return true;
    }

    // 1 or -1 on the first press, then again at intervals while held.
    private int HeldStep()
    {
        int direction = 0;
        if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S)) direction = 1;
        else if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)) direction = -1;

        if (direction != heldDirection)
        {
            heldDirection = direction;
            nextRepeat = Time.unscaledTime + repeatDelay;
            return direction;
        }

        if (direction == 0 || Time.unscaledTime < nextRepeat) return 0;

        nextRepeat = Time.unscaledTime + repeatInterval;
        return direction;
    }

    private static int Wrap(int i, int count) => (i + count) % count;

    // Spawns every item once. Sections just show and hide them.
    private void Build()
    {
        if (all.Count > 0) return;

        foreach (SkillData data in items)
        {
            SkillCard card = Instantiate(itemPrefab, scroll.content);
            card.Show(data);
            all.Add(new Entry { data = data, slot = card.GetComponent<SkillSlot>() });
        }
    }

    private void SetSection(int index)
    {
        
        section = index;
        visible.Clear();

        if(index == 0)
        {
             foreach (Entry e in all)
            {
                e.slot.gameObject.SetActive(true);
                e.slot.SetSelected(false);
                visible.Add(e);
            }
        }
        else {
            foreach (Entry e in all)
            {
                bool show = e.data.section == section;
                e.slot.gameObject.SetActive(show);
                e.slot.SetSelected(false);
                if (show) visible.Add(e);
            }
        }

        if (sectionTitle != null && section < sectionNames.Length)
            sectionTitle.text = sectionNames[section];

        // Lay out the list now so the selector snaps to the right place.
        Canvas.ForceUpdateCanvases();
        scroll.StopMovement();
        scroll.verticalNormalizedPosition = 1f;
        sectionMarker.position = sectionDots[section].position;

        itemSelector.gameObject.SetActive(visible.Count > 0);
        if (visible.Count > 0) SetItem(0, true);
    }

    private void SetItem(int index, bool instant = false)
    {
        itemIndex = index;

        for (int i = 0; i < visible.Count; i++)
            visible[i].slot.SetSelected(i == index);

        ScrollTo(visible[index].slot.Rect);
        itemsInfoBox.text = visible[index].data.desc;
        itemSelector.SetTarget(visible[index].slot.Rect, instant);
    }

    private void ScrollTo(RectTransform item)
    {
        Canvas.ForceUpdateCanvases();

        RectTransform view = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
        Bounds b = RectTransformUtility.CalculateRelativeRectTransformBounds(view, item);

        float move = 0f;
        if (b.max.y > view.rect.yMax) move = view.rect.yMax - b.max.y;
        else if (b.min.y < view.rect.yMin) move = view.rect.yMin - b.min.y;

        scroll.StopMovement();
        scroll.content.anchoredPosition += new Vector2(0f, move);
    }

    private void OpenCharacters()
    {
        if (characters.Length == 0) return;

        pickingCharacter = true;
        characterSelector.gameObject.SetActive(true);
        SetCharacter(0, true);
    }

    private void CloseCharacters()
    {
        pickingCharacter = false;
        heldDirection = 0;
        characterSelector.gameObject.SetActive(false);

        foreach (SkillSlot c in characters)
            c.SetSelected(false);
    }

    private void SetCharacter(int index, bool instant = false)
    {
        characterIndex = index;

        for (int i = 0; i < characters.Length; i++)
            characters[i].SetSelected(i == index);

        characterSelector.SetTarget(characters[index].Rect, instant);
    }

    private void UseItem()
    {
        // Put the actual item effect here.
        Debug.Log($"Used {visible[itemIndex].data.skillName} on {characters[characterIndex].name}");
    }
}