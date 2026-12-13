using UnityEngine;

public class BlizzShootEvent : MonoBehaviour
{
    private PlayerShooting playerShooting;
    private BlizzLauncherRig launcherRig;

    private void Awake()
    {
        playerShooting = GetComponentInParent<PlayerShooting>();
        launcherRig = GetComponentInParent<BlizzLauncherRig>();
    }

    public void FireSnowball()
    {
        if (playerShooting == null)
            return;

        int ammoBefore = playerShooting.CurrentAmmo;
        playerShooting.Shoot();

        // Trigger launcher recoil & icy muzzle burst ONLY when a snowball actually launched
        if (launcherRig != null && playerShooting.CurrentAmmo < ammoBefore)
        {
            launcherRig.TriggerFireEffects();
        }
    }
}
