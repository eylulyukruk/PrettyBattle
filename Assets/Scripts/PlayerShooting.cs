
using PrettyBattle.Audio;
using PrettyBattle.UI;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerShooting : MonoBehaviour
{
    [Header("References")]
    public Camera playerCamera;
    public Transform firePoint;
    public GameObject projectilePrefab;

    [Header("Shooting")]
    public float fireRate = 0.3f;
    public float aimDistance = 100f;

    [Header("Ammo System")]
    [Min(1)] public int maxAmmo = 6;
    [Min(0.1f)] public float ammoRechargeTime = 1.5f;

    public int CurrentAmmo => currentAmmo;
    public int MaxAmmo => Mathf.Max(1, maxAmmo);

    public float AmmoRechargeProgress =>
        currentAmmo >= MaxAmmo
            ? 1f
            : Mathf.Clamp01(rechargeTimer / Mathf.Max(0.1f, ammoRechargeTime));

    [Header("Aiming")]
    public LayerMask aimLayers = ~(1 << 2);

    [Header("Temporary Crosshair")]
    public bool showCrosshair = true;
    public float crosshairSize = 8f;
    public float crosshairGap = 5f;
    public float crosshairThickness = 2f;
    public Color crosshairColor = Color.white;

    private float nextFireTime;
    private int currentAmmo;
    private float rechargeTimer;

    private TeamMember teamMember;
    private Health health;
    private Animator animator;
    private BlizzAimController blizzAimController;

    private void Start()
    {
        teamMember = GetComponent<TeamMember>();
        health = GetComponent<Health>();
        animator = GetComponentInChildren<Animator>();
        blizzAimController = GetComponent<BlizzAimController>();

        currentAmmo = MaxAmmo;
        rechargeTimer = 0f;
    }

    private void Update()
    {
        if (GameCursorAndPauseManager.IsPaused)
            return;

        UpdateAmmoRecharge();

        if (GameCursorAndPauseManager.ShouldSuppressCombatInput)
        {
            return;
        }

        if (MatchManager.Instance != null && !MatchManager.Instance.IsCombatActive)
        {
            return;
        }

        if (Mouse.current == null ||
            playerCamera == null ||
            firePoint == null ||
            projectilePrefab == null ||
            teamMember == null)
        {
            return;
        }

        if (Mouse.current.leftButton.isPressed &&
            Time.time >= nextFireTime &&
            currentAmmo > 0)
        {
            if (animator != null)
            {
                animator.SetTrigger("Shoot");
            }

            nextFireTime = Time.time + fireRate;
        }
    }

    private void UpdateAmmoRecharge()
    {
        if (currentAmmo >= MaxAmmo)
        {
            rechargeTimer = 0f;
            return;
        }

        rechargeTimer += Time.deltaTime;

        float interval = Mathf.Max(0.1f, ammoRechargeTime);

        while (rechargeTimer >= interval &&
               currentAmmo < MaxAmmo)
        {
            rechargeTimer -= interval;
            currentAmmo++;
        }

        if (currentAmmo >= MaxAmmo)
        {
            rechargeTimer = 0f;
        }
    }

    public void Shoot()
    {
        if (GameCursorAndPauseManager.IsPaused)
            return;

        if (MatchManager.Instance != null && !MatchManager.Instance.IsCombatActive)
        {
            return;
        }

        if (currentAmmo <= 0 ||
            playerCamera == null ||
            firePoint == null ||
            projectilePrefab == null ||
            teamMember == null)
        {
            return;
        }

        // Aim from the center of the camera.
        Ray ray = playerCamera.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f)
        );

        Vector3 targetPoint = ray.GetPoint(aimDistance);

        RaycastHit[] hits = Physics.RaycastAll(
            ray,
            aimDistance,
            aimLayers,
            QueryTriggerInteraction.Ignore
        );

        float closestDistance = float.MaxValue;

        foreach (RaycastHit hit in hits)
        {
            // Ignore the shooter's own colliders.
            if (hit.collider.transform == transform ||
                hit.collider.transform.IsChildOf(transform))
            {
                continue;
            }

            if (hit.distance < closestDistance)
            {
                closestDistance = hit.distance;
                targetPoint = hit.point;
            }
        }

        // Blizz uses its snowball landing marker.
        if (blizzAimController != null &&
            blizzAimController.isActiveAndEnabled &&
            projectilePrefab.GetComponent<SnowballProjectile>() != null)
        {
            targetPoint = blizzAimController.TargetPoint;
        }

        Vector3 toTarget = targetPoint - firePoint.position;

        if (toTarget.sqrMagnitude < 0.0001f)
        {
            return;
        }

        Vector3 shootDirection = toTarget.normalized;

        GameObject bullet = Instantiate(
            projectilePrefab,
            firePoint.position,
            Quaternion.LookRotation(shootDirection)
        );

        SnowballProjectile snowball =
            bullet.GetComponent<SnowballProjectile>();

        if (snowball != null)
        {
            snowball.Initialize(
                targetPoint,
                teamMember.teamID,
                transform
            );
        }
        else if (bullet.TryGetComponent<LumiEnergyBolt>(
            out LumiEnergyBolt energyBolt))
        {
            energyBolt.Initialize(
                teamMember.teamID,
                transform
            );
        }
        else
        {
            Projectile projectile =
                bullet.GetComponent<Projectile>();

            if (projectile != null)
            {
                projectile.Initialize(
                    shootDirection,
                    teamMember.teamID,
                    transform
                );
            }
        }

        // Spend ammo only when a projectile is created.
        currentAmmo--;

        FighterId firedFighter = snowball != null ? FighterId.Blizz : FighterId.Lumi;
        PrettyBattleAudioManager.PlayFighterLaunch(firedFighter, true, firePoint.position);

        if (health != null)
        {
            health.NotifyShotFired();
        }
    }

    private void OnGUI()
    {
        if (!showCrosshair ||
            playerCamera == null ||
            !playerCamera.isActiveAndEnabled ||
            GameCursorAndPauseManager.IsPaused)
        {
            return;
        }

        if (MatchManager.Instance != null)
        {
            MatchPhase phase = MatchManager.Instance.CurrentPhase;
            if (phase != MatchPhase.CombatActive && phase != MatchPhase.PreRoundCountdown)
            {
                return;
            }
        }

        float centerX = Screen.width * 0.5f;
        float centerY = Screen.height * 0.5f;

        float size = Mathf.Max(1f, crosshairSize);
        float gap = Mathf.Max(0f, crosshairGap);
        float thickness = Mathf.Max(1f, crosshairThickness);

        Color previousColor = GUI.color;
        GUI.color = crosshairColor;

        Texture2D pixel = Texture2D.whiteTexture;

        GUI.DrawTexture(
            new Rect(
                centerX - gap - size,
                centerY - thickness * 0.5f,
                size,
                thickness
            ),
            pixel
        );

        GUI.DrawTexture(
            new Rect(
                centerX + gap,
                centerY - thickness * 0.5f,
                size,
                thickness
            ),
            pixel
        );

        GUI.DrawTexture(
            new Rect(
                centerX - thickness * 0.5f,
                centerY - gap - size,
                thickness,
                size
            ),
            pixel
        );

        GUI.DrawTexture(
            new Rect(
                centerX - thickness * 0.5f,
                centerY + gap,
                thickness,
                size
            ),
            pixel
        );

        GUI.color = previousColor;
    }
}
