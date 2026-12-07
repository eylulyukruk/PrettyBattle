
using UnityEngine;

public class LumiShootEvent : MonoBehaviour
{
    private PlayerShooting playerShooting;

    private void Awake()
    {
        playerShooting = GetComponentInParent<PlayerShooting>();
    }

    public void FireLumiShot()
    {
        if (playerShooting != null)
        {
            playerShooting.Shoot();
        }
    }
}
