
using UnityEngine;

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

            foreach (RaycastHit hit in hits)
            {
                if (owner != null &&
                    (hit.collider.transform == owner ||
                     hit.collider.transform.IsChildOf(owner)))
                {
                    continue;
                }

                // Collision response will be added next.
                Destroy(gameObject);
                return;
            }
        }

        transform.position = nextPosition;
        elapsedTime = nextTime;
    }
}
