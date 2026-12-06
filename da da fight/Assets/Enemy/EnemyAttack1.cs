using UnityEngine;
using System;

public class EnemyAttack1 : MonoBehaviour
{
    [SerializeField] private int _damage = 10;

    private float _lastAttackTime;

    private void OnCollisionStay(Collision other)
    {
        if (_lastAttackTime + 1f > Time.time)
            return;

        if (!other.transform.TryGetComponent(out PlayerHealth playerHealth) || !playerHealth.isOwner)
            return;

        _lastAttackTime = Time.time;
        playerHealth.ChangeHealth(-_damage);
    }
}
