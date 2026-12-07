
using UnityEngine;
using UnityEngine.UI;

public class AmmoUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerShooting playerShooting;
    [SerializeField] private Image[] ammoImages;

    [Header("Colors")]
    [SerializeField]
    private Color fullColor =
        new Color(1f, 0.68f, 0.33f, 1f);

    [SerializeField]
    private Color emptyColor =
        new Color(0.25f, 0.28f, 0.33f, 0.8f);

    private void LateUpdate()
    {
        if (playerShooting == null || ammoImages == null)
            return;

        int currentAmmo = playerShooting.CurrentAmmo;
        int maxAmmo = playerShooting.MaxAmmo;

        for (int i = 0; i < ammoImages.Length; i++)
        {
            if (ammoImages[i] == null)
                continue;

            ammoImages[i].enabled = i < maxAmmo;

            if (i < maxAmmo)
            {
                ammoImages[i].color =
                    i < currentAmmo ? fullColor : emptyColor;
            }
        }
    }
}
