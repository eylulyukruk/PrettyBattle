
using UnityEngine;
using System.Collections.Generic;

public class SnowballProjectile : MonoBehaviour
{
    [Header("Trajectory")]
    public float gravity = -9.81f;
    public float arcHeight = 3f;
    public float lifetime = 5f;

    private Vector3 startPosition;
    private Vector3 initialVelocity;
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


    public void Initialize(
        Vector3 targetPoint,
        int teamID,
        Transform shooter)
    {
        startPosition = transform.position;

        initialVelocity =
            SnowballTrajectory.CalculateVelocity(
                startPosition,
                targetPoint,
                arcHeight,
                gravity
            );

        ownerTeamID = teamID;
        owner = shooter;

        launched = true;
        Destroy(gameObject, lifetime);
    }

    void Update()
    {
        if (!launched)
            return;

        float nextTime = elapsedTime + Time.deltaTime;

        Vector3 nextPosition =
            SnowballTrajectory.CalculatePosition(
                startPosition,
                initialVelocity,
                nextTime,
                gravity
            );

        Vector3 movement =
            nextPosition - transform.position;

        if (movement.sqrMagnitude > 0.000001f)
        {

            RaycastHit[] hits = Physics.RaycastAll(
                transform.position,
                movement.normalized,
                movement.magnitude,
                ~0,
                QueryTriggerInteraction.Ignore
            );

            System.Array.Sort(
            hits,
            (a, b) => a.distance.CompareTo(b.distance)
             );

            foreach (RaycastHit hit in hits)
            {
                if (owner != null &&
                    (hit.collider.transform == owner ||
                     hit.collider.transform.IsChildOf(owner)))
                {
                    continue;
                }

                Explode(hit.point);
                return;
            }
        }

        transform.position = nextPosition;
        elapsedTime = nextTime;
    }

    private void Explode(Vector3 explosionPosition)
    {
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
                targetHealth.transform.IsChildOf(owner))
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
