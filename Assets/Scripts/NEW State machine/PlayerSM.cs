using UnityEditor;
using UnityEngine;

[SelectionBase]
public class PlayerSM : MonoBehaviour
{
    public static PlayerSM Instance;

    #region Variables

    //component vars
    [Header("References")]
    public PlayerMovementStatsSM MoveStats;
    public Collider2D Coll;
    public Transform VisualsTransform;
    public Transform RespawnPoint;

    public Rigidbody2D RB { get; private set; }
    public Animator Anim { get; private set; }
    public GhostTrail GhostTrail { get; private set; }

    [Header("FX")]
    public GameObject JumpParticles;
    public GameObject SecondJumpParticles;
    public GameObject LandParticles;
    public Transform ParticleSpawnTransform;
    public TrailRenderer TrailRenderer;
    public ParticleSystem SpeedParticles;
    public GameObject DashParticles;
    public ParticleSystem WallSlideParticles;

    [Header("Debug")]
    public bool ShowStateTrailLog = false;
    public bool ShowEnteredStateDebugLog = false;

    //animation vars
    public const string IS_WALKING = "isWalking";
    public const string IS_RUNNING = "isRunning";
    public const string IS_WALL_SLIDING = "isWallSliding";
    public const string IS_DASHING = "isDashing";
    public const string IS_AIR_DASH_FALLING = "isAirDashFalling";
    public const string JUMP = "jump";
    public const string LAND = "land";
    public const string LAND_WITH_NO_ANIMATION = "landExit";
    public const string IS_FALLING = "isFalling";
    public const string SLIDE = "isSliding";

    //state vars
    public PlayerStateMachineSM StateMachine { get; private set; }
    public PlayerIdleStateSM IdleState { get; private set; }
    public PlayerWalkStateSM WalkState { get; private set; }
    public PlayerRunStateSM RunState { get; private set; }
    public PlayerWallSlideStateSM WallSlideState { get; private set; }
    public PlayerDashStateSM DashState { get; private set; }

    //new
    public PlayerJumpAscendingStateSM JumpAscendingState { get; private set; }
    public PlayerJumpCutStateSM JumpCutState { get; private set; }
    public PlayerJumpFastFallStateSM JumpFastFallState { get; private set; }
    public PlayerFallingStateSM FallingState { get; private set; }
    public PlayerWallJumpAscendingStateSM WallJumpAscendingState { get; private set; }
    public PlayerWallJumpCutStateSM WallJumpCutState { get; private set; }
    public PlayerWallJumpFastFallStateSM WallJumpFastFallState { get; private set; }
    public PlayerDashFastFallStateSM DashFastFallState { get; private set; }
    public PlayerDashCancelVerticalStateSM DashCancelVerticalState { get; private set; }
    public PlayerSlideStateSM SlideState { get; private set; }

    //movement vars
    public bool IsFacingRight { get; private set; }
    [HideInInspector] public Vector2 Velocity;

    //jump vars
    public int NumberOfAirJumpsUsed { get; set; }
    //jump buffer vars
    public float JumpBufferTimer { get; set; }
    public enum BufferedJumpType { None, Full, Cut}
    public BufferedJumpType BufferedJumpState { get; set; }
    //coyote time vars
    public float CoyoteTimer { get; private set; }
    //wall jump vars
    public float WallJumpCoyoteTimer { get; set; }
    public int LastWallDirection { get; set; }

    //dash vars
    public bool IsAirDashing { get; set; }
    public float DashOnGroundTimer { get; set; }
    public float DashBufferTimer { get; set; }
    public int NumberOFDashesUsed { get; set; }
    public Vector2 DashDirection { get; set; }
    public float DashCoyoteTimer { get; set; }

    //raycast vars
    public MovementControllerSM Controller { get; private set; }

    //head bump vars
    public float JumpStartY { get; set; }
    public float DashStartY { get; set; }

    //land threshold vars
    private bool _wasGroundedLastFrame;
    private float _fallStartY;
    public float FallStartY => _fallStartY;

    //debug
    //jump debug
    private bool _isTrackingJumpApex;
    private float _peakYPosition;
    //dash Tracking
    private bool _isTrackingDashHeight;
    private float _peakDashY;

    //visual
    private Quaternion _targetRotation = Quaternion.identity;

    //platforms
    public Vector2 StoredPlatformVelocity { get; set; }
    public float PlatformMomentumRetentionTimer { get; set; }

