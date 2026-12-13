using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Lightweight self-destroying Frost AoE Impact VFX spawned at the exact snowball explosion
/// location: expanding icy rune shockwave matching explosionRadius, glowing central snowflake
/// flash, icy starburst, frost/snow particle burst, and brief cyan light pulse.
/// </summary>
public class BlizzFrostImpactVfx : MonoBehaviour
{
    private Transform ringTransform;
    private MeshRenderer ringRenderer;
    private Transform snowflakeTransform;
    private MeshRenderer snowflakeRenderer;
    private Transform starburstTransform;
    private MeshRenderer starburstRenderer;
    private Light impactLight;

    private float targetDiameter = 4f;
    private float duration = 0.95f;
    private float elapsed;
    private MaterialPropertyBlock mpb;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static Mesh cachedQuadMesh;

    public static BlizzFrostImpactVfx Spawn(
        Vector3 position,
        Vector3 surfaceNormal,
        float explosionRadius,
        Material runeRingMat,
        Material snowflakeMat,
        Material starburstMat,
        Material sparkleMat)
    {
        GameObject root = new GameObject("BlizzFrostImpactVFX");
        Vector3 n = surfaceNormal.sqrMagnitude > 0.001f ? surfaceNormal.normalized : Vector3.up;
        root.transform.position = position + n * 0.045f;
        root.transform.rotation = Quaternion.FromToRotation(Vector3.up, n);

        BlizzFrostImpactVfx vfx = root.AddComponent<BlizzFrostImpactVfx>();
        vfx.Initialize(explosionRadius, runeRingMat, snowflakeMat, starburstMat, sparkleMat);
        return vfx;
    }

