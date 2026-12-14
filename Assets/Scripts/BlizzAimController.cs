using PrettyBattle.UI;
using UnityEngine;

/// <summary>
/// Authoritative aiming & ballistic trajectory solver for Blizz.
/// Computes ONE shared collision-aware parabolic trajectory from Blizz's backpack launcher
/// muzzle so the trajectory ribbon, magical ice ground reticle, and actual SnowballProjectile
/// agree on the exact impact location. Respects MatchManager.IsCombatActive.
/// </summary>
public class BlizzAimController : MonoBehaviour
{
    [Header("References")]
    public Camera playerCamera;
    public Transform landingMarker;
    public Transform firePoint;
    public SnowballProjectile snowballPrefab;
    public BlizzReticleVisual reticleVisual;

    [Header("Aim Settings")]
    public float maxRange = 18f;
    public float minRange = 2.2f;
    public float markerHeight = 0.04f;
    public LayerMask aimLayers = ~(1 << 2);
    public LayerMask trajectoryCollisionLayers = ~(1 << 2);
    [Range(12, 64)]
    public int trajectorySampleCount = 36;

    // Preserved public TargetPoint used by PlayerShooting.Shoot() -> SnowballProjectile.Initialize()
    public Vector3 TargetPoint { get; private set; }

    // Shared authoritative trajectory state read by BlizzTrajectoryRenderer & BlizzLauncherRig
    public bool IsAimingActive { get; private set; }
    public bool HasValidImpact { get; private set; }
    public Vector3 PredictedImpactPoint { get; private set; }
    public Vector3 PredictedImpactNormal { get; private set; } = Vector3.up;
    public Vector3 LaunchVelocity { get; private set; }
    public float FlightTime { get; private set; }
    public Vector3[] ArcPoints => arcPoints;
    public int ArcPointCount { get; private set; }

    private Health health;
    private PlayerShooting playerShooting;
    private Vector3[] arcPoints;

    private void Awake()
    {
        health = GetComponent<Health>();
        playerShooting = GetComponent<PlayerShooting>();
        EnsureArcBuffer();

        if (firePoint == null && playerShooting != null)
            firePoint = playerShooting.firePoint;

        if (snowballPrefab == null && playerShooting != null && playerShooting.projectilePrefab != null)
            snowballPrefab = playerShooting.projectilePrefab.GetComponent<SnowballProjectile>();

        if (reticleVisual == null && landingMarker != null)
            reticleVisual = landingMarker.GetComponent<BlizzReticleVisual>();
    }

    private void OnDisable()
    {
        IsAimingActive = false;
        HasValidImpact = false;
        ArcPointCount = 0;
        if (reticleVisual != null)
            reticleVisual.SetVisible(false);
    }

