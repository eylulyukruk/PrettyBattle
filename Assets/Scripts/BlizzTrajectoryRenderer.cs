using UnityEngine;

/// <summary>
/// Renders Blizz's glowing curved cyan ballistic trajectory ribbon with scrolling chevron
/// arrows, a soft outer glow halo, and restrained frost sparkle particles along the arc.
/// Consumes BlizzAimController's shared collision-clipped arc points (zero GC allocations).
/// </summary>
[RequireComponent(typeof(LineRenderer))]
public class BlizzTrajectoryRenderer : MonoBehaviour
{
    [Header("References")]
    public Transform firePoint;
    public BlizzAimController aimController;
    public SnowballProjectile snowballPrefab;
    public LineRenderer outerGlowLine;
    public ParticleSystem arcSparkles;

    [Header("Ribbon Visuals")]
    [Range(8, 64)]
    public int resolution = 48;
    public float mainRibbonWidth = 0.28f;
    public float outerGlowWidth = 0.54f;
    public float chevronScrollSpeed = 1.85f;
    public float tilesPerMeter = 0.44f;
    public float sparkleEmissionRate = 18f;

    private LineRenderer lineRenderer;
    private Material runtimeRibbonMat;
    private float uvOffsetX;
    private float sparkleAccumulator;
    private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
    private static readonly int MainTexId = Shader.PropertyToID("_MainTex");

    private void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();
        ConfigureLine(lineRenderer, mainRibbonWidth);
        if (outerGlowLine != null)
            ConfigureLine(outerGlowLine, outerGlowWidth);

