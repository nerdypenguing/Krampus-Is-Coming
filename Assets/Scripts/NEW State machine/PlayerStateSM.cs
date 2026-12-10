using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static PlayerSM;

public class PlayerStateSM
{
    protected PlayerSM _player;
    protected PlayerStateMachineSM _playerStateMachine;

    protected PlayerMovementStatsSM _moveStats;

    public PlayerStateSM(PlayerSM player, PlayerStateMachineSM stateMachine)
    {
        _player = player;
        _playerStateMachine = stateMachine;

        _moveStats = _player.MoveStats;
    }

    public virtual void StateEnter()
    {
        if (_player.ShowEnteredStateDebugLog)
            Debug.Log("Entered State: " + _playerStateMachine.CurrentState);
    }


    public virtual void StateExit() { }


    public virtual void StateUpdate() { }


    public virtual void StateFixedUpdate()
    {
        _player.JumpTimers();
        _player.HandleWallJumpDirectionAndPostBufferTimer();
        _player.DashTimers();
        _player.ManagePlatformMomentumTimer();
    }

    #region Transitions

    #region Head Bump

    protected bool HitHead()
    {
        if (_player.BumpedHead)
        {
            if (_moveStats.JumpFollowSlopesWhenHeadTouching && _player.Controller.State.CeilingAngle > 0f)
            {
                Vector2 ceilingNormal = _player.Controller.State.CeilingNormal;
                _player.ChangeWholeVelocity(_player.Velocity - (Vector2.Dot(_player.Velocity, ceilingNormal) * ceilingNormal));
                return false;
            }

            else
            {
                if(_player.MoveStats.KillVerticalVelocityOnHeadBump)
                {
                    _player.ChangeVerticalVelocity(0f);
                }

                _playerStateMachine.RequestStateChange(_player.JumpFastFallState, "Hit Head");
                return true;
            }
        }

        return false;
    }

    #endregion

    #region Jump

    protected bool CanGroundOrCoyoteJump()
    {
        return (_player.CanJump());
    }

    private bool CanAirJump()
    {
        bool canJumpFromState = !_player.IsGrounded || _player.IsSliding;

        if ((canJumpFromState && _player.NumberOfAirJumpsUsed < _moveStats.NumberOfAirJumpsAllowed) && !_player.IsDashing)
                return true;

        return false;
    }

    protected bool AirJump()
    {
        if (_player.JumpBufferTimer > 0f && !_player.IsGrounded && !_player.IsTouchingWall)
        {
            if (_player.AttemptWallJumpBuffer())
            {
                _player.JumpBufferTimer = 0f;
                _playerStateMachine.RequestStateChange(_player.WallJumpAscendingState, "Buffered Wall Jump");
                return true;
            }
        }

        if (CanAirJump() && _player.JumpBufferTimer > 0f)
        {
            _player.JumpBufferTimer = 0f;
            _player.NumberOfAirJumpsUsed++;
            _player.SpawnJumpParticles(_player.SecondJumpParticles);
            _playerStateMachine.RequestStateChange(_player.JumpAscendingState, "Air Jump");
            return true;
        }
        return false;
    }

    protected bool CoyoteJump()
    {
        if (CanGroundOrCoyoteJump() && _player.JumpBufferTimer > 0f)
        {
            _player.JumpBufferTimer = 0f;
            _player.SpawnJumpParticles(_player.JumpParticles);
            _playerStateMachine.RequestStateChange(_player.JumpAscendingState, "Coyote Time Jump");
            return true;
        }
        return false;
    }

    #endregion

    #region Dash

    protected bool Dash()
    {
        if (_player.DashBufferTimer > 0f && (_player.CanDash() || _player.CanAirDash()))
        {
            _player.DashBufferTimer = 0f;
            _playerStateMachine.RequestStateChange(_player.DashState, "Dash");
            return true;
        }

        return false;
    }

    #endregion

    #region WallSlide

    protected bool WallSlide()
    {
        if (_player.ShouldWallSlide())
        {
            _playerStateMachine.RequestStateChange(_player.WallSlideState, "Wall Slide");
            return true;
        }

        return false;
    }

    #endregion

    #region Wall Jump

    protected bool CanWallJump()
    {
        if (_player.CanPostBufferWallJump() || _player.CanStandardWallJump())
        {
            return true;
        }

        return false;
    }

