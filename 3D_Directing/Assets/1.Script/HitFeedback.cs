using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;

// 타격 연출 (히트스톱, 카메라 셰이크, 기본 공격 이펙트, 무기 궤적)
// 기본 공격(CheckHit)과 스킬(SkillBase.HitWindow)이 여기를 부른다
// 스킬 이펙트 값은 각 스킬 SO에 있다
public class HitFeedback : MonoBehaviour
{
    // 스킬은 이 값을 안 쓰고 자기 SO의 hitStopDuration / hitStopTimeScale을 넘김
    // (얼마나 오래·얼마나 느리게 모두 호출한 쪽이 정함)
    public bool SecondHitWindow { get; private set; }
    public enum Followup { None, Uppercut, ThirdAttack }
    private float choiceDuration;
    public float ChoiceSecondsRemaining => SecondHitWindow ? Mathf.Max(0f, hitStopEndTime - Time.unscaledTime) : 0f;
    public float ChoiceRemaining => SecondHitWindow
        ? Mathf.Clamp01(ChoiceSecondsRemaining / choiceDuration) : 0f;

    public void SelectFollowup(Followup choice)
    {
        if (!SecondHitWindow || Time.unscaledTime >= hitStopEndTime) return;
        EndHitStop();
        owner.ResolveSecondHit(choice);
    }

    private bool finisher;
    private float finisherDuration;
    private MeshRenderer impactShade;
    private Mesh shadeMesh;
    private Material shadeMaterial;
    private bool isHitStop;
    private float hitStopEndTime;   // 끝나는 시각 (unscaledTime)

    [Header("===CameraShake===")]
    [SerializeField] private CinemachineImpulseSource hitImpulse;   // 셰이크 신호 (모양은 Inspector, 세기는 스킬 SO)

    [Header("===WeaponTrail===")]
    [SerializeField] private TrailRenderer weaponTrail;       // 대파 궤적
    [System.Serializable]
    public class ArcSettings
    {
        [Min(0f)] public float widthMultiplier = 1f;
        [Min(0f)] public float coreHDR = 1f, bodyHDR = 1f;
        public Color core = Color.white, inner, body, edge;
        [Range(0,3)] public int sideFilaments;
        [Range(.02f,.22f)] public float filamentSpacing = .12f;
        [Min(.01f)] public float duration;
        public ArcSettings(Color inner, Color body, Color edge, float duration)
        {
            this.inner = inner; this.body = body; this.edge = edge; this.duration = duration;
        }
    }

    [System.Serializable]
    public class FlashSettings
    {
        [Min(0)] public float sizeMultiplier = 1f;
        [Min(0)] public float coreHDR = 2f;
        [Range(1,16)] public int rays = 4;
        [Range(0,1)] public float rayLengthVariation;
        [Range(0,1)] public float glowSize;
        public Color glowColor = Color.white;
        [Range(0,24)] public int sparks;
    }

    [Header("Basic attack effects")]
    [SerializeField] private ArcSettings firstArc = new ArcSettings(new Color32(255,226,148,255),new Color32(255,156,35,255),new Color32(255,74,16,255),.18f);
    [SerializeField] private ArcSettings secondArc = new ArcSettings(new Color32(185,243,255,255),new Color32(70,174,255,255),new Color32(72,66,255,255),.18f);
    [SerializeField] private ArcSettings thirdArc = new ArcSettings(new Color32(255,194,236,255),new Color32(255,79,184,255),new Color32(255,141,49,255),.15f);
    [SerializeField] private FlashSettings hitFlash = new FlashSettings();
    public FlashSettings HitFlash => hitFlash;
    private ArcSettings activeArc;
    [SerializeField] private Texture2D thirdArcTexture;
    public Texture2D ThirdArcTexture => thirdArcTexture;
    [System.Serializable]
    public class ThirdHitTiming
    {
        [Min(0)] public float burst = .067f;
        [Min(0)] public float peak = .13f;
        [Min(0)] public float stretch = .20f;
        [Min(0)] public float lineTail = .33f;
        [Min(0)] public float end = .40f;
    }
    [SerializeField] private ThirdHitTiming thirdHitTiming = new ThirdHitTiming();
    public ThirdHitTiming ThirdTiming => thirdHitTiming;
    private int thirdHitFrame;
    private Material arcMaterial;
    private const int Samples = 32;
    private readonly Vector3[] points = new Vector3[Samples];
    private readonly Vector3[] vertices = new Vector3[Samples * 2];
    private Mesh thirdArcModel;
    private MeshFilter arcFilter;
    private Mesh arcMesh;
    private MeshRenderer arcRenderer;
    private bool swingDrawn;
    private float arcAge;
    private bool drawingThird, releasingThird;
    [Header("Third hit crescent")]
    [SerializeField] private bool showThirdHitArc;
    [Tooltip("Offset in attacker-local right, up and forward (world units).")]
    [SerializeField] private Vector3 crescentOffset;
    [Tooltip("Bank around the thrust direction, in degrees.")]
    [SerializeField] private Vector3 crescentEulerAngles = Vector3.zero;
    [Min(.01f)] [SerializeField] private float crescentSize = 1.5f;
    [Min(0f)] [SerializeField] private float crescentBrightness = 2.4f;
    [System.Serializable]
    private class BladePath { public Vector3[] root, tip; }
    private BladePath bladePath;
    private readonly Vector4[] bladeEdges = new Vector4[66];
    private float thirdClipTime;
    private Vector3 BladeSample(Vector3[] samples, float t)
    {
        float index = Mathf.Clamp01(t) * (samples.Length-1);
        int left = (int)index;
        return Vector3.Lerp(samples[left], samples[Mathf.Min(left+1,samples.Length-1)], index-left);
    }

