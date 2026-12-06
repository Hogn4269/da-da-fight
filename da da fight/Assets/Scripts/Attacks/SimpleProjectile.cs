using UnityEngine;
using PurrNet;
using System;

[RequireComponent(typeof(Rigidbody))]

public class SimpleProjectile : NetworkBehaviour
{
    private int _damage;
    private float _speed;
    private float _duration;
    private Rigidbody _rigidbody;

    private float _lifeTime;

    private void Awake()
    {
        TryGetComponent(out _rigidbody);
    }

    protected override void OnSpawned()
    {
        base.OnSpawned();

        enabled = isOwner;
    }

    public void Initialize(int damage, float speed, float duration = 4f)
    {
        _damage = damage;
        _speed = speed;
        _duration = duration;
        _rigidbody.linearVelocity = transform.forward * _speed;
    }

    private void Updae()
    {
        if(!isOwner)
            return;
        
        _lifeTime += Time.deltaTime;
        if(_lifeTime >= _duration)
            Destroy(gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {
        if(!isOwner)
        return;

        if(!other.TryGetComponent(out EnemyHealth enemyHealth))
        return;

        enemyHealth.DealDamage(_damage);
        Destroy(gameObject);
    }
}