    private VisualInterpolator _visuals;

    //new
    public bool IsInAirborneState => IsJumping || IsFalling || IsFastFalling || IsWallJumping || 
        IsWallJumpFastFalling || IsAirDashing || IsDashFastFalling ||IsWallSliding;

    public bool IsJumping => StateMachine.CurrentState is PlayerJumpAscendingStateSM || StateMachine.CurrentState is PlayerJumpCutStateSM;
    public bool IsJumpApexHanging => StateMachine.CurrentState is PlayerJumpAscendingStateSM && Velocity.y == 0f;
    public bool IsFalling => StateMachine.CurrentState is PlayerFallingStateSM;
    public bool IsFastFalling => StateMachine.CurrentState is PlayerJumpFastFallStateSM;
    public bool IsWallJumping => StateMachine.CurrentState is PlayerWallJumpAscendingStateSM || StateMachine.CurrentState is PlayerWallJumpCutStateSM;
    public bool IsWallJumpFastFalling => StateMachine.CurrentState is PlayerWallJumpFastFallStateSM;
    public bool IsDashing => StateMachine.CurrentState is PlayerDashStateSM;
    public bool IsDashFastFalling => StateMachine.CurrentState is PlayerDashFastFallStateSM;
    public bool IsWallSliding => StateMachine.CurrentState is PlayerWallSlideStateSM;
    public bool IsSliding => StateMachine.CurrentState is PlayerSlideStateSM;

    public bool IsRunning => InputManager.RunIsHeld;
    public bool BumpedHead => Controller.State.IsHittingCeiling;
    public bool IsGrounded => Controller.State.IsGrounded;
    public bool IsTouchingWall => Controller.State.IsAgainstWall;

    #endregion
    private void Awake()
    {
        if (Instance == null) Instance = this;

        Controller = GetComponent<MovementControllerSM>();
        Anim = GetComponentInChildren<Animator>();
        _visuals = GetComponentInChildren<VisualInterpolator>();

        StateMachine = new PlayerStateMachineSM();

        //initialize the individual states here
        IdleState = new PlayerIdleStateSM(this, StateMachine);
        WalkState = new PlayerWalkStateSM(this, StateMachine);
        RunState = new PlayerRunStateSM(this, StateMachine);
        WallSlideState = new PlayerWallSlideStateSM(this, StateMachine);
        DashState = new PlayerDashStateSM(this, StateMachine);

        JumpAscendingState = new PlayerJumpAscendingStateSM(this, StateMachine);
        JumpCutState = new PlayerJumpCutStateSM(this, StateMachine);
        JumpFastFallState = new PlayerJumpFastFallStateSM(this, StateMachine);
        FallingState = new PlayerFallingStateSM(this, StateMachine);
        WallJumpAscendingState = new PlayerWallJumpAscendingStateSM(this, StateMachine);
        WallJumpCutState = new PlayerWallJumpCutStateSM(this, StateMachine);
        WallJumpFastFallState = new PlayerWallJumpFastFallStateSM(this, StateMachine);
        DashCancelVerticalState = new PlayerDashCancelVerticalStateSM(this, StateMachine);
        DashFastFallState = new PlayerDashFastFallStateSM(this, StateMachine);
        SlideState = new PlayerSlideStateSM(this, StateMachine);

        //initialize the direction
        IsFacingRight = true;
    }

    private void OnEnable()
    {
        Controller.OnCrush += HandleCrush;
    }

    private void OnDisable()
    {
        Controller.OnCrush -= HandleCrush;
    }

    private void Start()
    {
        RB = GetComponent<Rigidbody2D>();
        GhostTrail = GetComponent<GhostTrail>();

        WallSlideParticles.gameObject.SetActive(false);

        StateMachine.InitializeDefaultState(IdleState);
    }

    private void Update()
    {
        StateMachine.CurrentState.StateUpdate();
    }

    private void FixedUpdate()
    {
        Controller.PollSensors(Velocity * Time.fixedDeltaTime);
        HandleInputCommands();

        PreventWallStick();
        PreventCeilingStick();
        CalculateRunOffMomentum();

        StateMachine.CurrentState.StateFixedUpdate();

        HandleFallThresholdTracking();
        HandleDebugHeightTracking();

        CalculateTargetRotation();
        ApplyConstantForce();

        ApplyVelocity();

        //alwasy apply queued state changes at the END of fixedupdate
        StateMachine.ApplyQueuedStateChange();

        _visuals.UpdatePhysicsState();
    }

