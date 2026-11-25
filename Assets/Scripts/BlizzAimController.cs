
using UnityEngine;

public class BlizzAimController : MonoBehaviour
{
    [Header("References")]
    public Camera playerCamera;
    public Transform landingMarker;

    [Header("Aim Settings")]
    public float maxRange = 18f;
    public float markerHeight = 0.05f;
    public LayerMask aimLayers = ~(1 << 2);


    public Vector3 TargetPoint { get; private set; }
    private void Update()
    {
        if (playerCamera == null || landingMarker == null)
            return;

        Ray ray = playerCamera.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f)
        );

        Vector3 targetPoint;

        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            100f,
            aimLayers,
            QueryTriggerInteraction.Ignore))
        {
            targetPoint = hit.point;
        }
        else
        {
            targetPoint = ray.GetPoint(maxRange);
        }

        Vector3 offset = targetPoint - transform.position;
        offset.y = 0f;

        offset = Vector3.ClampMagnitude(
            offset,
            maxRange
        );

        Vector3 position = transform.position + offset;

        if (Physics.Raycast(
            position + Vector3.up * 20f,
            Vector3.down,
            out RaycastHit groundHit,
            50f,
            aimLayers,
            QueryTriggerInteraction.Ignore))
        {
            position.y = groundHit.point.y + markerHeight;
        }
        else
        {
            position.y = transform.position.y + markerHeight;
        }


        TargetPoint = position - Vector3.up * markerHeight;

        landingMarker.position = position;
    }
}
