using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Timeline;
using UnityEngine.UI;
using System.Collections.Generic;

public sealed class ClearCut : MonoBehaviour
{
    public const float Duration = 1.67f;
    PlayableDirector director;
    TimelineAsset timeline;
    CinemachineCamera shot;
    Canvas canvas;
    TextMeshProUGUI title;
    Volume grade;
    VolumeProfile profile;
    Material silhouette;
    Material titleMaterial;
    readonly Dictionary<Renderer,Material[]> originals = new();
    Transform player;
    ImpactFrameFX impact;
    Vector3 origin, target;
    bool frozen;

    public double TimePosition => director.time;

    public void Begin(Vector3 contact)
    {
        player = GameManager.Instance.Miku.transform;
        var camera = Camera.main;
        if (!director) Build(camera);
        gameObject.SetActive(true);
        Vector3 actor = player.position + Vector3.up * .45f;
        Vector3 toward = Vector3.ProjectOnPlane(contact - actor,Vector3.up).normalized;
        if (toward.sqrMagnitude < .1f) toward = player.forward;
        Vector3 side = Vector3.Cross(Vector3.up,toward);
        if (Vector3.Dot(side,camera.transform.position-contact)<0) side=-side;
        float separation = Vector3.Distance(actor,contact);
        // Keep the strike in frame even for a distant damage-over-time kill.
        target = separation < 4 ? (actor+contact)*.5f : contact;
        origin = target + (side - toward*.35f).normalized * Mathf.Clamp(separation*1.2f+1.6f,2.1f,4f) + Vector3.up*.35f;
        shot.transform.SetPositionAndRotation(origin,Quaternion.LookRotation(target-origin));
        director.time=0;
        director.Play();
        Sample(0);
    }

    void Build(Camera camera)
    {
        shot=new GameObject("CLEAR shot").AddComponent<CinemachineCamera>();
        shot.transform.SetParent(transform,false);
        shot.Priority=-100;
        shot.Lens.FieldOfView=44;
        director=gameObject.AddComponent<PlayableDirector>();
        director.playOnAwake=false;
        director.timeUpdateMode=DirectorUpdateMode.UnscaledGameTime;
        director.extrapolationMode=DirectorWrapMode.Hold;
        timeline=ScriptableObject.CreateInstance<TimelineAsset>();
        var track=timeline.CreateTrack<CinemachineTrack>(null,"Last enemy");
        var clip=track.CreateClip<CinemachineShot>();
        clip.duration=Duration;
        ((CinemachineShot)clip.asset).VirtualCamera.defaultValue=shot;
        director.playableAsset=timeline;
        director.SetGenericBinding(track,camera.GetComponent<CinemachineBrain>());

        grade=gameObject.AddComponent<Volume>();
        grade.isGlobal=true;
        grade.priority=200;
        profile=ScriptableObject.CreateInstance<VolumeProfile>();
        grade.sharedProfile=profile;
        var adjustments=profile.Add<ColorAdjustments>();
        adjustments.colorFilter.Override(new Color(1,.88f,.44f));
        adjustments.contrast.Override(17);

        canvas=new GameObject("CLEAR overlay",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler)).GetComponent<Canvas>();
        canvas.transform.SetParent(transform,false);
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder=1500;
        var scaler=canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1920,1080);
        title=new GameObject("CLEAR",typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        title.transform.SetParent(canvas.transform,false);
        title.rectTransform.anchorMin=new Vector2(.04f,.01f);
        title.rectTransform.anchorMax=new Vector2(.96f,.41f);
        title.rectTransform.offsetMin=title.rectTransform.offsetMax=Vector2.zero;
        title.text="CLEAR";
        title.alignment=TextAlignmentOptions.Center;
        title.font=TMP_Settings.defaultFontAsset;
        title.fontStyle=FontStyles.Bold|FontStyles.Italic;
        title.enableAutoSizing=true;
        title.fontSizeMax=460;
        title.fontSizeMin=48;
        title.outlineColor=Color.black;
        title.outlineWidth=.23f;
        titleMaterial=title.fontMaterial;
        title.raycastTarget=false;
        silhouette=new Material(Resources.Load<Shader>("ClearCutSilhouette"));
        impact=FindFirstObjectByType<ImpactFrameFX>(FindObjectsInactive.Include);
    }

    public void Sample(float t)
    {
        bool still=t>=.87f;
        if(still && !frozen)
        {
            frozen=true;
            foreach(var r in player.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var slots=r.sharedMaterials;
                originals.Add(r,slots);
                var replacement=new Material[slots.Length];
                System.Array.Fill(replacement,silhouette);
                r.sharedMaterials=replacement;
            }
            if(impact) impact.SetClearCutOverride(true);
        }
        shot.transform.position=Vector3.Lerp(origin,target,still?.065f*Mathf.Clamp01((t-.87f)/.8f):0);
        title.rectTransform.localScale=Vector3.one*Mathf.Lerp(1.3f,1,Mathf.Clamp01(t/.1f));
        Color yellow=new Color(1,.85f,.12f);
        title.color=still ? (Mathf.FloorToInt((t-.87f)/.15f)%2==0?yellow:Color.gray)
            : t<.2f?Color.Lerp(new Color(1,.22f,.62f),Color.white,t/.2f):Color.Lerp(Color.white,yellow,(t-.2f)/.4f);
    }

    public void End()
    {
        if(frozen && impact) impact.SetClearCutOverride(false);
        foreach(var pair in originals) if(pair.Key) pair.Key.sharedMaterials=pair.Value;
        originals.Clear();
        frozen=false;
        director.Stop();
        gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if(silhouette) Destroy(silhouette);
        if(titleMaterial) Destroy(titleMaterial);
        if(profile) Destroy(profile);
        if(timeline) Destroy(timeline);
    }
}
