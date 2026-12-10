using UnityEngine;

public class PlayerDashFastFallStateSM : PlayerStateSM
{
    public PlayerDashFastFallStateSM(PlayerSM player, PlayerStateMachineSM stateMachine) : base(player, stateMachine)
    {
    }

    public override void StateEnter()
    {
        base.StateEnter();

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
        CheckTransitions();

        DashFastFall();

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

    private void CheckTransitions()
    {
        if (Land()) return;
        if (WallSlide()) return;
        if (WallJumpPostBuffer()) return;
        if (WallJump()) return;
        if (CoyoteJump()) return;
        if (AirJump()) return;
        if (Dash()) return;
    }

    private void DashFastFall()
    {
        _player.IncrementVerticalVelocity(_moveStats.Gravity * _moveStats.DashGravityOnReleaseMultiplier * Time.fixedDeltaTime);
    }
}