    private void LateUpdate()
    {
        EnsureArcBuffer();

        if (playerCamera == null)
            playerCamera = Camera.main;

        bool combatAllowed = (MatchManager.Instance == null || MatchManager.Instance.IsCombatActive)
                             && !GameCursorAndPauseManager.IsPaused;
        bool alive = health == null || health.CurrentHealth > 0f;

        if (!combatAllowed || !alive || playerCamera == null || firePoint == null || snowballPrefab == null)
        {
            IsAimingActive = false;
            HasValidImpact = false;
            ArcPointCount = 0;
            if (reticleVisual != null)
                reticleVisual.SetVisible(false);
            return;
        }

        IsAimingActive = true;

        // 1. Resolve player camera aim point (strictly ignoring Blizz's own colliders!)
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        Vector3 rawAimPoint = ray.GetPoint(maxRange);

        RaycastHit[] camHits = Physics.RaycastAll(ray, 120f, aimLayers, QueryTriggerInteraction.Ignore);
        if (camHits != null && camHits.Length > 0)
        {
            float bestDist = float.MaxValue;
            for (int i = 0; i < camHits.Length; i++)
            {
                Transform ht = camHits[i].collider.transform;
                if (ht == transform || ht.IsChildOf(transform))
                    continue;
                if (camHits[i].distance < bestDist)
                {
                    bestDist = camHits[i].distance;
                    rawAimPoint = camHits[i].point;
                }
            }
        }

        // 2. Clamp horizontal aim distance cleanly to [minRange .. maxRange]
        Vector3 horizontal = rawAimPoint - transform.position;
        horizontal.y = 0f;
        float dist = horizontal.magnitude;
        if (dist < minRange)
        {
            Vector3 fwd = playerCamera.transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = transform.forward;
            horizontal = fwd.normalized * minRange;
        }
        else if (dist > maxRange)
        {
            horizontal = horizontal.normalized * maxRange;
        }

        Vector3 plannedGround = transform.position + horizontal;

        // 3. Snap planned target Y to the valid surface below (supporting terraces, stairs, courtyard)
        Vector3 downOrigin = new Vector3(plannedGround.x, Mathf.Max(rawAimPoint.y + 4f, transform.position.y + 8f), plannedGround.z);
        RaycastHit[] groundHits = Physics.RaycastAll(downOrigin, Vector3.down, 40f, aimLayers, QueryTriggerInteraction.Ignore);
        if (groundHits != null && groundHits.Length > 0)
        {
            float bestDist = float.MaxValue;
            bool foundGround = false;
            for (int i = 0; i < groundHits.Length; i++)
            {
                Transform ht = groundHits[i].collider.transform;
                if (ht == transform || ht.IsChildOf(transform))
                    continue;
                if (groundHits[i].distance < bestDist)
                {
                    bestDist = groundHits[i].distance;
                    plannedGround.y = groundHits[i].point.y;
                    foundGround = true;
                }
            }
            if (!foundGround)
                plannedGround.y = transform.position.y;
        }
        else
        {
            plannedGround.y = transform.position.y;
        }

        // Authoritative target passed into SnowballProjectile.Initialize()
        TargetPoint = plannedGround;

        // 4. Run the EXACT SAME ballistic equation + SphereCast collision check as SnowballProjectile!
        Vector3 start = firePoint.position;
        float gravity = snowballPrefab.EffectiveGravity;
        float arcHeight = snowballPrefab.arcHeight;
        float collisionRadius = snowballPrefab.collisionRadius > 0.005f
            ? snowballPrefab.collisionRadius
            : SnowballTrajectory.DefaultCollisionRadius;

        LaunchVelocity = SnowballTrajectory.CalculateVelocity(start, TargetPoint, arcHeight, gravity);
        FlightTime = SnowballTrajectory.CalculateFlightTime(start, TargetPoint, arcHeight, gravity);

        SnowballArcResult sim = SnowballTrajectory.SimulateArc(
            start,
            LaunchVelocity,
            FlightTime,
            gravity,
            collisionRadius,
            trajectoryCollisionLayers,
            transform,
            arcPoints,
            trajectorySampleCount);

        ArcPointCount = sim.PointCount;
        HasValidImpact = sim.HitSurface && sim.PointCount >= 2;
        PredictedImpactPoint = sim.HitSurface ? sim.ImpactPoint : TargetPoint;
        PredictedImpactNormal = sim.HitSurface ? sim.ImpactNormal : Vector3.up;

        // 5. Update Magical Ice Ground Reticle (sized accurately to explosionRadius!)
        if (reticleVisual != null)
        {
            reticleVisual.UpdateReticle(
                PredictedImpactPoint,
                PredictedImpactNormal,
                snowballPrefab.explosionRadius,
                HasValidImpact);
        }
        else if (landingMarker != null)
        {
            landingMarker.position = PredictedImpactPoint + PredictedImpactNormal * markerHeight;
        }
    }

    private void EnsureArcBuffer()
    {
        int needed = Mathf.Max(16, trajectorySampleCount + 2);
        if (arcPoints == null || arcPoints.Length < needed)
            arcPoints = new Vector3[needed];
    }
}
