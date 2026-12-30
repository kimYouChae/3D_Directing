using System;
using UnityEngine;
using UnityEngine.AI;

public class Enemy : MonoBehaviour
{
    [SerializeField] private EnemyData data;   // 수치 (hp, 속도, 공격 쿨타임, 슈퍼아머 구간)

    [SerializeField] private bool trainingDummy;

    private float hp;   // 현재 HP (Start에서 data.MaxHp로 채움)

    // 공용 Animator 파라미터 (전부 Trigger)
    private static readonly int IdleHash = Animator.StringToHash("Idle");
    private static readonly int WalkHash = Animator.StringToHash("Walk");
    private static readonly int AttackHash = Animator.StringToHash("Attack");
    private static readonly int HitHash = Animator.StringToHash("Hit");
    private static readonly int DieHash = Animator.StringToHash("Die");

    private static readonly int HitStateHash = Animator.StringToHash("Base Layer.Monster_Hit");
    private static readonly int IdleStateHash = Animator.StringToHash("Base Layer.Monster_Idle01");
    private static readonly int WalkStateHash = Animator.StringToHash("Base Layer.Monster_Walk");

    private enum EnemyState { Idle, Walk, Attack, Hit, Dead }
    private EnemyState state;

    private Animator animator;
    private NavMeshAgent agent;        // 추적 이동 + 적끼리 회피 (회전은 코드가 맡음)
    private Transform target;          // 플레이어
    private float nextAttackTime;      // 다음 공격 가능 시각
    private bool attackHitChecked;
    private float attackProgress;      // Attack 애니 진행도 (EnemyAttackState가 매 프레임 넣어 줌)
    private bool isDestroying;         // Die 끝 Destroy 한 번만

    // 슈퍼아머: Attack 중 armorStart ~ armorEnd 구간은 데미지만 받고 경직(Hit) 없음
    public bool IsSuperArmor => state == EnemyState.Attack
                                && attackProgress >= data.ArmorStart
                                && attackProgress <= data.ArmorEnd;

    // 죽을 때 한 번 (FieldManager가 alive에서 빼는 데 사용)
    public Vector3 FinalHitPoint { get; private set; }
    public event Action<Enemy> Died;
    private bool isDead;   // 같은 프레임에 여러 번 맞아도 Died가 한 번만 불리게

    [Header("===Perfect Dodge (Test)===")]
    [SerializeField] private float flashInterval = 3f;    // 테스트용 반짝임 간격
    [SerializeField] private float perfectWindow = 0.3f;  // 창 길이 (게임 시간)
    [SerializeField] private Renderer bodyRenderer;       // 창 열림 표시용
    [SerializeField] private Transform eyeFlashAnchor;
    [SerializeField] private RedEyeFlashController eyeFlashPrefab;
    private RedEyeFlashController eyeFlash;

    private float flashTime = float.NegativeInfinity;     // 마지막 반짝임 시각
    private float nextFlashTime;

    // 콜라이더 (발밑 위치 계산용)
    private Collider bodyCollider;

    [Header("Hit Recoil")]
    [SerializeField, Min(0f)] private float recoilDistance = .12f;
    [SerializeField, Min(0f)] private float recoilDelay = .3f;
    private const float DefaultRecoilOutTime = .05f;
    private float recoilOutTime;
    private float recoilReturnTime;
    private const float DefaultRecoilReturnTime = .13f;
    private Transform visualRig;
    private Vector3 rigPositionBeforeRecoil;
    private Vector3 recoilOffset, recoilStart, recoilPeak;
    private float recoilStartsAt;
    private HitFeedback recoilHitStop;
    private bool recoiling, offsetApplied;

    // 띄우기 (y만 움직임)
    private bool isLaunched;
    private float launchElapsed;
    private float launchDuration;
    private float launchHeight;
    private float launchBaseY;      // 띄우기 전 바닥 높이

    // 밀어내기 (x, z만 움직임)
    private bool isKnockback;
    private float knockbackElapsed;
    private float knockbackDuration;
    private Vector3 knockbackStart;
    private Vector3 knockbackEnd;

    // 발밑 위치 (마법 원 생성용)
    public Vector3 FeetPosition => new Vector3(transform.position.x, bodyCollider.bounds.min.y, transform.position.z);
    // 몸 중심 (타격 이펙트 생성용)
    public Vector3 ClosestBodyPoint(Vector3 point) => bodyCollider.ClosestPoint(point);

