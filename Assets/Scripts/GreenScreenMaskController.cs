
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Sprites;

public class GreenScreenMaskController : MonoBehaviour
{
    [Header("Green Screen Mask")]
    [SerializeField] private Graphic maskImage;

    [Header("Shader Material")]
    [SerializeField] private Material greenScreenMaterial;

    [Header("Target UI Images (Image or RawImage)")]
    [SerializeField] private Graphic[] targetImages;

    private Material[] runtimeMaterials;
    private Material[] originalMaterials;

    private Texture maskTexture;
    private Vector4 maskUVRect;

    private bool originalMaskEnabled;
    private bool initialized;

    private static readonly int MaskTex =
        Shader.PropertyToID("_MaskTex");

    private static readonly int MaskUVRect =
        Shader.PropertyToID("_MaskUVRect");

    private static readonly int MaskRect =
        Shader.PropertyToID("_MaskRect");

    private static readonly int MaskWorldToLocal =
        Shader.PropertyToID("_MaskWorldToLocal");

    private void OnEnable()
    {
        ApplyMask();
    }

    private void ApplyMask()
    {
        if (maskImage == null || greenScreenMaterial == null)
        {
            Debug.LogError(
                "GreenScreenMaskController: Assign mask and material.",
                this
            );
            return;
        }

        if (!greenScreenMaterial.HasProperty(MaskTex))
        {
            Debug.LogError(
                "The assigned material does not have _MaskTex.",
                this
            );
            return;
        }

        if (targetImages == null || targetImages.Length == 0)
        {
            Debug.LogError("No target images assigned.", this);
            return;
        }

        if (!GetMaskTexture())
        {
            Debug.LogError(
                "Could not obtain the mask texture.",
                this
            );
            return;
        }

        runtimeMaterials = new Material[targetImages.Length];
        originalMaterials = new Material[targetImages.Length];

        originalMaskEnabled = maskImage.enabled;

        // The mask is a texture source, not a visible UI element.
        maskImage.enabled = false;

        for (int i = 0; i < targetImages.Length; i++)
        {
            Graphic target = targetImages[i];

            if (target == null || target == maskImage)
                continue;

            originalMaterials[i] = target.material;

            Material instance = new Material(greenScreenMaterial);

            instance.name =
                greenScreenMaterial.name + " (" + target.name + ")";

            instance.SetTexture(MaskTex, maskTexture);
            instance.SetVector(MaskUVRect, maskUVRect);

            runtimeMaterials[i] = instance;

            target.material = instance;
        }

        initialized = true;

        UpdateMaskTransform();
    }

    private bool GetMaskTexture()
    {
        // RawImage source.
        if (maskImage is RawImage rawImage)
        {
            maskTexture = rawImage.texture;

            if (maskTexture == null)
                return false;

            Rect uv = rawImage.uvRect;

            maskUVRect = new Vector4(
                uv.x,
                uv.y,
                uv.width,
                uv.height
            );

            return true;
        }

        // Image source.
        if (maskImage is Image image)
        {
            Sprite sprite = image.overrideSprite != null
                ? image.overrideSprite
                : image.sprite;

            if (sprite == null)
                return false;

            maskTexture = sprite.texture;

            Vector4 outerUV = DataUtility.GetOuterUV(sprite);

            maskUVRect = new Vector4(
                outerUV.x,
                outerUV.y,
                outerUV.z - outerUV.x,
                outerUV.w - outerUV.y
            );

            return true;
        }

        Debug.LogError(
            "Mask source must be a UI Image or RawImage.",
            this
        );

        return false;
    }

    private void LateUpdate()
    {
        if (initialized)
            UpdateMaskTransform();
    }

    private void UpdateMaskTransform()
    {
        RectTransform maskTransform = maskImage.rectTransform;

        Rect rect = maskTransform.rect;

        Matrix4x4 worldToLocal =
            maskTransform.worldToLocalMatrix;

        Vector4 maskRect = new Vector4(
            rect.xMin,
            rect.yMin,
            rect.width,
            rect.height
        );

        for (int i = 0; i < runtimeMaterials.Length; i++)
        {
            Material mat = runtimeMaterials[i];

            if (mat == null)
                continue;

            mat.SetMatrix(MaskWorldToLocal, worldToLocal);
            mat.SetVector(MaskRect, maskRect);
        }
    }

    private void OnDisable()
    {
        RestoreMaterials();
    }

    private void RestoreMaterials()
    {
        if (!initialized)
            return;

        for (int i = 0; i < runtimeMaterials.Length; i++)
        {
            Graphic target = targetImages[i];
            Material instance = runtimeMaterials[i];

            if (target != null && instance != null)
            {
                if (target.material == instance)
                    target.material = originalMaterials[i];
            }

            if (instance != null)
                Destroy(instance);
        }

        if (maskImage != null)
            maskImage.enabled = originalMaskEnabled;

        initialized = false;
    }
}
