using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.UI;

public class UIContoller : MonoBehaviour
{
    [Serializable]
    public class MenuEntry
    {
        public Button button;
        public RectTransform wrapRect;
    }

    private enum UIScreen
    {
        Main,
        Skill,
        Item,
        None,
    }

    [Header("Directors")]
    [SerializeField] private PlayableDirector startDirector;
    [SerializeField] private PlayableDirector skillDirector;

    [Header("Menu")]
    [SerializeField] private MenuSelector selector;
    [SerializeField] private MenuEntry[] entries;
    [SerializeField] private int startIndex = 0;
    [SerializeField] private bool wrapAround = true;

    [Header("Skill Menu")]
    [SerializeField] private SkillSelector skillSelector;
    [SerializeField] private SkillSlot[] skillSlots;

    [Header("Skill Options")]
    [SerializeField] private RectTransform skillList;    // parent of the skill buttons
    [SerializeField] private Vector2 listShift = new Vector2(-150f, 0f);
    [SerializeField] private float listSpeed = 15f;
    [SerializeField] private SkillCard[] cards;          // the 2 cards
    [SerializeField] private SkillSlot[] cardSlots;      // same 2 objects, same order
    [SerializeField] private SkillSelector cardSelector; // second red rectangle
    [SerializeField] private TMP_Text skillInfoBox;      // description of the selected card

    [Header("Item Menu")]
    [SerializeField] private ItemMenu itemMenu;
    [SerializeField] private GameObject itemScreen;
    [SerializeField] private int itemEntryIndex = 1;     // main menu button that opens items

    [Header("Screens")]
    [SerializeField] private GameObject mainMenu;
    [SerializeField] private GameObject skillMenu;


    private UIScreen curScreen = UIScreen.None;
    // Pointer to the current button.
    private int currentIndex = -1;
    private int skillIndex = 0;
    private int optionIndex = 0;
    private bool inOptions;
    private Vector2 listHome;
    private bool Transitioning => WaveTransition.Instance.IsTransitioning || CircleTransition.Instance.IsTransitioning;

    private void Awake()
    {
        listHome = skillList.anchoredPosition;
    }

    private void Start()
    {
        SetIndex(startIndex, true);
    }

