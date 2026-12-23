
using Unity.Multiplayer.Center.Common;
using UnityEngine;
using UnityEngine.InputSystem;

public class MikuMovement : MonoBehaviour
{
    [Header("Component")]
    [SerializeField] public GameObject cinemachindCameraTarget;
    [SerializeField] private CharacterController controller;
    [SerializeField] private GameObject mainCamera;


    #region Camera Rotationa
    private float lookSensitivity = 0.05f;

    private bool lockCameraPosition = false;

    private const float threshold = 0.01f;
    
    private float cinemachineTargetYaw;
    private float cinemachineTargetPitch;
    private float topClamp = 70f;
    private float bottomClamp = -30f;

    #endregion 

    #region Move
    private float speed;
    private float speedChangerate = 10f; // 속도내기 <-> 감소하기 사이 비율

    private float moveSpeed = 2f;
    public float GetLocomotionBlend(bool allowRun)
    {
        if (!controller.isGrounded) return 0f;
        float horizontalSpeed = Vector3.ProjectOnPlane(controller.velocity, Vector3.up).magnitude;
        float walk = Mathf.Clamp01(horizontalSpeed / moveSpeed);
        return allowRun ? walk + Mathf.InverseLerp(moveSpeed, sprintSpeed, horizontalSpeed) : walk;
    }
    private float sprintSpeed = 5.3f;

    private static readonly int PivotState = Animator.StringToHash("Base Layer.Running Turn 180");
    private float pivotStartYaw;
    private float pivotAngle;
    private Vector3 pivotEntryVelocity;
    private Vector2 sprintHeading;
    private float headingTime = float.NegativeInfinity;
    private const float DirectionChangeWindow = .14f;
    private const float PivotThreshold = 75f;

    private float targetRotation = 0.0f;
    private float rotationVelocity;
    private float rotationSmothTime = 0.12f;  // 캐릭터 회전 속도
    #endregion

    #region Jump
    private float jumpHeight = 1.2f;   // 점프 높이
    private float gravity = -15f;       // 중력값

    private float jumpTimeOut = 0.50f;  // 점프 - 점프 쿨타임 
    private float falltimeOut = 0.15f; 
    // 땅에서 떨어진 후 "낙하 애니메이션 켤 유예시간 , x만큼 떠있어야 공중에 뜬것 < 이라는 판정시간 

    private float jumpTimeoutDelta;
    private float fallTimeoutDelta;

    private float verticalVelocity;
    private float terminalVelocity = 53.0f;

    #endregion

    #region Grounded
    private bool grounded = true;   // 땅에 있는지 여부
    private float grounrdedOffset = -0.14f;
    private float groundedRadious = 0.28f;
    public LayerMask groundLayer;   // 캐릭터가 땅으로 인식하는 레이어
    #endregion


    [Header("Foot IK")]
    [SerializeField] private LayerMask footSurfaceLayers = Physics.DefaultRaycastLayers;
    [SerializeField, Range(0f, 1f)] private float footIKWeight = 1f;
    [SerializeField, Min(.01f)] private float maxFootAdjustment = .12f;
    private readonly RaycastHit[] footHits = new RaycastHit[16];
    private Animator footAnimator;
    private MikuCharacter character;
    private static readonly int IdleWalkState = Animator.StringToHash("Base Layer.Idle_2");

    private void OnAnimatorIK(int layerIndex)
    {
        if (layerIndex != 0 || !footAnimator || !footAnimator.isHuman) return;
        bool walking = character && character.IsLocomotion && controller && controller.isGrounded
            && footAnimator.GetCurrentAnimatorStateInfo(0).fullPathHash == IdleWalkState
            && !footAnimator.IsInTransition(0);
        PlaceFoot(AvatarIKGoal.LeftFoot, footAnimator.leftFeetBottomHeight, walking);
        PlaceFoot(AvatarIKGoal.RightFoot, footAnimator.rightFeetBottomHeight, walking);
    }

    private void PlaceFoot(AvatarIKGoal goal, float soleHeight, bool walking)
    {
        footAnimator.SetIKPositionWeight(goal, 0f);
        footAnimator.SetIKRotationWeight(goal, 0f);
        if (!walking || footIKWeight <= 0f) return;

        Vector3 ankle = footAnimator.GetIKPosition(goal);
        float floor = controller.bounds.min.y;
        float lift = Mathf.Max(0f, ankle.y - soleHeight - floor);
        // Let the animated swing foot clear the floor while the planted foot follows it.
        float weight = footIKWeight * (1f - Mathf.SmoothStep(0f, 1f, lift / maxFootAdjustment));
        if (weight <= 0f) return;

        Vector3 origin = new Vector3(ankle.x, floor + maxFootAdjustment + .02f, ankle.z);
        int count = Physics.RaycastNonAlloc(origin, Vector3.down, footHits,
            maxFootAdjustment * 2f + .04f, footSurfaceLayers, QueryTriggerInteraction.Ignore);
        int best = -1;
        float nearest = float.PositiveInfinity;
        float minNormalY = Mathf.Cos(controller.slopeLimit * Mathf.Deg2Rad);
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = footHits[i];
            if (hit.distance >= nearest || hit.normal.y < minNormalY || hit.collider.transform.IsChildOf(transform)) continue;
            nearest = hit.distance;
            best = i;
        }
        if (best < 0) return;

