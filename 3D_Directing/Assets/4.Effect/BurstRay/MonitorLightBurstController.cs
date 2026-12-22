using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Timeline;

[ExecuteAlways]
public sealed class MonitorLightBurstController : MonoBehaviour, ITimeControl
{
    public LightRayMeshGenerator[] monitors;
    public ScreenWhiteOutController screen;
    public Volume bloomVolume;
    [ColorUsage(false,true)] public Color rayColor = new Color(1.2f,.97f,.26f);
    [Min(0)] public float rayLength = 3, rayWidth = .018f, rayIntensity = 2.8f;
    [Range(0,65)] public float raySpreadAngle = 12;
    [Range(.02f,1)] public float raySoftness = .85f;
    [Range(0,1)] public float noiseIntensity = .3f;
    [Min(0)] public float noiseSpeed = 2;
    [Min(.001f)] public float chargingDuration = .5f, burstDuration = .7f, whiteOutDuration = .3f, revealDuration = .5f;
    [Min(0)] public float coveredHold = .5f;
    public bool waitForReady, playOnStart;
    public AnimationCurve animationCurve = AnimationCurve.EaseInOut(0,0,1,1);
    public UnityEvent onTransitionCovered = new UnityEvent(), onTransitionCompleted = new UnityEvent();
    public float CoveredTime => chargingDuration + burstDuration + whiteOutDuration;
    public float Duration => CoveredTime + coveredHold + revealDuration;
    bool playing, covered, ready, timeline;
    float elapsed;
    double previous;
    public void MarkReady() => ready = true;
    void Start()
    {
        if (playing || timeline) return;
        if (Application.isPlaying && playOnStart) Play();
        else enabled = false;
    }

    public void Play()
    {
        ResetState();
        enabled = true;
        playing = true;
        previous = Time.realtimeSinceStartupAsDouble;
        Sample(0,false);
    }

    void Update()
    {
        if (!playing) return;
        double now = Time.realtimeSinceStartupAsDouble;
        elapsed += (float)(now-previous);
        previous = now;
        if (waitForReady && !ready) elapsed = Mathf.Min(elapsed,CoveredTime + coveredHold);
        Sample(elapsed,Application.isPlaying);
        if (elapsed >= Duration) Finish(Application.isPlaying);
    }

    float Ease(float time, float duration) =>
        Mathf.Clamp01(animationCurve.Evaluate(Mathf.Clamp01(time/Mathf.Max(.001f,duration))));

    void Sample(float t, bool sendEvents)
    {
        float charge = Ease(t,chargingDuration);
        float burst = Ease(t-chargingDuration,burstDuration);
        float flash = Ease(t-chargingDuration-burstDuration,whiteOutDuration);
        float reveal = Ease(t-CoveredTime-coveredHold,revealDuration);
        float growth = .035f*charge + .55f*burst + .415f*flash;
        foreach (var monitor in monitors)
        {
            if (t >= CoveredTime) monitor.Hide();
            else monitor.Sample(growth,.12f*charge+.56f*burst+.32f*flash,t,this);
        }
        if (bloomVolume) { bloomVolume.weight = charge*(.15f+.85f*burst); bloomVolume.enabled = t < CoveredTime; }
        screen.SetCoverage(flash*(1-reveal));
        if (!covered && t >= CoveredTime && sendEvents)
        {
            covered = true;
            onTransitionCovered.Invoke();
        }
    }

    public void OnControlTimeStart()
    {
        ResetState();
        timeline = true;
        // Timeline drives sampling directly, including edit-mode scrubbing.
    }
    public void SetTime(double time)
    {
        elapsed = (float)time;
        Sample(elapsed,Application.isPlaying && timeline);
    }
    public void OnControlTimeStop()
    {
        if (timeline) Finish(Application.isPlaying && covered && elapsed >= Duration-.08f);
    }
    void Finish(bool notify)
    {
        ResetState();
        enabled = false;
        if (notify) onTransitionCompleted.Invoke();
    }
    void ResetState()
    {
        playing = timeline = covered = ready = false;
        elapsed = 0;
        if (monitors != null) foreach (var monitor in monitors) if (monitor) monitor.Hide();
        if (screen) screen.SetCoverage(0);
        if (bloomVolume) bloomVolume.enabled = false;
    }
    void OnDisable() => ResetState();
}
