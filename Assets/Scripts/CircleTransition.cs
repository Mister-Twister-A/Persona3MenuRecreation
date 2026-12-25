using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CircleTransition : MonoBehaviour
{
    public static CircleTransition Instance { get; private set; }
    public bool IsTransitioning { get; private set; }

    [Header("References")]
    [SerializeField] private RawImage overlay;  
    [SerializeField] private Shader shader;      

    [Header("Timing")]
    [SerializeField] private float duration = 0.8f;
    [SerializeField] private AnimationCurve ease = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Look")]
    [SerializeField] private Vector2 centerA = new Vector2(0.28f, 0.40f);
    [SerializeField] private Vector2 centerB = new Vector2(0.72f, 0.66f);
    [SerializeField, Range(0f, 0.15f)] private float wobble = 0.03f;
    [SerializeField] private float rimWidth = 0.012f;   
    [SerializeField] private Color rimColor = new Color(0f, 0.85f, 1f, 1f);

    private Material mat;
    private Texture2D snapshot;

    private void Awake()
    {
        Instance = this;
        mat = new Material(shader);
        overlay.material = mat;
        overlay.raycastTarget = true;   
        overlay.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (mat != null) Destroy(mat);
        if (snapshot != null) Destroy(snapshot);
    }

    public void Go(GameObject from, GameObject to, System.Action onSwap = null)
    {
        if (IsTransitioning) return;
        StartCoroutine(Run(from, to, onSwap));
    }

    private IEnumerator Run(GameObject from, GameObject to, System.Action onSwap)
    {
        IsTransitioning = true;

        var es = EventSystem.current;
        bool oldNav = es.sendNavigationEvents;
        es.sendNavigationEvents = false;
        es.SetSelectedGameObject(null);

        var fromGroup = GetGroup(from);
        var toGroup = GetGroup(to);
        fromGroup.interactable = false; fromGroup.blocksRaycasts = false;

        yield return new WaitForEndOfFrame();
        snapshot = ScreenCapture.CaptureScreenshotAsTexture();
        snapshot.wrapMode = TextureWrapMode.Clamp;

        float aspect = Screen.width / (float)Screen.height;
        float maxRadius = CoverRadius(aspect);

        overlay.texture = snapshot;
        mat.SetVector("_CenterA", centerA);
        mat.SetVector("_CenterB", centerB);
        mat.SetColor("_RimColor", rimColor);
        mat.SetFloat("_Aspect", aspect);
        mat.SetFloat("_Wobble", wobble);
        SetFrame(-0.01f, 0f, 0f);       // slightly below 0 = no visible holes yet

        // Swap screens underneath the snapshot
        overlay.gameObject.SetActive(true);
        from.SetActive(false);
        to.SetActive(true);
        toGroup.interactable = false; toGroup.blocksRaycasts = false;
        onSwap?.Invoke();

        // Grow both circles together
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float n = ease.Evaluate(Mathf.Clamp01(t / duration));
            float rim = rimWidth * Mathf.Clamp01(n * 5f);   // fade the rim in
            SetFrame(Mathf.Lerp(-0.01f, maxRadius, n), rim, t);
            yield return null;
        }

        overlay.gameObject.SetActive(false);
        overlay.texture = null;
        Destroy(snapshot);
        toGroup.interactable = true; toGroup.blocksRaycasts = true;
        fromGroup.interactable = true; fromGroup.blocksRaycasts = true;
        es.sendNavigationEvents = oldNav;
        IsTransitioning = false;
    }

    private void SetFrame(float radius, float rim, float time)
    {
        mat.SetFloat("_Radius", radius);
        mat.SetFloat("_RimWidth", rim);
        mat.SetFloat("_T", time);
    }

    private float CoverRadius(float aspect)
    {
        const int steps = 32;
        var scale = new Vector2(aspect, 1f);
        Vector2 a = Vector2.Scale(centerA, scale);
        Vector2 b = Vector2.Scale(centerB, scale);
        float radius = 0f;

        for (int x = 0; x <= steps; x++)
        for (int y = 0; y <= steps; y++)
        {
            Vector2 p = Vector2.Scale(new Vector2(x, y) / steps, scale);
            float nearest = Mathf.Min(Vector2.Distance(p, a), Vector2.Distance(p, b));
            radius = Mathf.Max(radius, nearest);
        }

        return radius / (1f - wobble) * 1.05f + rimWidth;
    }

    private static CanvasGroup GetGroup(GameObject go)
    {
        var g = go.GetComponent<CanvasGroup>();
        return g != null ? g : go.AddComponent<CanvasGroup>();
    }
}