using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class RedEyeFlashController : MonoBehaviour
{
    [SerializeField] private Transform targetTransform;
    [SerializeField] private Vector3 positionOffset;
    [SerializeField, Min(.001f)] private float coreSize = .055f;
    [SerializeField, Min(0)] private float coreIntensity = 5f;
    [SerializeField, Min(.001f)] private float horizontalLength = .9f;
    [SerializeField, Min(.001f)] private float horizontalThickness = .025f;
    [SerializeField, Min(.001f)] private float verticalLength = .3f;
    [SerializeField, Min(.001f)] private float verticalThickness = .02f;
    [SerializeField, Min(.001f)] private float glowSize = .16f;
    [SerializeField, Min(0)] private float glowIntensity = .5f;
    [SerializeField, Min(.001f)] private float duration = .35f;
    [SerializeField] private AnimationCurve scaleCurve = AnimationCurve.Linear(0, 1, 1, 1);
    [SerializeField] private AnimationCurve intensityCurve = AnimationCurve.Linear(0, 1, 1, 1);
    [SerializeField] private bool playOnEnable;
    [SerializeField, HideInInspector] private ParticleSystem billboard;

    private static readonly int Rays = Shader.PropertyToID("_Rays");
    private static readonly int Lights = Shader.PropertyToID("_Lights");
    private static readonly int Tail = Shader.PropertyToID("_Tail");
    private ParticleSystemRenderer display;
    private MaterialPropertyBlock properties;
    private Coroutine playback;
    private float elapsed;
    private float playbackDuration;
    private float diameter;

    private void Awake()
    {
        display = billboard.GetComponent<ParticleSystemRenderer>();
        properties = new MaterialPropertyBlock();
        display.enabled = false;
    }

    private void OnEnable()
    {
        if (playOnEnable) Play();
    }

    private void OnDisable() => Stop();

    public void Play() => PlayForDuration(duration);

    public void PlayForDuration(float seconds)
    {
        if (!isActiveAndEnabled) return;
        playbackDuration = Mathf.Max(.001f, seconds);
        elapsed = 0f;
        diameter = Mathf.Max(Mathf.Max(horizontalLength, verticalLength), Mathf.Max(coreSize, glowSize)) * 1.05f;
        billboard.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        billboard.Play(false);
        billboard.Emit(new ParticleSystem.EmitParams { position = Vector3.zero, startSize = diameter, startLifetime = 1f }, 1);
        // Keep a single stationary billboard. The controller supplies the phase envelopes.
        billboard.Simulate(.001f, false, false, false);
        display.enabled = true;
        Sample(0f);
        if (playback == null) playback = StartCoroutine(Advance());
    }

    public void Stop()
    {
        if (playback != null) StopCoroutine(playback);
        playback = null;
        if (display) display.enabled = false;
        if (billboard) billboard.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private IEnumerator Advance()
    {
        while (true)
        {
            yield return null;
            elapsed += Time.deltaTime;
            if (elapsed >= playbackDuration) break;
            Sample(elapsed / playbackDuration);
        }
        playback = null;
        display.enabled = false;
        billboard.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private static float Ramp(float a, float b, float t) =>
        Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));

    private void Sample(float progress)
    {
        billboard.transform.position = (targetTransform ? targetTransform : transform).TransformPoint(positionOffset);
        float t = progress * .35f;
        float charge = Ramp(0f, .07f, t);
        float burst = Ramp(.07f, .12f, t);
        float collapse = Ramp(.12f, .25f, t);
        float fade = 1f - Ramp(.25f, .35f, t);
        float size = Mathf.Max(0f, scaleCurve.Evaluate(progress));
        billboard.transform.localScale = Vector3.one * size;
        float intensity = Mathf.Max(0f, intensityCurve.Evaluate(progress));
        float core = charge * (1f - collapse);
        properties.SetVector(Rays, new Vector4(horizontalLength * burst, horizontalThickness * (1f - collapse),
            verticalLength * burst * (1f - collapse), verticalThickness * (1f - collapse)) / diameter);
        properties.SetVector(Lights, new Vector4(coreSize / diameter, coreIntensity * core,
            glowSize / diameter, glowIntensity * core));
        properties.SetVector(Tail, new Vector4(horizontalLength * .92f * Mathf.Lerp(.65f, 1f, fade) / diameter,
            horizontalThickness * .24f / diameter, collapse * fade, intensity));
        display.SetPropertyBlock(properties);
    }
}
