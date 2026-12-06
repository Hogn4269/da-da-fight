using UnityEngine;
using PurrNet.StateMachine;

public class GameState_Lost : StateNode
{
    public override void Enter(bool asServer)
    {
        base.Enter(asServer);
        if(asServer)
        {
            return;
               
        }
        Debug.Log($"GameState_Lost Entered"); 
    }
}
