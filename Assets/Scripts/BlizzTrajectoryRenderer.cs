
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class BlizzTrajectoryRenderer : MonoBehaviour
{
    [Header("References")]
    public Transform firePoint;
    public BlizzAimController aimController;
    public SnowballProjectile snowballPrefab;

    [Header("Trajectory")]
    [Range(5, 100)]
    public int resolution = 30;

    private LineRenderer lineRenderer;

    void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();
        lineRenderer.useWorldSpace = true;
    }

    void LateUpdate()
    {
        if (firePoint == null ||
            aimController == null ||
            snowballPrefab == null)
        {
            lineRenderer.enabled = false;
            return;
        }

        lineRenderer.enabled = true;

        Vector3 start = firePoint.position;
        Vector3 target = aimController.TargetPoint;

        float gravity = snowballPrefab.gravity;
        float arcHeight = snowballPrefab.arcHeight;

        Vector3 initialVelocity =
            SnowballTrajectory.CalculateVelocity(
                start,
                target,
                arcHeight,
                gravity
            );

        float g = Mathf.Abs(gravity);

        float apexHeight =
            Mathf.Max(start.y, target.y) + arcHeight;

        float rise = apexHeight - start.y;
        float fall = apexHeight - target.y;

        float totalTime =
            Mathf.Sqrt(2f * rise / g) +
            Mathf.Sqrt(2f * fall / g);

        lineRenderer.positionCount = resolution;

        for (int i = 0; i < resolution; i++)
        {
            float t = totalTime *
                i / (resolution - 1f);

            Vector3 position =
                SnowballTrajectory.CalculatePosition(
                    start,
                    initialVelocity,
                    t,
                    gravity
                );

            lineRenderer.SetPosition(i, position);
        }
    }
}
