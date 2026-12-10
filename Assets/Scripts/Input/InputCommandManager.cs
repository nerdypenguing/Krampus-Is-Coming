using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class InputCommandManager : MonoBehaviour
{
    public static Queue<InputCommand> CommandQueue { get; private set; } = new Queue<InputCommand>();

    private static PlayerInput _playerInput;

    private InputAction _jumpAction;
    private InputAction _dashAction;
    // We do NOT need continuous states here, only single frame ones

    private void Awake()
    {
        _playerInput = GetComponent<PlayerInput>();

        _jumpAction = _playerInput.actions["Jump"];
        _dashAction = _playerInput.actions["Dash"];
    }

    private void OnEnable()
    {
        _jumpAction.performed += OnJumpPerformed;
        _jumpAction.canceled += OnJumpCanceled;
        _dashAction.performed += OnDashPerformed;
    }

    private void OnDisable()
    {
        _jumpAction.performed -= OnJumpPerformed;
        _jumpAction.canceled -= OnJumpCanceled;
        _dashAction.performed -= OnDashPerformed;
    }


    private void OnJumpPerformed(InputAction.CallbackContext context)
    {
        var command = new InputCommand { Type = CommandType.JumpPressed, Timestamp = (float)context.time };
        CommandQueue.Enqueue(command);
    }


    private void OnJumpCanceled(InputAction.CallbackContext context)
    {
        var command = new InputCommand { Type = CommandType.JumpReleased, Timestamp = (float)context.time };
        CommandQueue.Enqueue(command);
    }

    private void OnDashPerformed(InputAction.CallbackContext context)
    {
        var command = new InputCommand { Type = CommandType.DashPressed, Timestamp = (float)context.time };
        CommandQueue.Enqueue(command);
    }
}