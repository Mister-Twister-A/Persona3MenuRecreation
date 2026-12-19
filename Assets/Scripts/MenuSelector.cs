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
    readonly Vector3[] _corners = new Vector3[4];
    float _beatStart;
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
    }

    void OnEnable()
    {
        _beatStart = Now();
        if (initialTarget != null) SetTarget(initialTarget, true);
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

    public void SetTarget(RectTransform target, bool instant = false)
    {
        if (target == null) return;
        _target = target;
        _targetText = target.GetComponentInChildren<TMP_Text>();
        if (_targetText != null) _targetText.ForceMeshUpdate();
        if (instant) _snapNext = true;
        if (restartBeatOnChange) _beatStart = Now();
    }

    public void SetTarget(Selectable selectable, bool instant = false)
    {
        if (selectable != null) SetTarget(selectable.transform as RectTransform, instant);
    }


    void LateUpdate()
    {
        if (_target != null && _parentRect != null) Follow();
        Animate();
    }

    void Follow()
    {
        Camera targetCam = CameraFor(_target);
        Camera selectorCam = CameraFor(_rt);
        GetTargetCorners();
        Vector2 bl = ToParentLocal(_corners[0], targetCam, selectorCam);
        Vector2 tl = ToParentLocal(_corners[1], targetCam, selectorCam);
        Vector2 tr = ToParentLocal(_corners[2], targetCam, selectorCam);
        Vector2 br = ToParentLocal(_corners[3], targetCam, selectorCam);

        Vector2 center = (bl + tr) * 0.5f;
        Vector2 right = br - bl;   
        Vector2 up = tl - bl;     

        float angle = Mathf.Atan2(right.y, right.x) * Mathf.Rad2Deg;
        Vector2 size = new Vector2(
            right.magnitude * (1f + relativePadding.x) + absolutePadding.x,
            up.magnitude * (1f + relativePadding.y) + absolutePadding.y);

        float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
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
}