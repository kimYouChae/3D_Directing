using UnityEngine;

[ExecuteAlways, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class LightRayMeshGenerator : MonoBehaviour
{
    public Transform monitorTransform;
    public Vector3 panelCenter;
    [Min(.01f)] public float monitorWidth = .836f, monitorHeight = .2656f;
    public float edgeDepth;
    [Range(4, 192)] public int rayCount = 32;
    public Renderer panelRenderer;
    public int emissionSlot;
    public Material rayMaterial;
    Mesh mesh;
    MeshRenderer rays;
    MaterialPropertyBlock props, panel, original;
    Color baseEmission;
    bool emitting, dirty = true;
    static readonly int Emission = Shader.PropertyToID("_EmissionColor");

    void OnValidate() => dirty = true;

    void Build()
    {
        rays = GetComponent<MeshRenderer>();
        props ??= new MaterialPropertyBlock();
        panel ??= new MaterialPropertyBlock();
        original ??= new MaterialPropertyBlock();
        if (!mesh) mesh = new Mesh { name = "Monitor perimeter ribbons", hideFlags = HideFlags.DontSave };
        int n = Mathf.Clamp(rayCount, 4, 192);
        var vertices = new Vector3[n * 4];
        var uv = new Vector2[n * 4];
        var indices = new int[n * 6];
        var seeds = new Color[n * 4];
        int horizontal = Mathf.Clamp(Mathf.RoundToInt(n * monitorWidth / (monitorWidth + monitorHeight)), 2, n-2);
        int index = 0;
        for (int side = 0; side < 4; side++)
        {
            int total = side < 2 ? horizontal : n - horizontal;
            int count = (total + (side % 2 == 0 ? 1 : 0)) / 2;
            for (int i = 0; i < count; i++, index++)
            {
                float t = (i + .5f) / count * 2 - 1;
                float x = side < 2 ? t : side == 2 ? -1 : 1;
                float y = side < 2 ? (side == 0 ? -1 : 1) : t;
                Vector3 root = new Vector3(x * monitorWidth * .5f, y * monitorHeight * .5f, edgeDepth * x*x);
                int j = index * 4;
                float seed = Mathf.Repeat(index * .618034f + .17f, 1);
                for (int k = 0; k < 4; k++)
                {
                    vertices[j+k] = root;
                    uv[j+k] = new Vector2(k == 0 || k == 3 ? -1 : 1, k >= 2 ? 1 : 0);
                    seeds[j+k] = new Color(seed, 0, 0, 1);
                }
                int p = index * 6;
                indices[p]=j; indices[p+1]=j+1; indices[p+2]=j+2;
                indices[p+3]=j; indices[p+4]=j+2; indices[p+5]=j+3;
            }
        }
        mesh.Clear(); mesh.vertices = vertices; mesh.uv = uv; mesh.colors = seeds; mesh.triangles = indices;
        GetComponent<MeshFilter>().sharedMesh = mesh;
        rays.sharedMaterial = rayMaterial;
        if (panelRenderer)
        {
            var materials = panelRenderer.sharedMaterials;
            if (emissionSlot >= 0 && emissionSlot < materials.Length && materials[emissionSlot] &&
                materials[emissionSlot].HasProperty(Emission))
                baseEmission = materials[emissionSlot].GetColor(Emission);
        }
        dirty = false;
    }

    public void Sample(float growth, float charge, float time, MonitorLightBurstController settings)
    {
        if (dirty || !mesh) Build();
        Transform source = monitorTransform ? monitorTransform : transform;
        // The renderer lives on an independent child. Follow the panel in world space.
        if (source != transform)
        {
            transform.SetPositionAndRotation(source.TransformPoint(panelCenter), source.rotation);
            Vector3 s = source.lossyScale;
            Vector3 p = transform.parent ? transform.parent.lossyScale : Vector3.one;
            transform.localScale = new Vector3(s.x/p.x, s.y/p.y, s.z/p.z);
        }
        float extent = 4 * (monitorWidth + monitorHeight + settings.rayLength + settings.rayWidth +
            settings.rayLength * Mathf.Tan(settings.raySpreadAngle * Mathf.Deg2Rad));
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * extent);
        props.SetColor("_RayColor", settings.rayColor);
        props.SetVector("_Shape", new Vector4(settings.rayLength, settings.rayWidth, Mathf.Tan(settings.raySpreadAngle*Mathf.Deg2Rad), growth));
        props.SetVector("_Light", new Vector4(settings.rayIntensity * charge, settings.raySoftness, settings.noiseIntensity, time * settings.noiseSpeed));
        rays.SetPropertyBlock(props);
        rays.enabled = charge > 0;
        if (panelRenderer)
        {
            if (!emitting)
            {
                panelRenderer.GetPropertyBlock(original, emissionSlot);
                panelRenderer.GetPropertyBlock(panel, emissionSlot);
                emitting = true;
            }
            panel.SetColor(Emission, baseEmission + settings.rayColor * (charge * settings.rayIntensity));
            panelRenderer.SetPropertyBlock(panel, emissionSlot);
        }
    }

    public void Hide()
    {
        if (!rays) rays = GetComponent<MeshRenderer>();
        rays.enabled = false;
        if (emitting && panelRenderer) panelRenderer.SetPropertyBlock(original.isEmpty ? null : original, emissionSlot);
        emitting = false;
    }

    void OnDestroy()
    {
        Hide();
        if (mesh) { if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh); }
    }
}
