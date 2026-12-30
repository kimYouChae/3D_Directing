using UnityEngine;

// A reusable contact effect. Its clock advances only outside the attacker's hit stop.
public sealed class ThirdHitContact : MonoBehaviour
{
    private static Material sharedMaterial;
    private MeshRenderer surface;
    private MaterialPropertyBlock properties;
    private HitFeedback source;
    private Vector3 contact, thrust;
    private float age;
    private int startFrame;

    public static ThirdHitContact Create(Transform parent)
    {
        var go = new GameObject("Third hit contact");
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        var effect = go.AddComponent<ThirdHitContact>();
        effect.surface = go.AddComponent<MeshRenderer>();
        if (!sharedMaterial) sharedMaterial = new Material(Resources.Load<Shader>("ThirdHitContact"));
        effect.surface.sharedMaterial = sharedMaterial;
        effect.surface.sortingOrder = 32002;
        effect.properties = new MaterialPropertyBlock();
        effect.surface.enabled = effect.enabled = false;
        return effect;
    }

    public void Play(HitFeedback feedback, Vector3 point, Vector3 direction)
    {
        source = feedback;
        contact = point;
        thrust = direction.normalized;
        age = 0;
        startFrame = Time.frameCount;
        surface.enabled = false;
        enabled = true;
    }

    private void LateUpdate()
    {
        if (!source) { surface.enabled = enabled = false; return; }
        if (!source.IsHitStop && Time.frameCount != startFrame) age += Time.deltaTime;
        var timing = source.ThirdTiming;
        if (age >= timing.end) { surface.enabled = enabled = false; return; }
        if (age < timing.burst) return;
        var cam = Camera.main;
        if (!cam) return;
        var screen = cam.WorldToScreenPoint(contact);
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
        surface.SetPropertyBlock(properties);
        surface.enabled = true;
    }
}
