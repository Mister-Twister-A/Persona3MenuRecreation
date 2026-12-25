using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class WaveTransition : MonoBehaviour
{
    public static WaveTransition Instance { get; private set; }
    public bool IsTransitioning { get; private set; }

    [Header("References")]
    [SerializeField] private RawImage overlay;          // full-screen, top-most, disabled by default
    [SerializeField] private Material transitionMaterial; // material using UI/P3WaveTransition

    [Header("Timing")]
    [SerializeField] private float blobDuration = 0.8f;
    [SerializeField] private float secondBlobDelay = 0.3f;
    [SerializeField] private AnimationCurve ease = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Look")]
    [SerializeField] private Vector2 origin = new Vector2(0.3f, 0.5f); // "middle left"
    [SerializeField] private Vector2 scaleRange = new Vector2(1.05f, 1.3f);
    [SerializeField, Range(0f, 0.4f)] private float wobble = 0.15f;

    private Material mat;
    private Texture2D snapshot;

    private void Awake()
    {
        Instance = this;
        mat = new Material(transitionMaterial);
        overlay.material = mat;
        overlay.raycastTarget = true;               // blocks clicks during the transition
        overlay.gameObject.SetActive(false);
    }

    public void Go(GameObject from, GameObject to, System.Action onSwap = null)
    {
        if (IsTransitioning) return;
        StartCoroutine(Run(from, to, onSwap));
    }

    private IEnumerator Run(GameObject from, GameObject to, System.Action onSwap)
    {
        IsTransitioning = true;

        // Disable input (pointer + keyboard/gamepad navigation)
        var es = EventSystem.current;
        bool oldNav = es.sendNavigationEvents;
        es.sendNavigationEvents = false;
        es.SetSelectedGameObject(null);
        var fromGroup = GetGroup(from);
        var toGroup = GetGroup(to);
        fromGroup.interactable = false; fromGroup.blocksRaycasts = false;

        // 1) Save current render (must be captured at end of frame, UI included)
        yield return new WaitForEndOfFrame();
        if (snapshot != null) Destroy(snapshot);
        snapshot = ScreenCapture.CaptureScreenshotAsTexture();
        snapshot.wrapMode = TextureWrapMode.Clamp;

        // Aspect-corrected distance to the farthest corner = radius needed to cover the screen
        float aspect = Screen.width / (float)Screen.height;
        float dx = Mathf.Max(origin.x, 1 - origin.x) * aspect;
        float dy = Mathf.Max(origin.y, 1 - origin.y);
        float maxR = Mathf.Sqrt(dx * dx + dy * dy) / (1f - wobble) * 1.02f;

        mat.SetTexture("_MainTex", snapshot);
        overlay.texture = snapshot;
        mat.SetVector("_Origin", origin);
        mat.SetFloat("_Aspect", aspect);
        mat.SetFloat("_Wobble", wobble);
        mat.SetFloat("_Seed1", Random.value * 6.28f);
        mat.SetFloat("_Seed2", Random.value * 6.28f);
        mat.SetFloat("_Radius1", 0f);
        mat.SetFloat("_Radius2", 0f);
        mat.SetFloat("_Scale", scaleRange.x);
        mat.SetFloat("_T", 0f);

        // Swap screens under the overlay. With radius 0 the overlay shows the plain
        // snapshot, so the player sees no change yet.
        overlay.gameObject.SetActive(true);
        from.SetActive(false);
        to.SetActive(true);
        onSwap?.Invoke();
        toGroup.interactable = false; toGroup.blocksRaycasts = false;

        // 2) + 3) + 4) Blob 1 grows (distorted old render), blob 2 follows (reveals new screen)
        float total = secondBlobDelay + blobDuration;
        float t = 0f;
        bool revealed = false;
        while (t < total)
        {
            t += Time.unscaledDeltaTime;
            if (!revealed && t >= secondBlobDelay)
            {
                revealed = true;
            }
            float n1 = Mathf.Clamp01(t / blobDuration);
            float n2 = Mathf.Clamp01((t - secondBlobDelay) / blobDuration);

            mat.SetFloat("_Radius1", ease.Evaluate(n1) * maxR);
            mat.SetFloat("_Radius2", ease.Evaluate(n2) * maxR);
            mat.SetFloat("_Scale", Mathf.Lerp(scaleRange.x, scaleRange.y, Mathf.Clamp01(t / total)));
            mat.SetFloat("_T", t);
            yield return null;
        }

        // 5) Done: re-enable functionality
        overlay.gameObject.SetActive(false);
        Destroy(snapshot);
        toGroup.interactable = true; toGroup.blocksRaycasts = true;
        fromGroup.interactable = true; fromGroup.blocksRaycasts = true; // ready for next time
        es.sendNavigationEvents = oldNav;
        IsTransitioning = false;
    }

    private static CanvasGroup GetGroup(GameObject go)
    {
        var g = go.GetComponent<CanvasGroup>();
        return g != null ? g : go.AddComponent<CanvasGroup>();
    }
}