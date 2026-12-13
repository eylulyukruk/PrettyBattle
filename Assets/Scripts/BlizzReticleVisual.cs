using UnityEngine;

/// <summary>
/// Reference-matched Magical Ice AoE Ground Reticle for Blizz:
/// - Layer A: Bright Central Snowflake Pinpoint
/// - Layer B: Translucent Inner Frost / Slow Field Disc
/// - Intermediate Concentric Glowing Cyan Ring
/// - Layer C: Decorative Outer Frost Rune Ring (exact gameplay explosionRadius * 2 diameter!)
/// - Subtle expanding Frost Ripple + Rising Crystal Sparkles
/// </summary>
public class BlizzReticleVisual : MonoBehaviour
{
    [Header("Visual Layers (Quads lying flat in XZ)")]
    public GameObject visualRoot;
    public Transform innerFrostField;
    public Transform outerRuneRing;
    public Transform innerConcentricRing;
    public Transform snowflakePinpoint;
    public Transform rippleRing;
    public MeshRenderer rippleRenderer;
    public ParticleSystem frostSparkles;

    [Header("Surface Alignment")]
    public float surfaceOffset = 0.08f;
    public float positionSmoothSpeed = 32f;
    public float rotationSmoothSpeed = 24f;

    [Header("Animation")]
    public float outerRuneSpinSpeed = 14f;
    public float innerRingSpinSpeed = -22f;
    public float pulseSpeed = 3.2f;
    public float rippleCycleSeconds = 1.45f;

    private bool isVisible;
    private float currentRadius = 2f;
    private float animTime;
    private bool hasSnappedOnce;
    private MaterialPropertyBlock rippleMpb;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private void Awake()
    {
        rippleMpb = new MaterialPropertyBlock();
        SetVisible(false);
    }

    public void SetVisible(bool visible)
    {
        isVisible = visible;
        if (visualRoot != null && visualRoot.activeSelf != visible)
        {
            visualRoot.SetActive(visible);
        }

        if (frostSparkles != null)
        {
            if (visible && !frostSparkles.isPlaying) frostSparkles.Play();
            else if (!visible && frostSparkles.isPlaying) frostSparkles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        if (!visible)
        {
            hasSnappedOnce = false;
        }
    }

    public void UpdateReticle(Vector3 impactPoint, Vector3 surfaceNormal, float aoeRadius, bool visible)
    {
        SetVisible(visible);
        if (!visible)
            return;

        currentRadius = Mathf.Max(0.25f, aoeRadius);
        Vector3 safeNormal = surfaceNormal.sqrMagnitude > 0.001f ? surfaceNormal.normalized : Vector3.up;
        Vector3 targetPos = impactPoint + safeNormal * surfaceOffset;
        Quaternion targetRot = Quaternion.FromToRotation(Vector3.up, safeNormal);

        if (!hasSnappedOnce || !Application.isPlaying)
        {
            transform.position = targetPos;
            transform.rotation = targetRot;
            hasSnappedOnce = true;
        }
        else
        {
            float posT = 1f - Mathf.Exp(-positionSmoothSpeed * Time.deltaTime);
            float rotT = 1f - Mathf.Exp(-rotationSmoothSpeed * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, targetPos, posT);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotT);
        }

        ApplyRadiusAndAnimate(Application.isPlaying ? Time.deltaTime : 0f);
    }

    private void ApplyRadiusAndAnimate(float dt)
    {
        animTime += dt;
        // Exact AoE diameter = explosionRadius * 2f!
        float diameter = currentRadius * 2f;
        float pulse = 1f + Mathf.Sin(animTime * pulseSpeed) * 0.03f;

        if (innerFrostField != null)
        {
            float d = diameter * 0.94f;
            innerFrostField.localScale = new Vector3(d, d, 1f);
            innerFrostField.localPosition = new Vector3(0f, 0.002f, 0f);
        }

        if (outerRuneRing != null)
        {
            float d = diameter * 1.02f; // outer glow edge aligns cleanly to exact explosionRadius
            outerRuneRing.localScale = new Vector3(d, d, 1f);
            outerRuneRing.localPosition = new Vector3(0f, 0.008f, 0f);
            outerRuneRing.localRotation = Quaternion.Euler(90f, animTime * outerRuneSpinSpeed, 0f);
        }

        if (innerConcentricRing != null)
        {
            float d = diameter * 0.62f * pulse;
            innerConcentricRing.localScale = new Vector3(d, d, 1f);
            innerConcentricRing.localPosition = new Vector3(0f, 0.012f, 0f);
            innerConcentricRing.localRotation = Quaternion.Euler(90f, animTime * innerRingSpinSpeed, 0f);
        }

        if (snowflakePinpoint != null)
        {
            float d = diameter * 0.34f * (1f + Mathf.Sin(animTime * (pulseSpeed * 1.35f)) * 0.055f);
            snowflakePinpoint.localScale = new Vector3(d, d, 1f);
            snowflakePinpoint.localPosition = new Vector3(0f, 0.018f, 0f);
            snowflakePinpoint.localRotation = Quaternion.Euler(90f, Mathf.Sin(animTime * 0.8f) * 6f, 0f);
        }

        if (rippleRing != null)
        {
            float cycle = Mathf.Repeat(animTime / Mathf.Max(0.25f, rippleCycleSeconds), 1f);
            float rd = Mathf.Lerp(diameter * 0.28f, diameter * 0.98f, cycle);
            rippleRing.localScale = new Vector3(rd, rd, 1f);
            rippleRing.localPosition = new Vector3(0f, 0.015f, 0f);

            if (rippleRenderer != null)
            {
                if (rippleMpb == null) rippleMpb = new MaterialPropertyBlock();
                float fade = Mathf.Sin(cycle * Mathf.PI) * (1f - cycle * 0.35f);
                Color col = new Color(0.45f, 1.35f, 1.75f, fade * 0.72f);
                rippleMpb.SetColor(BaseColorId, col);
                rippleMpb.SetColor(ColorId, col);
                rippleRenderer.SetPropertyBlock(rippleMpb);
            }
        }

        if (frostSparkles != null)
        {
            var shape = frostSparkles.shape;
            shape.radius = currentRadius * 0.88f;
        }
    }

    public void ApplyEditorPreview(Vector3 impactPoint, Vector3 surfaceNormal, float aoeRadius)
    {
        animTime = 0.45f;
        hasSnappedOnce = false;
        UpdateReticle(impactPoint, surfaceNormal, aoeRadius, true);
    }
}
