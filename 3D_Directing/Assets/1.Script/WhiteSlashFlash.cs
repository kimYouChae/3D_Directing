using UnityEngine;

public sealed class WhiteSlashFlash : MonoBehaviour
{
    private const float Duration = 1f;
    private static Sprite sharedSprite;
    private static Material overlayMaterial;
    private Material normalMaterial;
    private SpriteRenderer streak, splitEdge;
    private float started, drawSeconds;
    private Vector3 fullScale;

    public static WhiteSlashFlash Create(Transform owner)
    {
        var go = new GameObject("White Slash Flash");
        go.transform.SetParent(owner, false);
        var flash = go.AddComponent<WhiteSlashFlash>();
        flash.streak = go.AddComponent<SpriteRenderer>();
        if (!sharedSprite) sharedSprite = MakeSprite();
        flash.normalMaterial = flash.streak.sharedMaterial;
        flash.streak.sprite = sharedSprite;
        flash.streak.sortingOrder = 8;
        var edge = new GameObject("Split Edge");
        edge.transform.SetParent(go.transform, false);
        flash.splitEdge = edge.AddComponent<SpriteRenderer>();
        flash.splitEdge.sprite = sharedSprite;
        flash.splitEdge.sortingOrder = 8;
        flash.splitEdge.enabled = false;
        return flash;
    }

    private static Sprite MakeSprite()
    {
        const int width = 128, height = 24;
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[width * height];
        for (int x = 0; x < width; x++)
        {
            float u = (x + .5f) / width;
            float taper = Mathf.Sin(Mathf.PI * u);
            for (int y = 0; y < height; y++)
            {
                float v = (y + .5f) / height * 2f - 1f;
                float distance = Mathf.Abs(v - .14f * taper) / Mathf.Max(.01f, taper);
                float core = Mathf.Clamp01(1f - distance * 3.5f);
                float glow = Mathf.Clamp01(1f - distance);
                pixels[y * width + x] = new Color(1f, 1f, 1f, (core + .24f * glow * glow) * Mathf.Clamp01(taper * 4f));
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(.5f,.5f), 160f, 0, SpriteMeshType.FullRect);
    }

    public void Play(Vector3 point, Vector3 direction, Collider body, float drawDuration = 0f)
    {
        var cam = Camera.main;
        if (!cam) return;
        Vector3 view = (point - cam.transform.position).normalized;
        float reach = body.bounds.size.magnitude + .1f;
        if (body.Raycast(new Ray(point - view * reach, view), out var surface, reach * 2f))
            point = surface.point;
        Vector3 axis = Vector3.ProjectOnPlane(direction, view);
        if (axis.sqrMagnitude < .0001f) axis = cam.transform.right;
        transform.SetPositionAndRotation(point - view * .025f,
            Quaternion.LookRotation(view, Vector3.Cross(view, axis).normalized));
        float scale = transform.parent.TransformVector(transform.localRotation * Vector3.right).magnitude;
        transform.localScale = new Vector3(1.4f, 1.2f, 1f) / Mathf.Max(.001f, scale);
        drawSeconds = drawDuration;
        fullScale = transform.localScale;
        splitEdge.enabled = drawSeconds > 0f;
        streak.sharedMaterial = normalMaterial;
        if (splitEdge.enabled)
        {
            if (!overlayMaterial)
                overlayMaterial = new Material(Resources.Load<Shader>("SlashOverlay"));
            streak.sharedMaterial = splitEdge.sharedMaterial = overlayMaterial;

            splitEdge.transform.localScale = new Vector3(.82f, .45f, 1f);
            DrawStroke(0f);
        }
        started = Time.unscaledTime;
        streak.color = Color.white;
        streak.enabled = enabled = true;
    }

    private void DrawStroke(float t)
    {
        float extension = Mathf.Lerp(.025f, 1f, 1f - Mathf.Pow(1f - t, 3f));
        transform.localScale = new Vector3(fullScale.x * extension, fullScale.y, fullScale.z);
        float opening = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.12f, .7f, t));
        splitEdge.transform.localPosition = new Vector3(.04f, .09f * opening, 0f);
        splitEdge.color = new Color(1f, .88f, .7f, .7f * (1f - Mathf.InverseLerp(.65f, 1f, t)));
    }

    private void Update()
    {
        float t = Mathf.Clamp01((Time.unscaledTime - started) / (drawSeconds > 0f ? drawSeconds : Duration));
        if (drawSeconds > 0f) DrawStroke(t);
        float fade = drawSeconds > 0f ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.8f, 1f, t)) : t * t;
        streak.color = new Color(1f, 1f, 1f, 1f - fade);
        if (t >= 1f) splitEdge.enabled = streak.enabled = enabled = false;
    }
}
