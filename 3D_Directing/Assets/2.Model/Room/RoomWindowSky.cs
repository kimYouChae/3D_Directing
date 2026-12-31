using UnityEngine;
using UnityEngine.Playables;

[RequireComponent(typeof(MeshRenderer))]
public sealed class RoomWindowSky : MonoBehaviour
{
    [SerializeField] private Material daySky;
    [SerializeField] private Material nightSky;
    [SerializeField] private PlayableDirector dayFlow;
    [SerializeField] private bool startAtNight = true;
    [Header("Room lighting")]
    [SerializeField] private MikuCharacter player;
    [SerializeField] private Light mainLight;
    [SerializeField] private Light windowFill;
    [SerializeField, Range(0, 1)] private float nightKey = .17f;
    [SerializeField, Range(0, 1)] private float nightAmbient = .18f;
    [SerializeField] private Color moonlight = new Color(.56f, .63f, .91f);
    [SerializeField] private Color daylight = new Color(1f, .93f, .86f);
    [SerializeField, Min(0)] private float windowIntensity = 1.25f;

    private float nightAmount;
    private bool lightingApplied;
    private float fieldIntensity, fieldAmbient;
    private Color fieldColor;
    private MeshRenderer surface;
    private MaterialPropertyBlock properties;

    private void OnEnable()
    {
        surface = GetComponent<MeshRenderer>();
        properties = new MaterialPropertyBlock();
        SetNight(startAtNight);
        dayFlow.played += BeginDawn;
        dayFlow.stopped += EndDawn;
    }

    private void OnDisable()
    {
        RestoreFieldLighting();
        dayFlow.played -= BeginDawn;
        dayFlow.stopped -= EndDawn;
    }

    public void SetNight(bool night)
    {
        nightAmount = night ? 1f : 0f;
        surface.sharedMaterial = night ? nightSky : daySky;
        surface.SetPropertyBlock(null);
    }

    private void BeginDawn(PlayableDirector director) => SetNight(true);
    private void EndDawn(PlayableDirector director) => SetNight(false);

    private void LateUpdate()
    {
        if (dayFlow.state == PlayState.Playing)
        {
            float dawn = Mathf.InverseLerp(1.25f, 2.85f, (float)dayFlow.time);
            nightAmount = 1f - Mathf.SmoothStep(0f, 1f, dawn);
            properties.SetFloat("_Night", nightAmount);
            surface.SetPropertyBlock(properties);
        }

        if (!player || !player.IsInRoom || !mainLight || !windowFill)
        {
            RestoreFieldLighting();
            return;
        }
        if (!lightingApplied)
        {
            fieldIntensity = mainLight.intensity;
            fieldColor = mainLight.color;
            fieldAmbient = RenderSettings.ambientIntensity;
            lightingApplied = true;
        }
        mainLight.intensity = fieldIntensity * Mathf.Lerp(.78f, nightKey, nightAmount);
        mainLight.color = fieldColor * Color.Lerp(daylight, moonlight, nightAmount);
        RenderSettings.ambientIntensity = fieldAmbient * Mathf.Lerp(.9f, nightAmbient, nightAmount);
        windowFill.intensity = windowIntensity * (1f - nightAmount);
        windowFill.enabled = windowFill.intensity > .001f;
    }

    private void RestoreFieldLighting()
    {
        if (!lightingApplied) return;
        if (mainLight)
        {
            mainLight.intensity = fieldIntensity;
            mainLight.color = fieldColor;
        }
        RenderSettings.ambientIntensity = fieldAmbient;
        if (windowFill) windowFill.enabled = false;
        lightingApplied = false;
    }
}
