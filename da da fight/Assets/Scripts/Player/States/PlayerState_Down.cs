using UnityEngine;
using System.Collections.Generic;
using PurrNet.StateMachine;

public class PlayerState_Down : StateNode
{
    [Header("視覺")]
    [SerializeField] private GameObject _graphics; 
    
    [Header("組件控制")]
    [SerializeField] private List<MonoBehaviour> _componentsToDisable; 

    [Header("復活設定")]
    [SerializeField] private float _reviveDistance = 2f;
    [SerializeField] private float _reviveTime = 3f;
    [SerializeField] private StateNode _aliveState;
    
    private float _reviveProgress;

    public override void Enter(bool isInitial)
    {
        base.Enter(isInitial);
        
        if (_graphics != null) _graphics.SetActive(true);
        _reviveProgress = 0f;

        if (isOwner)
        {
            ToggleComponents(false);
            PublishReviveProgress();
        }
    }

    public override void Exit()
    {
        base.Exit();
        
        if (_graphics != null) _graphics.SetActive(false);

        _reviveProgress = 0f;

        if (isOwner)
        {
            ToggleComponents(true);
            PublishReviveProgress();
        }
    }

    private void ToggleComponents(bool enabled)
    {
        foreach (var component in _componentsToDisable)
        {
            if (component != null)
            {
                component.enabled = enabled;
            }
        }
    }

    public override void StateUpdate(bool isServer)
    {
        base.StateUpdate(isServer);
        
        if (!isOwner || isServer) return; 
        
        bool beingRevived = false;
        
        foreach (var player in PlayerHealth.allPlayers.Values)
        {
            if (player.isOwner) continue; 
            
            if (Vector3.Distance(player.transform.position, transform.position) <= _reviveDistance)
            {
                beingRevived = true;
                break;
            }
        }

        if (beingRevived)
        {
            _reviveProgress += Time.deltaTime;
        }
        else
        {
            _reviveProgress = 0f; 
        }

        if (_reviveProgress >= _reviveTime)
        {
            machine.SetState(_aliveState);
        }

        PublishReviveProgress();
    }

    void PublishReviveProgress()
    {
        var health = GetComponent<PlayerHealth>();
        if (health == null)
            return;

        float normalized = _reviveTime > 0f ? _reviveProgress / _reviveTime : 0f;
        health.PublishReviveProgress(normalized);
    }
}