    private void LateUpdate()
    {
        if (MoveStats.MatchVisualsToSlope)
        {
            RotateVisualTarget(Time.deltaTime);
        }
    }

    private void HandleFallThresholdTracking()
    {
        bool isGroundAWall = Controller.State.SlopeAngle >= MoveStats.MinAngleForWallSlide &&
                             Controller.State.SlopeAngle <= MoveStats.MaxAngleForWallSlide;

        bool isValidGround = Controller.State.IsGrounded && !isGroundAWall;

        if (_wasGroundedLastFrame && !isValidGround)
        {
            _fallStartY = RB.position.y;
        }

        _wasGroundedLastFrame = isValidGround;
    }

    public void ApplyVelocity()
    {
        //clamp speed
        if (Controller.IsSliding)
        {
            Velocity.y = Mathf.Clamp(Velocity.y, -MoveStats.SlideSpeed, 50);
        }

        else if (IsDashing)
        {
            Velocity.y = Mathf.Clamp(Velocity.y, -50f, 50f);
        }
        else
        {
            float dynamicFallSpeed = MoveStats.MaxFallSpeed;

            if (PlatformMomentumRetentionTimer > 0f)
            {
                if (StoredPlatformVelocity.y < -dynamicFallSpeed)
                {
                    dynamicFallSpeed = Mathf.Abs(StoredPlatformVelocity.y);
                }
            }

            Velocity.y = Mathf.Clamp(Velocity.y, -dynamicFallSpeed, 100f);
        }

        Controller.Move(Velocity * Time.fixedDeltaTime);
    }

    public void ChangeVerticalVelocity(float changeAmount)
    {
        Velocity.y = changeAmount;
    }

    public void IncrementVerticalVelocity(float incrementAmount)
    {
        Velocity.y += incrementAmount;
    }

    public void ChangeWholeVelocity(Vector2 newVelocity)
    {
        Velocity = newVelocity;
    }

    #region Input Handling

    private void HandleInputCommands()
    {
        while (InputCommandManager.CommandQueue.Count > 0)
        {
            var command = InputCommandManager.CommandQueue.Dequeue();

            //pass input command to state machine, which will then pass it to the current state.
            StateMachine.OnInputCommand(command);

            // Apply any state change requested by the command IMMEDIATELY so the next command in the queue is handled by the NEW state.
            StateMachine.ApplyQueuedStateChange();
        }
    }

    #endregion

    #region Movement

    public void Move(float acceleration, float deceleration, Vector2 moveInput)
    {
        if (!IsDashing)
        {
            float moveSpeed = 0f;
            if (InputManager.RunIsHeld)
            {
                moveSpeed = MoveStats.MaxRunSpeed;
            }
            else { moveSpeed = MoveStats.MaxWalkSpeed; }

            if (Mathf.Abs(moveInput.x) >= MoveStats.MoveThreshold)
            {
                TurnCheck(moveInput);
                float moveDirection = Mathf.Sign(moveInput.x);
                float targetVelocity = moveDirection * moveSpeed;

                float t = Mathf.Clamp01(acceleration * Time.fixedDeltaTime);

                Velocity.x = Mathf.Lerp(Velocity.x, targetVelocity, t);

                if (Mathf.Abs(Velocity.x - targetVelocity) <= 0.01f)
                {
                    Velocity.x = targetVelocity;
                }
            }

            else
            {
                float t = Mathf.Clamp01(deceleration * Time.fixedDeltaTime);

                Velocity.x = Mathf.Lerp(Velocity.x, 0f, t);

                if (Mathf.Abs(Velocity.x) <= 0.01f)
                {
                    Velocity.x = 0f;
                }
            }
        }
    }

    public void TurnCheck(Vector2 moveInput)
    {
        if (IsFacingRight && moveInput.x < 0)
        {
            Turn(false);
        }

        else if (!IsFacingRight && moveInput.x > 0)
        {
            Turn(true);
        }
    }

    private void PreventWallStick()
    {
        if (Controller.IsTouchingWall())
        {
            if ((Velocity.x > 0 && Controller.State.WallDirection == 1) || (Velocity.x < 0 && Controller.State.WallDirection == -1))
            {
                if (Controller.IsStep(Velocity))
                {
                    return;
                }

                Velocity.x = 0f;
            }
        }
    }

