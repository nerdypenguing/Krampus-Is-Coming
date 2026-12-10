using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerIdleStateSM : PlayerStateSM
{

    public PlayerIdleStateSM(PlayerSM player, PlayerStateMachineSM stateMachine) : base(player, stateMachine)
    {
    }

    public override void StateEnter()
    {
        base.StateEnter();

        CheckForAndApplyJumpBuffer();
        CheckForAndApplyDashBuffer();

        //_player.Anim.SetBool(PlayerKNew.IS_WALKING, false);
        //_player.Anim.SetBool(PlayerKNew.IS_RUNNING, false);
        _player.TrailRenderer.emitting = false;
    }

    public override void StateUpdate()
    {
        base.StateUpdate();
    }

    public override void StateFixedUpdate()
    {
        base.StateFixedUpdate();

        TransitionChecks();

        //this gets called here for deceleration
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
            _playerStateMachine.RequestStateChange(_player.FallingState, "No longer grounded");
            return;
        }

        if (Mathf.Abs(InputManager.Movement.x) > _moveStats.MoveThreshold && !InputManager.RunIsHeld)
        {
            _player.StateMachine.RequestStateChange(_player.WalkState, "movement");
            return;
        }

        else if (Mathf.Abs(InputManager.Movement.x) > _moveStats.MoveThreshold && InputManager.RunIsHeld)
        {
            _player.StateMachine.RequestStateChange(_player.RunState, "movement with run button held");
            return;
        }     
    }
}
