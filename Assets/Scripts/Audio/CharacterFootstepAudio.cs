using PrettyBattle.UI;
using UnityEngine;
using UnityEngine.AI;

namespace PrettyBattle.Audio
{
    /// <summary>
    /// Reusable grounded movement footstep audio controller for human players
    /// (CharacterController), AI bots (NavMeshAgent), and future playable fighters (e.g. Nyx).
    /// Uses Option A (looping runing.mp3 gated cleanly by grounded horizontal speed with smooth
    /// fade-in/out) because runing.mp3 is a 2.496s multi-step running loop.
    /// </summary>
    public class CharacterFootstepAudio : MonoBehaviour
    {
        [Header("Fighter Identity")]
        public FighterId fighterType = FighterId.Lumi;
        public bool isHumanPlayer = false;
        [Tooltip("Uses Nyx's dedicated footstep audio config without unlocking Nyx in FighterId.")]
        public bool useNyxAudioProfile = false;

        [Header("Movement Gating")]
        [SerializeField] private float minMoveSpeed = 0.65f;
        [SerializeField] private float referenceMoveSpeed = 5.0f;
        [SerializeField] private float fadeInSpeed = 14f;
        [SerializeField] private float fadeOutSpeed = 16f;

        private CharacterController characterController;
        private NavMeshAgent navMeshAgent;
        private Health health;
        private AudioSource footstepSource;
        private float targetBaseVolume;
        private float basePitch = 1f;
        private bool configured;

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            navMeshAgent = GetComponent<NavMeshAgent>();
            health = GetComponent<Health>();

            if (!isHumanPlayer && characterController != null && navMeshAgent == null)
            {
                isHumanPlayer = true;
            }

            EnemyAI ai = GetComponent<EnemyAI>();
            if (ai != null)
            {
                fighterType = ai.fighterType;
                isHumanPlayer = false;
            }
        }

        private void Start()
        {
            EnsureConfigured();
        }

        private void OnDisable()
        {
            StopImmediately();
        }

        private void Update()
        {
            if (!Application.isPlaying)
                return;

            if (!configured)
            {
                EnsureConfigured();
                if (!configured)
                    return;
            }

            if (footstepSource == null || footstepSource.clip == null)
                return;

            bool shouldPlay = EvaluateGroundedMovement(out float horizSpeed);
            PrettyBattleAudioManager mgr = PrettyBattleAudioManager.Instance;
            float sfxScale = mgr != null ? mgr.SfxVolume : 1f;
            float desiredVolume = shouldPlay ? Mathf.Clamp01(targetBaseVolume * sfxScale) : 0f;

            if (shouldPlay)
            {
                if (!footstepSource.isPlaying)
                {
                    // Offset AI start time so multiple running bots never phase-lock.
                    if (!isHumanPlayer && footstepSource.clip.length > 0.2f)
                    {
                        footstepSource.time = Random.Range(0f, footstepSource.clip.length * 0.9f);
                    }
                    footstepSource.Play();
                }

                float speedRatio = Mathf.Clamp(horizSpeed / Mathf.Max(1f, referenceMoveSpeed), 0.72f, 1.15f);
                footstepSource.pitch = Mathf.Clamp(basePitch * Mathf.Lerp(0.88f, 1.08f, (speedRatio - 0.72f) / 0.43f), 0.65f, 1.35f);
                footstepSource.volume = Mathf.MoveTowards(footstepSource.volume, desiredVolume, fadeInSpeed * Time.deltaTime);
            }
            else if (footstepSource.isPlaying)
            {
                footstepSource.volume = Mathf.MoveTowards(footstepSource.volume, 0f, fadeOutSpeed * Time.deltaTime);
                if (footstepSource.volume <= 0.002f)
                {
                    footstepSource.volume = 0f;
                    footstepSource.Pause();
                }
            }
        }

        private void EnsureConfigured()
        {
            PrettyBattleAudioManager mgr = PrettyBattleAudioManager.EnsureInstance();
            PrettyBattleAudioConfig cfg = mgr != null ? mgr.Config : null;
            if (cfg == null)
                return;

            AudioClip clipToUse;
            float playerVol;
            float aiVol;
            float pitchToUse;

            if ((useNyxAudioProfile || fighterType == FighterId.Nyx) && cfg.nyxFootstepClip != null)
            {
                clipToUse = cfg.nyxFootstepClip;
                playerVol = cfg.nyxFootstepVolume;
                aiVol = cfg.nyxFootstepVolume * 0.5f;
                pitchToUse = cfg.nyxFootstepPitch;
            }
            else if (cfg.TryGetFighterProfile(fighterType, out FighterAudioProfile profile) && profile.footstepClip != null)
            {
                clipToUse = profile.footstepClip;
                playerVol = profile.playerFootstepVolume;
                aiVol = profile.aiFootstepVolume;
                pitchToUse = profile.footstepPitch;
            }
            else
            {
                return;
            }

            if (footstepSource == null)
            {
                footstepSource = gameObject.AddComponent<AudioSource>();
            }

            footstepSource.clip = clipToUse;
            footstepSource.loop = true;
            footstepSource.playOnAwake = false;
            footstepSource.dopplerLevel = 0f;
            footstepSource.volume = 0f;

            if (isHumanPlayer)
            {
                footstepSource.spatialBlend = 0f;
                footstepSource.priority = 64;
                targetBaseVolume = playerVol;
            }
            else
            {
                footstepSource.spatialBlend = 1f;
                footstepSource.rolloffMode = AudioRolloffMode.Logarithmic;
                footstepSource.minDistance = Mathf.Max(0.5f, cfg.aiFootstepMinDistance);
                footstepSource.maxDistance = Mathf.Max(footstepSource.minDistance + 1f, cfg.aiFootstepMaxDistance);
                footstepSource.priority = 160;
                targetBaseVolume = aiVol;
            }

            basePitch = Mathf.Clamp(pitchToUse, 0.5f, 2f);
            configured = true;
        }

        private bool EvaluateGroundedMovement(out float horizontalSpeed)
        {
            horizontalSpeed = 0f;

            if (GameCursorAndPauseManager.IsPaused)
                return false;

            if (MatchManager.Instance != null && !MatchManager.Instance.IsCombatActive)
                return false;

            if (health != null && health.CurrentHealth <= 0f)
                return false;

            if (characterController != null)
            {
                if (!characterController.enabled || !characterController.isGrounded)
                    return false;

                Vector3 vel = characterController.velocity;
                horizontalSpeed = new Vector2(vel.x, vel.z).magnitude;
                return horizontalSpeed >= minMoveSpeed;
            }

            if (navMeshAgent != null)
            {
                if (!navMeshAgent.enabled || !navMeshAgent.isOnNavMesh || navMeshAgent.isStopped)
                    return false;

                Vector3 vel = navMeshAgent.velocity;
                horizontalSpeed = new Vector2(vel.x, vel.z).magnitude;
                return horizontalSpeed >= minMoveSpeed;
            }

            return false;
        }

        private void StopImmediately()
        {
            if (footstepSource != null)
            {
                footstepSource.volume = 0f;
                if (footstepSource.isPlaying)
                    footstepSource.Stop();
            }
        }
    }
}
