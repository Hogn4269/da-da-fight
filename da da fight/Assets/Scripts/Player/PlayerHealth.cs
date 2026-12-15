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

    // Owner writes the downed-state fill (0 to 1). Both machines read it for the bar.
    [SerializeField] private SyncVar<float> _reviveProgress01 = new(0f, ownerAuth: true);

    public int maxHealth => _maxHealth.value;
    public int currentHealth => _currentHealth.value;
    public bool isDowned => _currentHealth.value <= 0;
    public float ReviveProgress01 => _reviveProgress01.value;
    public Action<int> onHealthChanged;
    public Action onPlayerDied_local;

    public static Action<PlayerID> onPlayerDied;

    private int _lastHealth;
    private bool _holdCorpse;
    private bool _corpsePhysicsApplied;
    private Vector3 _corpsePosition;
    private Quaternion _corpseRotation;
    private RigidbodyInterpolation _liveInterpolation;
    private RigidbodyConstraints _liveConstraints;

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
        {
            if (!_holdCorpse)
            {
                _holdCorpse = true;
                if (TryGetComponent(out Rigidbody body))
                {
                    if (isOwner)
                    {
                        _corpsePosition = body.position;
                        _corpseRotation = body.rotation;
                    }

                    if (!body.isKinematic)
                    {
                        body.linearVelocity = Vector3.zero;
                        body.angularVelocity = Vector3.zero;
                    }
                }
                else if (isOwner)
                {
                    _corpsePosition = transform.position;
                    _corpseRotation = transform.rotation;
                }
            }
            Die();
        }
        else if (_holdCorpse)
        {
            _holdCorpse = false;
            if (_corpsePhysicsApplied)
                ReleaseCorpse();
            _corpsePhysicsApplied = false;
        }
    }

    private void LateUpdate()
    {
        if (!_holdCorpse || _corpsePhysicsApplied)
            return;

        // Death often happens inside OnCollisionStay. Switching the body to
        // kinematic in that callback is unsafe, so apply it after physics.
        // Only the owner restores the death position. The other machine's copy
        // stays kinematic and lets NetworkTransform keep the synced pose.
        if (isOwner)
            transform.SetPositionAndRotation(_corpsePosition, _corpseRotation);

        HoldCorpse();
        _corpsePhysicsApplied = true;
    }

    private void HoldCorpse()
    {
        if (!TryGetComponent(out Rigidbody body))
            return;

        _liveInterpolation = body.interpolation;
        _liveConstraints = body.constraints;

        if (!body.isKinematic)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }

        body.interpolation = RigidbodyInterpolation.None;
        body.constraints = RigidbodyConstraints.FreezeAll;
        body.isKinematic = true;

        if (!isOwner)
            return;

        body.position = _corpsePosition;
        body.rotation = _corpseRotation;
    }

    private void ReleaseCorpse()
    {
        if (!TryGetComponent(out Rigidbody body))
            return;

        body.isKinematic = false;
        body.constraints = _liveConstraints;
        body.interpolation = _liveInterpolation;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
    }

    private void Die()
    {
        if (owner.HasValue)
            onPlayerDied?.Invoke(owner.Value);

        // Health is owner-authored, so this also runs on the server when a
        // remote player's death replicates. The lose panel is server-driven.
        // Checking only the owner's machine dropped the case where the client
        // died last (or both died before that health packet had arrived).
        if (isServer && InstanceHandler.TryGetInstance(out GameManager gameManager))
            gameManager.CheckForGameOver();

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

        ReviveProgressUI.Attach(this);
    }

    public void PublishReviveProgress(float normalized)
    {
        if (!isOwner)
            return;

        float clamped = Mathf.Clamp01(normalized);
        float current = _reviveProgress01.value;
        if (Mathf.Abs(current - clamped) < 0.0001f)
            return;
        if (clamped > 0f && clamped < 1f && Mathf.Abs(current - clamped) < 0.02f)
            return;

        _reviveProgress01.value = clamped;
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