    private MikuCharacter owner;

    public int LastHitNumber { get; private set; }
    public float LastAttackHitAt { get; private set; }

    public bool IsHitStop => isHitStop;

    private void Start()
    {
        owner = GetComponent<MikuCharacter>();
        if (weaponTrail)
        {
            weaponTrail.emitting = false;
            weaponTrail.Clear();
            weaponTrail.enabled = false;
            var surface = new GameObject("Swing Arc");
            surface.transform.SetParent(transform, false);
            arcMesh = new Mesh { name = "Combat ribbon" };
            arcMesh.MarkDynamic();
            arcMesh.vertices = vertices;
            var uv = new Vector2[vertices.Length];
            var triangles = new int[(Samples - 1) * 6];
            for (int i = 0; i < Samples; i++)
            {
                int v = i * 2;
                float u = i / (Samples - 1f);
                uv[v] = new Vector2(u, 0);
                uv[v + 1] = new Vector2(u, 1);
                if (i == Samples - 1) break;
                int k = i * 6;
                triangles[k] = v; triangles[k+1] = v+1; triangles[k+2] = v+2;
                triangles[k+3] = v+2; triangles[k+4] = v+1; triangles[k+5] = v+3;
            }
            arcMesh.uv = uv;
            arcMesh.triangles = triangles;
            thirdArcModel = Resources.Load<GameObject>("ThirdArcModel").GetComponent<MeshFilter>().sharedMesh;
            arcFilter = surface.AddComponent<MeshFilter>();
            arcFilter.sharedMesh = arcMesh;
            arcRenderer = surface.AddComponent<MeshRenderer>();
            arcMaterial = new Material(Resources.Load<Shader>("CombatArc"));
            arcMaterial.SetTexture("_ThirdArcTexture", thirdArcTexture);
            arcRenderer.sharedMaterial = arcMaterial;
            arcRenderer.enabled = false;
        }
        CinemachineImpulseManager.Instance.IgnoreTimeScale = true;
    }

    private void Update()
    {
        TickHitStop();
    }

#if UNITY_EDITOR
    private Coroutine previewLoop;
    private WhiteSlashFlash previewFlash;
    private ThirdHitContact previewThirdContact;
    public bool PreviewRunning => previewLoop != null;
    public void StopPreview()
    {
        if (previewLoop == null) return;
        StopCoroutine(previewLoop);
        previewLoop = null;
        BeginSwing();
    }
    public void StartPreview(AttackStep step, Collider target)
    {
        StopPreview();
        if (!arcRenderer || !isActiveAndEnabled) return;
        previewLoop = StartCoroutine(PreviewEffects(step,target));
    }
    private System.Collections.IEnumerator PreviewEffects(AttackStep step, Collider target)
    {
        if (!previewFlash) previewFlash = WhiteSlashFlash.Create(transform);
        while (true)
        {
            BeginSwing();
            Vector3 point = target ? target.bounds.center : transform.position + Vector3.up*.85f + transform.forward*.65f;
            if (step == AttackStep.Third)
            {
                BeginThirdArc();
                ShowThirdArc(point);
                if (!previewThirdContact) previewThirdContact = ThirdHitContact.Create(transform);
                previewThirdContact.Play(this, point, transform.forward, target);
            }
            else
            {
                DrawSwing(step,point,transform.forward);
                arcAge=.065f;
                arcMaterial.SetFloat("_Reveal",1f);
            }
            if (step != AttackStep.Third) previewFlash.Play(point,target,step,hitFlash);
            yield return new WaitForSecondsRealtime(Mathf.Max(.65f,activeArc.duration+.25f));
        }
    }
#endif

