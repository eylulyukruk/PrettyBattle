using PrettyBattle.Audio;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PrettyBattle.UI
{
    /// <summary>
    /// Single authoritative controller for gameplay cursor lock/visibility,
    /// lightweight ESC Pause Menu, Time.timeScale suspension, and focus-loss safety.
    /// </summary>
    public class GameCursorAndPauseManager : MonoBehaviour
    {
        public static GameCursorAndPauseManager Instance { get; private set; }

        public static bool IsPaused { get; private set; }
        private static float resumeInputBlockUntil = -10f;

        /// <summary>
        /// True while paused OR during the brief post-resume debounce window so a click on
        /// CONTINUE or a focus-restoring click never triggers an unintended attack.
        /// </summary>
        public static bool ShouldSuppressCombatInput => IsPaused || Time.unscaledTime < resumeInputBlockUntil;

        private enum CursorModeState
        {
            Unknown,
            MenuUnlockedVisible,
            GameplayLockedHidden
        }

        private static CursorModeState lastCursorState = CursorModeState.Unknown;

        [Header("Lightweight Pause Menu UI")]
        public GameObject pauseOverlayRoot;
        public Button continueButton;
        public Button mainMenuButton;

        [Header("Debounce")]
        [SerializeField] private float postResumeAttackBlockSeconds = 0.22f;

        private bool subscribedToMatch;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
            IsPaused = false;
            resumeInputBlockUntil = -10f;
            lastCursorState = CursorModeState.Unknown;
        }

        /// <summary>
        /// Authoritative helper for MainMenu, CharacterSelection, Victory/Defeat, and Pause UI.
        /// </summary>
        public static void ApplyMenuCursor(bool force = false)
        {
            if (!force && lastCursorState == CursorModeState.MenuUnlockedVisible &&
                Cursor.lockState == CursorLockMode.None && Cursor.visible)
            {
                return;
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            lastCursorState = CursorModeState.MenuUnlockedVisible;
        }

        /// <summary>
        /// Authoritative helper for active gameplay, pre-round countdown, and non-interactive round results.
        /// </summary>
        public static void ApplyGameplayCursor(bool force = false)
        {
            if (!force && lastCursorState == CursorModeState.GameplayLockedHidden &&
                Cursor.lockState == CursorLockMode.Locked && !Cursor.visible)
            {
                return;
            }

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            lastCursorState = CursorModeState.GameplayLockedHidden;
        }

        /// <summary>
        /// Safely clears pause state and restores Time.timeScale = 1 before scene reloads or exits.
        /// </summary>
        public static void ForceClearPauseForTransition(bool unlockCursor)
        {
            IsPaused = false;
            Time.timeScale = 1f;
            resumeInputBlockUntil = -10f;

            if (Instance != null && Instance.pauseOverlayRoot != null)
            {
                Instance.pauseOverlayRoot.SetActive(false);
            }

            if (unlockCursor)
                ApplyMenuCursor(true);
            else
                ApplyGameplayCursor(true);
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            IsPaused = false;
            Time.timeScale = 1f;
            resumeInputBlockUntil = -10f;

            if (pauseOverlayRoot != null)
                pauseOverlayRoot.SetActive(false);

            if (continueButton != null)
            {
                continueButton.onClick.RemoveAllListeners();
                continueButton.onClick.AddListener(OnContinueClicked);
            }

            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.RemoveAllListeners();
                mainMenuButton.onClick.AddListener(OnMainMenuClicked);
            }
        }

        private void OnEnable()
        {
            TrySubscribeMatch();
        }

        private void Start()
        {
            TrySubscribeMatch();
            SyncCursorWithMatchPhase(true);
        }

        private void OnDisable()
        {
            if (subscribedToMatch && MatchManager.Instance != null)
            {
                MatchManager.Instance.OnStateChanged -= OnMatchStateChanged;
            }
            subscribedToMatch = false;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                IsPaused = false;
                Time.timeScale = 1f;
                Instance = null;
            }
        }

        private void Update()
        {
            if (!Application.isPlaying)
                return;

            if (!subscribedToMatch)
            {
                TrySubscribeMatch();
                if (subscribedToMatch)
                    SyncCursorWithMatchPhase(false);
            }

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (IsPaused)
                {
                    ResumeMatch(false);
                }
                else if (CanPauseInCurrentPhase())
                {
                    PauseMatch();
                }
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!Application.isPlaying)
                return;

            if (!hasFocus)
            {
                if (CanPauseInCurrentPhase() && !IsPaused)
                {
                    // Auto-pause active match on Alt-Tab / focus loss so cursor is never trapped!
                    PauseMatch();
                }
                else
                {
                    // Always release cursor safely if focus is lost during any non-pausable state
                    ApplyMenuCursor(true);
                }
            }
            else
            {
                // On returning focus: keep Pause Menu active (require explicit CONTINUE or ESC),
                // and block any stray focus-restoring click from firing an attack!
                resumeInputBlockUntil = Time.unscaledTime + postResumeAttackBlockSeconds;
                if (IsPaused)
                {
                    ApplyMenuCursor(true);
                }
                else
                {
                    SyncCursorWithMatchPhase(true);
                }
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (!Application.isPlaying)
                return;

            if (pauseStatus && CanPauseInCurrentPhase() && !IsPaused)
            {
                PauseMatch();
            }
        }

        public bool CanPauseInCurrentPhase()
        {
            MatchManager mm = MatchManager.Instance;
            if (mm == null)
                return false;

            return mm.CurrentPhase == MatchPhase.PreRoundCountdown ||
                   mm.CurrentPhase == MatchPhase.CombatActive;
        }

        public void PauseMatch()
        {
            if (IsPaused || !CanPauseInCurrentPhase())
                return;

            IsPaused = true;
            Time.timeScale = 0f;

            if (pauseOverlayRoot != null)
            {
                pauseOverlayRoot.transform.SetAsLastSibling();
                pauseOverlayRoot.SetActive(true);
            }

            ApplyMenuCursor(true);
        }

        public void ResumeMatch(bool playClickSound)
        {
            if (!IsPaused)
                return;

            if (playClickSound)
                PrettyBattleAudioManager.PlayMenuClick();

            IsPaused = false;
            Time.timeScale = 1f;
            resumeInputBlockUntil = Time.unscaledTime + postResumeAttackBlockSeconds;

            if (pauseOverlayRoot != null)
                pauseOverlayRoot.SetActive(false);

            SyncCursorWithMatchPhase(true);
        }

        private void OnContinueClicked()
        {
            ResumeMatch(true);
        }

        private void OnMainMenuClicked()
        {
            PrettyBattleAudioManager.PlayMenuClick();
            PrettyBattleAudioManager.StopResultAudio();
            ForceClearPauseForTransition(true);

            if (MatchManager.Instance != null)
            {
                MatchManager.Instance.ReturnToMainMenu();
            }
            else
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(GameSessionData.SceneMainMenu);
            }
        }

        private void TrySubscribeMatch()
        {
            if (subscribedToMatch || MatchManager.Instance == null)
                return;

            MatchManager.Instance.OnStateChanged += OnMatchStateChanged;
            subscribedToMatch = true;
        }

        private void OnMatchStateChanged()
        {
            MatchManager mm = MatchManager.Instance;
            if (mm == null)
                return;

            // Never leave Pause Menu open over RoundResult or MatchComplete (Victory/Defeat)!
            if (IsPaused && !CanPauseInCurrentPhase())
            {
                IsPaused = false;
                Time.timeScale = 1f;
                if (pauseOverlayRoot != null)
                    pauseOverlayRoot.SetActive(false);
            }

            SyncCursorWithMatchPhase(true);
        }

        private void SyncCursorWithMatchPhase(bool force)
        {
            if (IsPaused)
            {
                ApplyMenuCursor(force);
                return;
            }

            MatchManager mm = MatchManager.Instance;
            if (mm == null)
            {
                ApplyGameplayCursor(force);
                return;
            }

            switch (mm.CurrentPhase)
            {
                case MatchPhase.MatchComplete:
                    ApplyMenuCursor(force);
                    break;

                case MatchPhase.PreRoundCountdown:
                case MatchPhase.CombatActive:
                case MatchPhase.RoundResult:
                default:
                    ApplyGameplayCursor(force);
                    break;
            }
        }
    }
}