    private void PreventCeilingStick()
    {
        if (Controller.BumpedHead())
        {
            if (Velocity.y > 0)
            {
                bool isSlideableCeiling = MoveStats.JumpFollowSlopesWhenHeadTouching && Controller.State.CeilingAngle > 0;

                if (!IsDashing && !isSlideableCeiling)
                {
                    ChangeVerticalVelocity(0f);
                }
            }
        }
    }

    private void CalculateRunOffMomentum()
    {
        if (Controller.IsGrounded() || !Controller.State.WasGroundedLastFrame || IsJumping || IsWallJumping || Controller.PlatformFromLastFrame == null) return;

        if (PlatformMomentumRetentionTimer > 0f)
        {
            Vector2 platformVel = StoredPlatformVelocity;

            float hBoost = platformVel.x * MoveStats.PlatformHorizontalMomentumMultiplier;
            Velocity.x += hBoost;

            if (platformVel.y < 0f)
            {
                Velocity.y += platformVel.y;
            }
            else if (Controller.PlatformFromLastFrame.LaunchVerticallyOnExit)
            {
                float vBoost = platformVel.y * MoveStats.VerticalLaunchMultiplierOnLaunchExit;
                Velocity.y += vBoost;
            }
        }
    }

    private void Turn(bool turnRight)
    {
        IsFacingRight = turnRight;
        int mult = IsFacingRight ? 1 : -1;
        VisualsTransform.localScale = new Vector3(Mathf.Abs(VisualsTransform.localScale.x) * mult, VisualsTransform.localScale.y, VisualsTransform.localScale.z);

        //also rotate the speed particles
        SpeedParticles.transform.localScale = new Vector3(Mathf.Abs(SpeedParticles.transform.localScale.x) * mult, SpeedParticles.transform.localScale.y, SpeedParticles.transform.localScale.z);
    }

    private void CalculateTargetRotation()
    {
        if (!MoveStats.MatchVisualsToSlope) return;

        Vector3 targetNormal = Controller.State.AveragedVisualNormal;
        float signedAngle = Vector2.SignedAngle(Vector2.up, targetNormal);
        float clampedAngle = Mathf.Clamp(signedAngle, -MoveStats.MaxVisualRotationAngle, MoveStats.MaxVisualRotationAngle);
        Quaternion slopeRotation = Quaternion.AngleAxis(clampedAngle, Vector3.forward);

        _targetRotation = slopeRotation;
    }

    private void RotateVisualTarget(float timeStep)
    {
        VisualsTransform.rotation = Quaternion.Slerp(VisualsTransform.rotation, _targetRotation, MoveStats.SlopeRotationSpeed * Time.deltaTime);

        float angleDegrees = VisualsTransform.rotation.eulerAngles.z;
        if (angleDegrees > 180) angleDegrees -= 360;
        float angleRad = Mathf.Abs(angleDegrees * Mathf.Deg2Rad);

        float halfWidth = Coll.bounds.size.x / 2f;
        float halfHeight = Coll.bounds.size.y / 2f;

        float currentDistanceToBottom = (halfWidth * Mathf.Sin(angleRad)) + (halfHeight * Mathf.Cos(angleRad));

        float liftAmount = currentDistanceToBottom - halfHeight;

        _visuals.PivotOffset = new Vector3(0f, -liftAmount, 0f);
    }

    #endregion

    #region Landed

