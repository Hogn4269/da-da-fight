using UnityEngine;
using System.Collections.Generic;

// 1. 定義力場每個等級嘅數值
[System.Serializable]
public struct AuraLevelData
{
    public float radius;      
    public float tickRate;    
    public int damage;        
}

[CreateAssetMenu(fileName = "AuraData", menuName = "Attacks/Aura")]
public class AuraData : AttackData
{
    [Header("Aura Data Levels")]
    [SerializeField] private List<AuraLevelData> levels = new List<AuraLevelData>();

    public AuraLevelData GetLevelData(int level)
    {
        level = Mathf.Clamp(level, 0, levels.Count - 1);
        return levels[level];
    }

   
    // Level index is 0-based. The last configured row is Count - 1, same rule as AttackData.
    public override int maxLevel => levels.Count - 1; 
}