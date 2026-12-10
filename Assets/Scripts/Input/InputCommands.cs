using UnityEngine;

public enum CommandType
{
    JumpPressed,    
    JumpReleased,  
    DashPressed    

    // Add any single frame button presses or releases here that your state changes rely on
}

public struct InputCommand
{
    public CommandType Type;      
    public float Timestamp;         
}