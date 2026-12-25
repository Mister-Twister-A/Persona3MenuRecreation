using UnityEngine;

public class SkillSelector : MonoBehaviour
{
    [SerializeField] private Vector2 offset = new Vector2(10f, -10f);
    [SerializeField] private float speed = 20f;

    private RectTransform target;
    private bool snap;

    public void SetTarget(RectTransform newTarget, bool instant = false)
    {
        target = newTarget;
        snap = instant;
    }

    private void LateUpdate()
    {
        if (target == null) return;

        RectTransform rect = (RectTransform)transform;
        float t = snap ? 1f : 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime);

        rect.position = Vector3.Lerp(rect.position, target.TransformPoint(target.rect.center + offset), t);
        rect.sizeDelta = Vector2.Lerp(rect.sizeDelta, target.rect.size, t);
        rect.rotation = target.rotation;

        // Keep snapping while the transition is still running, then animate.
        if (snap && (WaveTransition.Instance == null || !WaveTransition.Instance.IsTransitioning))
            snap = false;
    }
}