using UnityEngine;
using UnityEngine.InputSystem.XR;

public class PlayerWallJumpAscendingStateSM : PlayerStateSM
{
    private float _wallJumpApexPoint;
    private float _timePastWallJumpApexThreshold;
    private bool _isPastWallJumpApexThreshold;

    public PlayerWallJumpAscendingStateSM(PlayerSM player, PlayerStateMachineSM stateMachine) : base(player, stateMachine)
    {
    }

    public override void StateEnter()
    {
        base.StateEnter();

        InitiateWallJump();
    }

    public override void StateExit()
    {
        base.StateExit();
    }

    public override void StateFixedUpdate()
    {
        base.StateFixedUpdate();

        TransitionChecks();

        WallJumpAscendingPhysics();

        _player.Move(_moveStats.WallJumpMoveAcceleration, _moveStats.WallJumpMoveDeceleration, InputManager.Movement);
    }

    public override void StateUpdate()
    {
        base.StateUpdate();
    }

    public override void OnInputCommand(InputCommand command)
    {
        if (command.Type == CommandType.JumpReleased)
        {
            _playerStateMachine.RequestStateChange(_player.WallJumpCutState, "JumpReleased during Wall Jump");
            return; // Exit early
        }

        AirborneInputCommands(command);
    }

    private void TransitionChecks()
    {
        if (HitHead()) return;
        if (WallJump()) return;
        if (AirJump()) return;
        if (Dash()) return;
    }

    private void InitiateWallJump()
    {
        _player.StopWallSliding();
        _player.ChangeVerticalVelocity(_moveStats.InitialWallJumpVelocity);

        float calculatedBaseX = Mathf.Abs(_moveStats.WallJumpDirection.x) * -_player.LastWallDirection;
        _player.Velocity.x = calculatedBaseX;

        //FX
        _player.Anim.SetTrigger("jump");
        _player.Anim.ResetTrigger("land");
        _player.TrailRenderer.emitting = true;

        //debug tracking
        _player.JumpStartY = _player.RB.position.y;
        _player.StartJumpTracking();

        //replenish air jumps
        _player.ReplenishJumps();

        if (_moveStats.InheritPlatformMomentum && _player.PlatformMomentumRetentionTimer > 0f)
        {
            Vector2 platformVel = _player.StoredPlatformVelocity;

            float hBoost = platformVel.x * _moveStats.PlatformHorizontalMomentumMultiplier;
            float vBoost = platformVel.y * _moveStats.PlatformVerticalMomentumMultiplier;

            vBoost = Mathf.Clamp(vBoost, 0f, _moveStats.MaxVerticalBoost);

            if (Mathf.Sign(hBoost) != Mathf.Sign(calculatedBaseX) && Mathf.Abs(hBoost) > 0.01f)
            {
                hBoost = 0f;
            }

            _player.Velocity.x += hBoost;
            _player.IncrementVerticalVelocity(vBoost);
        }
    }

    public void WallJumpAscendingPhysics()
    {
        //GRAVITY IN ASCENDING
        if (_player.Velocity.y >= 0f)
        {
            //APEX CONTROLS
            _wallJumpApexPoint = Mathf.InverseLerp(_moveStats.InitialWallJumpVelocity, 0f, _player.Velocity.y);

            if (_wallJumpApexPoint > _moveStats.ApexThreshold)
            {
                if (!_isPastWallJumpApexThreshold)
                {
                    _isPastWallJumpApexThreshold = true;
                    _timePastWallJumpApexThreshold = 0f;
                }

                if (_isPastWallJumpApexThreshold)
                {
                    _timePastWallJumpApexThreshold += Time.fixedDeltaTime;
                    if (_timePastWallJumpApexThreshold < _moveStats.ApexHangTime)
                    {
                        _player.ChangeVerticalVelocity(0f);
                    }
                    else
                    {
                        _player.ChangeVerticalVelocity(-0.01f);
                    }
                }
            }
            else
            {
                if (_isPastWallJumpApexThreshold) _isPastWallJumpApexThreshold = false;
                _player.IncrementVerticalVelocity(_moveStats.WallJumpGravity * Time.fixedDeltaTime);
            }
        }

        else
        {
            //moving to fast flal here is a deliberate CHOICE. You could also go to the regular fall state for a slightly less heavy feeling jump
            _playerStateMachine.RequestStateChange(_player.WallJumpFastFallState);
            return;
        }
    }
}
