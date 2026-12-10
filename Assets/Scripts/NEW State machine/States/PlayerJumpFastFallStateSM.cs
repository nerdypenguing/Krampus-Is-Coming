using UnityEngine;

public class PlayerJumpFastFallStateSM : PlayerStateSM
{
    public PlayerJumpFastFallStateSM(PlayerSM player, PlayerStateMachineSM stateMachine) : base(player, stateMachine)
    {
    }

    public override void StateEnter()
    {
        base.StateEnter();

        //_player.Anim.SetTrigger(PlayerSM.FALL);
        _player.Anim.SetBool(PlayerSM.IS_FALLING, true);
    }

    public override void StateExit()
    {
        base.StateExit();

        _player.Anim.SetBool(PlayerSM.IS_FALLING, false);
    }

    public override void StateFixedUpdate()
    {
        base.StateFixedUpdate();
        TransitionChecks();

        FastFall();

        _player.Move(_moveStats.AirAcceleration, _moveStats.AirDeceleration, InputManager.Movement);
    }

    public override void StateUpdate()
    {
        base.StateUpdate();
    }

    public override void OnInputCommand(InputCommand command)
    {
        AirborneInputCommands(command);
    }

    private void TransitionChecks()
    {
        if (Land()) return;
        if (WallJumpPostBuffer()) return;
        if (WallJump()) return;
        if (WallSlide()) return;
        if (CoyoteJump()) return;
        if (AirJump()) return;
        if (Dash()) return;
    }

    private void FastFall()
    {
        _player.IncrementVerticalVelocity(_moveStats.Gravity * _moveStats.GravityOnReleaseMultiplier * Time.fixedDeltaTime);     
    }
}
