using UnityEngine;
using PurrNet;
using System.Collections.Generic;

[RequireComponent(typeof(Rigidbody))]

public class SimpleProjectile : NetworkBehaviour
{
    private int _damage;
    private float _speed;
    private float _duration;
    private bool _explosive;
    private AttackHandler _shooter;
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

    public void Initialize(int damage, float speed, float duration = 4f, bool explosive = false, AttackHandler shooter = null)
    {
        _damage = damage;
        _speed = speed;
        _duration = duration;
        _explosive = explosive;
        _shooter = shooter;
        _rigidbody.linearVelocity = transform.forward * _speed;

        if (_explosive)
            ExplosiveShotgun.TintPellet(gameObject);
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

        if (_explosive)
        {
            Explode(enemyHealth);
            return;
        }

        enemyHealth.DealDamage(_damage);
        Destroy(gameObject);
    }

    private void Explode(EnemyHealth directHit)
    {
        var damaged = new HashSet<EnemyHealth>();
        Collider[] hits = Physics.OverlapSphere(transform.position, ExplosiveShotgun.BlastRadius);
        foreach (var hit in hits)
        {
            if (hit == null || !hit.TryGetComponent(out EnemyHealth enemy))
                continue;
            if (!damaged.Add(enemy))
                continue;

            enemy.DealDamage(_damage);
        }

        if (directHit != null && damaged.Add(directHit))
            directHit.DealDamage(_damage);

        if (_shooter != null)
            _shooter.ReportExplosiveBlast(transform.position, ExplosiveShotgun.BlastRadius);

        Destroy(gameObject);
    }
}
