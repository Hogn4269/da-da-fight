using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "Attacks/Fireball")]
public class FireballData : AttackData
{
    [System.Serializable]
    public struct LevelData
    {
        public int projectileCount;
        public int damage;
        public float cooldown;
        public float speed;
    }

    [SerializeField] private List<LevelData> _levels = new();
    public LevelData GetLevelData(int level) => _levels[Mathf.Clamp(level, 0, _levels.Count -1)];
}