    public bool HasLanded()
    {
        if (Controller.State.IsGrounded)
        {
            bool isGroundAWall = Controller.State.SlopeAngle >= MoveStats.MinAngleForWallSlide && Controller.State.SlopeAngle <= MoveStats.MaxAngleForWallSlide;
            if (isGroundAWall)
            {
                return false;
            }

            if ((IsInAirborneState) && Velocity.y <= 0f)
            {
                StopWallSliding();
                ResetDashes();
                DashLand();
                ReplenishJumps();
                Controller.UpdateSlopeMemory();

                TrailRenderer.emitting = false;

                bool isStable = Controller.State.SlopeAngle <= MoveStats.MaxSlopeAngle;
                bool isWedged = Controller.State.IsAgainstWall;

                if (MoveStats.ResetAirJumpsOnMaxSlopeLand || isStable || isWedged)
                {
                    ReplenishJumps();
                }

                //only play land animations if we fell a certain distance
                float fallDistance = _fallStartY - RB.position.y;
                if (fallDistance >= MoveStats.MinFallDistanceForLand)
                {
                    if (IsDashFastFalling && Controller.State.IsGrounded)
                    {
                        if (!Anim.GetBool(IS_AIR_DASH_FALLING))
                        {
                            Anim.ResetTrigger(JUMP);
                            Anim.SetTrigger(LAND);
                            Anim.SetBool(IS_FALLING, false);
                            return true;
                        }
                    }

                    SpawnJumpParticles(LandParticles);
                    Anim.ResetTrigger(JUMP);
                    Anim.SetTrigger(LAND);
                    Anim.SetBool(IS_FALLING, false);
                }
                else
                {
                    Anim.ResetTrigger(JUMP);
                    Anim.SetTrigger(LAND_WITH_NO_ANIMATION);
                    Anim.SetBool(IS_FALLING, false);
                }

                return true;               
            }

            return false;
        }

        return false;
    }

    #endregion

    #region Constant Force

    public void ApplyConstantForce()
    {
        if (Controller.IsSliding) return;

        if (Controller.State.IsGrounded)
        {
            if (!IsSlideableSlope(Controller.State.SlopeAngle))
            {
                if (Velocity.y <= 0f)
                {
                    ChangeVerticalVelocity(-2f);
                }
            }
        }
    }

    #endregion

    #region Jump
    public bool CanJump()
    {
        bool canJumpOnSlope = MoveStats.CanJumpOnMaxSlopes || Controller.State.SlopeAngle <= MoveStats.MaxSlopeAngle;

        if (!IsJumping && (Controller.State.IsGrounded || CoyoteTimer > 0f) && canJumpOnSlope)
        {
            return true;
        }
        return false;
    }

    public void ConsumeCoyoteTime()
    {
        CoyoteTimer = 0f;
    }
    public void ReplenishJumps()
    {
        NumberOfAirJumpsUsed = 0;
    }

    #endregion

    #region Wall Slide
    public bool ShouldWallSlide()
    {
        bool isTouchingSideWall = Controller.State.IsAgainstWall;
        bool isSideWallAngle = Controller.State.WallAngle >= MoveStats.MinAngleForWallSlide && Controller.State.WallAngle <= MoveStats.MaxAngleForWallSlide;

        if (isTouchingSideWall && !MoveStats.CanWallSlideFacingAwayFromWall)
        {
            int facingDir = IsFacingRight ? 1 : -1;
            if (facingDir != Controller.State.WallDirection)
            {
                isTouchingSideWall = false;
            }
        }

        if (!IsDashing && isTouchingSideWall && isSideWallAngle && !Controller.State.IsGrounded)
        {
            if (Velocity.y < 0f && !IsWallSliding)
            {
                return true;
            }
        }

        return false;
    }

    public bool ShouldStopWallSliding()
    {
        if (IsWallSliding && !Controller.State.IsAgainstWall)
        {
            if (PlatformMomentumRetentionTimer > 0f)
            {
                IncrementVerticalVelocity(StoredPlatformVelocity.y);
                Velocity.x += StoredPlatformVelocity.x;
            }

            return true;
        }

        return false;
    }

    public void StopWallSliding()
    {
        if (IsWallSliding)
        {
            Anim.SetBool(IS_WALL_SLIDING, false);
        }
    }

    #endregion

    #region Wall Jump