        RaycastHit surface = footHits[best];
        Quaternion animatedRotation = footAnimator.GetIKRotation(goal);
        Vector3 target = ankle;
        target.y += Mathf.Clamp(surface.point.y + soleHeight - ankle.y, -maxFootAdjustment, maxFootAdjustment);
        footAnimator.SetIKPosition(goal, target);
        footAnimator.SetIKRotation(goal, Quaternion.FromToRotation(animatedRotation * Vector3.up, surface.normal) * animatedRotation);
        footAnimator.SetIKPositionWeight(goal, weight);
        footAnimator.SetIKRotationWeight(goal, weight);
    }

    private void Awake()
    {
        footAnimator = GetComponent<Animator>();
        character = GetComponent<MikuCharacter>();
        mainCamera = GameObject.FindGameObjectWithTag("MainCamera");
    }

    private void Start()
    {
        // 커서 잠금 
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        controller = GetComponent<CharacterController>();

        // 점프 타임아웃 세팅 
        jumpTimeoutDelta = jumpTimeOut;
        fallTimeoutDelta = falltimeOut;
    }

    public void Tick(bool jumpInput, bool sprintInput , Vector2 moveInput) 
    {
        JumpAndGravity(jumpInput);
        GroundedCheck();
        if (moveInput != Vector2.zero)
            targetRotation = Mathf.Atan2(moveInput.x, moveInput.y) * Mathf.Rad2Deg + mainCamera.transform.eulerAngles.y;

        bool transitioning = footAnimator.IsInTransition(0);
        var state = transitioning ? footAnimator.GetNextAnimatorStateInfo(0) : footAnimator.GetCurrentAnimatorStateInfo(0);
        if (state.fullPathHash == PivotState)
        {
            float progress = Mathf.Clamp01(state.normalizedTime);
            float turn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.12f, .78f, progress));
            transform.rotation = Quaternion.Euler(0f, pivotStartYaw + pivotAngle * turn, 0f);
            Vector3 velocity = pivotEntryVelocity * (1f - Mathf.InverseLerp(0f, .28f, progress));
            if (moveInput != Vector2.zero)
                velocity += transform.forward * ((sprintInput ? sprintSpeed : moveSpeed) * Mathf.InverseLerp(.68f, 1f, progress));
            controller.Move((velocity + Vector3.up * verticalVelocity) * Time.deltaTime);
            if (progress >= .97f || jumpInput)
                footAnimator.CrossFadeInFixedTime(IdleWalkState, .06f, 0);
            return;
        }

        if (!transitioning && state.fullPathHash == IdleWalkState && controller.isGrounded &&
            !jumpInput && sprintInput)
        {
            Vector3 velocity = Vector3.ProjectOnPlane(controller.velocity, Vector3.up);
            bool recentHeading = Time.time - headingTime <= DirectionChangeWindow;
            if (moveInput != Vector2.zero)
            {
                // Compare camera-relative inputs so the same turn works on every axis.
                // Keep the reference briefly while keys overlap during a direction change.
                if (recentHeading && Vector2.Angle(sprintHeading, moveInput) >= PivotThreshold)
                {
                    pivotStartYaw = transform.eulerAngles.y;
                    pivotAngle = Mathf.DeltaAngle(pivotStartYaw, targetRotation);
                    pivotEntryVelocity = velocity;
                    headingTime = float.NegativeInfinity;
                    rotationVelocity = 0f;
                    footAnimator.CrossFadeInFixedTime(PivotState, .06f, 0, 0f);
                    controller.Move((velocity + Vector3.up * verticalVelocity) * Time.deltaTime);
                    return;
                }
                if (velocity.magnitude >= sprintSpeed * .7f && (!recentHeading || sprintHeading == moveInput))
                {
                    sprintHeading = moveInput;
                    headingTime = Time.time;
                }
            }
        }
        else headingTime = float.NegativeInfinity;
        Move(sprintInput, moveInput);
    }

    public void CameraTick(Vector2 lookInput) 
    {
        CameraRotation(lookInput);
    }

    public void MoveRaw(Vector3 delta) => controller.Move(delta);

    // 순간이동: CharacterController가 켜져 있으면 위치 변경이 무시될 수 있어 껐다 켬
    public void Teleport(Vector3 position, Quaternion rotation)
    {
        controller.enabled = false;
        controller.transform.SetPositionAndRotation(position, rotation);
        controller.enabled = true;

        // 카메라를 캐릭터 방향으로
        cinemachineTargetYaw = rotation.eulerAngles.y;
        cinemachineTargetPitch = 0f;
        verticalVelocity = 0f;
    }

    private void JumpAndGravity(bool jumpInput)
    {
        if (grounded)
        {
            // reset the fall timeout timer
            fallTimeoutDelta = falltimeOut;

            // ##TODO: 애니메이터 업데이트

            // stop our velocity dropping infinitely when grounded
            if (verticalVelocity < 0.0f)
            {
                verticalVelocity = -2f;
            }

            // Jump
            if (jumpInput&& jumpTimeoutDelta <= 0.0f)
            {
                // H * -2 * G : 등가속도 운동 공식 
                // 대충 jumpHeight만큼 뛰게 됨 . 
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

                // ##TODO:점프 애니메이션
            }

            // jump timeout
            if (jumpTimeoutDelta >= 0.0f)
            {
                jumpTimeoutDelta -= Time.deltaTime;
            }
        }
        else
        {
            // reset the jump timeout timer
            jumpTimeoutDelta = jumpTimeOut;

            // fall timeout
            if (fallTimeoutDelta >= 0.0f)
            {
                fallTimeoutDelta -= Time.deltaTime;
            }
            else
            {
                // ##TODO: 떨어지는 애니메이션
            }

            // 끝나면 false로
            jumpInput = false;
        }

        // apply gravity over time if under terminal (multiply by delta time twice to linearly speed up over time)
        if (verticalVelocity < terminalVelocity)
        {
            verticalVelocity += gravity * Time.deltaTime;
        }
    }

    private void GroundedCheck() 
    {
        Vector3 spherePosition = new Vector3(transform.position.x, transform.position.y - grounrdedOffset,
            transform.position.z);
        grounded = Physics.CheckSphere(spherePosition, groundedRadious, groundLayer,
            QueryTriggerInteraction.Ignore);

        // ##TODO: 땅에 착지하는 애니메이션
    }

    private void Move(bool sprintInput, Vector2 moveInput ) 
    {
        // 1. 목표 속도 정하기
        float targetSpeed = sprintInput ? sprintSpeed : moveSpeed;

        if (moveInput == Vector2.zero) targetSpeed = 0.0f;

        // 2. 실제 속도를 목표 속도에 부드럽게 
        // 직전 프레임에 얼마나 움직였는지(속도만)
        float currentHorizontalSpeed
            = new Vector3(controller.velocity.x,
            0.0f,
            controller.velocity.z).magnitude;

        float speedOffset = 0.1f;

        if (currentHorizontalSpeed < targetSpeed - speedOffset ||
            currentHorizontalSpeed > targetSpeed + speedOffset)
        {
            // 아직 멀었으면 -> 부드럽게 이동 
            // Lerp : 현재값과 목표값을 비율로 좁힘

            speed = Mathf.Lerp(currentHorizontalSpeed, targetSpeed,
                Time.deltaTime * speedChangerate);
        }
        else 
        {
            // 가까우면 > 속도 딱 맞추기
            speed = targetSpeed;
        }

        //애니메이션 blend
        // animationBlend = Mathf.Lerp(animationBlend, targetSpeed, Time.deltaTime * speedChangerate);
        // if(animationBlend < 0.01f) animationBlend = 0.0f;

        // 3. 캐릭터 회전 

        // 움직이고 있으면 
        if (moveInput != Vector2.zero) 
        {
            // 입력 방향 각도 + 카메라가 보는 각도 

            float rotation = Mathf.SmoothDampAngle(transform.eulerAngles.y, 
                targetRotation, ref rotationVelocity, rotationSmothTime);

            transform.rotation = Quaternion.Euler(0, rotation, 0);
        }

        Vector3 targetDirection = Quaternion.Euler(0, targetRotation, 0) * Vector3.forward;

        // 플레이어 움직임 
        controller.Move( targetDirection.normalized * (speed * Time.deltaTime) +
            new Vector3(0f, verticalVelocity, 0) * Time.deltaTime);
    
        // 애니메이션 실행 
    }

    private void CameraRotation(Vector2 lookInput) 
    {
        // 마우스 미세 떨림 검사
        // && 연출 중 조작 막을 플래그
        if (lookInput.sqrMagnitude >= threshold
            && !lockCameraPosition) 
        {
            cinemachineTargetYaw += lookInput.x * lookSensitivity;
            cinemachineTargetPitch += lookInput.y * lookSensitivity;
        }

        // Yaw : 좌우 ( 각도 제한 없음)
        cinemachineTargetYaw = ClampAngle(cinemachineTargetYaw, float.MinValue, float.MaxValue);
        // Pitch : 상하 ( -30 ~ 70사이 )
        cinemachineTargetPitch = ClampAngle(cinemachineTargetPitch, bottomClamp, topClamp);

        // 회전 적용
        cinemachindCameraTarget.transform.rotation = Quaternion.Euler(cinemachineTargetPitch,
            cinemachineTargetYaw , 0);
    }

    private float ClampAngle(float lfAngle, float lfMin, float lfMax) 
    {
        // 각도를 -360 ~ 360사이로 돌림
        if(lfAngle < -360f) lfAngle += 360f;
        if (lfAngle > 360f) lfAngle -= 360;
        return Mathf.Clamp(lfAngle, lfMin, lfMax);
    }
}
