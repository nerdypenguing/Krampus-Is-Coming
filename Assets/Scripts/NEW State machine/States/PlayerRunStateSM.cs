using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerRunStateSM : PlayerStateSM
{
    public PlayerRunStateSM(PlayerSM player, PlayerStateMachineSM stateMachine) : base(player, stateMachine)
    {
    }

    public override void StateEnter()
    {
        base.StateEnter();

        CheckForAndApplyJumpBuffer();
        CheckForAndApplyDashBuffer();

        //_player.Anim.SetBool(PlayerKNew.IS_WALKING, true);
        _player.Anim.SetBool(PlayerSM.IS_RUNNING, true);
    }

    public override void StateExit()
    {
        base.StateExit();

        if (_player.SpeedParticles.isPlaying)
        {
            _player.SpeedParticles.Stop();
        }

        _player.Anim.SetBool(PlayerSM.IS_RUNNING, false);
    }

    public override void StateUpdate()
    {
        base.StateUpdate();
    }

    public override void StateFixedUpdate()
    {
        base.StateFixedUpdate();

        TransitionChecks();
        HandleSpeedParticles();

        _player.Move(_moveStats.GroundAcceleration, _moveStats.GroundDeceleration, InputManager.Movement);
    }

    public override void OnInputCommand(InputCommand command)
    {
        GroundedInputCommands(command);
    }

    private void TransitionChecks()
    {
        if (Slide()) return;
        if (!_player.IsGrounded)
        {
            _playerStateMachine.RequestStateChange(_player.FallingState, "not grounded anymore");
            return;
        }

        if (Mathf.Abs(InputManager.Movement.x) < _moveStats.MoveThreshold)
        {
            //_player.Anim.SetBool(PlayerKNew.IS_WALKING, false);
            //_player.Anim.SetBool(PlayerKNew.IS_RUNNING, false);

            _player.StateMachine.RequestStateChange(_player.IdleState, "no movement input");
            return;
        }

        else if (Mathf.Abs(InputManager.Movement.x) > _moveStats.MoveThreshold && !InputManager.RunIsHeld)
        {
            //_player.Anim.SetBool(PlayerKNew.IS_RUNNING, false);

            _player.StateMachine.RequestStateChange(_player.WalkState, "no run input");
            return;
        }
    }

    private void HandleSpeedParticles()
    {
        if (Mathf.Abs(_player.Velocity.x) >= _player.MoveStats.MaxRunSpeed - 2f)
        {
            if (!_player.SpeedParticles.isPlaying)
            {
                _player.SpeedParticles.Play();
            }
        }

        else
        {
            if (_player.SpeedParticles.isPlaying)
            {
                _player.SpeedParticles.Stop();
            }
        }
    }
}