    private void Initialize(
        float explosionRadius,
        Material runeRingMat,
        Material snowflakeMat,
        Material starburstMat,
        Material sparkleMat)
    {
        mpb = new MaterialPropertyBlock();
        targetDiameter = Mathf.Max(0.8f, explosionRadius * 2f);
        duration = 1.05f;
        elapsed = 0f;

        Mesh quad = GetQuadMesh();

        // 1. Expanding AoE Frost Shockwave Ring (reaches exact explosionRadius * 2!)
        if (runeRingMat != null)
        {
            GameObject ringGo = CreateQuadChild("ImpactAoERing", quad, runeRingMat, new Vector3(0f, 0.01f, 0f), Quaternion.Euler(90f, 0f, 0f));
            ringTransform = ringGo.transform;
            ringRenderer = ringGo.GetComponent<MeshRenderer>();
            ringTransform.localScale = new Vector3(targetDiameter * 0.25f, targetDiameter * 0.25f, 1f);
        }

        // 2. Central Glowing Snowflake Flash
        if (snowflakeMat != null)
        {
            GameObject sfGo = CreateQuadChild("ImpactSnowflake", quad, snowflakeMat, new Vector3(0f, 0.025f, 0f), Quaternion.Euler(90f, 0f, 0f));
            snowflakeTransform = sfGo.transform;
            snowflakeRenderer = sfGo.GetComponent<MeshRenderer>();
            snowflakeTransform.localScale = new Vector3(targetDiameter * 0.45f, targetDiameter * 0.45f, 1f);
        }

        // 3. Vertical Billboard Ice Starburst Flash
        if (starburstMat != null)
        {
            GameObject sbGo = CreateQuadChild("ImpactStarburst", quad, starburstMat, new Vector3(0f, 0.35f, 0f), Quaternion.identity);
            starburstTransform = sbGo.transform;
            starburstRenderer = sbGo.GetComponent<MeshRenderer>();
            starburstTransform.localScale = Vector3.one * (targetDiameter * 0.38f);
        }

        // 4. Crisp Frost Sparkle & Snow Crystal Burst ParticleSystem
        if (sparkleMat != null)
        {
            GameObject psGo = new GameObject("FrostBurstParticles");
            // Keep inactive while adding & configuring ParticleSystem so PlayOnAwake
            // cannot start the system before main.duration is configured!
            psGo.SetActive(false);
            psGo.transform.SetParent(transform, false);
            psGo.transform.localPosition = new Vector3(0f, 0.12f, 0f);

            ParticleSystem ps = psGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.duration = 0.85f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.72f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 5.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.36f);
            main.startColor = new Color(0.65f, 0.96f, 1.00f, 1f);
            main.gravityModifier = 0.45f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 26) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = explosionRadius * 0.25f;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            AnimationCurve sc = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, sc);

            var psr = ps.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = sparkleMat;
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;

            psGo.SetActive(true);
            ps.Play(true);
        }

        // 5. Brief Cyan Impact Glow Light
        GameObject lightGo = new GameObject("ImpactCyanLight", typeof(Light));
        lightGo.transform.SetParent(transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 0.55f, 0f);
        impactLight = lightGo.GetComponent<Light>();
        impactLight.type = LightType.Point;
        impactLight.color = new Color(0.35f, 0.90f, 1.00f, 1f);
        impactLight.range = explosionRadius * 3.0f;
        impactLight.intensity = 5.5f;
        impactLight.shadows = LightShadows.None;

        if (Application.isPlaying)
        {
            Destroy(gameObject, duration + 0.15f);
        }
    }

    private void Update()
    {
        if (!Application.isPlaying)
            return;

        elapsed += Time.deltaTime;
        ApplyAnimationState(elapsed);
    }

    public void ApplyAnimationState(float timeSec)
    {
        float ringT = Mathf.Clamp01(timeSec / 0.48f);
        float easeOut = 1f - Mathf.Pow(1f - ringT, 3f);

        if (ringTransform != null)
        {
            float d = Mathf.Lerp(targetDiameter * 0.24f, targetDiameter * 1.02f, easeOut);
            ringTransform.localScale = new Vector3(d, d, 1f);
            ringTransform.localRotation = Quaternion.Euler(90f, timeSec * 42f, 0f);
            SetRendererAlpha(ringRenderer, new Color(0.50f, 1.45f, 1.85f, (1f - ringT) * 0.95f));
        }

        float sfT = Mathf.Clamp01(timeSec / 0.52f);
        if (snowflakeTransform != null)
        {
            float s = Mathf.Lerp(targetDiameter * 0.28f, targetDiameter * 0.58f, 1f - Mathf.Pow(1f - sfT, 2f));
            snowflakeTransform.localScale = new Vector3(s, s, 1f);
            SetRendererAlpha(snowflakeRenderer, new Color(0.65f, 1.65f, 2.00f, 1f - sfT));
        }

        float sbT = Mathf.Clamp01(timeSec / 0.28f);
        if (starburstTransform != null)
        {
            float s = Mathf.Lerp(targetDiameter * 0.22f, targetDiameter * 0.62f, sbT);
            starburstTransform.localScale = Vector3.one * s;
            Camera cam = Camera.main;
            if (cam != null)
                starburstTransform.rotation = Quaternion.LookRotation(starburstTransform.position - cam.transform.position);
            SetRendererAlpha(starburstRenderer, new Color(0.75f, 1.75f, 2.00f, 1f - sbT));
        }

        if (impactLight != null)
        {
            float lt = Mathf.Clamp01(timeSec / 0.32f);
            impactLight.intensity = Mathf.Lerp(5.5f, 0f, lt);
        }
    }

    private void SetRendererAlpha(MeshRenderer mr, Color col)
    {
        if (mr == null) return;
        if (mpb == null) mpb = new MaterialPropertyBlock();
        mpb.SetColor(BaseColorId, col);
        mpb.SetColor(ColorId, col);
        mr.SetPropertyBlock(mpb);
    }

    private GameObject CreateQuadChild(string name, Mesh quad, Material mat, Vector3 localPos, Quaternion localRot)
    {
        GameObject go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(transform, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        go.GetComponent<MeshFilter>().sharedMesh = quad;
        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return go;
    }

    private static Mesh GetQuadMesh()
    {
        if (cachedQuadMesh != null) return cachedQuadMesh;
        GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Quad);
        cachedQuadMesh = temp.GetComponent<MeshFilter>().sharedMesh;
        DestroyImmediate(temp);
        return cachedQuadMesh;
    }
}
