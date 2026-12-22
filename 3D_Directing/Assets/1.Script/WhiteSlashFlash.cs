using UnityEngine;

public sealed class WhiteSlashFlash : MonoBehaviour
{
    private const float Duration = 1f;
    private static Sprite sharedSprite;
    private SpriteRenderer streak;
    private float started;

    public static WhiteSlashFlash Create(Transform owner)
    {
        var go = new GameObject("White Slash Flash");
        go.transform.SetParent(owner, false);
        var flash = go.AddComponent<WhiteSlashFlash>();
        flash.streak = go.AddComponent<SpriteRenderer>();
        if (!sharedSprite) sharedSprite = MakeSprite();
        flash.streak.sprite = sharedSprite;
        flash.streak.sortingOrder = 8;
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

    public void Play(Vector3 point, Vector3 direction, Collider body)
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
        transform.localScale = Vector3.one / Mathf.Max(.001f, scale);
        started = Time.unscaledTime;
        streak.color = Color.white;
        streak.enabled = enabled = true;
    }

    private void Update()
    {
        float t = Mathf.Clamp01((Time.unscaledTime - started) / Duration);
        streak.color = new Color(1f, 1f, 1f, 1f - t * t);
        if (t >= 1f) streak.enabled = enabled = false;
    }
}
