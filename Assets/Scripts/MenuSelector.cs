using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public class MenuSelector : MonoBehaviour
{
    [Header("Triangles")]
    public UITriangle whiteTriangle;
    public UITriangle redTriangle;

    [Header("Follow")]
    public RectTransform initialTarget;
    public bool useTextBounds = true;
    public Vector2 relativePadding = new Vector2(0.08f, 0.15f);
    public Vector2 absolutePadding = Vector2.zero;
    public float followSpeed = 20f;
    public bool useUnscaledTime = true;

    [Header("Selected text")]
    [Tooltip("How much bigger the selected label gets.")]
    public float selectedScale = 1.35f;
    public float scaleSpeed = 18f;
    public Color textColor = Color.black;
    [Tooltip("Colour of the text where it overlaps the white triangle.")]
    public Color overlapTextColor = new Color(0.9f, 0.15f, 0.2f, 1f);

    [Header("Fan (so the triangles don't cover each other)")]
    public float whiteAngle = 5f;
    public float redAngle = -5f;

    [Header("Heartbeat (red triangle)")]
    public float beatPeriod = 0.9f;
    public Vector2 pulseAmount = new Vector2(0.15f, 0.2f);
    public bool restartBeatOnChange = true;

    RectTransform _rt;
    RectTransform _parentRect;
    RectTransform _target;
    TMP_Text _targetText;
    TMP_Text _blackText;   // sits between red and white triangle
    TMP_Text _redText;     // child of the white triangle (masked by it)
    readonly Vector3[] _corners = new Vector3[4];
    float _beatStart;
    float _scale = 1f;
    bool _snapNext = true;

    void Awake()
    {
        _rt = (RectTransform)transform;
        _parentRect = _rt.parent as RectTransform;
        if (_parentRect == null)
            Debug.LogWarning("MenuSelector must be a child of a RectTransform (e.g. a Canvas).", this);

        _rt.anchorMin = _rt.anchorMax = new Vector2(0.5f, 0.5f);
        _rt.pivot = new Vector2(0.5f, 0.5f);

        SetupTriangle(whiteTriangle);
        SetupTriangle(redTriangle);
        BuildTextLayers();
    }

    void OnEnable()
    {
        _beatStart = Now();
        if (initialTarget != null) SetTarget(initialTarget, true);
    }

    void OnDisable()
    {
        RestoreTargetText();
        SetTextVisible(false);
    }

    static void SetupTriangle(UITriangle t)
    {
        if (t == null) return;
        RectTransform rt = t.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.pivot = t.Centroid;
        rt.localScale = Vector3.one;
    }

    // Order inside the selector: red triangle -> black text -> white triangle (mask) -> red text
    void BuildTextLayers()
    {
        if (whiteTriangle == null) return;

        Mask mask = whiteTriangle.GetComponent<Mask>();
        if (mask == null) mask = whiteTriangle.gameObject.AddComponent<Mask>();
        mask.showMaskGraphic = true;

        _blackText = MakeText("SelectedText_Black", transform);
        _blackText.transform.SetSiblingIndex(whiteTriangle.transform.GetSiblingIndex());

        _redText = MakeText("SelectedText_Red", whiteTriangle.transform);

        SetTextVisible(false);
    }

    static TMP_Text MakeText(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.raycastTarget = false;
        RectTransform rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        return t;
    }

    void SetTextVisible(bool v)
    {
        if (_blackText != null) _blackText.gameObject.SetActive(v);
        if (_redText != null) _redText.gameObject.SetActive(v);
    }

    void RestoreTargetText()
    {
        if (_targetText != null) _targetText.canvasRenderer.SetAlpha(1f);
    }

    public void SetTarget(RectTransform target, bool instant = false)
    {
        if (target == null) return;

        TMP_Text newText = target.GetComponentInChildren<TMP_Text>();
        if (newText != _targetText) RestoreTargetText();

        _target = target;
        _targetText = newText;
        if (_targetText != null) _targetText.ForceMeshUpdate();

        _scale = instant ? selectedScale : 1f;   // pop-up animation on change
        if (instant) _snapNext = true;
        if (restartBeatOnChange) _beatStart = Now();
    }

    public void SetTarget(Selectable selectable, bool instant = false)
    {
        if (selectable != null) SetTarget(selectable.transform as RectTransform, instant);
    }

    void LateUpdate()
    {
        float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        _scale = Mathf.Lerp(_scale, selectedScale, 1f - Mathf.Exp(-scaleSpeed * dt));

        if (_target != null && _parentRect != null)
        {
            GetTargetCorners();
            Follow(dt);
            SyncText();
        }
        Animate();
    }

    void Follow(float dt)
    {
        Camera targetCam = CameraFor(_target);
        Camera selectorCam = CameraFor(_rt);
        Vector2 bl = ToParentLocal(_corners[0], targetCam, selectorCam);
        Vector2 tl = ToParentLocal(_corners[1], targetCam, selectorCam);
        Vector2 tr = ToParentLocal(_corners[2], targetCam, selectorCam);
        Vector2 br = ToParentLocal(_corners[3], targetCam, selectorCam);

        Vector2 center = (bl + tr) * 0.5f;
        Vector2 right = br - bl;
        Vector2 up = tl - bl;

        float angle = Mathf.Atan2(right.y, right.x) * Mathf.Rad2Deg;
        // the selector grows together with the enlarged text
        Vector2 size = new Vector2(
            right.magnitude * _scale * (1f + relativePadding.x) + absolutePadding.x,
            up.magnitude * _scale * (1f + relativePadding.y) + absolutePadding.y);

        float k = (_snapNext || followSpeed <= 0f) ? 1f : 1f - Mathf.Exp(-followSpeed * dt);
        _snapNext = false;

        Vector3 lp = _rt.localPosition;
        lp.x = Mathf.Lerp(lp.x, center.x, k);
        lp.y = Mathf.Lerp(lp.y, center.y, k);
        lp.z = 0f;
        _rt.localPosition = lp;

        float z = Mathf.LerpAngle(_rt.localEulerAngles.z, angle, k);
        _rt.localRotation = Quaternion.Euler(0f, 0f, z);

        _rt.sizeDelta = Vector2.Lerp(_rt.sizeDelta, size, k);
    }

    // Keeps the two text copies exactly on top of the real label (but bigger).
    void SyncText()
    {
        if (_targetText == null || _blackText == null || _redText == null)
        {
            SetTextVisible(false);
            return;
        }

        SetTextVisible(true);
        _targetText.canvasRenderer.SetAlpha(0f);   // hide the original label

        Vector3 center = (_corners[0] + _corners[2]) * 0.5f;
        Vector3 pos = center + (_targetText.transform.position - center) * _scale;
        Quaternion rot = _targetText.transform.rotation;

        ApplyCopy(_blackText, textColor, pos, rot);
        ApplyCopy(_redText, overlapTextColor, pos, rot);
    }

    void ApplyCopy(TMP_Text dst, Color col, Vector3 worldPos, Quaternion worldRot)
    {
        TMP_Text src = _targetText;

        if (dst.text != src.text) dst.text = src.text;
        dst.font = src.font;
        dst.fontSharedMaterial = src.fontSharedMaterial;
        dst.enableAutoSizing = false;
        dst.fontSize = src.fontSize;
        dst.fontStyle = src.fontStyle;
        dst.alignment = src.alignment;
        dst.characterSpacing = src.characterSpacing;
        dst.wordSpacing = src.wordSpacing;
        dst.lineSpacing = src.lineSpacing;
        dst.margin = src.margin;
        dst.richText = src.richText;
        dst.overflowMode = TextOverflowModes.Overflow;
#if UNITY_6000_0_OR_NEWER
        dst.textWrappingMode = src.textWrappingMode;
#else
        dst.enableWordWrapping = src.enableWordWrapping;
#endif
        dst.color = col;

        RectTransform r = dst.rectTransform;
        RectTransform sr = src.rectTransform;
        r.pivot = sr.pivot;
        r.sizeDelta = sr.rect.size;

        Vector3 ps = r.parent.lossyScale;
        Vector3 ss = sr.lossyScale;
        r.localScale = new Vector3(
            ps.x != 0f ? ss.x / ps.x * _scale : _scale,
            ps.y != 0f ? ss.y / ps.y * _scale : _scale,
            1f);
        r.SetPositionAndRotation(worldPos, worldRot);
    }

    void Animate()
    {
        if (whiteTriangle != null)
            whiteTriangle.rectTransform.localRotation = Quaternion.Euler(0f, 0f, whiteAngle);

        if (redTriangle != null)
        {
            float phase = Mathf.Repeat((Now() - _beatStart) / Mathf.Max(0.01f, beatPeriod), 1f);
            float b = Beat(phase);

            RectTransform rt = redTriangle.rectTransform;
            rt.localRotation = Quaternion.Euler(0f, 0f, redAngle);
            rt.localScale = new Vector3(1f + pulseAmount.x * b, 1f + pulseAmount.y * b, 1f);
        }
    }

    void GetTargetCorners()
    {
        if (useTextBounds && _targetText != null)
        {
            Bounds b = _targetText.textBounds;
            if (b.size.x > 0.001f && b.size.y > 0.001f)
            {
                Transform t = _targetText.transform;
                _corners[0] = t.TransformPoint(new Vector3(b.min.x, b.min.y, 0f));
                _corners[1] = t.TransformPoint(new Vector3(b.min.x, b.max.y, 0f));
                _corners[2] = t.TransformPoint(new Vector3(b.max.x, b.max.y, 0f));
                _corners[3] = t.TransformPoint(new Vector3(b.max.x, b.min.y, 0f));
                return;
            }
        }
        _target.GetWorldCorners(_corners);
    }

    Vector2 ToParentLocal(Vector3 worldPoint, Camera fromCam, Camera toCam)
    {
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(fromCam, worldPoint);
        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_parentRect, screen, toCam, out local);
        return local;
    }

    static Camera CameraFor(Component c)
    {
        Canvas canvas = c.GetComponentInParent<Canvas>();
        if (canvas == null) return null;
        canvas = canvas.rootCanvas;
        if (canvas.renderMode == RenderMode.ScreenSpaceOverlay) return null;
        return canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
    }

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

    [ContextMenu("Apply Reference Shape")]
    void ApplyReferenceShape()
    {
        if (whiteTriangle != null)
        {
            whiteTriangle.pointA = new Vector2(0.00f, 0.04f);   // left tip, at the text baseline
            whiteTriangle.pointB = new Vector2(1.02f, 0f);   // lower right, still near the baseline
            whiteTriangle.pointC = new Vector2(0f, 0f);   // spike, shorter than before
            whiteTriangle.skew = 0f;
            whiteTriangle.SetVerticesDirty();
        }
        if (redTriangle != null)
        {
            redTriangle.pointA = new Vector2(-0.10f, -0.06f);   // peeks out slightly below/left of white
            redTriangle.pointB = new Vector2(1.05f, 0.04f);
            redTriangle.pointC = new Vector2(0.4f, 0.6f);
            redTriangle.skew = 0f;
            redTriangle.color = new Color(0.93f, 0.28f, 0.28f, 1f);
            redTriangle.SetVerticesDirty();
        }
    }
}