    public bool AttemptWallJumpBuffer()
    {
        if (MoveStats.WallJumpInputBufferDistance <= 0f) return false;
        int[] directionsToCheck;

        if (MoveStats.CanWallSlideFacingAwayFromWall)
        {
            directionsToCheck = new int[] { 1, -1 }; 
        }
        else
        {
            directionsToCheck = new int[] { IsFacingRight ? 1 : -1 };
        }

        foreach (int dir in directionsToCheck)
        {
            Vector2 direction = Vector2.right * dir;
            Vector2 origin = Coll.bounds.center;
            Vector2 size = Coll.bounds.size;
            RaycastHit2D hit = Physics2D.BoxCast(origin, size, 0f, direction, MoveStats.WallJumpInputBufferDistance, MoveStats.GroundLayer);

            #region Debug Visualization
            if (MoveStats.DebugShowWallJumpBufferBox)
            {
                float duration = 0.5f;
                float drawDistance = hit ? hit.distance : MoveStats.WallJumpInputBufferDistance;

                bool isValidHit = false;
                if (hit)
                {
                    float angle = Mathf.Round(Vector2.Angle(hit.normal, Vector2.up));
                    if (angle >= MoveStats.MinAngleForWallSlide && angle <= MoveStats.MaxAngleForWallSlide)
                    {
                        isValidHit = true;
                    }
                }

                Color debugColor = isValidHit ? Color.cyan : Color.red;
                DrawDebugBox(origin + (direction * drawDistance), size, debugColor, duration);
                Debug.DrawLine(origin, origin + (direction * drawDistance), debugColor, duration);
            }
            #endregion

            if (hit)
            {
                float wallAngle = Mathf.Round(Vector2.Angle(hit.normal, Vector2.up));
                bool isValidWall = wallAngle >= MoveStats.MinAngleForWallSlide && wallAngle <= MoveStats.MaxAngleForWallSlide;

                if (isValidWall)
                {
                    var platform = hit.collider.GetComponent<IVelocityInheritable>();
                    if (platform != null)
                    {
                        StoredPlatformVelocity = platform.GetVelocity();
                        PlatformMomentumRetentionTimer = MoveStats.PlatformMomentumRetentionTime;
                    }

                    LastWallDirection = -(int)Mathf.Sign(hit.normal.x);
                    //no need to change state here, we do it in the actual Airjump method.-------------------------------------------------
                    //StateMachine.RequestStateChange(WallJumpAscendingState, "wall jump BUFFER");
                    return true; 
                }
            }
        }

        return false; 
    }

    public bool CanStandardWallJump()
    {
        bool isWallAngleValid = Controller.State.WallAngle >= MoveStats.MinAngleForWallSlide && Controller.State.WallAngle <= MoveStats.MaxAngleForWallSlide;

        if (Controller.State.IsAgainstWall && (isWallAngleValid || IsWallSliding) && JumpBufferTimer > 0f)
        {
            return true;
        }

        return false;
    }

    public bool CanPostBufferWallJump()
    {
        //we check for jump buffer timer here as IT is set above zero on an INPUT press.
        if (WallJumpCoyoteTimer > 0f && JumpBufferTimer > 0f)
        {
            return true;
        }

        return false;
    }

    #endregion

    #region Dash
    public void ResetDashes()
    {
        NumberOFDashesUsed = 0;
    }

    public void ResetDashValues()
    {
        DashOnGroundTimer = -0.01f;
        DashDirection = Vector2.zero;

        Anim.SetBool(IS_AIR_DASH_FALLING, false);
    }

    public void DashLand()
    {
        DashOnGroundTimer = -0.01f;
        Anim.SetBool(IS_AIR_DASH_FALLING, false);
    }

    public bool CanDash()
    {
        // Check Grounded OR Coyote Timer
        bool isGroundedOrCoyote = Controller.State.IsGrounded || DashCoyoteTimer > 0f;

        if (isGroundedOrCoyote && DashOnGroundTimer < 0 && !IsDashing)
        {
            return true;
        }
        return false;
    }

    public bool CanAirDash()
    {
        //air dash
        if (!Controller.State.IsGrounded && !IsDashing && NumberOFDashesUsed < MoveStats.NumberOfDashes)
        {
            IsAirDashing = true;

            return true;
        }
        return false;
    }

    #endregion

    #region Timers

    public void JumpTimers()
    {
        JumpBufferTimer -= Time.fixedDeltaTime;

        if (JumpBufferTimer < -Time.fixedDeltaTime)
        {
            BufferedJumpState = BufferedJumpType.None;
        }

        //HANDLE COYOTE TIMER
        HandleCoyoteTimer(Time.fixedDeltaTime);
    }

    private void HandleCoyoteTimer(float timeStep)
    {
        if (Controller.State.IsGrounded && !Controller.IsSliding)
        {
            CoyoteTimer = MoveStats.JumpCoyoteTime;
        }
        else
        {
            CoyoteTimer -= timeStep;
        }
    }

    public void HandleWallJumpDirectionAndPostBufferTimer()
    {
        if (!Controller.State.IsGrounded && Controller.State.IsAgainstWall)
        {
            LastWallDirection = Controller.State.WallDirection;
        }

        WallJumpCoyoteTimer -= Time.fixedDeltaTime;
    }

