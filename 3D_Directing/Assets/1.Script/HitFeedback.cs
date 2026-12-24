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
    public float ChoiceRemaining => SecondHitWindow
        ? Mathf.Clamp01((hitStopEndTime - Time.unscaledTime) / choiceDuration) : 0f;

    public void SelectFollowup(Followup choice)
    {
        if (!SecondHitWindow || Time.unscaledTime >= hitStopEndTime) return;
        EndHitStop();
        owner.ResolveSecondHit(choice);
    }

    private bool finisher;
    private float finisherDuration;
    private Image impactShade;
    private bool isHitStop;
    private float hitStopEndTime;   // 끝나는 시각 (unscaledTime)

    [Header("===CameraShake===")]
    [SerializeField] private CinemachineImpulseSource hitImpulse;   // 셰이크 신호 (모양은 Inspector, 세기는 스킬 SO)

    [Header("===AttackEffect===")]
    [SerializeField] private EffectSpawn attackHitEffect;     // 기본 공격 타격 이펙트 (Stone slash)
    [SerializeField] private float attackEffectSpreadAngle;   // 여러 개일 때 서로 기울이는 각도 (겹침 방지)

    [Header("===WeaponTrail===")]
    [SerializeField] private TrailRenderer weaponTrail;       // 대파 궤적
    private int lastSwingFrame = -1;                          // 마지막으로 판정한(휘두른) 프레임

    private MikuCharacter owner;

    public int LastHitNumber { get; private set; }
    public float LastAttackHitAt { get; private set; }

    public bool IsHitStop => isHitStop;

    private void Start()
    {
        owner = GetComponent<MikuCharacter>();

        // 셰이크는 실제 시간으로 재생 -> 히트스톱(timeScale↓) 중에도 흔들림
        CinemachineImpulseManager.Instance.IgnoreTimeScale = true;
    }

    private void Update()
    {
        TickHitStop();
    }

    private void LateUpdate()
    {
        // 판정 구간(CheckHit이 불린 프레임)에만 궤적을 그림
        // -> 상태 전환, 회피 캔슬, 크로스페이드 때 따로 끌 필요 없음
        if (weaponTrail != null) weaponTrail.emitting = lastSwingFrame == Time.frameCount;
    }

    // 기본 공격 판정 중 매 프레임 (MikuCharacter.CheckHit)
    public void MarkSwing()
    {
        lastSwingFrame = Time.frameCount;
    }

    // 기본 공격이 이번 프레임에 새로 맞힌 적이 있을 때 (여러 명이어도 한 번)
    public void PlayAttackHit(AttackStep step, List<Enemy> newHits, float duration, float attackHitStopTimeScale)
    {
        if (duration > 0f && !FinalBlowClock.Active && !owner.IsPerfectDodge)
        {

            StartHitStop(duration, attackHitStopTimeScale);
            SecondHitWindow = step == AttackStep.Second;

            choiceDuration = duration;
            if (step == AttackStep.Third)
            {
                finisher = true;
                finisherDuration = duration;
                Shader.SetGlobalFloat("_MikuSplitProgress", 0f);
                Shader.SetGlobalFloat("_MikuSplitAmount", 1f);
                SetShade(owner.BasicCombo.ThirdHitDarkness);
            }
        }

        // 1타 1개, 2타 2개, 3타 3개
        int count = (int)step + 1;
        LastHitNumber = count;
        LastAttackHitAt = Time.unscaledTime;
        foreach (Enemy enemy in newHits)
            SpawnAttackEffects(enemy, count);

        DashLog.Log($"AttackEffect step={step} count={count} enemies={newHits.Count}");
    }

    // 적의 몸에, 적이 플레이어를 보는 방향으로 count개
    // 진행 방향(Z) 축으로 조금씩 기울여 겹치지 않게
    private void SpawnAttackEffects(Enemy enemy, int count)
    {
        Vector3 toPlayer = transform.position - enemy.transform.position;
        toPlayer.y = 0;
        if (toPlayer.sqrMagnitude < 0.0001f) toPlayer = -transform.forward;
        var camera = Camera.main;
        Vector3 observer = camera ? camera.transform.position : transform.position;
        Vector3 center = enemy.GetAttackEffectPoint(observer);
        Vector3 facing = observer - center;
        Quaternion look = Quaternion.LookRotation(facing.sqrMagnitude > .0001f ? facing : transform.forward);


        for (int i = 0; i < count; i++)
        {
            // 가운데 기준 대칭: 3개면 -spread, 0, +spread
            float angle = (i - (count - 1) * 0.5f) * attackEffectSpreadAngle;
            attackHitEffect.Spawn(center + look * Vector3.right * ((i - (count - 1) * .5f) * .14f), look * Quaternion.Euler(0f, 0f, angle));

        }
    }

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
        float returnStart = 1f - owner.BasicCombo.ThirdHitSplitReturnFraction;
        Shader.SetGlobalFloat("_MikuSplitProgress", progress);
        Shader.SetGlobalFloat("_MikuSplitAmount", 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(returnStart, 1f, progress)));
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
            var canvasObject = new GameObject("Third Hit Dim", typeof(RectTransform), typeof(Canvas));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -1;
            impactShade = new GameObject("Shade", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            var rect = impactShade.rectTransform;
            rect.SetParent(canvas.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            impactShade.raycastTarget = false;
        }
        impactShade.enabled = true;
        impactShade.color = new Color(0f, 0f, 0f, alpha);
    }

    private void ClearFinisher()
    {
        if (finisher) Shader.SetGlobalFloat("_MikuSplitAmount", 0f);
        finisher = false;
        if (impactShade) impactShade.enabled = false;
    }

    private void OnDisable() => EndHitStop();

    #region CameraShake
    // 카메라 셰이크: Impulse Source가 신호를 내면 CM_Default의 Impulse Listener가 흔듦
    public void ShakeCamera(float force)
    {
        hitImpulse.GenerateImpulseWithForce(force);
        DashLog.Log($"CameraShake force={force} real={Time.unscaledTime:F3}");
    }
    #endregion
}
