using System;
using UnityEngine;
using PurrNet;

public class EnemyHealth : NetworkIdentity
{
    [Header("Boss 設定")]
    [Tooltip("勾選此選項，這隻敵人死亡時會觸發勝利條件")]
    public bool isBoss = false;
    public static EnemyHealth currentBoss;

    [SerializeField] private int _maxHealth = 10;
    [SerializeField] private int _expForKill = 1;

    // 血量同死亡狀態用 SyncVar，Host 同 Client 讀到同一個數。
    [SerializeField] private SyncVar<int> _currentHealth = new(0);
    [SerializeField] private SyncVar<int> _syncedMaxHealth = new(0);
    [SerializeField] private SyncVar<bool> _dead = new(false);

    public int currentHealth => _currentHealth.value;
    public int maxHealth => _syncedMaxHealth.value > 0 ? _syncedMaxHealth.value : _maxHealth;

    public static Action<EnemyHealth> OnEnemyKilled;

    private int _lastShownHealth;

    protected override void OnSpawned()
    {
        base.OnSpawned();

        // 每部機都要登記自己嗰份 Boss，血條先會喺 Client 出現。
        if (isBoss)
        {
            currentBoss = this;
            AudioManager.Play(AudioManager.Sfx.BossSpawn);
        }

        if (isServer)
        {
            _syncedMaxHealth.value = Mathf.Max(1, _maxHealth);
            if (_currentHealth.value <= 0)
                _currentHealth.value = _syncedMaxHealth.value;
        }

        _lastShownHealth = _currentHealth.value;
        _currentHealth.onChanged += OnHealthChanged;
        _dead.onChanged += OnDeadChanged;
    }

    protected override void OnDespawned()
    {
        if (currentBoss == this)
            currentBoss = null;

        _currentHealth.onChanged -= OnHealthChanged;
        _dead.onChanged -= OnDeadChanged;
        base.OnDespawned();
    }

    private void OnHealthChanged(int newHealth)
    {
        int delta = _lastShownHealth - newHealth;
        _lastShownHealth = newHealth;

        if (delta > 0)
        {
            DamageNumberManager.Show(transform.position, delta, Color.white);
            AudioManager.Play(AudioManager.Sfx.EnemyHit);
        }
    }

    private void OnDeadChanged(bool dead)
    {
        if (!dead) return;

        if (currentBoss == this)
            currentBoss = null;

        AudioManager.Play(AudioManager.Sfx.Explosion);
        Destroy(gameObject);
    }

    [ServerRpc(requireOwnership: false)]
    public void DealDamage(int damage)
    {
        if (_dead.value) return;

        _currentHealth.value -= damage;

        if (_currentHealth.value <= 0)
            Die();
    }

    private void Die()
    {
        if (_dead.value) return;

        OnEnemyKilled?.Invoke(this);

        if (InstanceHandler.TryGetInstance(out LevelManager levelManager))
            levelManager.AddExp(_expForKill);

        if (isBoss)
            currentBoss = null;

        _dead.value = true;
    }

    public void SetMaxHealth(int newMaxHealth)
    {
        _maxHealth = Mathf.Max(1, newMaxHealth);
        if (!isServer) return;

        _syncedMaxHealth.value = _maxHealth;
        _currentHealth.value = _maxHealth;
    }

    public void SetHealth(int health)
    {
        if (!isServer) return;
        _currentHealth.value = health;
    }
}
