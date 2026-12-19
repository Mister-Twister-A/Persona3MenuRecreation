using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Two-triangle menu selector (white + red).
/// - Call SetTarget(...) to move it onto a button. It copies the button's rotation, position and size,
///   so the triangle's left apex sits on the button's left side and the two other vertices on its right side.
/// - The red triangle pulses like a heartbeat (lub-dub), scaling around its left apex.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public class MenuSelector : MonoBehaviour
{
    [Header("Triangles")]
    public UITriangle whiteTriangle;
    public UITriangle redTriangle;

    [Header("Follow")]
    [Tooltip("Optional: target used when the object is enabled.")]
    public RectTransform initialTarget;
    [Tooltip("Extra size added around the target rect (canvas units).")]
    public Vector2 padding = new Vector2(24f, 12f);
    [Tooltip("Higher = snappier. 0 = instant.")]
    public float followSpeed = 20f;
    [Tooltip("Keep true so it works while Time.timeScale = 0 (pause menus).")]
    public bool useUnscaledTime = true;

    [Header("Heartbeat (red triangle)")]
    [Tooltip("Seconds per full heartbeat (lub-dub).")]
    public float beatPeriod = 0.9f;
    [Range(0f, 0.6f)] public float pulseAmount = 0.15f;
    [Tooltip("Restart the beat every time the selection changes.")]
    public bool restartBeatOnChange = true;

    RectTransform _rt;
    RectTransform _target;
    float _beatStart;
    bool _snapNext = true;

    void Awake()
    {
        _rt = (RectTransform)transform;
        _rt.anchorMin = _rt.anchorMax = new Vector2(0.5f, 0.5f);
        _rt.pivot = new Vector2(0.5f, 0.5f);

        Stretch(whiteTriangle);
        Stretch(redTriangle);

        // Scale the red triangle around its left apex, so the tip stays on the button's left side.
        if (redTriangle != null)
            redTriangle.rectTransform.pivot = redTriangle.pointA;
    }

    void OnEnable()
    {
        _beatStart = Now();
        if (initialTarget != null) SetTarget(initialTarget, true);
    }

    static void Stretch(UITriangle t)
    {
        if (t == null) return;
        RectTransform rt = t.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
    }

    // ---------- Public API ----------

    /// <summary>Move the selector onto a button. Use instant = true to skip the slide.</summary>
    public void SetTarget(RectTransform target, bool instant = false)
    {
        if (target == null) return;
        _target = target;
        if (instant) _snapNext = true;
        if (restartBeatOnChange) _beatStart = Now();
    }

    public void SetTarget(Selectable selectable, bool instant = false)
    {
        if (selectable != null) SetTarget(selectable.transform as RectTransform, instant);
    }

    // ---------- Update ----------

    void LateUpdate()
    {
        if (_target != null) Follow();
        Pulse();
    }

    void Follow()
    {
        Transform parent = _rt.parent;
        Vector3 ps = parent != null ? parent.lossyScale : Vector3.one;
        Vector3 ls = _target.lossyScale;
        Rect r = _target.rect;

        // Target size converted into this selector's parent space.
        Vector2 size = new Vector2(
            r.width * ls.x / Mathf.Max(0.0001f, ps.x),
            r.height * ls.y / Mathf.Max(0.0001f, ps.y)) + padding;

        Vector3 pos = _target.TransformPoint(r.center); // true center, even if the pivot isn't centered
        Quaternion rot = _target.rotation;              // same rotation as the button

        float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        float k = (_snapNext || followSpeed <= 0f) ? 1f : 1f - Mathf.Exp(-followSpeed * dt);
        _snapNext = false;

        _rt.position = Vector3.Lerp(_rt.position, pos, k);
        _rt.rotation = Quaternion.Slerp(_rt.rotation, rot, k);
        _rt.sizeDelta = Vector2.Lerp(_rt.sizeDelta, size, k);
    }

    void Pulse()
    {
        if (redTriangle == null) return;
        float phase = Mathf.Repeat((Now() - _beatStart) / Mathf.Max(0.01f, beatPeriod), 1f);
        float s = 1f + pulseAmount * Beat(phase);
        redTriangle.rectTransform.localScale = new Vector3(s, s, 1f);
    }

    // Two quick bumps per cycle: a strong "lub" and a softer "dub".
    static float Beat(float p)
    {
        return Mathf.Max(Bump(p, 0.10f, 0.06f), 0.65f * Bump(p, 0.30f, 0.07f));
    }

    static float Bump(float x, float center, float width)
    {
        float d = (x - center) / width;
        return Mathf.Exp(-d * d);
    }

    float Now() { return useUnscaledTime ? Time.unscaledTime : Time.time; }
}