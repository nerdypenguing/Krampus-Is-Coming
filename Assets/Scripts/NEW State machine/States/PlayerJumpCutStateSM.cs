using UnityEngine;

public class PlayerJumpCutStateSM : PlayerStateSM
{
    private float _jumpCutTime;
    private float _jumpCutStartingSpeed;

    public PlayerJumpCutStateSM(PlayerSM player, PlayerStateMachineSM stateMachine) : base(player, stateMachine)
    {
    }

    public override void StateEnter()
    {
        base.StateEnter();

        _jumpCutTime = 0f;
        _jumpCutStartingSpeed = _player.Velocity.y;
    }

    public override void StateExit()
    {
        base.StateExit();
    }

    public override void StateFixedUpdate()
    {
        base.StateFixedUpdate();
        CheckTransitions();

        JumpCut();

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
        if (HitHead()) return;
        if (WallJump()) return;
        if (AirJump()) return;
        if (Dash()) return;

        //timer has lapsed
        if (_jumpCutTime >= _moveStats.TimeForUpwardsCancel)
        {
            _playerStateMachine.RequestStateChange(_player.JumpFastFallState, "timer has lapsed");
            return;
        }
    }

    private void JumpCut()
    {
        //HANDLE RELEASED JUMP DECELERATION
        if (_jumpCutTime < _moveStats.TimeForUpwardsCancel)
        {
            _player.ChangeVerticalVelocity(Mathf.Lerp(_jumpCutStartingSpeed, 0f, (_jumpCutTime / _moveStats.TimeForUpwardsCancel)));
            _jumpCutTime += Time.fixedDeltaTime;        
        }
    }
}
