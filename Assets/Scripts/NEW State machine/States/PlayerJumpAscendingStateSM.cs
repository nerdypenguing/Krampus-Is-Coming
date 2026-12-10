using UnityEditor;
using UnityEngine;
using static PlayerSM;

public class PlayerJumpAscendingStateSM : PlayerStateSM
{
    private float _apexPoint;
    private float _timePastApexThreshold;
    private bool _isPastApexThreshold;

    public PlayerJumpAscendingStateSM(PlayerSM player, PlayerStateMachineSM stateMachine) : base(player, stateMachine)
    {
    }

    public override void StateEnter()
    {
        base.StateEnter();

        _player.Anim.ResetTrigger(PlayerSM.LAND);
        _player.Anim.ResetTrigger(PlayerSM.LAND_WITH_NO_ANIMATION);

        _isPastApexThreshold = false;
        _timePastApexThreshold = 0f;

        InitiateJump();

        if (_player.BufferedJumpState == BufferedJumpType.Cut)
        {
            _playerStateMachine.RequestStateChange(_player.JumpCutState, "Buffered jump cut");
        }

        _player.BufferedJumpState = BufferedJumpType.None;
    }

    public override void StateExit()
    {
        base.StateExit();
    }

    public override void StateFixedUpdate()
    {
        base.StateFixedUpdate();

        TransitionChecks();

        JumpAscendingPhysics();

        _player.Move(_moveStats.AirAcceleration, _moveStats.AirDeceleration, InputManager.Movement);
    }

    public override void StateUpdate()
    {
        base.StateUpdate();
    }

    private void InitiateJump()
    {
         _player.ConsumeCoyoteTime();

        _player.ChangeVerticalVelocity(_moveStats.InitialJumpVelocity);

        _player.Anim.SetTrigger(PlayerSM.JUMP);
        _player.Anim.ResetTrigger(PlayerSM.LAND);
        if (!_player.TrailRenderer.emitting)
        {
            _player.TrailRenderer.emitting = true;
        }
        _player.Anim.SetBool(PlayerSM.IS_AIR_DASH_FALLING, false);

        _player.JumpStartY = _player.RB.position.y;
        _player.StartJumpTracking();

        if (_moveStats.InheritPlatformMomentum && _player.PlatformMomentumRetentionTimer > 0f)
        {
            Vector2 platformVel = _player.StoredPlatformVelocity;

            float hBoost = platformVel.x * _moveStats.PlatformHorizontalMomentumMultiplier;
            float vBoost = platformVel.y * _moveStats.PlatformVerticalMomentumMultiplier;

            vBoost = Mathf.Clamp(vBoost, 0f, _moveStats.MaxVerticalBoost);

            _player.Velocity.x += hBoost;
            _player.IncrementVerticalVelocity(vBoost);
        }
    }

    private void JumpAscendingPhysics()
    {         
        if (_player.Velocity.y >= 0f)
        {
            //APEX CONTROLS
            _apexPoint = Mathf.InverseLerp(_moveStats.InitialJumpVelocity, 0f, _player.Velocity.y);

            if (_apexPoint > _moveStats.ApexThreshold)
            {
                if (!_isPastApexThreshold)
                {
                    _isPastApexThreshold = true;
                    _timePastApexThreshold = 0f;
                }

                if (_isPastApexThreshold)
                {
                    _timePastApexThreshold += Time.fixedDeltaTime;
                    if (_timePastApexThreshold < _moveStats.ApexHangTime)
                    {
                        _player.ChangeVerticalVelocity(0f);
                    }
                    else
                    {
                        //start moving downward
                        _player.ChangeVerticalVelocity(-0.01f);
                    }
                }
            }
            else
            {
                if (_isPastApexThreshold) _isPastApexThreshold = false;
                _player.IncrementVerticalVelocity(_moveStats.Gravity * Time.fixedDeltaTime);
            }
        }

        else
        {
            //moving to fast fall here is a deliberate CHOICE. you could also go to the regular Fall State for a slightly less heavy feeling jump
            _player.StateMachine.RequestStateChange(_player.JumpFastFallState);
            return;
        }
    }

    public override void OnInputCommand(InputCommand command)
    {
        if (command.Type == CommandType.JumpReleased && _player.Velocity.y > 0)
        {
            _playerStateMachine.RequestStateChange(_player.JumpCutState, "JumpReleased during Jump Ascent");
            return; 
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
}
