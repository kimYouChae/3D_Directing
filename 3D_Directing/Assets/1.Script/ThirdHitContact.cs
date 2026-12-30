using UnityEngine;

// The star follows gameplay time. The cut and sparks pause during hit stop.
public sealed class ThirdHitContact : MonoBehaviour
{
    private static Material[] sharedMaterials;
    private MeshRenderer surface;
    private MaterialPropertyBlock properties;
    private HitFeedback source;
    private Vector3 contact, thrust;
    private Bounds targetBounds;
    private float age;
    private int startFrame;
    private float impactTime;
    private const float StarHold = .12f;
    private const float StarFade = .18f;

    public static ThirdHitContact Create(Transform parent)
    {
        var go = new GameObject("Third hit contact");
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        var effect = go.AddComponent<ThirdHitContact>();
        effect.surface = go.AddComponent<MeshRenderer>();
        if (sharedMaterials == null || !sharedMaterials[0])
        {
            var overlay = new Material(Resources.Load<Shader>("ThirdHitContact")) { renderQueue = 4003 };
            var star = new Material(overlay);
            star.EnableKeyword("IMPACT_STAR_ONLY");
            star.SetInt("_DepthTest", (int)UnityEngine.Rendering.CompareFunction.LessEqual);
            sharedMaterials = new[] { overlay, star };
        }
        effect.surface.sharedMaterials = sharedMaterials;
        effect.surface.sortingOrder = 32002;
        effect.properties = new MaterialPropertyBlock();
        effect.surface.enabled = effect.enabled = false;
        return effect;
    }

    public void Play(HitFeedback feedback, Vector3 point, Vector3 direction, Collider target)
    {
        source = feedback;
        contact = point;
        targetBounds = target ? target.bounds : new Bounds(point, Vector3.zero);
        thrust = direction.normalized;
        age = 0;
        startFrame = Time.frameCount;
        impactTime = Time.time;
        surface.enabled = false;
        enabled = true;
    }

    private void LateUpdate()
    {
        if (!source) { surface.enabled = enabled = false; return; }
        if (!source.IsHitStop && Time.frameCount != startFrame) age += Time.deltaTime;
        var timing = source.ThirdTiming;
        float starAge = Time.time - impactTime;
        float starEnd = StarHold + StarFade;
        bool cutVisible = age >= timing.burst && age < timing.end;
        if (starAge >= starEnd && !cutVisible)
        {
            surface.enabled = false;
            enabled = age < timing.end;
            return;
        }
        var cam = Camera.main;
        if (!cam) return;
        var screen = cam.WorldToScreenPoint(contact);
        var forward = cam.transform.forward;
        var extent = targetBounds.extents;
        float frontDepth = Vector3.Dot(targetBounds.center - cam.transform.position, forward)
            - Mathf.Abs(forward.x) * extent.x - Mathf.Abs(forward.y) * extent.y - Mathf.Abs(forward.z) * extent.z;
        properties.SetFloat("_StarDepth", Mathf.Max(cam.nearClipPlane + .001f, Mathf.Min(screen.z, frontDepth) - .01f));
        Vector2 projected = cam.WorldToScreenPoint(contact + thrust * .1f) - screen;
        float angle = Mathf.Atan2(projected.y, projected.x) * Mathf.Rad2Deg;
        transform.SetPositionAndRotation(contact, cam.transform.rotation * Quaternion.Euler(0, 0, angle));
        float span = Vector3.Distance(cam.ScreenToWorldPoint(screen + Vector3.up * cam.pixelHeight), contact) * 1.55f;
        var parent = transform.parent;
        transform.localScale = new Vector3(span / parent.TransformVector(transform.localRotation * Vector3.right).magnitude,
            span / parent.TransformVector(transform.localRotation * Vector3.up).magnitude, 1);
        properties.SetVector("_Phase", new Vector4(Mathf.InverseLerp(timing.burst,timing.end,age),
            Mathf.InverseLerp(timing.peak,timing.end,age), Mathf.InverseLerp(timing.stretch,timing.lineTail,age),
            Mathf.InverseLerp(timing.lineTail,timing.end,age)));
        properties.SetFloat("_StarFade", Mathf.InverseLerp(StarHold, starEnd, starAge));
        properties.SetFloat("_CutVisible", cutVisible ? 1f : 0f);
        surface.SetPropertyBlock(properties);
        surface.enabled = true;
    }
}
