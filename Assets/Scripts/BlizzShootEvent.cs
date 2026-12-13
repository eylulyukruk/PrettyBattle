using UnityEngine;

public class BlizzShootEvent : MonoBehaviour
{
    private PlayerShooting playerShooting;
    private BlizzLauncherRig launcherRig;
    private EnemyAI enemyAI;

    private void Awake()
    {
        playerShooting = GetComponentInParent<PlayerShooting>();
        launcherRig = GetComponentInParent<BlizzLauncherRig>();
        enemyAI = GetComponentInParent<EnemyAI>();
    }

    public void FireSnowball()
    {
        if (playerShooting != null)
        {
            int ammoBefore = playerShooting.CurrentAmmo;
            playerShooting.Shoot();

            // Trigger launcher recoil & icy muzzle burst ONLY when a snowball actually launched
            if (launcherRig != null && playerShooting.CurrentAmmo < ammoBefore)
            {
                launcherRig.TriggerFireEffects();
            }
        }
        else if (enemyAI != null)
        {
            enemyAI.ExecuteQueuedShot();
        }
    }
}
