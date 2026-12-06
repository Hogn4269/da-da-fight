using UnityEngine;
using TMPro; 

public class GameTimerUI : MonoBehaviour
{
    [Header("Setting")]
    [SerializeField] private EnemySpawner enemySpawner; 
    [SerializeField] private TMP_Text timerText;       

    private void Update()
    {
        if (enemySpawner != null && timerText != null)
        {
            float time = enemySpawner.GameTime;
            
            int minutes = Mathf.FloorToInt(time / 60f);
            int seconds = Mathf.FloorToInt(time % 60f);
            
            timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
        }
    }
}