using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class UIFloat : MonoBehaviour
{
    [SerializeField, Min(0f)] private float maxDistance = 15f;

    [SerializeField, Min(0f)] private float speed = 0.3f;
    [SerializeField] private bool ignoreTimeScale = true;

    private RectTransform rectTransform;
    private Vector2 startPosition;
    private Vector2 seed;
    private float time;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        startPosition = rectTransform.anchoredPosition;
        seed = new Vector2(Random.Range(0f, 100f), Random.Range(0f, 100f));
    }

    private void OnDisable()
    {
        rectTransform.anchoredPosition = startPosition;
        time = 0f;
    }

    private void Update()
    {
        time += ignoreTimeScale ? Time.unscaledDeltaTime : Time.deltaTime;
        float t = time * speed;

        Vector2 noise = new Vector2(
            Mathf.PerlinNoise(seed.x + t, seed.y) * 2f - 1f,
            Mathf.PerlinNoise(seed.x, seed.y + t) * 2f - 1f
        );

        float fadeIn = Mathf.SmoothStep(0f, 1f, time);
        Vector2 offset = noise * (maxDistance * fadeIn);

        offset = Vector2.ClampMagnitude(offset, maxDistance);

        rectTransform.anchoredPosition = startPosition + offset;
    }
}