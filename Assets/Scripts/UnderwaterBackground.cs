using UnityEngine;
using UnityEngine.UI;

//[ExecuteAlways]
[RequireComponent(typeof(RawImage))]
public class UnderwaterBackground : MonoBehaviour
{
    public Color waterTint = new Color(0.35f, 0.6f, 1f, 1f);
    [Range(0, 1)] public float tintStrength = 0.6f;
    [Range(0, 1)] public float darken = 0.15f;
    [Range(1, 1.3f)] public float zoom = 1.05f;
    [Range(0, 0.05f)] public float waveAmount = 0.008f;
    [Range(1, 40)] public float waveFrequency = 8f;
    [Range(0, 3)] public float waveSpeed = 0.6f;
    [Range(0, 0.5f)] public float shimmer = 0.08f;
    [Tooltip("Tick if the green holes show the school upside down")]
    public bool flipY = false;

    RawImage raw;
    readonly Vector3[] corners = new Vector3[4];

    void OnEnable() { Apply(); }
    void Update() { Apply(); }

    void Apply()
    {
        if (raw == null) raw = GetComponent<RawImage>();
        if (raw.texture != null) Shader.SetGlobalTexture("_WaterBgTex", raw.texture);

        // School rect in screen pixels, so the green holes line up with it
        var canvas = raw.canvas;
        Camera cam = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay) ? canvas.worldCamera : null;
        raw.rectTransform.GetWorldCorners(corners);
        Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
        Vector2 b = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
        Shader.SetGlobalVector("_WaterRect", new Vector4(a.x, a.y, b.x - a.x, b.y - a.y));

        Shader.SetGlobalColor("_WaterTint", waterTint);
        Shader.SetGlobalFloat("_WaterTintStrength", tintStrength);
        Shader.SetGlobalFloat("_WaterDarken", darken);
        Shader.SetGlobalFloat("_WaterZoom", zoom);
        Shader.SetGlobalFloat("_WaveAmount", waveAmount);
        Shader.SetGlobalFloat("_WaveFrequency", waveFrequency);
        Shader.SetGlobalFloat("_WaveSpeed", waveSpeed);
        Shader.SetGlobalFloat("_WaterShimmer", shimmer);
        Shader.SetGlobalFloat("_WaterFlipY", flipY ? 1f : 0f);
    }
}