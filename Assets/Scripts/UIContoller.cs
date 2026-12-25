using System;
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

    

    [Header("Screens")]
    [SerializeField] private GameObject mainMenu;
    [SerializeField] private GameObject skillMenu;


    private UIScreen curScreen = UIScreen.None;
    // Pointer to the current button.
    private int currentIndex = -1;
    private int skillIndex = 0;
    private bool Transitioning => WaveTransition.Instance.IsTransitioning || CircleTransition.Instance.IsTransitioning;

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
        if (Input.GetKeyDown(KeyCode.Q))
        {
            Debug.Log("pressed");
            curScreen = UIScreen.Main;
            startDirector.time = 0;
            startDirector.Play();
        }

        if (Input.GetKeyDown(KeyCode.E) && currentIndex == 0 && mainMenu.activeSelf && !WaveTransition.Instance.IsTransitioning)
        {
            WaveTransition.Instance.Go(mainMenu, skillMenu, () =>
            {
                SetSkillIndex(0, true);
                skillDirector.time = 0;
                skillDirector.Play();
            });
            curScreen = UIScreen.Skill;
        }

        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) Move(+1);
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) Move(-1);
    }

    private void UpdateSkill()
    {
        if (WaveTransition.Instance.IsTransitioning) return;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            CircleTransition.Instance.Go(skillMenu, mainMenu, () => {
                SetIndex(currentIndex, true);
                skillDirector.Stop();
            });
            curScreen = UIScreen.Main;
            return;
        }

        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) MoveSkill(+1);
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) MoveSkill(-1);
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

        skillSelector.SetTarget(skillSlots[index].Rect, instant);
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