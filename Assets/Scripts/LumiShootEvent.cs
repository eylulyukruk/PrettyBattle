using UnityEngine;

public class LumiShootEvent : MonoBehaviour
{
    private PlayerShooting playerShooting;
    private EnemyAI enemyAI;

    private void Awake()
    {
        playerShooting = GetComponentInParent<PlayerShooting>();
        enemyAI = GetComponentInParent<EnemyAI>();
    }

    public void FireLumiShot()
    {
        if (playerShooting != null)
        {
            playerShooting.Shoot();
        }
        else if (enemyAI != null)
        {
            enemyAI.ExecuteQueuedShot();
        }
    }
}
