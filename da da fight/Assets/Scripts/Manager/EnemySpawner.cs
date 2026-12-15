using System;
using UnityEngine;
using PurrNet;
using System.Collections.Generic;

public class EnemySpawner : NetworkBehaviour
{
    [Header("Boss Setting")]
    [SerializeField] private EnemyHealth bossPrefab;       
    [SerializeField] private float bossSpawnTime = 120f;   
    
    private bool _hasBossSpawned = false;
    private EnemyHealth _currentBoss; 
    [Header("Setting")]
    [SerializeField] private List<EnemyHealth> _enemies = new();
    [SerializeField] private List<Transform> _spawnPoints = new();
    [SerializeField] private int _maxEnemies = 20;
    [SerializeField] private float _spawnInterval = 2f;

    
    [SerializeField] private float _difficultyGrowthRate = 0.05f; 
    
    
    [SerializeField] private float _minSpawnInterval = 0.2f;
    
   
    [SerializeField] private int _maxEnemiesGrowthPerMinute = 5;

    private SyncVar<float> _gameTime = new SyncVar<float>(0f); 
    public float GameTime => _gameTime.value;
    private List<EnemyHealth> _spawnedEnemies = new();
    private float _lastSpawnTime;

    protected override void OnSpawned()
    {
        base.OnSpawned();
        enabled = isServer;
        if (isServer)
            EnemyHealth.OnEnemyKilled += OnEnemyKilled;
    }

    protected override void OnDespawned()
    {
        base.OnDespawned();
        EnemyHealth.OnEnemyKilled -= OnEnemyKilled;
    }

    private void OnEnemyKilled(EnemyHealth enemy)
    {
        _spawnedEnemies.Remove(enemy);

      
        if (enemy.isBoss)
        {
            Debug.Log("[Spawner] Boss 已被擊敗！");
            if (InstanceHandler.TryGetInstance(out GameManager gameManager))
            {
                gameManager.TriggerVictory();
            }
        }
    }

    private void Update()
    {
        if (!isServer)
            return;


        _gameTime.value += Time.deltaTime;
        if (!_hasBossSpawned && _gameTime >= bossSpawnTime)
        {
            SpawnBoss();
            return; 
        }

        if (_hasBossSpawned) return; 

        float currentDifficulty = 1f + (_gameTime * _difficultyGrowthRate);
        float playerCount = Mathf.Max(1, networkManager.players.Count);
        float currentInterval = (_spawnInterval / playerCount) / currentDifficulty;
        
        currentInterval = Mathf.Max(currentInterval, _minSpawnInterval);


        int currentMaxEnemies = _maxEnemies + (int)(_gameTime / 60f * _maxEnemiesGrowthPerMinute);


        if (_spawnedEnemies.Count >= currentMaxEnemies)
            return;

        if (_lastSpawnTime + currentInterval > Time.time)
            return;

        _lastSpawnTime = Time.time;
        SpawnEnemy(currentDifficulty);
    }

    private void SpawnEnemy(float difficultyMultiplier)
    {
        if (_enemies.Count <= 0 || _spawnPoints.Count <= 0)
        {
            Debug.LogWarning("No enemies or spawn point available for spawn");
            return;
        }

        var spawnPosition = _spawnPoints[UnityEngine.Random.Range(0, _spawnPoints.Count)].position;
        var enemyPrefab = _enemies[UnityEngine.Random.Range(0, _enemies.Count)];

        var enemy = Instantiate(enemyPrefab, spawnPosition, Quaternion.identity);
        _spawnedEnemies.Add(enemy);

        ApplyDifficultyToEnemy(enemy, difficultyMultiplier);
        networkManager.Spawn(enemy.gameObject);
    }
    


    private void ApplyDifficultyToEnemy(EnemyHealth enemy, float multiplier)
    {
        if (enemy == null) return;

        int newMaxHealth = Mathf.RoundToInt(10 * multiplier);
        enemy.SetMaxHealth(newMaxHealth);
        enemy.SetHealth(newMaxHealth);

        var movement = enemy.GetComponent<EnemyMovement>();
        if (movement != null)
        {
            float newSpeed = 2.5f * multiplier;
            movement.SetSpeed(newSpeed);
        }

        //Debug.Log($"[Spawner] 生成怪物！難度係數: {multiplier:F2}, 血量: {newMaxHealth}");
    }
    private void SpawnBoss()
    {
        if (bossPrefab == null || _spawnPoints.Count == 0)
        {
            //Debug.LogError("[Spawner] Boss Prefab 或 Spawn Points 未設定！");
            return;
        }

        _hasBossSpawned = true;

        var spawnPosition = _spawnPoints[UnityEngine.Random.Range(0, _spawnPoints.Count)].position;
        _currentBoss = Instantiate(bossPrefab, spawnPosition, Quaternion.identity);
        EnemyHealth.currentBoss = _currentBoss;

        _currentBoss.isBoss = true;
        networkManager.Spawn(_currentBoss.gameObject);
    }
}