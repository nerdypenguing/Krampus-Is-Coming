using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerWallSlideStateSM : PlayerStateSM
{
    public PlayerWallSlideStateSM(PlayerSM player, PlayerStateMachineSM stateMachine) : base(player, stateMachine)
    {
    }

    public override void StateEnter()
    {
        base.StateEnter();

        _player.TrailRenderer.emitting = false;
        _player.Anim.SetBool(PlayerSM.IS_WALL_SLIDING, true);
        _player.Anim.SetBool(PlayerSM.IS_FALLING, false);

        if (_player.WallSlideParticles.isPlaying)
        {
            _player.WallSlideParticles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        _player.WallSlideParticles.gameObject.SetActive(true);
        _player.WallSlideParticles.Play();


        //replenish dash/air jumps
        if (_player.MoveStats.ResetDashOnWallSlide)
        {
            _player.ResetDashes();
        }

        if (_player.MoveStats.ResetJumpsOnWallSlide)
        {
            _player.ReplenishJumps();
        }

        _player.ResetDashValues();
    }

    public override void StateExit()
    {
        base.StateExit();

        _player.Anim.SetBool(PlayerSM.IS_WALL_SLIDING, false);

        _player.WallSlideParticles.Stop();
        _player.TrailRenderer.emitting = true;
    }

    public override void StateUpdate()
    {
        base.StateUpdate();
    }

    public override void StateFixedUpdate()
    {
        base.StateFixedUpdate();

        TransitionChecks();

        _player.ChangeVerticalVelocity(Mathf.Lerp(_player.Velocity.y, -_player.MoveStats.WallSlideSpeed, _player.MoveStats.WallSlideDecelerationSpeed * Time.fixedDeltaTime));

        _player.Move(_moveStats.AirAcceleration, _moveStats.AirDeceleration, InputManager.Movement);
    }

    public override void OnInputCommand(InputCommand command)
    {
        if (command.Type == CommandType.JumpPressed)
        {
            _player.WallJumpCoyoteTimer = 0f;
            _playerStateMachine.RequestStateChange(_player.WallJumpAscendingState, "JumpPressed from WallSlide");
            return; 
        }

        AirborneInputCommands(command);
    }


    private void TransitionChecks()
    {
        //EXITS wall slide due to moving away from wall
        if (_player.ShouldStopWallSliding())
        {
            _player.WallJumpCoyoteTimer = _moveStats.WallJumpCoyoteTime;
            _player.StopWallSliding();

            _playerStateMachine.RequestStateChange(_player.FallingState, "not touching wall anymore");
            return;
        }

        if (Dash()) return;

        //EXITS wall slide due to landing on ground
        if (_player.HasLanded())
        {
            _player.StateMachine.RequestStateChange(_player.IdleState, "land");
            return;
        }
    }
}
