using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
[RequireComponent(typeof(RawImage))]
public class BackgroundTint : MonoBehaviour
{
    private RawImage image;

    private void LateUpdate()
    {
        if (image == null) image = GetComponent<RawImage>();

        Color c = image.color;
        if (QualitySettings.activeColorSpace == ColorSpace.Linear) c = c.linear;

        Shader.SetGlobalVector("_BackgroundTintInv", Vector4.one - (Vector4)c);
    }
}