    public Vector3 BodyPosition => bodyCollider.bounds.center;

    // 반짝인 뒤 경과 시간 (로그용)
    public float TimeSinceFlash => Time.time - flashTime;
    // 창이 열려 있는지 (경과 시간 <= 창 길이)
    public bool IsPerfectWindowOpen => TimeSinceFlash <= perfectWindow;

    private void Start()
    {
        if (!trainingDummy && eyeFlashPrefab && eyeFlashAnchor)
            eyeFlash = Instantiate(eyeFlashPrefab, eyeFlashAnchor, false);
        nextFlashTime = Time.time + flashInterval;
        bodyCollider = GetComponentInChildren<Collider>();

        if (bodyRenderer is SkinnedMeshRenderer skin && skin.rootBone && skin.rootBone.IsChildOf(transform))
        {
            Transform rig = skin.rootBone;
            while (rig != transform && rig.parent != transform) rig = rig.parent;
            if (rig != transform) visualRig = rig;
        }

        hp = data.MaxHp;
        animator = GetComponentInChildren<Animator>();
        target = GameManager.Instance.Miku.transform;

        agent = GetComponent<NavMeshAgent>();
        agent.speed = data.MoveSpeed;
        agent.updateRotation = false;
        // 스폰 위치가 NavMesh에서 살짝 벗어나 있으면 가장 가까운 NavMesh 위로 (안 하면 SetDestination 에러)
        if (!agent.isOnNavMesh)
        {
            bool ok = PlaceOnNavMesh();
            DashLog.Log($"EnemyNavPlace {name} ok={ok} pos={transform.position}");
        }

        // 생성되자마자 플레이어 쪽으로 몸을 돌리고 Walk
        if (trainingDummy)
        {
            StopAgent();
            agent.updatePosition = false;
            visualRig = transform;
            ShowTrainingCapsule();
            SetAnim(IdleHash);
            state = EnemyState.Idle;
            return;
        }
        LookAtTarget();
        SetAnim(WalkHash);
        state = EnemyState.Walk;
        nextAttackTime = Time.time;   // 첫 공격은 사거리에 들어오자마자 (쿨타임은 공격 사이에만)
    }