    public void BeginSwing()
    {
        drawingThird = releasingThird = false;
        swingDrawn = false;
        if (arcMaterial) { arcMaterial.SetFloat("_Reveal", 1f); arcMaterial.SetFloat("_ScreenDiagonal", 0f); }
        if (arcRenderer) arcRenderer.enabled = false;
    }

    public void DrawSwing(AttackStep step, Vector3 tip, Vector3 swing)
    {
        var lens = Camera.main;
        if (swingDrawn || !arcRenderer || !lens) return;
        swingDrawn = true;
        SetSwingPalette(step);
        var cam = lens.transform;
        if (step != AttackStep.Third)
        {
            arcMaterial.SetFloat("_ScreenDiagonal", step == AttackStep.First ? 2f : 1f);
            arcMaterial.SetVector("_Contact", tip);
            Vector3 center = lens.WorldToViewportPoint(tip);
            float span = Mathf.Clamp(Mathf.Min(center.x, 1f-center.x)-.035f, .16f, .36f);
            for (int i = 0; i < Samples; i++)
            {
                float u = i/(Samples-1f);
                float x = (2f*u-1f)*span;
                float y = -x*lens.aspect*.54f;
                Vector3 point = lens.ViewportToWorldPoint(center + new Vector3(x,y,0));
                float width = Mathf.Sin(Mathf.PI*u) * .045f;
                Vector3 side = (cam.up + .54f*cam.right).normalized * width * activeArc.widthMultiplier;
                vertices[2*i] = arcRenderer.transform.InverseTransformPoint(point-side);
                vertices[2*i+1] = arcRenderer.transform.InverseTransformPoint(point+side);
            }
            arcMesh.vertices = vertices;
            arcMesh.RecalculateBounds();
            arcMaterial.SetFloat("_Intensity", 1.5f);
            arcMaterial.SetFloat("_Fade", 1f);
            arcMaterial.SetFloat("_Reveal", .32f);
            arcAge = 0f;
            arcRenderer.enabled = true;
            return;
        }
        bool third = step == AttackStep.Third;
        float slope = step == AttackStep.Second ? -.57f : .035f;
        Vector3 direction = (cam.right + cam.up * slope).normalized;
        
        Vector3 normal = Vector3.Cross(cam.forward, direction);
        if (Vector3.Dot(normal, cam.up) < 0) normal = -normal;
        float size = third ? 1.5f : step == AttackStep.Second ? 1.12f : 1f;
        float bend = step == AttackStep.Second ? .09f : .06f;
        tip -= cam.forward * .18f;
        Vector3 anchor = lens.WorldToViewportPoint(tip);
        bool fitToView = anchor.z > 0 && anchor.x > .08f && anchor.x < .92f && anchor.y > .08f && anchor.y < .92f;
        float fit = 1f;
        for (int i = 0; i < Samples; i++)
        {
            float angle = Mathf.Lerp(-1.55f, 1.55f, i / (Samples - 1f));
            points[i] = tip + size * (.68f * (Mathf.Sin(angle) - Mathf.Sin(1.55f)) * direction
                + bend * (Mathf.Cos(angle) - Mathf.Cos(1.55f)) * normal);
            if (!fitToView) continue;
            Vector3 delta = lens.WorldToViewportPoint(points[i]) - anchor;
            if (delta.x > 0) fit = Mathf.Min(fit, (.94f-anchor.x)/delta.x);
            if (delta.x < 0) fit = Mathf.Min(fit, (.06f-anchor.x)/delta.x);
            if (delta.y > 0) fit = Mathf.Min(fit, (.94f-anchor.y)/delta.y);
            if (delta.y < 0) fit = Mathf.Min(fit, (.06f-anchor.y)/delta.y);
        }
        for (int i = 0; i < Samples; i++)
        {
            Vector3 point = Vector3.Lerp(tip, points[i], fit);
            Vector3 tangent = points[Mathf.Min(i+1,Samples-1)] - points[Mathf.Max(i-1,0)];
            float taper = i == Samples-1 ? 0f : Mathf.Sin(Mathf.PI*i/(Samples-1));
            Vector3 side = Vector3.Cross(cam.forward,tangent).normalized * ((step == AttackStep.First ? .105f : .068f) * size * taper * activeArc.widthMultiplier);
            vertices[2*i] = arcRenderer.transform.InverseTransformPoint(point-side);
            vertices[2*i+1] = arcRenderer.transform.InverseTransformPoint(point+side);
        }
        arcMesh.vertices = vertices;
        arcMesh.RecalculateBounds();
        arcMaterial.SetFloat("_Intensity", third ? 1.6f : 1.15f);
        arcMaterial.SetFloat("_Fade", 1f);
        arcAge = 0f;
        arcMaterial.SetFloat("_Reveal", .32f);
        arcRenderer.enabled = true;
    }

