using UnityEngine;

public interface IRunnerInput
{
    float Move { get; }       
    bool JumpPressed { get; }  
    bool SlideHeld { get; }   
}
