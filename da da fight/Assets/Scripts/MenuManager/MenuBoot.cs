using UnityEngine;
public class MenuBoot : MonoBehaviour
{
    private void Awake() { Time.timeScale = 1f; EnemyHealth.currentBoss = null; }
}