    private void ShowTrainingCapsule()
    {
        if (!(bodyCollider is CapsuleCollider body)) return;

        foreach (var mesh in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            mesh.enabled = false;

        var capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        capsule.name = "Training Capsule";
        var extraCollider = capsule.GetComponent<CapsuleCollider>();
        extraCollider.enabled = false;
        Destroy(extraCollider);

        capsule.transform.SetParent(body.transform, false);
        capsule.transform.localPosition = body.center;
        float diameter = body.radius * 2f;
        capsule.transform.localScale = new Vector3(diameter, body.height * .5f, diameter);
    }

    private void Update()
    {
        RestoreRigPose();
        if (flashTime != float.NegativeInfinity && !IsPerfectWindowOpen) ConsumePerfectWindow();
        TickStatus();
        if (trainingDummy)
        {
            LookAtTarget();
            return;
        }
        if (IsFrozen)
        {
            nextFlashTime += Time.deltaTime;   // 얼어 있는 동안 깜빡임 타이머 정지 (풀린 뒤 몰아서 깜빡이는 것 방지)
            StopAgent();                       // 안 멈추면 Agent가 남은 경로를 따라 계속 이동 (풀리면 TickBehaviour가 다시 출발)
            return;                            // 넉백·띄우기·퍼펙트 창 정지
        }

        TickLaunch();
        TickKnockback();
        SyncAgentDisplacement();

        if (!isDead && Time.time >= nextFlashTime)
        {
            OpenPerfectWindow();
            nextFlashTime += flashInterval;
        }

        TickBehaviour();
    }

    private void OpenPerfectWindow()
    {
        flashTime = Time.time;
        SoundManager.Instance.PlaySFX(SFXType.DodgeWarning);
        if (eyeFlash) eyeFlash.PlayForDuration(perfectWindow);
        // DashLog.Log($"EnemyFlash {name}");
    }

    // 퍼펙트로 쓰였으면 창 닫기 (한 공격에 한 번)
    // NegativeInfinity -> 경과 시간이 무한대가 되어 자동으로 닫힌 상태
    public void ConsumePerfectWindow()
    {
        flashTime = float.NegativeInfinity;
        if (eyeFlash) eyeFlash.Stop();
    }

    #region Hit Reaction
    // 띄우기: height까지 올라갔다가 duration 뒤 원래 높이로 (포물선)
    public void Launch(float height, float duration)
    {
        if (trainingDummy) return;
        // 떠 있는 중에 다시 맞으면 원래 바닥 높이 기준으로 다시 띄움
        if (!isLaunched) launchBaseY = transform.position.y;

        isLaunched = true;
        launchElapsed = 0f;
        launchHeight = height;
        launchDuration = duration;

        DashLog.Log($"Launch {name} height={height} duration={duration}");
    }

    private void BeginHitRecoil(HitFeedback hitStop, MikuBasicCombo.Recoil? recoil)
    {
        float distance = recoil?.distanceMeters ?? recoilDistance;
        if ((recoiling && !hitStop) || !visualRig || distance <= 0f) return;

        Vector3 away = Vector3.ProjectOnPlane(transform.position - target.position, Vector3.up);
        if (away.sqrMagnitude < .0001f) away = -transform.forward;
        recoilStart = recoilOffset;
        recoilOutTime = recoil?.outSeconds ?? DefaultRecoilOutTime;
        recoilReturnTime = recoil?.returnSeconds ?? DefaultRecoilReturnTime;
        recoilPeak = away.normalized * distance;
        recoilHitStop = hitStop;
        recoilStartsAt = Time.time + (hitStop ? 0f : recoilDelay);
        recoiling = true;
    }

    private float RecoilProgress(float t)
    {
        if (!trainingDummy) return Mathf.SmoothStep(0f, 1f, t);
        return t < .5f ? 4f * t * t * t : 1f - 4f * (1f - t) * (1f - t) * (1f - t);
    }

    private void LateUpdate()
    {
        if (!recoiling) return;
        if (recoilHitStop)
        {
            if (recoilHitStop.IsHitStop)
            {
                rigPositionBeforeRecoil = visualRig.localPosition;
                visualRig.position += recoilOffset;
                offsetApplied = true;
                return;
            }
            recoilHitStop = null;
            recoilStartsAt = Time.time;
        }
        float recoilTime = Time.time - recoilStartsAt;
        if (recoilTime < 0f) return;
        if (recoilTime >= recoilOutTime + recoilReturnTime)
        {
            recoilOffset = Vector3.zero;
            recoiling = false;
            return;
        }

        recoilOffset = recoilTime < recoilOutTime
            ? Vector3.Lerp(recoilStart, recoilPeak, RecoilProgress(recoilTime / recoilOutTime))
            : recoilPeak * (1f - RecoilProgress((recoilTime - recoilOutTime) / recoilReturnTime));
        rigPositionBeforeRecoil = visualRig.localPosition;
        visualRig.position += recoilOffset;
        offsetApplied = true;
    }

    // Remove the visual offset before the Animator evaluates the next pose.
    private void RestoreRigPose()
    {
        if (offsetApplied && visualRig) visualRig.localPosition = rigPositionBeforeRecoil;
        offsetApplied = false;
    }

    private void OnDisable()
    {
        ConsumePerfectWindow();
        RestoreRigPose();
        recoilHitStop = null;
        recoiling = false;
        recoilOffset = Vector3.zero;
    }

    private void TickLaunch()
    {
        if (!isLaunched) return;

        launchElapsed += Time.deltaTime;
        float p = Mathf.Min(launchElapsed / launchDuration, 1f);

        // 4p(1-p): p=0 -> 0, p=0.5 -> 1(정점), p=1 -> 0
        Vector3 pos = transform.position;
        pos.y = launchBaseY + launchHeight * 4f * p * (1f - p);
        transform.position = pos;

        if (p >= 1f)
        {
            isLaunched = false;
            DashLog.Log($"LaunchEnd {name} y={pos.y:F3}");
        }
    }

    // 밀어내기: dir 방향으로 distance만큼 duration 동안 (처음 빠르고 끝에 느려짐)
    public void Knockback(Vector3 dir, float distance, float duration)
    {
        if (trainingDummy) return;
        dir.y = 0;

        isKnockback = true;
        knockbackElapsed = 0f;
        knockbackDuration = duration;
        knockbackStart = transform.position;
        knockbackEnd = transform.position + dir.normalized * distance;

        DashLog.Log($"Knockback {name} dir={dir.normalized} distance={distance} duration={duration}");
    }

    private void TickKnockback()
    {
        if (!isKnockback) return;

        knockbackElapsed += Time.deltaTime;
        float p = Mathf.Min(knockbackElapsed / knockbackDuration, 1f);

        // ease-out: 1-(1-p)^2
        float eased = 1f - (1f - p) * (1f - p);
        Vector3 flat = Vector3.Lerp(knockbackStart, knockbackEnd, eased);

        // y는 띄우기가 담당하므로 x, z만
        Vector3 pos = transform.position;
        pos.x = flat.x;
        pos.z = flat.z;
        transform.position = pos;

        if (p >= 1f)
        {
            isKnockback = false;
            DashLog.Log($"KnockbackEnd {name} pos={pos}");
        }
    }
    #endregion

    #region Status
    // 얼림: 지속시간 동안 Update 반응(넉백·띄우기·깜빡임) 정지 + 얼음 이펙트
    private float frozenUntil = float.NegativeInfinity;
    private GameObject freezeFx;    // 얼음 이펙트 (적 자식, 해제 시 Destroy)
    public bool IsFrozen => Time.time < frozenUntil;

    public void Freeze(float duration, EffectSpawn effect)
    {
        frozenUntil = Time.time + duration;

        // 이미 얼어 있으면 시간만 갱신 (이펙트 중복 생성 방지)
        if (freezeFx == null) freezeFx = effect.Spawn(BodyPosition, Quaternion.identity, transform);

        DashLog.Log($"Freeze {name} duration={duration}");
    }

    private void TickStatus()
    {
        // 얼림 해제 -> 얼음 이펙트 제거
        if (freezeFx != null && !IsFrozen)
        {
            Destroy(freezeFx);
            freezeFx = null;
            DashLog.Log($"FreezeEnd {name}");
        }
    }
    #endregion

    #region Behaviour
    // Walk/Idle: 플레이어 쪽으로 돌고, 사거리 밖이면 Walk로 이동 / 안이면 쿨타임 대기(Idle) 후 Attack
    private void TickBehaviour()
    {
        if (isDead || (state != EnemyState.Walk && state != EnemyState.Idle)) return;

        // 사거리 안: 쿨타임이 돌았으면 바로 공격, 아니면 Idle로 대기 (플레이어 몸 안으로 파고들지 않게)
        // 멈추는 거리(AttackRange)와 다시 쫓는 거리(ChaseRange)를 나눔 -> 경계에서 Wait/Chase가 매 프레임 바뀌는 것 방지
        float distance = FlatDistanceToTarget();
        float range = state == EnemyState.Idle ? data.ChaseRange : data.AttackRange;
        if (distance <= range)
        {
            StopAgent();
            LookAtTarget();

            if (Time.time >= nextAttackTime)
            {
                SetAnim(AttackHash);
                attackProgress = 0f;
                state = EnemyState.Attack;
                nextAttackTime = Time.time + data.AttackCooldown;
                DashLog.Log($"EnemyAttack {name} distance={distance:F2}");
            }
            else if (state == EnemyState.Walk)
            {
                SetAnim(IdleHash);
                state = EnemyState.Idle;
                DashLog.Log($"EnemyWait {name} distance={distance:F2} remain={nextAttackTime - Time.time:F2}");
            }
            return;
        }

        // 사거리 밖: 대기 중이었으면 다시 Walk
        if (state == EnemyState.Idle)
        {
            SetAnim(WalkHash);
            state = EnemyState.Walk;
            DashLog.Log($"EnemyChase {name} distance={distance:F2}");
        }

        // 플레이어 쪽으로 NavMesh 추적 (띄우기·넉백 중엔 코드가 transform을 움직이므로 생략)
        if (!IsDisplaced && agent.isOnNavMesh)
        {
            agent.isStopped = false;
            agent.SetDestination(target.position);
        }

        // 진행 방향을 봄 (장애물을 돌아갈 때 뒷걸음질처럼 안 보이게). 거의 안 움직이면 플레이어 쪽
        Vector3 vel = agent.velocity;
        vel.y = 0f;
        if (vel.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(vel);
        else LookAtTarget();
    }

    #region NavMesh
    // 띄우기·넉백 중: transform은 코드가 움직임 (Agent가 켜져 있으면 NavMesh 위로 되돌려 버림)
    private bool IsDisplaced => isLaunched || isKnockback;

    // 멈춤: 경로 지우고 속도 0 (안 지우면 관성으로 미끄러짐)
    private void StopAgent()
    {
        if (!agent.enabled || !agent.isOnNavMesh) return;
        agent.isStopped = true;
        agent.ResetPath();
        agent.velocity = Vector3.zero;
    }

    // 띄우기·넉백 시작 -> Agent 위치 갱신 끔 / 끝 -> 현재 위치로 Warp 후 다시 켬
    private void SyncAgentDisplacement()
    {
        if (!agent.enabled) return;

        if (IsDisplaced)
        {
            agent.updatePosition = false;
            return;
        }

        if (!agent.updatePosition)
        {
            bool ok = PlaceOnNavMesh();   // 넉백으로 NavMesh 밖에 떨어졌을 수도 있어서 가장 가까운 점으로
            agent.updatePosition = true;
            DashLog.Log($"EnemyNavResume {name} ok={ok} pos={transform.position}");
        }
    }

    // 현재 위치에서 가장 가까운 NavMesh 점으로 Warp
    private bool PlaceOnNavMesh()
    {
        if (!NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 2f, NavMesh.AllAreas)) return false;
        return agent.Warp(hit.position);
    }
    #endregion

    // 트리거 하나만 남기고 나머지는 지움
    // (전환에 안 쓰이고 남은 트리거가 나중에 엉뚱한 상태에서 발동하는 것 방지. 예: Idle 트리거가 남은 채 Hit -> Walk 복귀 후 바로 Idle로 빠짐)
    private void SetAnim(int hash)
    {
        ResetAnimTriggers();
        animator.SetTrigger(hash);
    }

    private void ResetAnimTriggers()
    {
        animator.ResetTrigger(IdleHash);
        animator.ResetTrigger(WalkHash);
        animator.ResetTrigger(AttackHash);
        animator.ResetTrigger(HitHash);
        animator.ResetTrigger(DieHash);
    }

    // y를 뺀 플레이어까지 거리
    private float FlatDistanceToTarget()
    {
        Vector3 diff = target.position - transform.position;
        diff.y = 0f;
        return diff.magnitude;
    }

    // y 평면에서 플레이어 쪽으로 회전
    private void LookAtTarget()
    {
        Vector3 dir = target.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(dir);
    }

    // ---- EnemyAttackState ----
    public void OnAttackEnter()
    {
        attackProgress = 0f;
        attackHitChecked = false;
    }

    public void SetAttackProgress(float t)
    {
        if (state != EnemyState.Attack) return;
        attackProgress = t;
        if (attackHitChecked || t < data.AttackHitTime) return;

        // A miss also consumes this swing.
        attackHitChecked = true;
        Vector3 center = transform.position + transform.forward;
        foreach (var hit in Physics.OverlapSphere(center, 1f, Physics.AllLayers, QueryTriggerInteraction.Ignore))
        {
            var miku = hit.GetComponentInParent<MikuCharacter>();
            if (miku == null || miku.transform != target) continue;
            miku.TakeDamage(data.AttackDamage);
            break;
        }
    }

    public void OnAttackExit()
    {
        // Attack -> Hit 블렌드가 끝날 때 Exit가 늦게 불림 -> 이미 Hit면 덮어쓰지 않음
        if (state != EnemyState.Attack) return;
        state = EnemyState.Walk;
        DashLog.Log($"EnemyAttackEnd {name}");
    }

    // ---- EnemyHitState ----
    public void OnHitEnd()
    {
        if (state != EnemyState.Hit) return;
        bool inRange = trainingDummy || FlatDistanceToTarget() <= data.AttackRange;
        state = inRange ? EnemyState.Idle : EnemyState.Walk;
        animator.CrossFadeInFixedTime(inRange ? IdleStateHash : WalkStateHash, .05f, 0);
        DashLog.Log($"EnemyHitEnd {name}");
    }

    // ---- EnemyDieState ----
    public void OnDieEnd()
    {
        if (isDestroying) return;
        isDestroying = true;
        DashLog.Log($"EnemyDestroy {name}");
        Destroy(gameObject);
    }
    #endregion

    // 데미지 받기
    public void TakeDamage(float damage) => TakeDamage(damage, target ? target.position : transform.position - transform.forward);

    private WhiteSlashFlash slashFlash;
    private ThirdHitContact thirdContact;
    public Vector3 SlashContact { get; private set; }



    public void TakeDamage(float damage, Vector3 hitOrigin, Vector3 swingDirection = default, HitFeedback hitStop = null, MikuBasicCombo.Recoil? recoil = null, AttackStep step = AttackStep.First)
    {
        // 죽은 뒤(Die 애니 중) 장판·마법에 또 맞는 것 무시
        if (isDead) return;

        bool armor = IsSuperArmor;
        if (damage > 0f) SoundManager.Instance.PlaySFX(armor ? SFXType.SuperArmorHit : SFXType.Hit);
        if (armor && damage > 0f)
        {
            Vector3 center = bodyCollider.bounds.center;
            Vector3 outward = (hitOrigin - center).normalized;
            if (outward.sqrMagnitude < .001f) outward = -transform.forward;
            Vector3 point = bodyCollider.ClosestPoint(hitOrigin);
            // Overlap queries can place the weapon inside the body. Recover a surface contact.
            if ((point - hitOrigin).sqrMagnitude < .000001f)
            {
                float reach = bodyCollider.bounds.extents.magnitude + .05f;
                if (bodyCollider.Raycast(new Ray(center + outward * reach, -outward), out RaycastHit contact, reach * 2f))
                    point = contact.point;
            }
            data.ArmorHitSparks.Spawn(point, Quaternion.LookRotation(outward));
        }
        SlashContact = bodyCollider.ClosestPoint(hitOrigin);
        if (step == AttackStep.Third && hitStop && damage > 0f)
        {
            var camera = Camera.main;
            if (camera)
            {
                var view = (hitOrigin-camera.transform.position).normalized;
                float reach = bodyCollider.bounds.size.magnitude+.1f;
                if (bodyCollider.Raycast(new Ray(hitOrigin-view*reach, view), out var contact, 2*reach))
                    SlashContact = contact.point;
            }
            if (!thirdContact) thirdContact = ThirdHitContact.Create(transform);
            thirdContact.Play(hitStop, SlashContact, hitStop.transform.forward, bodyCollider);
        }
        else if (!armor && damage > 0f && swingDirection.sqrMagnitude > 0f)
        {
            if (!slashFlash) slashFlash = WhiteSlashFlash.Create(transform);
            slashFlash.Play(hitOrigin, bodyCollider, step, hitStop ? hitStop.HitFlash : null);
            SlashContact = slashFlash.transform.position;
        }
        if (damage > 0f) BeginHitRecoil(armor ? null : hitStop, recoil);
        if (!trainingDummy) hp -= damage;

        // hp가 0 이하 -> Die 애니, Destroy는 애니 끝(OnDieEnd)
        if (hp <= 0)
        {
            isDead = true;
            ConsumePerfectWindow();
            state = EnemyState.Dead;
            FinalHitPoint = swingDirection.sqrMagnitude > .00001f ? bodyCollider.ClosestPoint(hitOrigin) : BodyPosition;
            if (Camera.main is Camera camera)
            {
                Vector3 view = (FinalHitPoint - camera.transform.position).normalized;
                float reach = bodyCollider.bounds.size.magnitude + .1f;
                if (bodyCollider.Raycast(new Ray(FinalHitPoint - view * reach, view), out var surface, 2f * reach))
                    FinalHitPoint = surface.point;
            }
            bodyCollider.enabled = false;   // 무기 판정·퍼펙트 회피·장판 대상에서 빠짐
            agent.enabled = false;          // 시체는 다른 적의 회피 대상에서 빠짐
            Died?.Invoke(this);             // FieldManager 카운트는 즉시
            SetAnim(DieHash);
            DashLog.Log($"EnemyDie {name}");
            return;
        }

        DashLog.Log($"EnemyHit {name} state={state} t={attackProgress:F3} armor={armor} hp={hp}");

        if (damage > 0f && !armor)
        {
            StopAgent();
            state = EnemyState.Hit;
            ResetAnimTriggers();
            animator.Play(HitStateHash, 0, 0f);
        }
    }
}
