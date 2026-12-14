using System.Collections.Generic;
using PrettyBattle.Audio;
using PrettyBattle.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PrettyBattle.Nyx
{
    /// <summary>
    /// Short-range agile assassin melee combat controller for Nyx.
    /// Uses right-hand dagger attacks timed to Frame 8 via AnimationEvent (ApplyMeleeHit),
    /// strict forward arc filtering, wall/cover line-of-sight blocking, friendly-fire
    /// prevention, and zero projectile/ammo mechanics.
    /// </summary>
    public class NyxMeleeCombat : MonoBehaviour
    {
        [Header("Control Mode (Shared by Human Player & Bot_Nyx AI)")]
        public bool allowPlayerInput = true;
        public bool isHumanPlayer = true;

        [Header("Melee Combat Stats")]
        [Min(1f)] public float attackDamage = 35f;
        [Min(0.5f)] public float attackRange = 2.5f;
        [Min(0.1f)] public float attackCooldown = 0.6f;

        [Header("Forward Strike Arc & Hit Filtering")]
        [Range(20f, 85f)] public float attackArcHalfAngle = 62f;
        [Min(1)] public int maxTargetsPerSwing = 1;
        public float strikeOriginHeight = 0.35f;
        public float strikeOriginForward = 0.35f;
        public LayerMask obstacleMask = ~(1 << 2);

        [Header("Timing & Visuals")]
        [Tooltip("Safety fallback delay (seconds) in case an animation transition skips the Frame 8 event; never fires twice.")]
        [SerializeField] private float fallbackHitDelay = 0.26f;
        [SerializeField] private float swingTrailDuration = 0.32f;
        [SerializeField] private NyxSlashVfx slashVfx;

        [Header("Minimal Melee Center Marker (Human Nyx Only — No Ammo UI)")]
        public bool showMeleeCrosshair = true;
        [SerializeField] private float markerArmLength = 5f;
        [SerializeField] private float markerGap = 4f;
        [SerializeField] private float markerThickness = 2f;
        [SerializeField] private Color markerColor = new Color(0.94f, 0.88f, 1.00f, 0.92f);

        private const int MaxOverlapColliders = 24;

        private readonly Collider[] overlapBuffer = new Collider[MaxOverlapColliders];
        private readonly HashSet<Health> evaluatedTargets = new HashSet<Health>();

        private Animator animator;
        private Health health;
        private TeamMember teamMember;
        private Camera mainCamera;

        private float nextAttackTime;
        private float swingStartTime;
        private bool swingActive;
        private bool swingHitApplied;

        public bool IsOnCooldown => Time.time < nextAttackTime;
        public bool IsSwingActive => swingActive;

        private void Awake()
        {
            animator = GetComponentInChildren<Animator>();
            health = GetComponent<Health>();
            teamMember = GetComponent<TeamMember>();
            if (slashVfx == null)
                slashVfx = GetComponentInChildren<NyxSlashVfx>(true);
        }

        private void OnEnable()
        {
            ResetCombatState();
        }

        private void OnDisable()
        {
            ResetCombatState();
        }

        private void ResetCombatState()
        {
            swingActive = false;
            swingHitApplied = false;
            nextAttackTime = 0f;
            if (slashVfx != null)
                slashVfx.StopImmediate();
        }

        private void Update()
        {
            if (GameCursorAndPauseManager.IsPaused)
                return;

            if (MatchManager.Instance != null && !MatchManager.Instance.IsCombatActive)
            {
                if (swingActive)
                {
                    swingActive = false;
                    swingHitApplied = false;
                    if (slashVfx != null)
                        slashVfx.StopImmediate();
                }
                return;
            }

            if (health != null && health.CurrentHealth <= 0f)
            {
                if (swingActive)
                {
                    swingActive = false;
                    if (slashVfx != null)
                        slashVfx.StopImmediate();
                }
                return;
            }

            // Safety fallback if a blend interrupted the Frame-8 Animation Event
            if (swingActive && !swingHitApplied && (Time.time - swingStartTime) >= fallbackHitDelay)
            {
                ApplyMeleeHit();
            }

            if (swingActive && (Time.time - swingStartTime) >= swingTrailDuration)
            {
                swingActive = false;
                if (slashVfx != null)
                    slashVfx.SetBladeTrailEmitting(false);
            }

            if (!allowPlayerInput || Mouse.current == null || GameCursorAndPauseManager.ShouldSuppressCombatInput)
                return;

            bool attackPressed = Mouse.current.leftButton.wasPressedThisFrame ||
                                 Mouse.current.leftButton.isPressed;

            if (attackPressed && Time.time >= nextAttackTime)
            {
                TryTriggerMeleeSwing();
            }
        }

        /// <summary>
        /// Shared entry point for both human left-click input and Bot_Nyx AI decisions.
        /// Respects combat phase, alive state and cooldown; real damage occurs at Frame 8 via ApplyMeleeHit().
        /// </summary>
        public bool TryTriggerMeleeSwing()
        {
            if (MatchManager.Instance != null && !MatchManager.Instance.IsCombatActive)
                return false;

            if (health != null && health.CurrentHealth <= 0f)
                return false;

            if (Time.time < nextAttackTime)
                return false;

            StartMeleeSwing();
            return true;
        }

        private void StartMeleeSwing()
        {
            nextAttackTime = Time.time + Mathf.Max(0.1f, attackCooldown);
            swingStartTime = Time.time;
            swingActive = true;
            swingHitApplied = false;

            // Orient human Nyx toward camera horizontal look direction (AI bots orient via EnemyAI.FaceTarget)
            if (isHumanPlayer)
            {
                if (mainCamera == null) mainCamera = Camera.main;
                if (mainCamera != null)
                {
                    Vector3 camForward = mainCamera.transform.forward;
                    camForward.y = 0f;
                    if (camForward.sqrMagnitude > 0.001f)
                    {
                        transform.rotation = Quaternion.LookRotation(camForward.normalized);
                    }
                }
            }

            if (animator != null && animator.isActiveAndEnabled)
            {
                animator.ResetTrigger("Attack");
                animator.SetTrigger("Attack");
            }

            if (slashVfx != null)
            {
                slashVfx.SetBladeTrailEmitting(true);
            }

            PrettyBattleAudioManager.PlayNyxSlash(transform.position, isHumanPlayer);

            if (health != null)
            {
                health.NotifyShotFired();
            }
        }

        /// <summary>
        /// Invoked via Unity Animation Event at Nyx_Attack Frame 8 (through NyxAttackEvent)
        /// or via deterministic fallback if a transition clipped the event.
        /// Guaranteed to execute at most ONCE per valid swing.
        /// </summary>
        public void ApplyMeleeHit()
        {
            if (GameCursorAndPauseManager.IsPaused || !swingActive || swingHitApplied)
                return;

            if (MatchManager.Instance != null && !MatchManager.Instance.IsCombatActive)
            {
                swingActive = false;
                return;
            }

            if (health != null && health.CurrentHealth <= 0f)
            {
                swingActive = false;
                return;
            }

            swingHitApplied = true;

            if (slashVfx != null)
            {
                slashVfx.PlaySlashBurst();
            }

            PerformForwardArcHitCheck();
        }

        private void PerformForwardArcHitCheck()
        {
            if (teamMember == null)
                return;

            Vector3 chestPos = transform.position + Vector3.up * strikeOriginHeight;
            Vector3 queryCenter = chestPos + transform.forward * strikeOriginForward;
            float queryRadius = attackRange + 0.35f;

            int count = Physics.OverlapSphereNonAlloc(
                queryCenter,
                queryRadius,
                overlapBuffer,
                ~0,
                QueryTriggerInteraction.Ignore
            );

            if (count <= 0)
                return;

            evaluatedTargets.Clear();
            Health nearestTarget = null;
            Vector3 nearestHitPoint = Vector3.zero;
            float nearestDist = float.MaxValue;

            Vector3 forwardFlat = transform.forward;
            forwardFlat.y = 0f;
            if (forwardFlat.sqrMagnitude < 0.0001f) forwardFlat = Vector3.forward;
            forwardFlat.Normalize();

            for (int i = 0; i < count; i++)
            {
                Collider col = overlapBuffer[i];
                if (col == null) continue;

                // Never hit self
                if (col.transform == transform || col.transform.IsChildOf(transform))
                    continue;

                TeamMember targetTeam = col.GetComponentInParent<TeamMember>();
                Health targetHealth = col.GetComponentInParent<Health>();
                if (targetTeam == null || targetHealth == null)
                    continue;

                // Strict friendly-fire & eliminated-target prevention
                if (targetTeam.teamID == teamMember.teamID)
                    continue;
                if (targetHealth.CurrentHealth <= 0f)
                    continue;
                if (!evaluatedTargets.Add(targetHealth))
                    continue;

                // Use closest point on target collider (not just transform origin)
                Vector3 closestPt = col.ClosestPoint(chestPos);
                Vector3 toTarget = closestPt - chestPos;
                float dist = toTarget.magnitude;
                if (dist > attackRange)
                    continue;

                // Enforce narrow forward-facing strike arc (never 360° or behind Nyx)
                Vector3 toTargetFlat = new Vector3(toTarget.x, 0f, toTarget.z);
                if (toTargetFlat.sqrMagnitude > 0.0004f)
                {
                    float angle = Vector3.Angle(forwardFlat, toTargetFlat.normalized);
                    if (angle > attackArcHalfAngle)
                        continue;
                }

                // Line-of-sight wall/cover check so melee cannot pass through solid walls
                if (!HasClearMeleeLine(chestPos, closestPt, targetHealth.transform))
                    continue;

                if (dist < nearestDist)
                {
                    nearestDist = dist;
                    nearestTarget = targetHealth;
                    nearestHitPoint = closestPt;
                }
            }

            if (nearestTarget != null)
            {
                PrettyBattleAudioManager.PlayNyxImpact(nearestHitPoint);
                nearestTarget.TakeDamage(attackDamage);
            }
        }

        private bool HasClearMeleeLine(Vector3 origin, Vector3 targetPoint, Transform targetRoot)
        {
            Vector3 dir = targetPoint - origin;
            float dist = dir.magnitude;
            if (dist < 0.05f)
                return true;

            RaycastHit[] hits = Physics.RaycastAll(
                origin,
                dir / dist,
                dist,
                obstacleMask,
                QueryTriggerInteraction.Ignore
            );

            for (int i = 0; i < hits.Length; i++)
            {
                Transform ht = hits[i].collider.transform;
                if (ht == transform || ht.IsChildOf(transform))
                    continue;
                if (ht == targetRoot || ht.IsChildOf(targetRoot))
                    continue;

                // Blocked by solid arena geometry (wall/pillar/cover)
                return false;
            }

            return true;
        }

        private void OnGUI()
        {
            if (!isHumanPlayer || !showMeleeCrosshair || GameCursorAndPauseManager.IsPaused)
                return;

            if (health != null && health.CurrentHealth <= 0f)
                return;

            if (MatchManager.Instance != null)
            {
                MatchPhase phase = MatchManager.Instance.CurrentPhase;
                if (phase != MatchPhase.CombatActive && phase != MatchPhase.PreRoundCountdown)
                    return;
            }

            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            float len = Mathf.Max(2f, markerArmLength);
            float gap = Mathf.Max(1f, markerGap);
            float thk = Mathf.Max(1f, markerThickness);

            Texture2D px = Texture2D.whiteTexture;
            Color prev = GUI.color;

            // Subtle dark backing outline for legibility against bright arena stone
            GUI.color = new Color(0.10f, 0.06f, 0.18f, 0.55f);
            DrawMeleeCrosshairBars(px, cx, cy, len + 1f, gap - 0.5f, thk + 2f);

            // Crisp pale lavender-white minimal melee direction marker (center dot + 4 compact ticks)
            GUI.color = markerColor;
            DrawMeleeCrosshairBars(px, cx, cy, len, gap, thk);

            GUI.color = prev;
        }

        private static void DrawMeleeCrosshairBars(Texture2D px, float cx, float cy, float len, float gap, float thk)
        {
            float half = thk * 0.5f;
            // Tiny center dot
            GUI.DrawTexture(new Rect(cx - half, cy - half, thk, thk), px);
            // Compact horizontal & vertical ticks
            GUI.DrawTexture(new Rect(cx - gap - len, cy - half, len, thk), px);
            GUI.DrawTexture(new Rect(cx + gap, cy - half, len, thk), px);
            GUI.DrawTexture(new Rect(cx - half, cy - gap - len, thk, len), px);
            GUI.DrawTexture(new Rect(cx - half, cy + gap, thk, len), px);
        }
    }
}
