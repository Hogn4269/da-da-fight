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

    // 🌟 升級 1：血量同死亡狀態改用 SyncVar，自動同步畀所有玩家
    private SyncVar<int> _currentHealth = new SyncVar<int>(0);
    private SyncVar<bool> _dead = new SyncVar<bool>(false);

    // 🌟 升級 2：公開屬性，畀 Boss 血條 UI 讀取 (解決編譯錯誤)
    public int currentHealth => _currentHealth.value;
    public int maxHealth => _maxHealth;

    public static Action<EnemyHealth> OnEnemyKilled;

    private int _lastShownHealth;

    protected override void OnSpawned()
    {
        base.OnSpawned();

        if (isServer)
        {
            _currentHealth.value = _maxHealth;
            if (isBoss) currentBoss = this; // 🌟 Boss 登記 (Spawner 嗰行可留可刪)
        }

        // 訂閱同步事件
        _lastShownHealth = _currentHealth.value;
        _currentHealth.onChanged += OnHealthChanged;
        _dead.onChanged += OnDeadChanged;
    }

    protected override void OnDespawned()
    {
        base.OnDespawned();
        _currentHealth.onChanged -= OnHealthChanged;
        _dead.onChanged -= OnDeadChanged;
    }

    // 🌟 升級 3：傷害數字改由同步事件觸發 → 兩個玩家都睇到！
    private void OnHealthChanged(int newHealth)
    {
        int delta = _lastShownHealth - newHealth;
        _lastShownHealth = newHealth;

        if (delta > 0)
            DamageNumberManager.Show(transform.position, delta, Color.white);
    }

    // 🌟 升級 4：死亡同步 → 每部機各自 Destroy 自己嘅副本
    private void OnDeadChanged(bool dead)
    {
        if (dead)
            Destroy(gameObject);
    }

    [ServerRpc(requireOwnership: false)]
    public void DealDamage(int damage)
    {
        _currentHealth.value -= damage;

        if (_currentHealth.value <= 0)
            Die();
    }

    private void Die()
    {
        OnEnemyKilled?.Invoke(this);

        if (InstanceHandler.TryGetInstance(out LevelManager levelManager))
            levelManager.AddExp(_expForKill);

        if (isBoss) currentBoss = null;

        _dead.value = true; // 同步畀所有人 → 一齊 Destroy
    }

    public void SetMaxHealth(int newMaxHealth)
    {
        _maxHealth = newMaxHealth;
        if (isServer) _currentHealth.value = _maxHealth;
    }

    public void SetHealth(int health)
    {
        if (!isServer) return;
        _currentHealth.value = health;
    }
}