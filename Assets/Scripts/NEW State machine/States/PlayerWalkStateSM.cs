using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerWalkStateSM : PlayerStateSM
{
    public PlayerWalkStateSM(PlayerSM player, PlayerStateMachineSM stateMachine) : base(player, stateMachine)
    {
    }

    public override void StateEnter()
    {
        base.StateEnter();

        CheckForAndApplyJumpBuffer();
        CheckForAndApplyDashBuffer();

        _player.Anim.SetBool(PlayerSM.IS_WALKING, true);
    }

    public override void StateExit()
    {
        base.StateExit();

        _player.Anim.SetBool(PlayerSM.IS_WALKING, false);
    }

    public override void StateUpdate()
    {
        base.StateUpdate();
    }

    public override void StateFixedUpdate()
    {
        base.StateFixedUpdate();

        TransitionChecks();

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

        if (Mathf.Abs(InputManager.Movement.x) > _moveStats.MoveThreshold && InputManager.RunIsHeld)
        {
            _player.StateMachine.RequestStateChange(_player.RunState, "run input");
            return;
        }

        else if (Mathf.Abs(InputManager.Movement.x) < _moveStats.MoveThreshold)
        {
            _player.StateMachine.RequestStateChange(_player.IdleState, "no movement input");
            return;
        }
    }
}
