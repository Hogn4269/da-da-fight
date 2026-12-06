using UnityEngine;
using PurrNet.StateMachine;

public class PlayerState_Alive : StateNode
{
    [SerializeField] private GameObject _graphics;
    [SerializeField] private PlayerHealth _playerHealth;

    private void Awake()
    {
        _playerHealth = GetComponent<PlayerHealth>(); 
    }

    public override void Enter(bool isInitial)
    {
        base.Enter(isInitial);
        
        if (_graphics != null) _graphics.SetActive(true);

        if (_playerHealth != null && _playerHealth.isOwner)
        {
            _playerHealth.onPlayerDied_local += OnPlayerDead;
            
            _playerHealth.SetHealth(_playerHealth.maxHealth);
            Debug.Log("[PlayerState_Alive] 復活/生成成功，血量已恢復！");
            
            EnableComponents(true);
        }
    }

    public override void Exit()
    {
        base.Exit();
        
        if (_graphics != null) _graphics.SetActive(false);

        if (_playerHealth != null)
        {
            _playerHealth.onPlayerDied_local -= OnPlayerDead;
        }
    }

    private void EnableComponents(bool enabled)
    {
        if (!isOwner) return;
        
        var movement = GetComponent<PlayerMovement>(); 
        if (movement != null) movement.enabled = enabled;

        var attackHandler = GetComponent<AttackHandler>();
        if (attackHandler != null) attackHandler.enabled = enabled;
    }

    private void OnPlayerDead()
    {
        machine.Next();
    }
}