using UnityEngine;
using System;
using PurrNet;

public class EnemyMovement : NetworkBehaviour, ITick
{
    [SerializeField] private float _speed = 2f;

    private Rigidbody _rigidbody;
    private PlayerHealth _targetPlayer;
    private float _lastPlayerCheck;

    private void Awake()
    {
        TryGetComponent(out _rigidbody);
    }

    protected override void OnSpawned()
    {
        base.OnSpawned();

        enabled = isServer;
    }

    private void FixedUpdate()
    {
        if (!isServer)
            return;

        if (!_targetPlayer)
            return;

        var targetPos = _targetPlayer.transform.position;
        var direction = (targetPos - transform.position).normalized;
        direction.y = 0;
        _rigidbody.linearVelocity = direction * _speed;
        var lookRotation = Quaternion.LookRotation(direction);
        _rigidbody.MoveRotation(Quaternion.Slerp(transform.rotation, lookRotation, Time.fixedDeltaTime * 10f));
    }
    public void OnTick(float delta)
    {
        if(!isServer)
            return;
        if(_lastPlayerCheck + 1 > Time.time)
            return;
        _lastPlayerCheck = Time.time;

        var allPlayer = PlayerHealth.allPlayers;
        if(allPlayer.Count <= 0 )
            return;
        PlayerID closestPlayer = default;
        float closestDistance = float.MaxValue;
        foreach (var player in allPlayer)
        {
        var playerPos = player.Value.transform.position;
        var distance = Vector3.Distance(playerPos, transform.position);
        if (distance < closestDistance && !player.Value.isDowned)
        {
            closestPlayer = player.Key;
            closestDistance = distance;
        }
    }

    if (closestPlayer == default)
        return;
    PlayerHealth.allPlayers.TryGetValue(closestPlayer, out _targetPlayer);
    }
    public void SetSpeed(float newSpeed)
    {
        _speed = newSpeed; 
    }
}
