using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public struct ShotgunLevelData
{
    public int projectileCount; 
    public float spreadAngle;   
    public int damage;          
    public float cooldown;      
    public float speed;         
    public float duration;      
}

[CreateAssetMenu(fileName = "ShotgunData", menuName = "Attacks/Shotgun")]
public class ShotgunData : AttackData
{
    [Header("散彈等級設定")]
    [SerializeField] private List<ShotgunLevelData> levels = new List<ShotgunLevelData>();

    
    public GameObject projectilePrefab; 

    public ShotgunLevelData GetLevelData(int level)
    {
        level = Mathf.Clamp(level, 0, levels.Count - 1);
        return levels[level];
    }

    // Level index is 0-based. The last configured row is Count - 1, same rule as AttackData.
    public override int maxLevel => levels.Count - 1; 
}