    public void DashTimers()
    {
        HandleDashOnGroundTimer(Time.fixedDeltaTime);

        DashBufferTimer -= Time.fixedDeltaTime;
    }

    private void HandleDashOnGroundTimer(float timeStep)
    {
        if (Controller.State.IsGrounded && !Controller.IsSliding)
        {
            DashOnGroundTimer -= timeStep;
        }
    }

    public void ManagePlatformMomentumTimer()
    {
        if (Controller.LastKnownPlatform != null)
        {
            StoredPlatformVelocity = Controller.LastKnownPlatform.GetVelocity();
            PlatformMomentumRetentionTimer = MoveStats.PlatformMomentumRetentionTime;
        }
        else
        {
            if (PlatformMomentumRetentionTimer > 0f)
            {
                PlatformMomentumRetentionTimer -= Time.fixedDeltaTime;

                if (PlatformMomentumRetentionTimer <= 0f)
                {
                    StoredPlatformVelocity = Vector2.zero;
                }
            }
        }
    }

    #endregion

    #region FX

    public void SpawnJumpParticles(GameObject particlesToSpawn)
    {
        Instantiate(particlesToSpawn, ParticleSpawnTransform.position, Quaternion.identity);
    }

    #endregion

    #region Crush

    public void HandleCrush()
    {
        Debug.Log("crushed");
        _visuals.ForceTeleport(RespawnPoint.position);
    }

    #endregion

    #region Helper Methods

    public bool IsSlideableSlope(float slopeAngle)
    {
        if (slopeAngle >= MoveStats.MaxSlopeAngle && slopeAngle < MoveStats.MinAngleForWallSlide)
        {
            return true;
        }

        return false;
    }

    public bool IsWalkableSlope(float angle)
    {
        return angle <= MoveStats.MaxSlopeAngle && angle < MoveStats.MinAngleForWallSlide;
    }

    public bool IsWallSlideable(float angle)
    {
        return angle >= MoveStats.MinAngleForWallSlide && angle <= MoveStats.MaxAngleForWallSlide;
    }

    #endregion

    #region Vizualizations

    private void OnDrawGizmos()
    {
        if (MoveStats.ShowWalkJumpArc)
        {
            DrawJumpArc(MoveStats.MaxWalkSpeed, Color.white);
        }

        if (MoveStats.ShowRunJumpArc)
        {
            DrawJumpArc(MoveStats.MaxRunSpeed, Color.red);
        }
    }

    private void DrawJumpArc(float moveSpeed, Color gizmoColor)
    {
        Vector2 startPosition = new Vector2(Coll.bounds.center.x, Coll.bounds.min.y);
        Vector2 previousPosition = startPosition;
        float speed = 0f;
        if (MoveStats.DrawRight)
        {
            speed = moveSpeed;
        }
        else { speed = -moveSpeed; }
        Vector2 velocity = new Vector2(speed, MoveStats.InitialJumpVelocity);

        Gizmos.color = gizmoColor;

        float timeStep = 2 * MoveStats.TimeTillJumpApex / MoveStats.ArcResolution;

        for (int i = 0; i < MoveStats.VisualizationSteps; i++)
        {
            float simulationTime = i * timeStep;
            Vector2 displacement;
            Vector2 drawPoint;
            float downTime = MoveStats.Gravity * MoveStats.GravityOnReleaseMultiplier;

            //ascending
            if (simulationTime < MoveStats.TimeTillJumpApex)
            {
                displacement = velocity * simulationTime + 0.5f * new Vector2(0, MoveStats.Gravity) * simulationTime * simulationTime;
            }

            //apex hang time
            else if (simulationTime < MoveStats.TimeTillJumpApex + MoveStats.ApexHangTime)
            {
                float apexTime = simulationTime - MoveStats.TimeTillJumpApex;
                displacement = velocity * MoveStats.TimeTillJumpApex + 0.5f * new Vector2(0, MoveStats.Gravity) * MoveStats.TimeTillJumpApex * MoveStats.TimeTillJumpApex;
                displacement += new Vector2(speed, 0) * apexTime;
            }

            //descending
            else
            {
                float descendTime = simulationTime - (MoveStats.TimeTillJumpApex + MoveStats.ApexHangTime);
                displacement = velocity * MoveStats.TimeTillJumpApex + 0.5f * new Vector2(0, MoveStats.Gravity) * MoveStats.TimeTillJumpApex * MoveStats.TimeTillJumpApex;
                displacement += new Vector2(speed, 0) * MoveStats.ApexHangTime;

                downTime *= descendTime * descendTime;


                displacement += new Vector2(speed, 0) * descendTime + 0.5f * new Vector2(0, downTime);
            }

            drawPoint = startPosition + displacement;

            if (MoveStats.StopOnCollision)
            {
                RaycastHit2D hit = Physics2D.Raycast(previousPosition, drawPoint - previousPosition, Vector2.Distance(previousPosition, drawPoint), MoveStats.GroundLayer);
                if (hit.collider != null)
                {
                    // If a hit is detected, stop drawing the arc at the hit point
                    Gizmos.DrawLine(previousPosition, hit.point);
                    break;
                }
            }

            Gizmos.DrawLine(previousPosition, drawPoint);
            previousPosition = drawPoint;
        }
    }