    protected bool WallJump()
    {
        bool isWallAngleValid = _player.Controller.State.WallAngle >= _moveStats.MinAngleForWallSlide && _player.Controller.State.WallAngle <= _moveStats.MaxAngleForWallSlide;

        if (CanWallJump() && isWallAngleValid)
        {
            _player.JumpBufferTimer = 0f;
            _player.WallJumpCoyoteTimer = 0f;

            _playerStateMachine.RequestStateChange(_player.WallJumpAscendingState, "Wall Jump");
            return true;
        }
        return false;
    }

    protected bool WallJumpPostBuffer()
    {
        bool isWallAngleValid = _player.Controller.State.WallAngle >= _moveStats.MinAngleForWallSlide && _player.Controller.State.WallAngle <= _moveStats.MaxAngleForWallSlide;

        if (_player.CanPostBufferWallJump() && _player.JumpBufferTimer > 0f && isWallAngleValid)
        {
            _player.JumpBufferTimer = 0f;
            _player.WallJumpCoyoteTimer = 0f;

            _playerStateMachine.RequestStateChange(_player.WallJumpAscendingState, "Wall Jump Post Buffer State");
            return true;
        }
        return false;
    }

    #endregion

    #region Landed

    protected bool Land()
    {
        if (_player.HasLanded())
        {
            bool isSlideAngle = _player.Controller.State.SlopeAngle > _moveStats.MaxSlopeAngle && _player.Controller.State.SlopeAngle < _moveStats.MinAngleForWallSlide;
            if (isSlideAngle)
            {
                _playerStateMachine.RequestStateChange(_player.SlideState, "Landed on slope too steep to walk");
            }

            if (_player.IsGrounded && Mathf.Abs(InputManager.Movement.x) < _moveStats.MoveThreshold)
            {
                _player.StateMachine.RequestStateChange(_player.IdleState, "landed with no move input");
                return true;
            }

            else if (_player.IsGrounded && Mathf.Abs(InputManager.Movement.x) > _moveStats.MoveThreshold)
            {
                if (InputManager.RunIsHeld)
                {
                    _playerStateMachine.RequestStateChange(_player.RunState, "landed with run input");
                    return true;
                }
                else
                {
                    _playerStateMachine.RequestStateChange(_player.WalkState, "landed with walk input");
                    return true;
                }
            }
        }

        return false;
    }

    #endregion

    #region Slide

    protected bool Slide()
    {
        //bool isSlideAngle = _player.Controller.SlopeAngle > _moveStats.MaxSlopeAngle && _player.Controller.SlopeAngle < _moveStats.MinAngleForWallSlide;

        if (_player.IsGrounded && _player.Controller.IsSliding)
        {
            _playerStateMachine.RequestStateChange(_player.SlideState, "Slide");
            return true;
        }

        return false;
    }

    #endregion


    #region Input Commands

    public virtual void OnInputCommand(InputCommand command) { }
    public virtual void AirborneInputCommands(InputCommand command)
    {
        if (command.Type == CommandType.JumpPressed)
        {
            _player.JumpBufferTimer = _moveStats.JumpBufferTime;
            _player.BufferedJumpState = BufferedJumpType.Full;
        }
        else if (command.Type == CommandType.JumpReleased)
        {
            if (_player.JumpBufferTimer > 0f)
            {
                _player.BufferedJumpState = BufferedJumpType.Cut;
            }
        }
        else if (command.Type == CommandType.DashPressed)
        {
            _player.DashBufferTimer = _moveStats.DashBufferTime;
        }
    }

    public virtual void GroundedInputCommands(InputCommand command)
    {
        if (command.Type == CommandType.JumpPressed && CanGroundOrCoyoteJump())
        {
            _player.JumpBufferTimer = 0f;
            _player.BufferedJumpState = BufferedJumpType.None;
            _player.SpawnJumpParticles(_player.JumpParticles);
            _playerStateMachine.RequestStateChange(_player.JumpAscendingState);
            return; 
        }

        if (command.Type == CommandType.DashPressed && _player.CanDash())
        {
            _playerStateMachine.RequestStateChange(_player.DashState);
            return;
        }
    }

    #endregion

    #region Helper Methods

    public void CheckForAndApplyJumpBuffer()
    {
        if (_player.JumpBufferTimer > 0f)
        {
            _player.JumpBufferTimer = 0f;
            _playerStateMachine.RequestStateChange(_player.JumpAscendingState, "Buffered Jump");
        }
    }

    public void CheckForAndApplyDashBuffer()
    {
        if (_player.DashBufferTimer > 0f)
        {
            _player.DashBufferTimer = 0f;
            _playerStateMachine.RequestStateChange (_player.DashState);
        }
    }

    #endregion

    #endregion

}
