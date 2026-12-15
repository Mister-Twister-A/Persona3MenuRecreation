using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
public class BackgroundCapture : MonoBehaviour
{
    public Camera captureCamera;      
    public RawImage display;          

    RenderTexture rt;

    void OnEnable() { Setup(); }

    void LateUpdate()
    {
        if (rt == null || rt.width != Screen.width || rt.height != Screen.height) Setup();
    }

    void Setup()
    {
        if (captureCamera == null) return;
        int w = Mathf.Max(1, Screen.width), h = Mathf.Max(1, Screen.height);

        if (rt != null) { captureCamera.targetTexture = null; rt.Release(); DestroyImmediate(rt); }
        rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32);
        rt.name = "BackgroundCapture";
        captureCamera.targetTexture = rt;

        Shader.SetGlobalTexture("_BackgroundCapture", rt);
        if (display != null) display.texture = rt;
    }

    void OnDisable()
    {
        if (captureCamera != null) captureCamera.targetTexture = null;
        if (rt != null) { rt.Release(); DestroyImmediate(rt); rt = null; }
    }
}