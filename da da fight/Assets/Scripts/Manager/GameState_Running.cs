using UnityEngine;
using PurrNet.StateMachine;
using PurrNet;
public class GameState_Running : StateNode
{
    [SerializeField] private StateNode _lostState;
    [SerializeField] private StateNode _levelState;
    public override void Enter(bool asServer)
    {
        base.Enter(asServer);
        if(!asServer)
        {
            return;   
        }
        PlayerHealth.onPlayerDied += OnPlayerDied;
        LevelManager.onLevelChanged+= OnLevelChange;
    }
    public override void Exit(bool asServer)
    {
        base.Exit(asServer);
        
        PlayerHealth.onPlayerDied -= OnPlayerDied;
        LevelManager.onLevelChanged-= OnLevelChange;
    }
    private void OnLevelChange(int newLevel)
    {
        machine.SetState(_levelState);
    }
    private void OnPlayerDied(PlayerID playerId)
    {
        foreach(var player in PlayerHealth.allPlayers.Values)
        {
            if(!player.isDowned)
                return;
        }
        machine.SetState(_lostState);
    }
}
