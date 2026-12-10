using UnityEditor;
using UnityEngine;

public class PlayerFallingStateSM : PlayerStateSM
{
    private bool _hasTriggeredFallAnimation;

    public PlayerFallingStateSM(PlayerSM player, PlayerStateMachineSM stateMachine) : base(player, stateMachine)
    {
    }

    public override void StateEnter()
    {
        base.StateEnter();

        _hasTriggeredFallAnimation = false;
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

        CheckAndTriggerFallAnimation();

        Fall();

        _player.Move(_moveStats.AirAcceleration, _moveStats.AirDeceleration, InputManager.Movement);
    }

    public override void StateUpdate()
    {
        base.StateUpdate();
    }

    private void Fall()
    {     
         _player.IncrementVerticalVelocity(_moveStats.Gravity * Time.fixedDeltaTime);        
    }

    public override void OnInputCommand(InputCommand command)
    {
        AirborneInputCommands(command);
    }

    private void TransitionChecks()
    {
        if (Land()) return;
        if (WallSlide()) return;
        if (WallJumpPostBuffer()) return;
        if (WallJump()) return;

        if (CoyoteJump()) return;
        if (AirJump()) return;
        if (Dash()) return;
    }

    private void CheckAndTriggerFallAnimation()
    {
        if (!_hasTriggeredFallAnimation)
        {
            float fallDistance = _player.FallStartY - _player.RB.position.y;

            if (fallDistance >= _moveStats.MinFallDistanceForLand)
            {
                // _player.Anim.ResetTrigger(PlayerSM.FALL);
                //_player.Anim.SetTrigger(PlayerSM.FALL);
                _player.Anim.SetBool(PlayerSM.IS_FALLING, true);
                _hasTriggeredFallAnimation = true;
            }
        }
    }
}
    

