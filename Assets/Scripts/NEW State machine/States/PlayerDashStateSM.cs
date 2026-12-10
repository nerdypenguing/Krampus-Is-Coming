using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem.XR;
using static UnityEngine.RuleTile.TilingRuleOutput;

public class PlayerDashStateSM : PlayerStateSM
{
    private float _dashTimer;
    private bool _isPerformingSlopeDash;
    private float _slopeDashAngle;
    private float _dashDelayTimer;
    private Vector2 _dashIntentDirection;

    public PlayerDashStateSM(PlayerSM player, PlayerStateMachineSM stateMachine) : base(player, stateMachine)
    {
    }

    public override void StateEnter()
    {
        base.StateEnter();

        _isPerformingSlopeDash = false;
        _slopeDashAngle = 0f;

        InitiateDash();
    }

    public override void StateExit()
    {
        base.StateExit();

        if (_player.IsGrounded)
        {
            _player.ResetDashes();
        }
        else { _player.Anim.SetBool(PlayerSM.IS_AIR_DASH_FALLING, true); }
        _player.Anim.SetBool(PlayerSM.IS_DASHING, false);

        _player.IsAirDashing = false;

        if (NextStateIsGroundState())
        {
            //we need to kill our vertical velocity here, or it'll continue upwards, making IsGrounded false, and then we'll incorrectly transition to the Falling state
            _player.ChangeVerticalVelocity(-0.001f);
        }
    }

    public override void StateUpdate()
    {
        base.StateUpdate();
    }

    public override void StateFixedUpdate()
    {
        base.StateFixedUpdate();

        TransitionChecks();

        DashPhysics();
    }

    public override void OnInputCommand(InputCommand command)
    {
        if (command.Type == CommandType.JumpPressed && CanGroundOrCoyoteJump())
        {
            _player.JumpBufferTimer = 0f;
            _player.SpawnJumpParticles(_player.JumpParticles);
            _playerStateMachine.RequestStateChange(_player.JumpAscendingState);
            return;
        }

        AirborneInputCommands(command);
    }

    private void TransitionChecks()
    {       
        if (WallSlide()) return;
        if (AirJump()) return;

        if (DashTimerOver()) return;
    }

    private void InitiateDash()
    {
        _player.NumberOFDashesUsed++;

        if (!_player.IsGrounded && _player.DashCoyoteTimer > 0f)
        {
            _player.NumberOFDashesUsed--;
        }

        _dashDelayTimer = _moveStats.DashFreezeTime;

        _dashTimer = 0f;
        _player.DashOnGroundTimer = _moveStats.TimeBtwDashesOnGround;

        _player.DashStartY = _player.RB.position.y;

        //FX
        Quaternion particleRot = Quaternion.FromToRotation(Vector2.right, -_player.DashDirection);
        GameObject.Instantiate(_player.DashParticles, _player.transform.position, particleRot);

        _player.Anim.SetBool("isDashing", true);
        _player.GhostTrail.LeaveGhostTrail(_moveStats.DashTime * 1.75f);

        _player.StopWallSliding();

        _player.DashBufferTimer = 0f;

        if (_player.DashDirection.y > 0)
        {
            _player.StartDashTracking();
        }

        _player.ChangeVerticalVelocity(0f);
        _player.Velocity.x = 0f;
    }

    private void CalculateDashDirection()
    {
        Vector2 input = InputManager.Movement;
        _player.TurnCheck(input);

        if (input == Vector2.zero)
        {
            _player.DashDirection = _player.IsFacingRight ? Vector2.right : Vector2.left;
            return;
        }

        bool isUpperHemisphere = input.y >= 0;
        Vector2 verticalDirection = isUpperHemisphere ? Vector2.up : Vector2.down;

        float verticalAngleTolerance = isUpperHemisphere ? _moveStats.DashUpwardAngleTolerance : _moveStats.DashDownwardAngleTolerance;
        float verticalThreshold = Mathf.Cos(verticalAngleTolerance * Mathf.Deg2Rad);

        float horizontalThreshold = Mathf.Cos(_moveStats.DashHorizontalAngleTolerance * Mathf.Deg2Rad);

        Vector2 finalDir = Vector2.zero;

        if (Vector2.Dot(input, verticalDirection) >= verticalThreshold)
        {
            finalDir = verticalDirection;
        }

        else if (Mathf.Abs(Vector2.Dot(input, Vector2.right)) >= horizontalThreshold)
        {
            finalDir = Mathf.Sign(input.x) == 1 ? Vector2.right : Vector2.left;
        }

        else
        {
            finalDir = new Vector2(Mathf.Sign(input.x), isUpperHemisphere ? 1 : -1).normalized;
        }

        _player.DashDirection = finalDir;
        _dashIntentDirection = _player.DashDirection;

        if (_player.IsGrounded && finalDir.y < 0 && finalDir.x != 0)
        {
            _player.DashDirection = new Vector2(Mathf.Sign(finalDir.x), 0);
        }
    }

