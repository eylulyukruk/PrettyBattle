using System.Collections.Generic;
using PrettyBattle.Audio;
using UnityEngine;

public class SnowballProjectile : MonoBehaviour
{
    [Header("Trajectory")]
    public float gravity = -9.81f;
    public float arcHeight = 3f;
    [Tooltip("Scales total snowball flight duration while preserving the exact curved arc shape (1.0 = original speed, 0.60 = 40% faster flight).")]
    [Range(0.30f, 1.50f)]
    public float flightDurationMultiplier = 0.60f;
    public float lifetime = 5f;
    public float collisionRadius = 0.16f;
    public LayerMask collisionMask = ~(1 << 2);

    /// <summary>
    /// Shared effective gravity used by BOTH BlizzAimController (preview/reticle) and
    /// SnowballProjectile (real flight). Scaling gravity by 1/m^2 preserves the exact
    /// parabolic arc geometry while multiplying flight duration by flightDurationMultiplier.
    /// </summary>
    public float EffectiveGravity
    {
        get
        {
            float m = Mathf.Clamp(flightDurationMultiplier, 0.30f, 1.50f);
            return gravity / (m * m);
        }
    }

    private Vector3 startPosition;
    private Vector3 initialVelocity;
    private float activeGravity;
    private float elapsedTime;
    private bool launched;

    private int ownerTeamID;
    private Transform owner;

    [Header("Explosion")]
    public float explosionRadius = 2f;
    public float explosionDamage = 15f;

    [Header("Slow Effect")]
    [Range(0f, 1f)] public float slowPercent = 0.25f;
    public float slowDuration = 1.5f;

    [Header("Impact VFX Materials")]
    public Material impactRuneRingMat;
    public Material impactSnowflakeMat;
    public Material impactStarburstMat;
    public Material impactSparkleMat;

    [Header("Visual Polish")]
    public float spinSpeed = 320f;

    public void Initialize(
        Vector3 targetPoint,
        int teamID,
        Transform shooter)
    {
        startPosition = transform.position;
        activeGravity = EffectiveGravity;

        initialVelocity =
            SnowballTrajectory.CalculateVelocity(
                startPosition,
                targetPoint,
                arcHeight,
                activeGravity
            );

        ownerTeamID = teamID;
        owner = shooter;
        elapsedTime = 0f;
        launched = true;

        Destroy(gameObject, lifetime);
    }

    private void Update()
    {
        if (!launched)
            return;

        // Clean up safely if the Knockout round has already ended
        if (MatchManager.Instance != null && !MatchManager.Instance.IsCombatActive)
        {
            Destroy(gameObject);
            return;
        }

        float nextTime = elapsedTime + Time.deltaTime;

        Vector3 nextPosition =
            SnowballTrajectory.CalculatePosition(
                startPosition,
                initialVelocity,
                nextTime,
                activeGravity
            );

        Vector3 movement = nextPosition - transform.position;
        float dist = movement.magnitude;

        if (dist > 0.0005f)
        {
            Vector3 dir = movement / dist;
            float rad = collisionRadius > 0.005f ? collisionRadius : SnowballTrajectory.DefaultCollisionRadius;

            // Exact same SphereCastAll collision check used by SnowballTrajectory.SimulateArc!
            RaycastHit[] hits = Physics.SphereCastAll(
                transform.position,
                rad,
                dir,
                dist,
                collisionMask,
                QueryTriggerInteraction.Ignore
            );

            if (hits != null && hits.Length > 0)
            {
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

                foreach (RaycastHit hit in hits)
                {
                    if (hit.collider == null) continue;
                    if (owner != null &&
                        (hit.collider.transform == owner ||
                         hit.collider.transform.IsChildOf(owner)))
                    {
                        continue;
                    }
                    if (hit.distance <= 0.0001f && hit.point == Vector3.zero)
                        continue;

                    Vector3 normal = hit.normal.sqrMagnitude > 0.001f ? hit.normal.normalized : Vector3.up;
                    Explode(hit.point, normal);
                    return;
                }
            }
        }

        transform.position = nextPosition;
        transform.Rotate(Vector3.right * (spinSpeed * Time.deltaTime), Space.Self);
        elapsedTime = nextTime;
    }

    private void Explode(Vector3 explosionPosition, Vector3 surfaceNormal)
    {
        if (!launched)
            return;
        launched = false;

        // Spawn crisp Ice AoE Impact VFX (visible & sized accurately to explosionRadius!)
        BlizzFrostImpactVfx.Spawn(
            explosionPosition,
            surfaceNormal,
            explosionRadius,
            impactRuneRingMat,
            impactSnowflakeMat,
            impactStarburstMat,
            impactSparkleMat
        );

        // Never apply gameplay damage or re-resolve rounds outside live combat
        if (MatchManager.Instance != null && !MatchManager.Instance.IsCombatActive)
        {
            Destroy(gameObject);
            return;
        }

        // Play Blizz snowball impact sound ONCE per explosion (never per damaged splash target).
        PrettyBattleAudioManager.PlayBlizzExplosion(explosionPosition);

        Collider[] colliders = Physics.OverlapSphere(
            explosionPosition,
            explosionRadius,
            ~0,
            QueryTriggerInteraction.Ignore
        );

        HashSet<Health> damagedTargets = new HashSet<Health>();

        foreach (Collider collider in colliders)
        {
            TeamMember targetTeam =
                collider.GetComponentInParent<TeamMember>();

            Health targetHealth =
                collider.GetComponentInParent<Health>();

            if (targetTeam == null || targetHealth == null)
                continue;

            // Never damage teammates or the shooter.
            if (targetTeam.teamID == ownerTeamID)
                continue;

            if (owner != null &&
                (targetHealth.transform == owner || targetHealth.transform.IsChildOf(owner)))
                continue;

            if (damagedTargets.Add(targetHealth))
            {
                targetHealth.TakeDamage(explosionDamage);

                MovementSlowEffect slowEffect =
                    targetHealth.GetComponent<MovementSlowEffect>();

                if (slowEffect != null)
                {
                    slowEffect.ApplySlow(slowPercent, slowDuration);
                }
            }
        }

        Destroy(gameObject);
    }
}
