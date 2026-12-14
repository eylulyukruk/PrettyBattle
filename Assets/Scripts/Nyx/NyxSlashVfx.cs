using UnityEngine;

namespace PrettyBattle.Nyx
{
    /// <summary>
    /// Lightweight URP lavender-and-cyan dagger slash VFX for Nyx.
    /// Uses pre-built mesh + small sparkle burst + blade TrailRenderer with ZERO per-swing allocations.
    /// </summary>
    public class NyxSlashVfx : MonoBehaviour
    {
        [Header("Pre-Built Lightweight VFX Components")]
        public Transform slashArcTransform;
        public Renderer slashArcRenderer;
        public ParticleSystem slashSparkles;
        public TrailRenderer bladeTrail;

        [Header("Slash Arc Animation")]
        [SerializeField] private float arcDuration = 0.18f;
        [SerializeField] private float startScale = 0.72f;
        [SerializeField] private float endScale = 1.18f;
        [SerializeField] private float sweepStartAngle = -38f;
        [SerializeField] private float sweepEndAngle = 42f;
        [SerializeField] private Color slashTint = new Color(0.84f, 0.56f, 1.00f, 0.95f);

        private MaterialPropertyBlock mpb;
        private float arcTimer;
        private bool arcPlaying;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private void Awake()
        {
            mpb = new MaterialPropertyBlock();
            StopImmediate();
        }

        private void OnDisable()
        {
            StopImmediate();
        }

        public void SetBladeTrailEmitting(bool emitting)
        {
            if (bladeTrail == null)
                return;

            if (emitting)
                bladeTrail.Clear();

            bladeTrail.emitting = emitting;
        }

        public void PlaySlashBurst()
        {
            arcPlaying = true;
            arcTimer = 0f;

            if (slashArcTransform != null)
            {
                slashArcTransform.gameObject.SetActive(true);
                UpdateSlashVisual(0f);
            }

            if (slashSparkles != null)
            {
                slashSparkles.Emit(14);
            }
        }

        public void StopImmediate()
        {
            arcPlaying = false;
            arcTimer = 0f;

            if (slashArcTransform != null)
                slashArcTransform.gameObject.SetActive(false);

            if (bladeTrail != null)
            {
                bladeTrail.emitting = false;
                bladeTrail.Clear();
            }

            if (slashSparkles != null)
                slashSparkles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void Update()
        {
            if (!arcPlaying)
                return;

            arcTimer += Time.deltaTime;
            float t = Mathf.Clamp01(arcTimer / Mathf.Max(0.05f, arcDuration));
            UpdateSlashVisual(t);

            if (t >= 1f)
            {
                arcPlaying = false;
                if (slashArcTransform != null)
                    slashArcTransform.gameObject.SetActive(false);
            }
        }

        private void UpdateSlashVisual(float t)
        {
            if (slashArcTransform != null)
            {
                float s = Mathf.Lerp(startScale, endScale, 1f - Mathf.Pow(1f - t, 2f));
                slashArcTransform.localScale = new Vector3(s, s, s);
                float yaw = Mathf.Lerp(sweepStartAngle, sweepEndAngle, t);
                // Diagonal assassin slash plane aligned with Nyx's right-to-left strike
                slashArcTransform.localRotation = Quaternion.Euler(14f, yaw, -22f);
            }

            if (slashArcRenderer != null)
            {
                if (mpb == null) mpb = new MaterialPropertyBlock();
                float alpha = Mathf.Sin(t * Mathf.PI) * slashTint.a;
                Color c = new Color(slashTint.r, slashTint.g, slashTint.b, alpha);
                slashArcRenderer.GetPropertyBlock(mpb);
                mpb.SetColor(BaseColorId, c);
                mpb.SetColor(ColorId, c);
                slashArcRenderer.SetPropertyBlock(mpb);
            }
        }
    }
}
