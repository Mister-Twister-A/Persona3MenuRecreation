using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class ButtonsIntro : MonoBehaviour
{
    [Header("Targets")]
    [SerializeField] RectTransform[] targets;

    [Header("Animation")]
    [SerializeField] float offset = 20f;       // start this far above the final position
    [SerializeField] float duration = 0.4f;
    [SerializeField] float stagger = 0.08f;    // delay between consecutive buttons
    [SerializeField] AnimationCurve ease = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Behaviour")]
    [SerializeField] bool hideOnStart = true;
    [SerializeField] bool playOnEnable = false;
    [SerializeField] bool disableLayoutGroup = true; // frees children from layout after caching positions

    RectTransform[] rts;
    CanvasGroup[] groups;
    Vector2[] endPos;
    Coroutine routine;
    bool cached;

    void Awake()
    {
        Cache();
        if (hideOnStart) ApplyStartState();
    }

    void OnEnable()
    {
        if (playOnEnable) PlayAll();
    }

    void Cache()
    {
        if (cached) return;

        // Collect targets
        if (targets == null || targets.Length == 0)
        {
            int n = transform.childCount;
            targets = new RectTransform[n];
            for (int i = 0; i < n; i++) targets[i] = (RectTransform)transform.GetChild(i);
        }

        // Let any layout group settle, record final positions, then stop it from fighting the animation
        var layout = GetComponent<LayoutGroup>();
        if (layout != null)
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)transform);
        }

        int count = targets.Length;
        rts = targets;
        groups = new CanvasGroup[count];
        endPos = new Vector2[count];

        for (int i = 0; i < count; i++)
        {
            endPos[i] = rts[i].anchoredPosition;
            groups[i] = rts[i].GetComponent<CanvasGroup>();
            if (groups[i] == null) groups[i] = rts[i].gameObject.AddComponent<CanvasGroup>();
        }

        if (layout != null && disableLayoutGroup) layout.enabled = false;

        cached = true;
    }

    void ApplyStartState()
    {
        for (int i = 0; i < rts.Length; i++)
        {
            rts[i].anchoredPosition = endPos[i] + Vector2.up * offset;
            groups[i].alpha = 0f;
            groups[i].interactable = false;
            groups[i].blocksRaycasts = false;
        }
    }

    // Hook this up to the Signal Receiver
    public void PlayAll()
    {
        Cache();
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        ApplyStartState();

        float totalTime = duration + stagger * (rts.Length - 1);

        for (float t = 0f; t < totalTime; t += Time.deltaTime)
        {
            for (int i = 0; i < rts.Length; i++)
            {
                float local = Mathf.Clamp01((t - i * stagger) / duration);
                float k = ease.Evaluate(local);

                rts[i].anchoredPosition = Vector2.LerpUnclamped(endPos[i] + Vector2.up * offset, endPos[i], k);
                groups[i].alpha = Mathf.Clamp01(k);
            }
            yield return null;
        }

        for (int i = 0; i < rts.Length; i++)
        {
            rts[i].anchoredPosition = endPos[i];
            groups[i].alpha = 1f;
            groups[i].interactable = true;
            groups[i].blocksRaycasts = true;
        }

        routine = null;
    }
}