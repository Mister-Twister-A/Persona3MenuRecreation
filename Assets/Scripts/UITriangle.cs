using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A solid-color triangle for uGUI. No sprite needed.
/// Points are in NORMALIZED rect space: (0,0) = bottom-left, (1,1) = top-right.
/// Values outside 0..1 are allowed, so a point can stick out of the rect.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class UITriangle : MaskableGraphic
{
    [Tooltip("Left apex (the single vertex on the left side).")]
    public Vector2 pointA = new Vector2(-0.16f, 0.5f);

    [Tooltip("Right side, lower vertex.")]
    public Vector2 pointB = new Vector2(1.15f, 0.55f);

    [Tooltip("Right side, upper vertex.")]
    public Vector2 pointC = new Vector2(1.44f, 2.08f);

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = GetPixelAdjustedRect();

        vh.AddVert(ToLocal(pointA, r), color, Vector2.zero);
        vh.AddVert(ToLocal(pointB, r), color, Vector2.zero);
        vh.AddVert(ToLocal(pointC, r), color, Vector2.zero);
        vh.AddTriangle(0, 1, 2);
    }

    static Vector3 ToLocal(Vector2 p, Rect r)
    {
        return new Vector3(r.xMin + p.x * r.width, r.yMin + p.y * r.height, 0f);
    }

    // The selector should never block clicks on buttons.
    public override bool Raycast(Vector2 sp, Camera eventCamera) { return false; }

    protected override void Reset()
    {
        base.Reset();
        raycastTarget = false;
    }

#if UNITY_EDITOR
    protected override void OnValidate()
    {
        base.OnValidate();
        SetVerticesDirty();
    }
#endif
}