    public void DashPhysics()
    {
        if (_dashDelayTimer > 0)
        {
            CalculateDashDirection();
            _player.ChangeVerticalVelocity(0f);
            _player.Velocity.x = 0f;

            _dashDelayTimer -= Time.fixedDeltaTime;

            if (_dashDelayTimer <= 0)
            {
                _isPerformingSlopeDash = _player.IsGrounded && _player.Controller.State.SlopeAngle > 0 && _player.DashDirection.y == 0 && Mathf.Sign(_player.DashDirection.x) != Mathf.Sign(_player.Controller.State.SlopeNormal.x);

                if (_isPerformingSlopeDash)
                {
                    _slopeDashAngle = _player.Controller.State.SlopeAngle;
                }
            }
            else
            {
                return;
            }
        }

        //stop the dash after the timer
        _dashTimer += Time.fixedDeltaTime;

        //slope dash
        if (_moveStats.DashDirectionMatchesSlopeDirection && _isPerformingSlopeDash)
        {
            _player.Velocity.x = Mathf.Cos(_slopeDashAngle * Mathf.Deg2Rad) * _moveStats.DashSpeed * _player.DashDirection.x;
            _player.ChangeVerticalVelocity(Mathf.Sin(_slopeDashAngle * Mathf.Deg2Rad) * _moveStats.DashSpeed);
        }

        //regular dash
        else if (_player.BumpedHead)
        {
            if (_moveStats.DashFollowSlopesWhenHeadTouching && _player.Controller.State.CeilingAngle > 0f)
            {
                // Redirect velocity just like your original script
                Vector2 ceilingNormal = _player.Controller.State.CeilingNormal;
                _player.ChangeWholeVelocity(_player.Velocity - (Vector2.Dot(_player.Velocity, ceilingNormal) * ceilingNormal));
            }
            else
            {
                _player.ChangeVerticalVelocity(0f);

                // Transition out of the dash state into a fast fall
                //_playerStateMachine.RequestStateChange(_player.DashFastFallState, "Dash hit flat ceiling");
                return; // We are changing state, so stop processing this frame
            }
        }

        else
        {
            _player.Velocity.x = _moveStats.DashSpeed * _player.DashDirection.x;

            if (_player.DashDirection.y != 0f || _player.IsAirDashing)
            {
                _player.ChangeVerticalVelocity(_moveStats.DashSpeed * _player.DashDirection.y);
            }

            else if (!_player.IsJumping && _player.DashDirection.y == 0f)
            {
                _player.ChangeVerticalVelocity(-0.001f);
            }
        }

        #region Debug Dash Angle Visualization
        if (_moveStats.DebugShowDashAngle)
        {
            Vector2 drawOrigin = _player.Coll.bounds.center;
            Vector2 drawDirection = _player.Velocity.normalized;
            float drawLength = _moveStats.ExtraRayDebugDistance * 4f;

            Debug.DrawRay(drawOrigin, drawDirection * drawLength, Color.cyan);
        }
        #endregion
    }

    private bool DashTimerOver()
    {
        if (_dashTimer >= _moveStats.DashTime)
        {
            if (_dashIntentDirection.y >= 0)
            {
                if (Mathf.Abs(_player.Velocity.x) > _moveStats.MaxRunSpeed)
                {
                    _player.Velocity.x = _moveStats.MaxRunSpeed * Mathf.Sign(_player.Velocity.x);
                }
            }

            if (_player.IsGrounded && Mathf.Abs(InputManager.Movement.x) < _moveStats.MoveThreshold)
            {
                _player.StateMachine.RequestStateChange(_player.IdleState, "is grounded with no movement input");
                return true;
            }

            else if (_player.IsGrounded && Mathf.Abs(InputManager.Movement.x) > _moveStats.MoveThreshold)
            {
                if (InputManager.RunIsHeld)
                {
                    _playerStateMachine.RequestStateChange(_player.RunState, "is grounded and running");
                    return true;
                }
                else
                {
                    _playerStateMachine.RequestStateChange(_player.WalkState, "isGrounded and dashing");
                    return true;
                }
            }
            else if (_player.Velocity.y >= 0f && !_player.IsGrounded)
            {
                _playerStateMachine.RequestStateChange(_player.DashCancelVerticalState, "we're moving up (or 0) and not grounded");
                return true;
            }
            else if (_player.Velocity.y < 0 && !_player.IsGrounded)
            {
                _playerStateMachine.RequestStateChange(_player.DashFastFallState, "we're moving down and are not grounded");
                return true;
            }
        }

        return false;
    }

    #region Helper

    private bool NextStateIsGroundState()
    {
        PlayerStateSM nextState = _player.StateMachine.NextState;

        if (nextState == _player.IdleState || nextState == _player.WalkState || nextState == _player.RunState)
        {
            return true;
        }

        return false;
    }

    #endregion
}
