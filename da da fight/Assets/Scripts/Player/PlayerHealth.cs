using UnityEngine;
using System;
using System.Collections.Generic;
using PurrNet;

public class PlayerHealth : NetworkBehaviour
{
    private static readonly Dictionary<PlayerID, PlayerHealth> _allPlayers = new();
    public static Dictionary<PlayerID, PlayerHealth> allPlayers => _allPlayers;

    [SerializeField] private SyncVar<int> _maxHealth = new(100, ownerAuth: true);
    [SerializeField] private SyncVar<int> _currentHealth = new(100, ownerAuth: true);

    public int maxHealth => _maxHealth.value;
    public int currentHealth => _currentHealth.value;
    public bool isDowned => _currentHealth.value <= 0;
    public Action<int> onHealthChanged;
    public Action onPlayerDied_local;

    public static Action<PlayerID> onPlayerDied;

    private int _lastHealth;

    private void Awake()
    {
        _lastHealth = _currentHealth.value;
        _currentHealth.onChanged += OnHealthChanged;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();

        _currentHealth.onChanged -= OnHealthChanged;
    }

    private void OnHealthChanged(int newHealth)
    {
        int previous = _lastHealth;
        _lastHealth = newHealth;
        onHealthChanged?.Invoke(newHealth);

        if (newHealth < previous)
        {
            AudioManager.Play(AudioManager.Sfx.PlayerHit);
            if (isOwner)
            {
                CameraShake.Trigger(0.2f, 0.15f);
                var fx = GetComponent<HitFlash>();
                if (fx != null) fx.Flash();
            }
        }

        if (newHealth <= 0)
            Die();
    }

        private void Die()
    {
        if (owner.HasValue)
            onPlayerDied?.Invoke(owner.Value);
            
        if (!isOwner)
            return;
            
        onPlayerDied_local?.Invoke();
        Debug.Log($"[PlayerHealth] 玩家 {owner.Value} 已死亡！");
        var movement = GetComponent<PlayerMovement>(); 
        if (movement != null)
        {
            movement.enabled = false;
        }
        var attackHandler = GetComponent<AttackHandler>();
        if (attackHandler != null)
        {
            attackHandler.enabled = false;
        }
        if (InstanceHandler.TryGetInstance(out GameManager gameManager))
        {
            gameManager.CheckForGameOver();
        }
    }

    [RuntimeInitializeOnLoadMethod]
    private static void Clear()
    {
        _allPlayers.Clear();
    }

    protected override void OnSpawned()
    {
        base.OnSpawned();

        if (owner.HasValue)
            _allPlayers[owner.Value] = this;
    }

    protected override void OnDespawned()
    {
        base.OnDespawned();
        if (owner.HasValue)
            _allPlayers.Remove(owner.Value);
    }
    public void ChangeHealth(int change)
    {
        _currentHealth.value = Mathf.Clamp(_currentHealth.value + change, 0, _maxHealth.value);
    }
    public void SetHealth(int health)
    {
        if (!isOwner) 
        {
            Debug.LogWarning($"[PlayerHealth] Player {owner.Value} 嘗試修改血量，但沒有權限！");
            return;
        }
        _currentHealth.value = health;
    }
}
