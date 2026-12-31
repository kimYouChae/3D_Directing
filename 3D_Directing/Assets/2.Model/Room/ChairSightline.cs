using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(11000)]
public class ChairSightline : MonoBehaviour
{
    [SerializeField] private Collider[] obstacles;
    [SerializeField] private Renderer[] surfaces;
    [SerializeField] private Shader ditherShader;
    [SerializeField] private MikuCharacter player;

    private Material[][] original, cutout;
    private readonly Dictionary<Material, Material> variants = new();
    private Transform head, chest;
    private Camera gameCamera;
    private float fade;
    private bool showingCutout;

    private void Start()
    {
        var animator = player.GetComponentInChildren<Animator>();
        head = animator.GetBoneTransform(HumanBodyBones.Head);
        chest = animator.GetBoneTransform(HumanBodyBones.Chest) ?? animator.GetBoneTransform(HumanBodyBones.Spine);
        gameCamera = Camera.main;
        original = new Material[surfaces.Length][];
        cutout = new Material[surfaces.Length][];
        for (int i = 0; i < surfaces.Length; i++)
        {
            original[i] = surfaces[i].sharedMaterials;
            cutout[i] = new Material[original[i].Length];
            for (int j = 0; j < original[i].Length; j++)
            {
                var source = original[i][j];
                if (!variants.TryGetValue(source, out var variant))
                {
                    variant = new Material(ditherShader);
                    variant.CopyMatchingPropertiesFromMaterial(source);
                    variants.Add(source, variant);
                }
                cutout[i][j] = variant;
            }
        }
    }

    private bool Obstructs(Vector3 origin, Vector3 target)
    {
        Vector3 delta = target - origin;
        var ray = new Ray(origin, delta.normalized);
        foreach (var obstacle in obstacles)
        {
            if (!obstacle.enabled || !obstacle.gameObject.activeInHierarchy) continue;
            if ((obstacle.ClosestPoint(origin)-origin).sqrMagnitude < .000001f ||
                obstacle.Raycast(ray, out _, delta.magnitude)) return true;
        }
        return false;
    }

    private void LateUpdate()
    {
        if (!gameCamera || !head || !chest) return;
        Vector3 origin = gameCamera.transform.position;
        bool blocked = player.IsInRoom && (Obstructs(origin, head.position) || Obstructs(origin, chest.position));
        fade = Mathf.MoveTowards(fade, blocked ? 1f : 0f, Time.unscaledDeltaTime * 8f);
        SetCutout(fade > 0f);
        if (!showingCutout) return;
        foreach (var mat in variants.Values)
        {
            mat.SetVector("_ChairHead", head.position);
            mat.SetVector("_ChairChest", chest.position);
            mat.SetFloat("_ChairFade", fade);
        }
    }

    private void SetCutout(bool active)
    {
        if (showingCutout == active) return;
        showingCutout = active;
        for (int i = 0; i < surfaces.Length; i++)
            if (surfaces[i]) surfaces[i].sharedMaterials = active ? cutout[i] : original[i];
    }

    private void OnDisable() { SetCutout(false); fade = 0f; }
    private void OnDestroy() { foreach (var mat in variants.Values) Destroy(mat); }
}
