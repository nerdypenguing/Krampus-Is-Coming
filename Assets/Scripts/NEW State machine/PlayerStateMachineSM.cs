using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Runtime.CompilerServices;

public class PlayerStateMachineSM
{
    public PlayerStateSM CurrentState { get; private set; }
    public PlayerStateSM PreviousState { get; private set; }
    public PlayerStateSM NextState { get; private set; }

    //this is for debugging purposes ONLY.
    private string _transitionReason;

    public void InitializeDefaultState(PlayerStateSM startState)
    {
        CurrentState = startState;
        CurrentState.StateEnter();
    }

    public void RequestStateChange(PlayerStateSM newState, [CallerMemberName] string reason = "")
    {
        if (NextState == null)
        {
            NextState = newState;
            _transitionReason = reason;
        }
    }

    public void ApplyQueuedStateChange()
    {
        if (NextState == null) return;

        if (PlayerSM.Instance.ShowStateTrailLog)
        {
            Debug.Log($"STATE TRANSITION: [{CurrentState?.GetType().Name}] -> [{NextState.GetType().Name}] | Reason: [{_transitionReason}]");
        }

        CurrentState?.StateExit();
        PreviousState = CurrentState;
        CurrentState = NextState;

        NextState = null;
        _transitionReason = null;

        CurrentState.StateEnter();
    }

    public void OnInputCommand(InputCommand command)
    {
        CurrentState?.OnInputCommand(command);
    }
}
