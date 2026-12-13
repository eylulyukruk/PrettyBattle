using UnityEngine;

public struct SnowballArcResult
{
    public int PointCount;
    public bool HitSurface;
    public Vector3 ImpactPoint;
    public Vector3 ImpactNormal;
    public float ImpactTime;
}

public static class SnowballTrajectory
{
    public const float DefaultCollisionRadius = 0.16f;

    public static float CalculateFlightTime(
        Vector3 start,
        Vector3 target,
        float arcHeight,
        float gravity)
    {
        float gravityMagnitude = Mathf.Max(0.01f, Mathf.Abs(gravity));
        float safeArc = Mathf.Max(0.15f, arcHeight);
        float apexHeight = Mathf.Max(start.y, target.y) + safeArc;

        float rise = Mathf.Max(0.01f, apexHeight - start.y);
        float fall = Mathf.Max(0.01f, apexHeight - target.y);

        float timeUp = Mathf.Sqrt(2f * rise / gravityMagnitude);
        float timeDown = Mathf.Sqrt(2f * fall / gravityMagnitude);
        return Mathf.Max(0.05f, timeUp + timeDown);
    }

    public static Vector3 CalculateVelocity(
        Vector3 start,
        Vector3 target,
        float arcHeight,
        float gravity)
    {
        float gravityMagnitude = Mathf.Max(0.01f, Mathf.Abs(gravity));
        float safeArc = Mathf.Max(0.15f, arcHeight);

        // Apex is always above both the start and target.
        float apexHeight = Mathf.Max(start.y, target.y) + safeArc;
        float rise = Mathf.Max(0.01f, apexHeight - start.y);
        float totalTime = CalculateFlightTime(start, target, safeArc, gravity);

        Vector3 horizontal = target - start;
        horizontal.y = 0f;

        Vector3 horizontalVelocity = horizontal / totalTime;
        float verticalVelocity = Mathf.Sqrt(2f * gravityMagnitude * rise);

        return horizontalVelocity + Vector3.up * verticalVelocity;
    }

    public static Vector3 CalculatePosition(
        Vector3 start,
        Vector3 initialVelocity,
        float elapsedTime,
        float gravity)
    {
        return start +
               initialVelocity * elapsedTime +
               0.5f * Vector3.up * gravity * elapsedTime * elapsedTime;
    }

    /// <summary>
    /// Shared collision-aware ballistic simulation used by Blizz's preview trajectory
    /// and ground reticle so the displayed arc stops at the exact first surface
    /// that SnowballProjectile will collide with. Zero heap allocations beyond Physics hits.
    /// </summary>
    public static SnowballArcResult SimulateArc(
        Vector3 start,
        Vector3 initialVelocity,
        float nominalFlightTime,
        float gravity,
        float collisionRadius,
        LayerMask collisionMask,
        Transform ignoreRoot,
        Vector3[] outPoints,
        int sampleCount)
    {
        SnowballArcResult result = new SnowballArcResult
        {
            PointCount = 0,
            HitSurface = false,
            ImpactPoint = start,
            ImpactNormal = Vector3.up,
            ImpactTime = nominalFlightTime
        };

        if (outPoints == null || outPoints.Length < 2)
            return result;

        int steps = Mathf.Clamp(sampleCount, 4, outPoints.Length);
        // Simulate slightly past nominalFlightTime so descending arcs reliably intersect sloped floors below target.y
        float maxSimTime = nominalFlightTime * 1.18f;
        float dt = maxSimTime / (steps - 1);

        Vector3 prevPos = start;
        outPoints[0] = start;
        int written = 1;

        for (int i = 1; i < steps; i++)
        {
            float t = dt * i;
            Vector3 nextPos = CalculatePosition(start, initialVelocity, t, gravity);
            Vector3 seg = nextPos - prevPos;
            float dist = seg.magnitude;

            if (dist > 0.0005f)
            {
                Vector3 dir = seg / dist;
                RaycastHit[] hits = collisionRadius > 0.005f
                    ? Physics.SphereCastAll(prevPos, collisionRadius, dir, dist, collisionMask, QueryTriggerInteraction.Ignore)
                    : Physics.RaycastAll(prevPos, dir, dist, collisionMask, QueryTriggerInteraction.Ignore);

                if (hits != null && hits.Length > 0)
                {
                    float bestDist = float.MaxValue;
                    bool found = false;
                    RaycastHit bestHit = default;

                    for (int h = 0; h < hits.Length; h++)
                    {
                        RaycastHit hit = hits[h];
                        if (hit.collider == null) continue;
                        if (ignoreRoot != null &&
                            (hit.collider.transform == ignoreRoot || hit.collider.transform.IsChildOf(ignoreRoot)))
                            continue;

                        // SphereCastAll can report distance==0 with point==(0,0,0) when starting overlapped; filter cleanly
                        if (hit.distance <= 0.0001f && hit.point == Vector3.zero)
                            continue;

                        if (hit.distance < bestDist)
                        {
                            bestDist = hit.distance;
                            bestHit = hit;
                            found = true;
                        }
                    }

                    if (found)
                    {
                        Vector3 hitPt = bestHit.point;
                        Vector3 hitNorm = bestHit.normal.sqrMagnitude > 0.001f ? bestHit.normal.normalized : Vector3.up;
                        outPoints[written] = hitPt;
                        written++;

                        result.PointCount = written;
                        result.HitSurface = true;
                        result.ImpactPoint = hitPt;
                        result.ImpactNormal = hitNorm;
                        result.ImpactTime = dt * (i - 1) + dt * Mathf.Clamp01(bestDist / dist);
                        return result;
                    }
                }
            }

            outPoints[written] = nextPos;
            written++;
            prevPos = nextPos;
        }

        result.PointCount = written;
        result.HitSurface = true;
        result.ImpactPoint = outPoints[written - 1];
        result.ImpactNormal = Vector3.up;
        result.ImpactTime = maxSimTime;
        return result;
    }
}
