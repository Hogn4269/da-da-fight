using UnityEngine;
using PurrNet;

public class BossProjectile : MonoBehaviour
{
    [SerializeField] private float speed = 6f;
    [SerializeField] private int damage = 10;
    [SerializeField] private float lifetime = 4f;

    private void Update()
    {
        transform.position += transform.forward * speed * Time.deltaTime;

        lifetime -= Time.deltaTime;
        if (lifetime <= 0)
            Destroy(gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {
        var ph = other.GetComponentInParent<PlayerHealth>();

        // 只扣「自己機器擁有嘅玩家」→ 雙人各自判定，唔會雙重扣血
        if (ph != null && ph.isOwner && ph.currentHealth > 0)
        {
            ph.ChangeHealth(-damage);
            Destroy(gameObject);
        }
    }
}