    void Update()
    {
        if(curScreen == UIScreen.Skill)
        {
            UpdateSkill();
            return;
        }
        if (curScreen == UIScreen.Item)
        {
            UpdateItem();
            return;
        }
        if (Input.GetKeyDown(KeyCode.Q))
        {
            Debug.Log("pressed");
            curScreen = UIScreen.Main;
            startDirector.time = 0;
            startDirector.Play();
        }

        if (Input.GetKeyDown(KeyCode.E) && currentIndex == 0 && mainMenu.activeSelf && !Transitioning)
        {
            WaveTransition.Instance.Go(mainMenu, skillMenu, () =>
            {
                SetSkillIndex(0, true);
                CloseOptions();
                startDirector.Stop();
                skillList.anchoredPosition = listHome;
                skillDirector.time = 0;
                skillDirector.Play();
            });
            curScreen = UIScreen.Skill;
            return;
        }

        if (Input.GetKeyDown(KeyCode.E) && currentIndex == itemEntryIndex && mainMenu.activeSelf && !Transitioning)
        {
            WaveTransition.Instance.Go(mainMenu, itemScreen, () =>
            {
                startDirector.Stop();
                itemMenu.Open();
            });
            curScreen = UIScreen.Item;
            return;
        }

        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) Move(+1);
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) Move(-1);
    }

    // Holds the intro on its last frame instead of letting it replay.
    private void RestoreMainMenu()
    {
        startDirector.extrapolationMode = DirectorWrapMode.Hold;
        startDirector.time = startDirector.duration;
        startDirector.Play();
        startDirector.Evaluate();
        SetIndex(currentIndex, true);
    }

    private void UpdateItem()
    {
        if (Transitioning || itemMenu.Tick()) return;

        CircleTransition.Instance.Go(itemScreen, mainMenu, RestoreMainMenu);
        curScreen = UIScreen.Main;
    }

    private void UpdateSkill()
    {
        Vector2 goal = inOptions ? listHome + listShift : listHome;
        skillList.anchoredPosition = Vector2.Lerp(skillList.anchoredPosition, goal,
            1f - Mathf.Exp(-listSpeed * Time.unscaledDeltaTime));

        if (Transitioning) return;

        int step = 0;
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) step = 1;
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) step = -1;

        bool confirm = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
        bool escape = Input.GetKeyDown(KeyCode.Escape);

        if (inOptions)
        {
            if (escape || Input.GetKeyDown(KeyCode.Backspace)) CloseOptions();
            else if (step != 0) SetOptionIndex((optionIndex + step + cardSlots.Length) % cardSlots.Length);
            else if (confirm) Debug.Log("Picked " + skillSlots[skillIndex].skills[optionIndex].skillName);
            return;
        }

        if (escape)
        {
            CircleTransition.Instance.Go(skillMenu, mainMenu, () =>
            {
                skillDirector.Stop();
                RestoreMainMenu();
            });
            curScreen = UIScreen.Main;
        }
        else if (confirm) OpenOptions();
        else if (step != 0) MoveSkill(step);
    }

    private void MoveSkill(int step)
    {
        int count = skillSlots.Length;
        if (count == 0) return;

        int i = skillIndex + step;

        if (wrapAround) i = (i % count + count) % count;
        else if (i < 0 || i >= count) return;

        SetSkillIndex(i);
    }

    private void SetSkillIndex(int index, bool instant = false)
    {
        if (index < 0 || index >= skillSlots.Length) return;

        skillIndex = index;

        for (int i = 0; i < skillSlots.Length; i++)
            skillSlots[i].SetSelected(i == index);

        SkillData[] skills = skillSlots[index].skills;
        for (int i = 0; i < cards.Length && i < skills.Length; i++)
            cards[i].Show(skills[i]);

        skillSelector.SetTarget(skillSlots[index].Rect, instant);
    }

    private void OpenOptions()
    {
        inOptions = true;
        skillInfoBox.gameObject.SetActive(true);
        cardSelector.gameObject.SetActive(true);
        SetOptionIndex(0, true);
    }

    private void CloseOptions()
    {
        inOptions = false;
        cardSelector.gameObject.SetActive(false);
        skillInfoBox.gameObject.SetActive(false);

        foreach (SkillSlot slot in cardSlots)
            slot.SetSelected(false);
    }

    private void SetOptionIndex(int index, bool instant = false)
    {
        optionIndex = index;
        skillInfoBox.text = skillSlots[skillIndex].skills[optionIndex].desc;

        for (int i = 0; i < cardSlots.Length; i++)
            cardSlots[i].SetSelected(i == index);

        cardSelector.SetTarget(cardSlots[index].Rect, instant);
    }

    // Moves the pointer and puts the selector on the new button.
    private void SetIndex(int index, bool instant = false)
    {
        if (entries == null || index < 0 || index >= entries.Length) return;
        if (entries[index].button == null) return;
        if (index == currentIndex && !instant) return;

        currentIndex = index;

        MenuEntry e = entries[index];
        RectTransform rect = e.wrapRect != null ? e.wrapRect : (RectTransform)e.button.transform;
        selector.SetTarget(rect, instant);
    }

    private void Move(int step)
    {
        if (entries == null || entries.Length == 0) return;

        int count = entries.Length;
        int i = currentIndex;

        // Try each entry once so disabled buttons are skipped.
        for (int tries = 0; tries < count; tries++)
        {
            i += step;

            if (wrapAround) i = (i % count + count) % count;
            else if (i < 0 || i >= count) return;

            Button b = entries[i].button;
            if (b != null && b.gameObject.activeInHierarchy && b.IsInteractable())
            {
                SetIndex(i);
                return;
            }
        }
    }

}