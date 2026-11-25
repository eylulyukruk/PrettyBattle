
using UnityEngine;

public static class SnowballTrajectory
{
    public static Vector3 CalculateVelocity(
        Vector3 start,
        Vector3 target,
        float arcHeight,
        float gravity)
    {
        float gravityMagnitude = Mathf.Abs(gravity);

        float heightDifference = target.y - start.y;

        // Apex is above both the start and target.
        float apexHeight =
            Mathf.Max(start.y, target.y) + arcHeight;

        float rise = apexHeight - start.y;
        float fall = apexHeight - target.y;

        float timeUp = Mathf.Sqrt(
            2f * rise / gravityMagnitude
        );

        float timeDown = Mathf.Sqrt(
            2f * fall / gravityMagnitude
        );

        float totalTime = timeUp + timeDown;

        Vector3 horizontal = target - start;
        horizontal.y = 0f;

        Vector3 horizontalVelocity =
            horizontal / totalTime;

        float verticalVelocity =
            Mathf.Sqrt(2f * gravityMagnitude * rise);

        return horizontalVelocity +
               Vector3.up * verticalVelocity;
    }

    public static Vector3 CalculatePosition(
        Vector3 start,
        Vector3 initialVelocity,
        float elapsedTime,
        float gravity)
    {
        return start +
               initialVelocity * elapsedTime +
               0.5f * Vector3.up *
               gravity * elapsedTime * elapsedTime;
    }
}
