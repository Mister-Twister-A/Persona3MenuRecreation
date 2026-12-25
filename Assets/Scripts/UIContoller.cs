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

    [Header("Directors")]
    [SerializeField] private PlayableDirector startDirector;
    [SerializeField] private PlayableDirector skillDirector;

    [Header("Menu")]
    [SerializeField] private MenuSelector selector;
    [SerializeField] private MenuEntry[] entries;
    [SerializeField] private int startIndex = 0;
    [SerializeField] private bool wrapAround = true;

    [Header("Screens")]
    [SerializeField] private GameObject mainMenu;
    [SerializeField] private GameObject skillMenu;
    // Pointer to the current button.
    private int currentIndex = -1;

    private void Start()
    {
        SetIndex(startIndex, true);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Q))
        {
            Debug.Log("pressed");
            startDirector.time = 0;
            startDirector.Play();
        }

        if (Input.GetKeyDown(KeyCode.E) && currentIndex == 0 && mainMenu.activeSelf && !WaveTransition.Instance.IsTransitioning)
        {
            WaveTransition.Instance.Go(mainMenu, skillMenu, () =>
            {
                skillDirector.time = 0;
                skillDirector.Play();
            });
        }

        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) Move(+1);
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) Move(-1);
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)) Confirm();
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

    private void Confirm()
    {
        if (currentIndex < 0) return;
        Button b = entries[currentIndex].button;
        if (b != null && b.IsInteractable()) b.onClick.Invoke();
    }
}