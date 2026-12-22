using UnityEngine;
using UnityEngine.UI;

// The timeline animates nightTime so the same stars appear when scrubbing or replaying.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class DayFlowStarlight : MaskableGraphic
{
    [SerializeField] private float nightTime;
    private static readonly Vector2[] Positions = {
        new(.09f,.69f), new(.17f,.82f), new(.22f,.54f), new(.29f,.75f),
        new(.34f,.62f), new(.38f,.88f), new(.45f,.71f), new(.50f,.56f),
        new(.56f,.82f), new(.61f,.63f), new(.69f,.73f), new(.76f,.86f),
        new(.81f,.57f), new(.88f,.69f), new(.93f,.79f)
    };

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        float visibility = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.25f, 2.85f, nightTime));
        if (visibility <= 0) return;
        Rect rect = rectTransform.rect;
        float scale = Mathf.Min(rect.width / 1920f, rect.height / 1080f);
        for (int i = 0; i < Positions.Length; ++i)
        {
            Vector2 point = rect.min + Vector2.Scale(Positions[i], rect.size);
            float pulse = .5f + .5f * Mathf.Sin(nightTime * (3.7f + i % 4) + i * 2.4f);
            float gleam = pulse * pulse;
            float radius = scale * (i % 3 == 0 ? 21f : 10.5f) * (.65f + .6f * gleam);
            Color center = color;
            center.a *= visibility * (.14f + .86f * gleam);
            Color edge = center;
            edge.a = 0;
            int first = mesh.currentVertCount;
            mesh.AddVert(point, center, Vector2.zero);
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4;
                float r = (k % 2 == 0 ? 1f : .2f) * radius;
                mesh.AddVert(point + new Vector2(Mathf.Cos(a) * .76f, Mathf.Sin(a)) * r, edge, Vector2.zero);
            }
            for (int k = 0; k < 8; k++)
                mesh.AddTriangle(first, first + 1 + (k + 1) % 8, first + 1 + k);
        }
    }
}

