using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public class UITriangle : MaskableGraphic
{
    public Vector2 pointA = new Vector2(-0.16f, 0.5f);

    public Vector2 pointB = new Vector2(1.15f, 0.55f);

    public Vector2 pointC = new Vector2(1.44f, 2.08f);

    public float skew = 0f;

    public Vector2 Centroid
    {
        get { return (Skewed(pointA) + Skewed(pointB) + Skewed(pointC)) / 3f; }
    }

    Vector2 Skewed(Vector2 p)
    {
        return new Vector2(p.x + (p.y - 0.5f) * skew, p.y);
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = GetPixelAdjustedRect();

        vh.AddVert(ToLocal(Skewed(pointA), r), color, Vector2.zero);
        vh.AddVert(ToLocal(Skewed(pointB), r), color, Vector2.zero);
        vh.AddVert(ToLocal(Skewed(pointC), r), color, Vector2.zero);
        vh.AddTriangle(0, 1, 2);
    }

    static Vector3 ToLocal(Vector2 p, Rect r)
    {
        return new Vector3(r.xMin + p.x * r.width, r.yMin + p.y * r.height, 0f);
    }

    public override bool Raycast(Vector2 sp, Camera eventCamera) { return false; }

    
#if UNITY_EDITOR
    protected override void Reset()
    {
        base.Reset();
        raycastTarget = false;
    }
#endif
#if UNITY_EDITOR
    protected override void OnValidate()
    {
        base.OnValidate();
        SetVerticesDirty();
    }
#endif
}