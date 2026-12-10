using UnityEngine;

public class PlayerWallJumpCutStateSM : PlayerStateSM
{
    private float _wallJumpCutTime;
    private float _wallJumpCutStartingSpeed;

    public PlayerWallJumpCutStateSM(PlayerSM player, PlayerStateMachineSM stateMachine) : base(player, stateMachine)
    {
    }

    public override void StateEnter()
    {
        base.StateEnter();

        _wallJumpCutTime = 0f;
        _wallJumpCutStartingSpeed = _player.Velocity.y;
    }

    public override void StateExit()
    {
        base.StateExit();
    }

    public override void StateFixedUpdate()
    {
        base.StateFixedUpdate();
        CheckTransitions();

        WallJumpCut();

        _player.Move(_moveStats.WallJumpMoveAcceleration, _moveStats.WallJumpMoveDeceleration, InputManager.Movement);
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
        if (HitHead()) return;
        if (WallJump()) return;
        if (AirJump()) return;
        if (Dash()) return;

        //timer has lapsed
        if (_wallJumpCutTime >= _moveStats.TimeForUpwardsCancel)
        {
            _playerStateMachine.RequestStateChange(_player.WallJumpFastFallState, "timer has lapsed");
            return;
        }
    }

    private void WallJumpCut()
    {
        if (_wallJumpCutTime < _moveStats.TimeForUpwardsCancel)
        {
            _player.ChangeVerticalVelocity(Mathf.Lerp(_wallJumpCutStartingSpeed, 0f, (_wallJumpCutTime / _moveStats.TimeForUpwardsCancel)));
            _wallJumpCutTime += Time.fixedDeltaTime;        
        }

    }
}