        if (Application.isPlaying && lineRenderer.sharedMaterial != null)
        {
            runtimeRibbonMat = lineRenderer.material; // instanced cleanly once
        }
    }

    private void OnDisable()
    {
        SetLinesVisible(false);
    }

    private void LateUpdate()
    {
        if (aimController == null || !aimController.IsAimingActive || !aimController.HasValidImpact || aimController.ArcPointCount < 2)
        {
            SetLinesVisible(false);
            return;
        }

        Vector3[] pts = aimController.ArcPoints;
        int count = aimController.ArcPointCount;

        SetLinesVisible(true);
        ApplyPoints(pts, count);
        ScrollChevrons(pts, count, Time.deltaTime);
        EmitArcSparkles(pts, count, Time.deltaTime);
    }

    private void ConfigureLine(LineRenderer lr, float width)
    {
        if (lr == null) return;
        lr.useWorldSpace = true;
        lr.alignment = LineAlignment.View;
        lr.textureMode = LineTextureMode.Tile;
        lr.numCornerVertices = 2;
        lr.numCapVertices = 2;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;

        // Sleek ribbon tapering cleanly at muzzle & snowflake pinpoint (matching reference!)
        AnimationCurve curve = new AnimationCurve(
            new Keyframe(0.00f, width * 0.58f),
            new Keyframe(0.20f, width * 1.00f),
            new Keyframe(0.80f, width * 0.94f),
            new Keyframe(1.00f, width * 0.42f)
        );
        lr.widthCurve = curve;
        lr.widthMultiplier = 1f;
    }

    private void SetLinesVisible(bool visible)
    {
        if (lineRenderer != null && lineRenderer.enabled != visible)
            lineRenderer.enabled = visible;
        if (outerGlowLine != null && outerGlowLine.enabled != visible)
            outerGlowLine.enabled = visible;
        if (!visible && arcSparkles != null && arcSparkles.isPlaying)
            arcSparkles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    private void ApplyPoints(Vector3[] pts, int count)
    {
        lineRenderer.positionCount = count;
        for (int i = 0; i < count; i++)
            lineRenderer.SetPosition(i, pts[i]);

        if (outerGlowLine != null)
        {
            outerGlowLine.positionCount = count;
            for (int i = 0; i < count; i++)
                outerGlowLine.SetPosition(i, pts[i]);
        }
    }

    private void ScrollChevrons(Vector3[] pts, int count, float dt)
    {
        if (runtimeRibbonMat == null)
            return;

        // Negative U scroll moves '>' chevrons forward along the arc toward the landing pinpoint
        uvOffsetX = Mathf.Repeat(uvOffsetX - chevronScrollSpeed * dt, 1f);

        Vector2 scale = new Vector2(tilesPerMeter, 1f);
        Vector2 offset = new Vector2(uvOffsetX, 0f);

        if (runtimeRibbonMat.HasProperty(BaseMapId))
        {
            runtimeRibbonMat.SetTextureScale(BaseMapId, scale);
            runtimeRibbonMat.SetTextureOffset(BaseMapId, offset);
        }
        if (runtimeRibbonMat.HasProperty(MainTexId))
        {
            runtimeRibbonMat.SetTextureScale(MainTexId, scale);
            runtimeRibbonMat.SetTextureOffset(MainTexId, offset);
        }
    }

    private void EmitArcSparkles(Vector3[] pts, int count, float dt)
    {
        if (arcSparkles == null || count < 2)
            return;

        sparkleAccumulator += sparkleEmissionRate * dt;
        int emitCount = Mathf.Min(4, Mathf.FloorToInt(sparkleAccumulator));
        if (emitCount <= 0)
            return;

        sparkleAccumulator -= emitCount;

        for (int e = 0; e < emitCount; e++)
        {
            float t = Random.Range(0.06f, 0.94f);
            float fIdx = t * (count - 1);
            int idx0 = Mathf.Clamp(Mathf.FloorToInt(fIdx), 0, count - 2);
            Vector3 pos = Vector3.Lerp(pts[idx0], pts[idx0 + 1], fIdx - idx0);
            pos += Random.insideUnitSphere * 0.24f;

            var emitParams = new ParticleSystem.EmitParams
            {
                position = pos,
                velocity = Vector3.up * Random.Range(0.15f, 0.55f) + Random.insideUnitSphere * 0.22f,
                startSize = Random.Range(0.10f, 0.24f),
                startLifetime = Random.Range(0.35f, 0.65f)
            };
            arcSparkles.Emit(emitParams, 1);
        }
    }

    /// <summary>
    /// Edit-Mode helper so we can inspect the exact rendered ribbon + chevrons in screenshots.
    /// </summary>
    public void ApplyEditorPreview(Vector3 start, Vector3 target, float arcHeight, float gravity)
    {
        if (lineRenderer == null) lineRenderer = GetComponent<LineRenderer>();
        ConfigureLine(lineRenderer, mainRibbonWidth);
        if (outerGlowLine != null) ConfigureLine(outerGlowLine, outerGlowWidth);

        int count = Mathf.Clamp(resolution, 16, 48);
        Vector3[] pts = new Vector3[count];
        Vector3 vel = SnowballTrajectory.CalculateVelocity(start, target, arcHeight, gravity);
        float totalTime = SnowballTrajectory.CalculateFlightTime(start, target, arcHeight, gravity);

        for (int i = 0; i < count; i++)
        {
            float t = totalTime * (i / (float)(count - 1));
            pts[i] = SnowballTrajectory.CalculatePosition(start, vel, t, gravity);
        }

        SetLinesVisible(true);
        ApplyPoints(pts, count);

        if (lineRenderer.sharedMaterial != null)
        {
            Vector2 sc = new Vector2(tilesPerMeter, 1f);
            if (lineRenderer.sharedMaterial.HasProperty(BaseMapId))
                lineRenderer.sharedMaterial.SetTextureScale(BaseMapId, sc);
            if (lineRenderer.sharedMaterial.HasProperty(MainTexId))
                lineRenderer.sharedMaterial.SetTextureScale(MainTexId, sc);
        }
    }

    public void HideEditorPreview()
    {
        if (lineRenderer == null) lineRenderer = GetComponent<LineRenderer>();
        SetLinesVisible(false);
    }
}
