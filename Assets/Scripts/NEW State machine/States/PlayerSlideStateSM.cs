using UnityEngine;

public class PlayerSlideStateSM : PlayerStateSM
{
    public PlayerSlideStateSM(PlayerSM player, PlayerStateMachineSM stateMachine) : base(player, stateMachine)
    {
    }

    public override void OnInputCommand(InputCommand command)
    {
        if (command.Type == CommandType.JumpPressed && CanGroundOrCoyoteJump())
        {
            _player.JumpBufferTimer = 0f;
            _player.SpawnJumpParticles(_player.JumpParticles);
            _playerStateMachine.RequestStateChange(_player.JumpAscendingState, "Ground Jump from Slide");
            return; 
        }

        AirborneInputCommands(command);
    }

    public override void StateEnter()
    {
        base.StateEnter();

        _player.Anim.SetBool(PlayerSM.SLIDE, true);
    }

    public override void StateExit()
    {
        base.StateExit();
        _player.Anim.SetBool(PlayerSM.SLIDE, false);
    }

    public override void StateFixedUpdate()
    {
        base.StateFixedUpdate();

        TransitionChecks();

        HandleSlide();

        _player.Move(_moveStats.GroundAcceleration, _moveStats.GroundDeceleration, InputManager.Movement);
    }

    public override void StateUpdate()
    {
        base.StateUpdate();
    }

    private void HandleSlide()
    {
        _player.IncrementVerticalVelocity(_moveStats.Gravity * Time.fixedDeltaTime);
    }

    private void TransitionChecks()
    {
        if (!_player.Controller.IsSliding)
        {
            if (_player.IsGrounded)
            {
                if (Mathf.Abs(InputManager.Movement.x) > _moveStats.MoveThreshold)
                {
                    if (InputManager.RunIsHeld)
                    {
                        _player.StateMachine.RequestStateChange(_player.RunState, "no longer sliding and hit the ground running");
                        return;
                    }
                    else
                    {
                        _player.StateMachine.RequestStateChange(_player.WalkState, "no longer sliding and hit the ground walking");
                        return;
                    }
                }
                else
                {
                    _player.StateMachine.RequestStateChange(_player.IdleState, "no longer sliding, no movement input");
                    return;
                }
            }

            _player.StateMachine.RequestStateChange(_player.FallingState, "no longer sliding, and no longer grounded");
            return;
        }

        if (AirJump()) return;

        if (!_player.IsGrounded && !_player.IsTouchingWall)
        {
            _playerStateMachine.RequestStateChange(_player.FallingState, "No longer grounded");
            return;
        }

        bool isSlideAngle = _player.Controller.State.SlopeAngle > _moveStats.MaxSlopeAngle &&
                            _player.Controller.State.SlopeAngle < _moveStats.MinAngleForWallSlide;

        //if the angle is NO LONGER slideable, we transition out.
        if (!isSlideAngle)
        {

            if (_player.ShouldWallSlide())
            {
                _playerStateMachine.RequestStateChange(_player.WallSlideState, "Slid onto a wall slide");
                return;
            }

            if (Mathf.Abs(InputManager.Movement.x) > _moveStats.MoveThreshold)
            {
                if (InputManager.RunIsHeld)
                {
                    _player.StateMachine.RequestStateChange(_player.RunState, "Slid onto runnable slope with input");
                    return;
                }
                else
                {
                    _player.StateMachine.RequestStateChange(_player.WalkState, "Slid onto walkable slope with input");
                    return;
                }
            }

            _player.StateMachine.RequestStateChange(_player.IdleState, "Slid onto walkable ground");
            return;
        }
    }
}
