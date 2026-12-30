using UnityEngine;

public sealed class WhiteSlashFlash : MonoBehaviour
{
    private const float Duration = .1f;
    private static Sprite crossSprite;
    private static Material flashMaterial, thirdHitMaterial;
    private SpriteRenderer flash;
    private MaterialPropertyBlock properties;
    private static readonly HitFeedback.FlashSettings defaults = new HitFeedback.FlashSettings();
    private float started;
    private Vector3 initialScale;

    public static WhiteSlashFlash Create(Transform owner)
    {
        var go = new GameObject("Hit Flash");
        go.transform.SetParent(owner, false);
        var effect = go.AddComponent<WhiteSlashFlash>();
        effect.flash = go.AddComponent<SpriteRenderer>();


        if (!flashMaterial) flashMaterial = new Material(Resources.Load<Shader>("CombatHitCross"));
        effect.flash.sharedMaterial = flashMaterial;
        if (!crossSprite) crossSprite = CreateStar();
        effect.flash.sprite = crossSprite;
        effect.flash.enabled = false;
        effect.flash.sortingOrder = 8;
        return effect;
    }

    private static Sprite CreateStar()
    {
        const int size = 96;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            var p = new Vector2((2*x+1f)/size-1f, (2*y+1f)/size-1f);
            float along = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y));
            float across = Mathf.Min(Mathf.Abs(p.x), Mathf.Abs(p.y));
            float width = .012f + .19f * Mathf.Pow(1f-along, 3f);
            float alpha = (1f-Mathf.SmoothStep(0f,1f,across/width)) * (1f-along*along);
            Color color = new Color(1f,1f,1f,alpha);
            pixels[y*size+x] = color;
        }
        texture.SetPixels32(pixels);
        texture.Apply(false,true);
        return Sprite.Create(texture,new Rect(0,0,size,size),Vector2.one*.5f,size,0,SpriteMeshType.FullRect);
    }

    public void Play(Vector3 point, Collider body, AttackStep step, HitFeedback.FlashSettings settings)
    {
        var cam = Camera.main;
        if (!cam) return;
        var view = (point-cam.transform.position).normalized;
        settings ??= defaults;
        bool third = step == AttackStep.Third;
        if (third && !thirdHitMaterial) thirdHitMaterial = new Material(flashMaterial) { renderQueue = 4003 };
        flash.sharedMaterial = third ? thirdHitMaterial : flashMaterial;
        flash.sortingOrder = third ? 32002 : 8;
        float reach = body ? body.bounds.size.magnitude + .1f : 0f;
        if (body && body.Raycast(new Ray(point-view*reach,view),out var hit,2f*reach)) point = hit.point;
        var position = point - view * .025f;
        float perspectiveScale = 1f;
        if (!third && body)
        {
            var bounds = body.bounds;
            var forward = cam.transform.forward;
            var extents = bounds.extents;
            float frontDepth = cam.WorldToScreenPoint(bounds.center).z
                - Mathf.Abs(forward.x) * extents.x - Mathf.Abs(forward.y) * extents.y - Mathf.Abs(forward.z) * extents.z;
            var screen = cam.WorldToScreenPoint(position);
            if (screen.z > cam.nearClipPlane)
            {
                float depth = Mathf.Clamp(frontDepth - .01f, cam.nearClipPlane + .001f, screen.z);
                if (!cam.orthographic) perspectiveScale = depth / screen.z;
                screen.z = depth;
                position = cam.ScreenToWorldPoint(screen);
            }
        }
        transform.SetPositionAndRotation(position,cam.transform.rotation * Quaternion.Euler(0,0,18));
        float scale = transform.parent.TransformVector(transform.localRotation * Vector3.right).magnitude;
        initialScale = Vector3.one * settings.sizeMultiplier * ((step == AttackStep.First ? .38f : step == AttackStep.Second ? .56f : .78f) / Mathf.Max(.001f,scale));
        initialScale *= perspectiveScale;
        transform.localScale = initialScale;
        started = Time.unscaledTime;
        properties ??= new MaterialPropertyBlock();
        flash.GetPropertyBlock(properties);
        properties.SetFloat("_CoreHDR", settings.coreHDR);
        properties.SetFloat("_Rays", settings.rays);
        properties.SetFloat("_SecondHit", step == AttackStep.Second ? 1f : 0f);
        properties.SetFloat("_Variation", settings.rayLengthVariation);
        properties.SetFloat("_GlowSize", settings.glowSize);
        properties.SetColor("_GlowColor", settings.glowColor);
        properties.SetFloat("_Sparks", settings.sparks);
        flash.SetPropertyBlock(properties);
        flash.color = Color.white;
        flash.enabled = enabled = true;
    }

    private void Update()
    {
        float t = Mathf.Clamp01((Time.unscaledTime-started)/Duration);
        transform.localScale = initialScale * Mathf.Lerp(1f,.55f,t);
        flash.color = new Color(1,1,1,1-t*t);
        if (t >= 1f) flash.enabled = enabled = false;
    }
}
