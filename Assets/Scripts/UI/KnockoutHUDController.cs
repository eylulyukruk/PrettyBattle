using System.Collections;
using PrettyBattle.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PrettyBattle.UI
{
    /// <summary>
    /// Controls all six CrystalGarden Knockout UI states:
    /// 1. Crystal Knockout Scoreboard HUD (live combat)
    /// 2. Round Start & Countdown Banner
    /// 3. Round Won Overlay
    /// 4. Round Lost / Round Draw Overlay
    /// 5. Full-Screen Victory UI (with 3D character showcase & +50 XP animation)
    /// 6. Full-Screen Defeat UI (with 3D character showcase & -20 XP animation)
    /// </summary>
    public class KnockoutHUDController : MonoBehaviour
    {
        [Header("1. Crystal Knockout Scoreboard HUD")]
        public GameObject scoreboardRoot;
        public TextMeshProUGUI scoreboardBlueText;
        public TextMeshProUGUI scoreboardRedText;
        public TextMeshProUGUI scoreboardTimerText;
        public TextMeshProUGUI scoreboardRoundText;
        public Image centerCrystalImage;
        public RectTransform centerCrystalRect;

        [Header("2. Round Start & Countdown Banner")]
        public GameObject roundStartRoot;
        public TextMeshProUGUI roundStartTitleText;
        public TextMeshProUGUI countdownPillText;
        public RectTransform countdownPillRect;

        [Header("3 & 4. Round Result Overlay")]
        public GameObject roundResultRoot;
        public CanvasGroup roundResultCanvasGroup;
        public TextMeshProUGUI roundResultTitleText;
        public TextMeshProUGUI roundResultSubtitleText;
        public TextMeshProUGUI roundResultBlueText;
        public TextMeshProUGUI roundResultRedText;

        [Header("5 & 6. Full-Screen Final Match Result")]
        public GameObject finalResultRoot;
        public CanvasGroup finalResultCanvasGroup;
        public Image finalBackgroundImage;
        public Sprite victoryBgSprite;
        public Sprite defeatBgSprite;
        public TextMeshProUGUI finalTitleText;
        public TextMeshProUGUI finalSubtitleText;
        public TextMeshProUGUI finalBlueText;
        public TextMeshProUGUI finalRedText;
        public TextMeshProUGUI finalXpDeltaText;
        public TextMeshProUGUI finalLevelText;
        public Image finalXpBarFill;
        public TextMeshProUGUI finalXpPercentText;
        public Button playAgainButton;
        public Button mainMenuButton;
        public ResultCharacterShowcase characterShowcase;

        [Header("Typography Materials")]
        public Material goldTitleMaterial;
        public Material pinkTitleMaterial;
        public Material drawTitleMaterial;

        [Header("Colors")]
        public Color normalCrystalTint = Color.white;
        public Color lowTimeCrystalTint = new Color(1.00f, 0.45f, 0.50f, 1f);
        public Color normalTimerTextColor = new Color(0.96f, 0.99f, 1.00f, 1f);
        public Color lowTimeTimerTextColor = new Color(1.00f, 0.94f, 0.94f, 1f);
        public Color xpGainTextColor = new Color(0.22f, 0.20f, 0.44f, 1f);
        public Color xpLossTextColor = new Color(0.55f, 0.16f, 0.30f, 1f);

        private int lastDisplayedSecond = -1;
        private string lastCountdownLabel = "";
        private bool finalResultShown = false;
        private bool subscribed = false;
        private Coroutine xpAnimCoroutine;
        private Coroutine countdownPunchCoroutine;
        private Coroutine roundFadeCoroutine;

        private void Awake()
        {
            if (playAgainButton != null)
            {
                playAgainButton.onClick.RemoveAllListeners();
                playAgainButton.onClick.AddListener(OnPlayAgainClicked);
            }

            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.RemoveAllListeners();
                mainMenuButton.onClick.AddListener(OnMainMenuClicked);
            }
        }

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void Start()
        {
            TrySubscribe();
            RefreshFromMatchManager();
        }

        private void OnDisable()
        {
            if (subscribed && MatchManager.Instance != null)
            {
                MatchManager.Instance.OnStateChanged -= RefreshFromMatchManager;
            }
            subscribed = false;
        }

        private void TrySubscribe()
        {
            if (subscribed || MatchManager.Instance == null)
                return;

            MatchManager.Instance.OnStateChanged += RefreshFromMatchManager;
            subscribed = true;
        }

        private void Update()
        {
            if (!Application.isPlaying)
                return;

            if (!subscribed)
            {
                TrySubscribe();
                if (subscribed)
                {
                    RefreshFromMatchManager();
                }
            }

            MatchManager mm = MatchManager.Instance;
            if (mm == null)
                return;

            if (scoreboardRoot != null && scoreboardRoot.activeSelf)
            {
                UpdateTimerDisplay(mm.RemainingRoundTime, mm.IsLowTime);
            }
        }

        private void RefreshFromMatchManager()
        {
            MatchManager mm = MatchManager.Instance;
            if (mm == null)
                return;

            MatchPhase phase = mm.CurrentPhase;
            bool showBattleBanner = phase == MatchPhase.CombatActive && !string.IsNullOrEmpty(mm.CountdownLabel);

            // 1. Scoreboard visible during active combat
            bool showScoreboard = phase == MatchPhase.CombatActive;
            SetActiveSafe(scoreboardRoot, showScoreboard);
            if (showScoreboard)
            {
                if (scoreboardBlueText != null) scoreboardBlueText.text = $"BLUE {mm.BlueRoundWins}";
                if (scoreboardRedText != null) scoreboardRedText.text = $"RED {mm.RedRoundWins}";
                if (scoreboardRoundText != null) scoreboardRoundText.text = $"ROUND {mm.CurrentRoundNumber}";
                lastDisplayedSecond = -1;
                UpdateTimerDisplay(mm.RemainingRoundTime, mm.IsLowTime);
            }

            // 2. Round Start / Countdown banner
            bool showRoundStart = phase == MatchPhase.PreRoundCountdown || showBattleBanner;
            SetActiveSafe(roundStartRoot, showRoundStart);
            if (showRoundStart)
            {
                if (roundStartTitleText != null)
                    roundStartTitleText.text = $"ROUND {mm.CurrentRoundNumber}";

                if (countdownPillText != null)
                    countdownPillText.text = string.IsNullOrEmpty(mm.CountdownLabel) ? "GET READY!" : mm.CountdownLabel;

                if (mm.CountdownLabel != lastCountdownLabel)
                {
                    lastCountdownLabel = mm.CountdownLabel;
                    if (countdownPunchCoroutine != null) StopCoroutine(countdownPunchCoroutine);
                    if (isActiveAndEnabled && countdownPillRect != null)
                        countdownPunchCoroutine = StartCoroutine(PunchScale(countdownPillRect, 1.14f, 0.18f));
                }
            }
            else
            {
                lastCountdownLabel = "";
            }

            // 3 & 4. Round Result overlay
            bool showRoundResult = phase == MatchPhase.RoundResult;
            SetActiveSafe(roundResultRoot, showRoundResult);
            if (showRoundResult)
            {
                ApplyRoundResultVisuals(mm.LastRoundOutcome, mm.CompletedRoundNumber, mm.BlueRoundWins, mm.RedRoundWins);
                if (roundFadeCoroutine != null) StopCoroutine(roundFadeCoroutine);
                if (isActiveAndEnabled && roundResultCanvasGroup != null)
                    roundFadeCoroutine = StartCoroutine(FadeInGroup(roundResultCanvasGroup, 0.22f));
            }

            // 5 & 6. Full-screen Final Result
            bool showFinal = phase == MatchPhase.MatchComplete;
            SetActiveSafe(finalResultRoot, showFinal);
            if (showFinal)
            {
                if (!finalResultShown)
                {
                    finalResultShown = true;
                    ShowFinalMatchResult(mm.DidBlueWinMatch, mm.BlueRoundWins, mm.RedRoundWins, mm.LastMatchXpSummary);
                }
            }
            else
            {
                finalResultShown = false;
                if (characterShowcase != null)
                    characterShowcase.Hide();
            }
        }

        private void UpdateTimerDisplay(float remainingSeconds, bool isLowTime)
        {
            int ceilSec = Mathf.Max(0, Mathf.CeilToInt(remainingSeconds));
            if (ceilSec != lastDisplayedSecond)
            {
                lastDisplayedSecond = ceilSec;
                int mins = ceilSec / 60;
                int secs = ceilSec % 60;
                if (scoreboardTimerText != null)
                {
                    scoreboardTimerText.text = $"{mins:00}:{secs:00}";
                }
            }

            if (centerCrystalImage != null)
            {
                centerCrystalImage.color = isLowTime ? lowTimeCrystalTint : normalCrystalTint;
            }

            if (scoreboardTimerText != null)
            {
                scoreboardTimerText.color = isLowTime ? lowTimeTimerTextColor : normalTimerTextColor;
            }

            if (centerCrystalRect != null)
            {
                if (isLowTime)
                {
                    float pulse = 1f + Mathf.Sin(Time.unscaledTime * 6.5f) * 0.045f;
                    centerCrystalRect.localScale = new Vector3(pulse, pulse, 1f);
                }
                else
                {
                    centerCrystalRect.localScale = Vector3.one;
                }
            }
        }

        private void ApplyRoundResultVisuals(RoundOutcome outcome, int roundNum, int blueScore, int redScore)
        {
            if (roundResultBlueText != null) roundResultBlueText.text = $"BLUE {blueScore}";
            if (roundResultRedText != null) roundResultRedText.text = $"RED {redScore}";

            if (outcome == RoundOutcome.BlueWin)
            {
                if (roundResultTitleText != null)
                {
                    roundResultTitleText.text = "ROUND WON!";
                    if (goldTitleMaterial != null) roundResultTitleText.fontSharedMaterial = goldTitleMaterial;
                    roundResultTitleText.color = Color.white;
                }
                if (roundResultSubtitleText != null)
                    roundResultSubtitleText.text = $"ROUND {roundNum} COMPLETE";
            }
            else if (outcome == RoundOutcome.RedWin)
            {
                if (roundResultTitleText != null)
                {
                    roundResultTitleText.text = "ROUND LOST!";
                    if (pinkTitleMaterial != null) roundResultTitleText.fontSharedMaterial = pinkTitleMaterial;
                    roundResultTitleText.color = Color.white;
                }
                if (roundResultSubtitleText != null)
                    roundResultSubtitleText.text = $"ROUND {roundNum} COMPLETE";
            }
            else
            {
                if (roundResultTitleText != null)
                {
                    roundResultTitleText.text = "ROUND DRAW!";
                    if (drawTitleMaterial != null) roundResultTitleText.fontSharedMaterial = drawTitleMaterial;
                    roundResultTitleText.color = Color.white;
                }
                if (roundResultSubtitleText != null)
                    roundResultSubtitleText.text = $"ROUND {roundNum} TIED — REPLAYING";
            }
        }

        private void ShowFinalMatchResult(bool isVictory, int blueScore, int redScore, XpChangeSummary xpSummary)
        {
            if (playAgainButton != null) playAgainButton.interactable = true;
            if (mainMenuButton != null) mainMenuButton.interactable = true;

            ApplyFinalVisualsStatic(isVictory, blueScore, redScore, xpSummary.RequestedDelta,
                xpSummary.BeforeLevel, xpSummary.BeforeLevelXp);

            if (isVictory)
                PrettyBattleAudioManager.PlayVictory();
            else
                PrettyBattleAudioManager.PlayDefeat();

            if (characterShowcase != null)
            {
                characterShowcase.ShowCharacter(GameSessionData.SelectedFighter, isVictory);
            }

            if (finalResultCanvasGroup != null && isActiveAndEnabled)
            {
                StartCoroutine(FadeInGroup(finalResultCanvasGroup, 0.30f));
            }

            if (xpAnimCoroutine != null) StopCoroutine(xpAnimCoroutine);
            if (isActiveAndEnabled)
            {
                xpAnimCoroutine = StartCoroutine(AnimateXpProgress(xpSummary));
            }
        }

        private void ApplyFinalVisualsStatic(
            bool isVictory,
            int blueScore,
            int redScore,
            int displayXpDelta,
            int levelNumber,
            int levelXp)
        {
            if (finalBackgroundImage != null)
            {
                Sprite targetBg = isVictory ? victoryBgSprite : defeatBgSprite;
                if (targetBg != null) finalBackgroundImage.sprite = targetBg;
                finalBackgroundImage.color = Color.white;
            }

            if (finalTitleText != null)
            {
                finalTitleText.text = isVictory ? "VICTORY!" : "DEFEAT!";
                Material targetMat = isVictory ? goldTitleMaterial : pinkTitleMaterial;
                if (targetMat != null) finalTitleText.fontSharedMaterial = targetMat;
                finalTitleText.color = Color.white;
            }

            if (finalSubtitleText != null)
                finalSubtitleText.text = "KNOCKOUT \u2014 MATCH COMPLETE";

            if (finalBlueText != null) finalBlueText.text = $"BLUE {blueScore}";
            if (finalRedText != null) finalRedText.text = $"RED {redScore}";

            if (finalXpDeltaText != null)
            {
                finalXpDeltaText.text = displayXpDelta >= 0
                    ? $"+{displayXpDelta} XP"
                    : $"{displayXpDelta} XP";
                finalXpDeltaText.color = displayXpDelta >= 0 ? xpGainTextColor : xpLossTextColor;
            }

            SetXpBarDisplay(levelNumber, levelXp);
        }

        private void SetXpBarDisplay(int levelNumber, float levelXpFloat)
        {
            float clampedXp = Mathf.Clamp(levelXpFloat, 0f, GameSessionData.XpPerLevel);
            float fill = clampedXp / GameSessionData.XpPerLevel;
            int displayXp = Mathf.Clamp(Mathf.RoundToInt(clampedXp), 0, GameSessionData.XpPerLevel);

            if (finalLevelText != null)
                finalLevelText.text = $"LV. {Mathf.Max(1, levelNumber)}";

            if (finalXpBarFill != null)
                finalXpBarFill.fillAmount = fill;

            if (finalXpPercentText != null)
                finalXpPercentText.text = $"{displayXp} / {GameSessionData.XpPerLevel} XP  ({displayXp}%)";
        }

        private IEnumerator AnimateXpProgress(XpChangeSummary summary)
        {
            SetXpBarDisplay(summary.BeforeLevel, summary.BeforeLevelXp);
            yield return new WaitForSecondsRealtime(0.45f);

            int startTotal = summary.BeforeTotalXp;
            int endTotal = summary.AfterTotalXp;

            if (startTotal == endTotal)
            {
                SetXpBarDisplay(summary.AfterLevel, summary.AfterLevelXp);
                yield break;
            }

            bool didLevelUp = summary.AfterLevel > summary.BeforeLevel;
            bool levelUpSoundPlayed = false;

            float duration = 0.95f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);

                float currentTotal = Mathf.Lerp(startTotal, endTotal, eased);
                int level = Mathf.FloorToInt(currentTotal / GameSessionData.XpPerLevel) + 1;
                float xpInLevel = currentTotal - ((level - 1) * GameSessionData.XpPerLevel);

                if (didLevelUp && !levelUpSoundPlayed && level > summary.BeforeLevel)
                {
                    levelUpSoundPlayed = true;
                    PrettyBattleAudioManager.PlayLevelUp();
                }

                SetXpBarDisplay(level, xpInLevel);
                yield return null;
            }

            if (didLevelUp && !levelUpSoundPlayed)
            {
                levelUpSoundPlayed = true;
                PrettyBattleAudioManager.PlayLevelUp();
            }

            SetXpBarDisplay(summary.AfterLevel, summary.AfterLevelXp);
        }

        private IEnumerator FadeInGroup(CanvasGroup cg, float duration)
        {
            if (cg == null) yield break;
            cg.alpha = 0f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                cg.alpha = Mathf.Clamp01(elapsed / duration);
                yield return null;
            }
            cg.alpha = 1f;
        }

        private IEnumerator PunchScale(RectTransform rect, float peakScale, float duration)
        {
            if (rect == null) yield break;
            float half = duration * 0.5f;
            float elapsed = 0f;
            while (elapsed < half)
            {
                elapsed += Time.unscaledDeltaTime;
                float s = Mathf.Lerp(1f, peakScale, Mathf.Clamp01(elapsed / half));
                rect.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            elapsed = 0f;
            while (elapsed < half)
            {
                elapsed += Time.unscaledDeltaTime;
                float s = Mathf.Lerp(peakScale, 1f, Mathf.Clamp01(elapsed / half));
                rect.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            rect.localScale = Vector3.one;
        }

        private void OnPlayAgainClicked()
        {
            PrettyBattleAudioManager.StopResultAudio();
            PrettyBattleAudioManager.PlayMenuClick();

            if (playAgainButton != null) playAgainButton.interactable = false;
            if (mainMenuButton != null) mainMenuButton.interactable = false;

            if (MatchManager.Instance != null)
            {
                MatchManager.Instance.PlayAgain();
            }
        }

        private void OnMainMenuClicked()
        {
            PrettyBattleAudioManager.StopResultAudio();
            PrettyBattleAudioManager.PlayMenuClick();

            if (playAgainButton != null) playAgainButton.interactable = false;
            if (mainMenuButton != null) mainMenuButton.interactable = false;

            if (MatchManager.Instance != null)
            {
                MatchManager.Instance.ReturnToMainMenu();
            }
        }

        private static void SetActiveSafe(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active)
                go.SetActive(active);
        }

        /// <summary>
        /// Purely visual Edit-Mode helper for screenshot verification.
        /// NEVER modifies PlayerPrefs or GameSessionData progression.
        /// </summary>
        public void ApplyEditorPreview(
            int modeIndex,
            int blueScore = 0,
            int redScore = 0,
            int roundNumber = 1,
            float timerSeconds = 105f,
            string countdownText = "GET READY!",
            FighterId previewFighter = FighterId.Lumi,
            int previewLevel = 1,
            int previewLevelXp = 80)
        {
            // 0 = Hidden/Clean, 1 = Scoreboard, 2 = RoundStart, 3 = RoundWon, 4 = RoundLost, 5 = Victory, 6 = Defeat
            SetActiveSafe(scoreboardRoot, modeIndex == 1);
            SetActiveSafe(roundStartRoot, modeIndex == 2);
            SetActiveSafe(roundResultRoot, modeIndex == 3 || modeIndex == 4);
            SetActiveSafe(finalResultRoot, modeIndex == 5 || modeIndex == 6);

            if (roundResultCanvasGroup != null) roundResultCanvasGroup.alpha = 1f;
            if (finalResultCanvasGroup != null) finalResultCanvasGroup.alpha = 1f;
            if (centerCrystalRect != null) centerCrystalRect.localScale = Vector3.one;
            if (countdownPillRect != null) countdownPillRect.localScale = Vector3.one;

            if (modeIndex == 1)
            {
                if (scoreboardBlueText != null) scoreboardBlueText.text = $"BLUE {blueScore}";
                if (scoreboardRedText != null) scoreboardRedText.text = $"RED {redScore}";
                if (scoreboardRoundText != null) scoreboardRoundText.text = $"ROUND {roundNumber}";
                lastDisplayedSecond = -1;
                UpdateTimerDisplay(timerSeconds, timerSeconds <= MatchManager.LowTimeThreshold);
            }
            else if (modeIndex == 2)
            {
                if (roundStartTitleText != null) roundStartTitleText.text = $"ROUND {roundNumber}";
                if (countdownPillText != null) countdownPillText.text = countdownText;
            }
            else if (modeIndex == 3)
            {
                ApplyRoundResultVisuals(RoundOutcome.BlueWin, roundNumber, blueScore, redScore);
            }
            else if (modeIndex == 4)
            {
                ApplyRoundResultVisuals(RoundOutcome.RedWin, roundNumber, blueScore, redScore);
            }
            else if (modeIndex == 5)
            {
                ApplyFinalVisualsStatic(true, blueScore, redScore, GameSessionData.VictoryXpReward, previewLevel, previewLevelXp);
                if (characterShowcase != null) characterShowcase.RenderOnceForEditorPreview(previewFighter, true);
            }
            else if (modeIndex == 6)
            {
                ApplyFinalVisualsStatic(false, blueScore, redScore, GameSessionData.DefeatXpPenalty, previewLevel, previewLevelXp);
                if (characterShowcase != null) characterShowcase.RenderOnceForEditorPreview(previewFighter, false);
            }

            if (modeIndex != 5 && modeIndex != 6 && characterShowcase != null)
            {
                characterShowcase.Hide();
            }
        }
    }
}
