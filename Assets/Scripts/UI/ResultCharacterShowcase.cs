using UnityEngine;
using UnityEngine.UI;

namespace PrettyBattle.UI
{
    /// <summary>
    /// Isolated offscreen Layer-29 3D studio rig that renders the player's actually selected
    /// fighter (Lumi or Blizz) onto the Victory / Defeat full-screen result panel.
    /// The offscreen camera stays disabled during live gameplay (0 ms overhead).
    /// </summary>
    public class ResultCharacterShowcase : MonoBehaviour
    {
        public const int ShowcaseLayer = 29;

        [Header("Offscreen Camera & Display")]
        public Camera showcaseCamera;
        public RenderTexture renderTexture;
        public RawImage targetDisplay;

        [Header("Display-Only Fighter Models")]
        public Transform turntableRoot;
        public GameObject lumiModel;
        public GameObject blizzModel;
        public GameObject nyxModel;

        [Header("Studio Lighting & Pedestal")]
        public Light keyLight;
        public Light fillLight;
        public Light rimLight;
        public MeshRenderer pedestalRingRenderer;

        [Header("Idle Presentation")]
        public float subtleSwayAmplitude = 6f;
        public float subtleSwaySpeed = 0.75f;

        private bool isShowing;
        private float baseYaw;
        private float swayTime;

        private void Awake()
        {
            if (turntableRoot != null)
            {
                baseYaw = turntableRoot.localEulerAngles.y;
            }
            Hide();
        }

        private void OnDisable()
        {
            if (showcaseCamera != null)
            {
                showcaseCamera.enabled = false;
            }
        }

        private void Update()
        {
            if (!isShowing || turntableRoot == null)
                return;

            swayTime += Time.unscaledDeltaTime;
            float offset = Mathf.Sin(swayTime * subtleSwaySpeed) * subtleSwayAmplitude;
            Vector3 euler = turntableRoot.localEulerAngles;
            turntableRoot.localEulerAngles = new Vector3(euler.x, baseYaw + offset, euler.z);
        }

        public void ShowCharacter(FighterId fighter, bool isVictory)
        {
            isShowing = true;
            swayTime = 0f;

            ApplyFighterSelection(fighter);
            ApplyMoodLighting(isVictory);
            EnsureRenderTargetBound();

            if (showcaseCamera != null)
            {
                showcaseCamera.enabled = true;
            }
        }

        public void Hide()
        {
            isShowing = false;
            if (showcaseCamera != null)
            {
                showcaseCamera.enabled = false;
            }
        }

        /// <summary>
        /// Edit-Mode helper for deterministic screenshot capture without entering Play Mode.
        /// </summary>
        public void RenderOnceForEditorPreview(FighterId fighter, bool isVictory)
        {
            ApplyFighterSelection(fighter);
            ApplyMoodLighting(isVictory);
            EnsureRenderTargetBound();

            if (renderTexture != null && !renderTexture.IsCreated())
            {
                renderTexture.Create();
            }

            if (showcaseCamera != null)
            {
                bool prev = showcaseCamera.enabled;
                showcaseCamera.enabled = true;
                // Warm up + render clean frame so SkinnedMeshRenderer and URP materials are guaranteed ready
                showcaseCamera.Render();
                showcaseCamera.Render();
                showcaseCamera.enabled = prev;
            }
        }

        private void ApplyFighterSelection(FighterId fighter)
        {
            bool showLumi = fighter == FighterId.Lumi;
            bool showBlizz = fighter == FighterId.Blizz;
            bool showNyx = fighter == FighterId.Nyx;

            if (lumiModel != null)
            {
                lumiModel.SetActive(showLumi);
                if (showLumi) ResetPreviewAnimator(lumiModel);
            }

            if (blizzModel != null)
            {
                blizzModel.SetActive(showBlizz);
                if (showBlizz) ResetPreviewAnimator(blizzModel);
            }

            if (nyxModel != null)
            {
                nyxModel.SetActive(showNyx);
                if (showNyx) ResetPreviewAnimator(nyxModel);
            }
        }

        private void ResetPreviewAnimator(GameObject modelRoot)
        {
            if (modelRoot == null) return;

            Animator[] animators = modelRoot.GetComponentsInChildren<Animator>(true);
            foreach (Animator anim in animators)
            {
                if (anim == null) continue;
                anim.fireEvents = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                anim.speed = 1f;

                if (anim.isActiveAndEnabled && anim.runtimeAnimatorController != null)
                {
                    foreach (AnimatorControllerParameter p in anim.parameters)
                    {
                        if (p.type == AnimatorControllerParameterType.Float &&
                            (p.name == "Speed" || p.name == "MoveSpeed"))
                        {
                            anim.SetFloat(p.name, 0f);
                        }
                        else if (p.type == AnimatorControllerParameterType.Bool &&
                                 (p.name == "IsRunning" || p.name == "IsMoving"))
                        {
                            anim.SetBool(p.name, false);
                        }
                        else if (p.type == AnimatorControllerParameterType.Trigger &&
                                 (p.name == "Shoot" || p.name == "Attack" || p.name == "Jump"))
                        {
                            anim.ResetTrigger(p.name);
                        }
                    }
                }
            }
        }

        private void ApplyMoodLighting(bool isVictory)
        {
            if (keyLight != null)
            {
                keyLight.color = isVictory
                    ? new Color(1.00f, 0.98f, 0.94f, 1f)
                    : new Color(0.95f, 0.95f, 1.00f, 1f);
                keyLight.intensity = isVictory ? 2.45f : 2.15f;
            }

            if (fillLight != null)
            {
                fillLight.color = isVictory
                    ? new Color(0.68f, 0.96f, 0.98f, 1f)
                    : new Color(0.76f, 0.84f, 1.00f, 1f);
                fillLight.intensity = isVictory ? 1.35f : 1.15f;
            }

            if (rimLight != null)
            {
                rimLight.color = isVictory
                    ? new Color(0.86f, 0.78f, 1.00f, 1f)
                    : new Color(1.00f, 0.74f, 0.88f, 1f);
                rimLight.intensity = isVictory ? 1.65f : 1.50f;
            }

            if (pedestalRingRenderer != null && pedestalRingRenderer.sharedMaterial != null)
            {
                Color ringColor = isVictory
                    ? new Color(0.32f, 0.95f, 1.00f, 1f)
                    : new Color(0.55f, 0.88f, 1.00f, 1f);
                if (Application.isPlaying)
                {
                    Material mat = pedestalRingRenderer.material;
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", ringColor);
                    if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", ringColor * 1.6f);
                }
            }
        }

        private void EnsureRenderTargetBound()
        {
            if (showcaseCamera != null && renderTexture != null && showcaseCamera.targetTexture != renderTexture)
            {
                showcaseCamera.targetTexture = renderTexture;
            }

            if (targetDisplay != null && renderTexture != null && targetDisplay.texture != renderTexture)
            {
                targetDisplay.texture = renderTexture;
            }
        }
    }
}
