using UnityEngine;

public class PlayerDashCancelVerticalStateSM : PlayerStateSM
{
    private float _dashCancelTime;
    private float _dashCancelStartingSpeed;

    public PlayerDashCancelVerticalStateSM(PlayerSM player, PlayerStateMachineSM stateMachine) : base(player, stateMachine)
    {
    }

    public override void StateEnter()
    {
        base.StateEnter();

        _dashCancelStartingSpeed = _player.Velocity.y;
        _dashCancelTime = 0f;
    }

    public override void StateExit()
    {
        base.StateExit();

        _player.StopDashTracking("Dash Timer Ended");
    }

    public override void StateFixedUpdate()
    {
        base.StateFixedUpdate();

        //Debug.Log($"DashCancelState -- Timer: {_dashCancelTime}, Velocity.y: {_player.Velocity.y}"); // ADD THIS
        _dashCancelTime += Time.fixedDeltaTime;

        CheckTransitions();

        DashCut();

        if (_player.IsGrounded)
        {
            _player.Move(_moveStats.GroundAcceleration, _moveStats.GroundDeceleration, InputManager.Movement);
        }
        else{
            _player.Move(_moveStats.AirAcceleration, _moveStats.AirDeceleration, InputManager.Movement);
        }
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

        if (WallJump()) return;
        if (CoyoteJump()) return;
        if (AirJump()) return;
        if (Dash()) return;

        if (DashTimeEnded()) return;
    }

    private bool DashTimeEnded()
    {
        if (_dashCancelTime >= _moveStats.DashTimeForUpwardsCancel)
        {
            _playerStateMachine.RequestStateChange(_player.DashFastFallState);
            return true;
        }

        return false;
    }

    private void DashCut()
    {
        if (_dashCancelTime < _moveStats.DashTimeForUpwardsCancel)
        {
            _player.ChangeVerticalVelocity(Mathf.Lerp(_dashCancelStartingSpeed, 0f, (_dashCancelTime / _moveStats.DashTimeForUpwardsCancel)));
        }      
    }
}
