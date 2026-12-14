using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace PrettyBattle.UI
{
    /// <summary>
    /// Displays the real 3D Unity fighter model (Lumi or Blizz) on the lobby/selection pedestal
    /// with gentle turntable rotation support via mouse drag.
    /// </summary>
    public class CharacterPreviewStage : MonoBehaviour
    {
        [Header("Turntable & Models")]
        [SerializeField] private Transform turntableRoot;
        [SerializeField] private GameObject lumiModelRoot;
        [SerializeField] private GameObject blizzModelRoot;
        [SerializeField] private GameObject nyxModelRoot;
        [SerializeField] private Renderer pedestalGlowRenderer;

        [Header("Interaction")]
        [SerializeField] private bool allowDragRotate = true;
        [SerializeField] private float dragSpeed = 0.45f;
        [SerializeField] private float defaultYaw = 180f;

        private bool isDragging;
        private float currentYaw;

        private void Awake()
        {
            currentYaw = defaultYaw;
            if (turntableRoot != null)
                turntableRoot.localRotation = Quaternion.Euler(0f, currentYaw, 0f);

            ConfigurePreviewAnimators(lumiModelRoot);
            ConfigurePreviewAnimators(blizzModelRoot);
            ConfigurePreviewAnimators(nyxModelRoot);
        }

        public void ShowFighter(FighterId fighter)
        {
            if (lumiModelRoot != null)
                lumiModelRoot.SetActive(fighter == FighterId.Lumi);

            if (blizzModelRoot != null)
                blizzModelRoot.SetActive(fighter == FighterId.Blizz);

            if (nyxModelRoot != null)
                nyxModelRoot.SetActive(fighter == FighterId.Nyx);

            GameObject activeRoot = fighter == FighterId.Nyx
                ? nyxModelRoot
                : (fighter == FighterId.Blizz ? blizzModelRoot : lumiModelRoot);
            ConfigurePreviewAnimators(activeRoot);

            currentYaw = defaultYaw;
            if (turntableRoot != null)
                turntableRoot.localRotation = Quaternion.Euler(0f, currentYaw, 0f);

            if (pedestalGlowRenderer != null)
            {
                var meta = GameSessionData.GetMetadata(fighter);
                var mat = Application.isPlaying ? pedestalGlowRenderer.material : pedestalGlowRenderer.sharedMaterial;
                if (mat != null)
                {
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", meta.AccentColor);
                    if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", meta.AccentColor * 1.4f);
                }
            }
        }

        private void Update()
        {
            if (!allowDragRotate || turntableRoot == null || Mouse.current == null)
                return;

            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                isDragging = !overUI;
            }
            else if (Mouse.current.leftButton.wasReleasedThisFrame)
            {
                isDragging = false;
            }

            if (isDragging && Mouse.current.leftButton.isPressed)
            {
                float dx = Mouse.current.delta.x.ReadValue();
                currentYaw -= dx * dragSpeed;
                turntableRoot.localRotation = Quaternion.Euler(0f, currentYaw, 0f);
            }
        }

        private static void ConfigurePreviewAnimators(GameObject modelRoot)
        {
            if (modelRoot == null) return;
            foreach (var anim in modelRoot.GetComponentsInChildren<Animator>(true))
            {
                anim.fireEvents = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                if (anim.isActiveAndEnabled && anim.runtimeAnimatorController != null)
                {
                    if (anim.layerCount > 1)
                        anim.SetLayerWeight(1, 0f);

                    foreach (var p in anim.parameters)
                    {
                        if (p.type == AnimatorControllerParameterType.Float && p.name == "Speed")
                            anim.SetFloat("Speed", 0f);
                        else if (p.type == AnimatorControllerParameterType.Trigger && (p.name == "Shoot" || p.name == "Attack" || p.name == "Jump"))
                            anim.ResetTrigger(p.name);
                    }

                    if (anim.HasState(0, Animator.StringToHash("Blizz_Armature|Blizz_Idle")))
                        anim.Play("Blizz_Armature|Blizz_Idle", 0, 0f);
                    else if (anim.HasState(0, Animator.StringToHash("Nyx_Idle")))
                        anim.Play("Nyx_Idle", 0, 0f);
                }
            }
        }
    }
}