    private void DrawDebugBox(Vector2 center, Vector2 size, Color color, float duration)
    {
        // Calculate corners
        Vector2 halfSize = size / 2f;
        Vector2 topLeft = center + new Vector2(-halfSize.x, halfSize.y);
        Vector2 topRight = center + new Vector2(halfSize.x, halfSize.y);
        Vector2 bottomLeft = center + new Vector2(-halfSize.x, -halfSize.y);
        Vector2 bottomRight = center + new Vector2(halfSize.x, -halfSize.y);

        // Draw the 4 sides
        Debug.DrawLine(topLeft, topRight, color, duration);
        Debug.DrawLine(topRight, bottomRight, color, duration);
        Debug.DrawLine(bottomRight, bottomLeft, color, duration);
        Debug.DrawLine(bottomLeft, topLeft, color, duration);
    }

    #endregion

    #region Debug Height Trackers

    private void HandleDebugHeightTracking()
    {
        if (_isTrackingJumpApex)
        {
            if (RB.position.y > _peakYPosition)
            {
                _peakYPosition = RB.position.y;
            }

            if (Velocity.y <= 0)
            {
                StopJumpTracking("Apex Reached");
            }
        }

        if (RB.position.y > _peakDashY)
        {
            _peakDashY = RB.position.y;
        }
    }

    public void StartJumpTracking()
    {
        if (!MoveStats.TrackJumpHeight) return;

        _isTrackingJumpApex = true;
        _peakYPosition = JumpStartY;
    }

    public void StopJumpTracking(string reason)
    {
        if (!_isTrackingJumpApex) return;

        _isTrackingJumpApex = false;
        float finalJumpHeight = _peakYPosition - JumpStartY;
        Debug.Log($"[Jump Debugger] {reason}! Max height was: {finalJumpHeight} units.");
    }

    public void StartDashTracking()
    {
        if (!MoveStats.TrackDashHeight) return;

        _isTrackingDashHeight = true;
        _peakDashY = DashStartY;
    }

    public void StopDashTracking(string reason)
    {
        if (!_isTrackingDashHeight) return;

        _isTrackingDashHeight = false;
        float finalDashHeight = _peakDashY - DashStartY;
        Debug.Log($"[Dash Debugger] {reason}! Max dash height: {finalDashHeight} units.");
    }

    public void DisplayCurrentDashHeight()
    {
        float finalDashHeight = _peakDashY - DashStartY;
        Debug.Log($"[Dash Debugger]! Max dash height: {finalDashHeight} units.");
    }

    #endregion

}

#region Custom Inspector

#if UNITY_EDITOR
[CustomEditor(typeof(PlayerSM))]
public class PlayerKNewEditor : Editor
{
    private bool _showDebuginfo = false;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        serializedObject.Update();

        PlayerSM player = (PlayerSM)target;

        _showDebuginfo = EditorGUILayout.BeginFoldoutHeaderGroup(_showDebuginfo, "Debug Info");
        if (_showDebuginfo)
        {
            EditorGUILayout.Space();
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Velocity:", player.Velocity.ToString(), EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Current State:", player.StateMachine?.CurrentState?.GetType().Name ?? "None", EditorStyles.boldLabel);
            EditorGUILayout.EndVertical();
        }
        EditorGUILayout.EndFoldoutHeaderGroup();

        serializedObject.ApplyModifiedProperties();
    }
}
#endif

#endregion