    private void SetSwingPalette(AttackStep step)
    {
        bool isThird = step == AttackStep.Third;
        arcFilter.sharedMesh = isThird ? thirdArcModel : arcMesh;
        arcRenderer.ResetBounds();
        arcMaterial.SetInt("_ArcZTest", (int)(isThird ? UnityEngine.Rendering.CompareFunction.LessEqual : UnityEngine.Rendering.CompareFunction.Always));
        arcMaterial.renderQueue = isThird ? 4002 : -1;
        arcRenderer.sortingOrder = step == AttackStep.Third ? 32001 : 0;
        arcMaterial.SetFloat("_ThirdNeon", step == AttackStep.Third ? 1f : 0f);
        activeArc = step == AttackStep.First ? firstArc : step == AttackStep.Second ? secondArc : thirdArc;
        arcMaterial.SetColor("_OriginalEdge",new Color32(255,141,49,255));
        arcMaterial.SetColor("_Core",activeArc.core);
        arcMaterial.SetColor("_Inner",activeArc.inner);
        arcMaterial.SetColor("_Body",activeArc.body);
        arcMaterial.SetColor("_Edge",activeArc.edge);
        arcMaterial.SetFloat("_CoreHDR",activeArc.coreHDR);
        arcMaterial.SetFloat("_BodyHDR",activeArc.bodyHDR);
        arcMaterial.SetFloat("_Width",activeArc.widthMultiplier);
        arcMaterial.SetFloat("_Filaments",activeArc.sideFilaments);
        arcMaterial.SetFloat("_Spacing",activeArc.filamentSpacing);
    }

    public void BeginThirdArc()
    {
        if (!arcRenderer) return;
        drawingThird = swingDrawn = true;
        SetSwingPalette(AttackStep.Third);
        bladePath ??= JsonUtility.FromJson<BladePath>(Resources.Load<TextAsset>("Attack3BladePath").text);
        thirdClipTime = .39f;
        arcMaterial.SetFloat("_Intensity", crescentBrightness);
        arcMaterial.SetFloat("_Fade", 0f);
        arcMaterial.SetFloat("_Reveal", 0f);
        arcRenderer.enabled = false;
    }

    public void UpdateThirdArc(float progress, Vector3 end)
    {
        if (drawingThird) thirdClipTime = progress;
    }

    private void FitBladePath(Vector3 contact)
    {
        float start = Mathf.Min(35f/120f, thirdClipTime);
        float end = Mathf.Max(70f/120f, thirdClipTime);
        Vector3 pivot = BladeSample(bladePath.tip, thirdClipTime);
        var rotation = Quaternion.Euler(crescentEulerAngles);
        Vector3 anchor = transform.InverseTransformPoint(contact) + crescentOffset;
        float scale = crescentSize / 1.5f;
        Bounds bounds = new Bounds(contact, Vector3.zero);
        for (int i=0; i<=32; i++)
        {
            float u = i/32f;
            float t = Mathf.Lerp(start,end,u);
            Vector3 tip = BladeSample(bladePath.tip,t);
            Vector3 root = BladeSample(bladePath.root,t);
            Vector3 width = (root-tip) * Mathf.Sin(Mathf.PI*u) * activeArc.widthMultiplier;
            Vector3 outer = transform.TransformPoint(anchor + rotation * ((tip-pivot)*scale));
            Vector3 inner = outer + transform.TransformVector(rotation * (width*scale));
            bladeEdges[2*i] = outer;
            bladeEdges[2*i+1] = inner;
            bounds.Encapsulate(outer);
            bounds.Encapsulate(inner);
        }
        arcMaterial.SetVectorArray("_BladeEdges", bladeEdges);
        bounds.Expand(.04f);
        arcRenderer.bounds = bounds;
    }
    public void ReleaseThirdArc()
    {
        drawingThird = false;
    }

    private void ShowThirdArc(Vector3 contact)
    {
        if (!showThirdHitArc) return;
        drawingThird = true;
        FitBladePath(contact);
        drawingThird = false;
        releasingThird = arcRenderer.enabled = true;
        arcAge = 0f;
        thirdHitFrame = Time.frameCount;
        arcMaterial.SetFloat("_Reveal", 0f);
        arcMaterial.SetFloat("_Fade", 1f);
    }

    private void LateUpdate()
    {
        if (!arcRenderer || !arcRenderer.enabled || isHitStop) return;
        if (drawingThird) return;
        if (releasingThird)
        {
            if (Time.frameCount != thirdHitFrame) arcAge += Time.deltaTime;
            float fadeStart = thirdHitTiming.burst * .80f;
            float fadeEnd = thirdHitTiming.burst;
            arcMaterial.SetFloat("_Fade", 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(fadeStart, fadeEnd, arcAge)));
            if (arcAge >= fadeEnd) arcRenderer.enabled = releasingThird = false;
            return;
        }
        arcAge += Time.deltaTime;
        arcMaterial.SetFloat("_Reveal", Mathf.Lerp(.32f, 1.45f, Mathf.Clamp01(arcAge/.11f)));
        arcMaterial.SetFloat("_Fade", 1f - Mathf.InverseLerp(Mathf.Min(.03f,activeArc.duration*.5f), activeArc.duration, arcAge));
        if (arcAge >= activeArc.duration) arcRenderer.enabled = false;
    }

    private void OnDestroy()
    {
        if (shadeMesh) Destroy(shadeMesh);
        if (shadeMaterial) Destroy(shadeMaterial);
        if (arcMesh) Destroy(arcMesh);
        if (arcMaterial) Destroy(arcMaterial);
    }
    public void PlayAttackHit(AttackStep step, List<Enemy> newHits, float duration, float attackHitStopTimeScale)
    {
        if (step != AttackStep.Third && newHits.Count > 0)
        {
            swingDrawn = false;
            DrawSwing(step, newHits[0].SlashContact, transform.forward);
        }
        if (arcMaterial && (arcRenderer.enabled || step == AttackStep.Third))
        {
            if (step == AttackStep.Third && newHits.Count > 0)
            {
                ShowThirdArc(newHits[0].SlashContact);
            }
            else arcAge = Mathf.Max(arcAge, .065f);
            arcMaterial.SetFloat("_Reveal", step == AttackStep.Third ? 0f : 1f);
        }
        if (duration > 0f && !FinalBlowClock.Active && !owner.IsPerfectDodge)
        {

            StartHitStop(duration, attackHitStopTimeScale);
            SecondHitWindow = step == AttackStep.Second;

            choiceDuration = duration;
            if (step == AttackStep.Third)
            {
                finisher = true;
                finisherDuration = duration;
                SetShade(owner.BasicCombo.ThirdHitDarkness);
            }
        }

        // 1타 1개, 2타 2개, 3타 3개
        int count = (int)step + 1;
        LastHitNumber = count;
        LastAttackHitAt = Time.unscaledTime;


        DashLog.Log($"AttackEffect step={step} count={count} enemies={newHits.Count}");
    }

    // 적의 몸에, 적이 플레이어를 보는 방향으로 count개
    // 진행 방향(Z) 축으로 조금씩 기울여 겹치지 않게
    #region HitStop
    // 히트스톱: 맞은 순간 timeScale을 낮췄다가 실제 시간으로 duration 뒤 복구
    // 게임 시간으로 재면 느려진 동안 시간도 같이 멈춰서 안 풀림 -> unscaledTime
    public void StartHitStop(float duration, float timeScale)
    {
        // 퍼펙트 회피 슬로우가 timeScale을 쓰는 중이면 건드리지 않음
        if (FinalBlowClock.Active || owner.IsPerfectDodge) return;

        ClearFinisher();
        SecondHitWindow = false;

        isHitStop = true;
        hitStopEndTime = Time.unscaledTime + duration;
        FinalBlowClock.SetGameplayScale(timeScale);

        DashLog.Log($"HitStopStart duration={duration} ts={timeScale} real={Time.unscaledTime:F3}");
    }

    private void TickHitStop()
    {
        if (!isHitStop) return;
        float remaining = hitStopEndTime - Time.unscaledTime;
        if (remaining <= 0f)
        {
            bool resolve = SecondHitWindow;

            EndHitStop();
            if (resolve) owner.ResolveSecondHit(Followup.None);
            return;
        }
        if (!finisher) return;
        if (FinalBlowClock.Active || owner.IsPerfectDodge) { EndHitStop(); return; }
        float progress = 1f - remaining / finisherDuration;
        float elapsed = finisherDuration - remaining;
        float zoom = elapsed < .08f
            ? Mathf.SmoothStep(0f, 1f, elapsed / .08f)
            : 1f - Mathf.SmoothStep(0f, 1f, (elapsed - .08f) / .16f);
        owner.SetThirdHitZoom(zoom);
        float recovery = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(owner.BasicCombo.ThirdHitBrightenStart, 1f, progress));
        SetShade(owner.BasicCombo.ThirdHitDarkness * (1f - recovery));
    }

    // 회피 시작 시 MikuCharacter도 부름 (퍼펙트 슬로우보다 먼저 복구)
    public void EndHitStop()
    {
        if (!isHitStop) return;

        ClearFinisher();
        SecondHitWindow = false;

        isHitStop = false;
        FinalBlowClock.SetGameplayScale(1f);

        DashLog.Log($"HitStopEnd real={Time.unscaledTime:F3}");
    }
    #endregion

    private void SetShade(float alpha)
    {
        if (!impactShade)
        {
            var surface = new GameObject("Third Hit Dim");
            surface.transform.SetParent(transform, false);
            shadeMesh = new Mesh { name = "Finisher screen triangle" };
            shadeMesh.vertices = new[] { new Vector3(-1,-1), new Vector3(-1,3), new Vector3(3,-1) };
            shadeMesh.triangles = new[] { 0, 1, 2 };
            surface.AddComponent<MeshFilter>().sharedMesh = shadeMesh;
            impactShade = surface.AddComponent<MeshRenderer>();
            impactShade.allowOcclusionWhenDynamic = false;
            impactShade.sortingOrder = 32000;
            shadeMaterial = new Material(Resources.Load<Shader>("ThirdHitDim"));
            impactShade.sharedMaterial = shadeMaterial;
        }
        impactShade.enabled = true;
        shadeMaterial.SetFloat("_Opacity", alpha);
    }

    private void ClearFinisher()
    {
        if (finisher)
        {
            owner.SetThirdHitZoom(0f);
        }
        finisher = false;
        if (impactShade) impactShade.enabled = false;
    }

    private void OnDisable()
    {
#if UNITY_EDITOR
        StopPreview();
#endif
        BeginSwing();
        EndHitStop();
    }

    #region CameraShake
    // 카메라 셰이크: Impulse Source가 신호를 내면 CM_Default의 Impulse Listener가 흔듦
    public void ShakeCamera(float force)
    {
        hitImpulse.GenerateImpulseWithForce(force);
        DashLog.Log($"CameraShake force={force} real={Time.unscaledTime:F3}");
    }
    #endregion
}

#if UNITY_EDITOR
[UnityEditor.CustomEditor(typeof(HitFeedback))]
public class HitFeedbackInspector : UnityEditor.Editor
{
    private AttackStep previewStep;
    private Collider previewTarget;
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var feedback = (HitFeedback)target;
        UnityEditor.EditorGUILayout.Space();
        UnityEditor.EditorGUILayout.LabelField("Effect preview", UnityEditor.EditorStyles.boldLabel);
        previewStep = (AttackStep)UnityEditor.EditorGUILayout.EnumPopup("Attack step",previewStep);
        previewTarget = (Collider)UnityEditor.EditorGUILayout.ObjectField("Target (optional)",previewTarget,typeof(Collider),true);
        using (new UnityEditor.EditorGUI.DisabledScope(!Application.isPlaying || !feedback.isActiveAndEnabled))
        {
            if (GUILayout.Button("Repeat selected hit"))
            {
                UnityEditor.EditorApplication.isPaused = false;
                feedback.StartPreview(previewStep,previewTarget);
            }
            if (GUILayout.Button("Stop preview")) feedback.StopPreview();
        }
    }
}
#endif