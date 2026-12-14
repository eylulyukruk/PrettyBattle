using System;
using System.Collections;
using System.Collections.Generic;
using PrettyBattle.Audio;
using PrettyBattle.UI;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public enum MatchPhase
{
    PreRoundCountdown,
    CombatActive,
    RoundResult,
    MatchComplete
}

public enum RoundOutcome
{
    None,
    BlueWin,
    RedWin,
    Draw
}

public class MatchManager : MonoBehaviour
{
    public static MatchManager Instance { get; private set; }

    public const int TargetRoundWins = 2;
    public const float DefaultRoundDuration = 120f;
    public const float LowTimeThreshold = 15f;
    public const int BotSlotCount = 5; // 0-1: FriendlyBot1-2 (Blue), 2-4: EnemyBot1-3 (Red)

    // Cross-round persistent match state (lives across round reloads, reset on new match / Main Menu)
    private static int blueRoundWins = 0;
    private static int redRoundWins = 0;
    private static int currentRoundNumber = 1;
    private static bool matchXpAwarded = false;
    private static XpChangeSummary lastMatchXpSummary;

    // Authoritative match-scoped AI fighter roster (randomized ONCE per match, preserved across rounds)
    private static bool matchRosterInitialized = false;
    private static readonly FighterId[] botRoster = new FighterId[BotSlotCount];
    private static FighterId humanMatchFighter = FighterId.Lumi;
    private static readonly FighterId[] PlayableRandomPool = { FighterId.Lumi, FighterId.Blizz, FighterId.Nyx }; // ComingSoonFox strictly excluded!

    [Header("Timing")]
    public float roundDuration = DefaultRoundDuration;
    public float getReadyDuration = 0.75f;
    public float countdownStepDuration = 0.70f;
    public float battleBannerDuration = 0.50f;
    public float roundResultDisplayDuration = 2.0f;
    public float finalRoundBeatDuration = 1.25f;
    public float healthTieTolerance = 0.5f;

    // Public authoritative state
    public int BlueRoundWins => blueRoundWins;
    public int RedRoundWins => redRoundWins;
    public int CurrentRoundNumber => currentRoundNumber;
    public int CompletedRoundNumber => completedRoundNumber;
    public MatchPhase CurrentPhase => currentPhase;
    public RoundOutcome LastRoundOutcome => lastRoundOutcome;
    public float RemainingRoundTime => remainingRoundTime;
    public bool IsLowTime => currentPhase == MatchPhase.CombatActive && remainingRoundTime <= LowTimeThreshold;
    public string CountdownLabel => countdownLabel;

    public bool IsCombatActive => currentPhase == MatchPhase.CombatActive;
    public bool IsRoundOver => currentPhase == MatchPhase.RoundResult || currentPhase == MatchPhase.MatchComplete;
    public bool IsFinalResult => currentPhase == MatchPhase.MatchComplete;
    // Health.cs checks IsMatchOver to prevent damage outside live combat!
    public bool IsMatchOver => currentPhase != MatchPhase.CombatActive;
    public bool DidBlueWinMatch => blueRoundWins >= TargetRoundWins;
    public string ResultMessage => resultMessage;
    public XpChangeSummary LastMatchXpSummary => lastMatchXpSummary;

    // Events for KnockoutHUDController
    public event Action OnStateChanged;

    private MatchPhase currentPhase = MatchPhase.PreRoundCountdown;
    private RoundOutcome lastRoundOutcome = RoundOutcome.None;
    private float remainingRoundTime = DefaultRoundDuration;
    private string countdownLabel = "GET READY!";
    private string resultMessage = "";
    private int completedRoundNumber = 1;
    private bool roundResolved = false;
    private bool isTransitioning = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSavedRoundsOnDomainReload()
    {
        ResetMatchState();
    }

    public static void ResetMatchState()
    {
        blueRoundWins = 0;
        redRoundWins = 0;
        currentRoundNumber = 1;
        matchXpAwarded = false;
        lastMatchXpSummary = default;
        matchRosterInitialized = false;
    }

    /// <summary>
    /// Authoritative single entry point for match-scoped AI roster randomization.
    /// Rolls 5 independent 50/50 Lumi/Blizz slots ONCE per match (Nyx strictly excluded),
    /// preserves assignments across all rounds of the match, and rerolls only after ResetMatchState().
    /// </summary>
    public static FighterId[] EnsureMatchRosterInitialized(FighterId humanFighter, int? debugSeed = null)
    {
        if (!matchRosterInitialized)
        {
            humanMatchFighter = humanFighter;

            if (debugSeed.HasValue)
            {
                System.Random rng = new System.Random(debugSeed.Value);
                for (int i = 0; i < BotSlotCount; i++)
                    botRoster[i] = PlayableRandomPool[rng.Next(0, PlayableRandomPool.Length)];
            }
            else
            {
                for (int i = 0; i < BotSlotCount; i++)
                    botRoster[i] = PlayableRandomPool[UnityEngine.Random.Range(0, PlayableRandomPool.Length)];
            }

            matchRosterInitialized = true;

            Debug.Log(
                "[PrettyBattle] NEW MATCH ROSTER\n\n" +
                "BLUE:\n" +
                $"- Player: {humanMatchFighter}\n" +
                $"- FriendlyBot1: {botRoster[0]}\n" +
                $"- FriendlyBot2: {botRoster[1]}\n\n" +
                "RED:\n" +
                $"- EnemyBot1: {botRoster[2]}\n" +
                $"- EnemyBot2: {botRoster[3]}\n" +
                $"- EnemyBot3: {botRoster[4]}"
            );
        }

        return botRoster;
    }

    public static bool HasActiveMatchRoster => matchRosterInitialized;

    public static FighterId GetAssignedBotFighter(int slotIndex)
    {
        if (!matchRosterInitialized)
            EnsureMatchRosterInitialized(GameSessionData.SelectedFighter);

        if (slotIndex < 0 || slotIndex >= BotSlotCount)
            return FighterId.Lumi;

        return botRoster[slotIndex];
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        GameCursorAndPauseManager.ForceClearPauseForTransition(false);
        remainingRoundTime = Mathf.Max(1f, roundDuration);
        currentPhase = MatchPhase.PreRoundCountdown;
        roundResolved = false;
        isTransitioning = false;
    }

    private void Start()
    {
        // Guard against entering a completed match state unexpectedly
        if (blueRoundWins >= TargetRoundWins || redRoundWins >= TargetRoundWins)
        {
            ResetMatchState();
        }

        completedRoundNumber = currentRoundNumber;
        remainingRoundTime = Mathf.Max(1f, roundDuration);
        NotifyStateChanged();
        StartCoroutine(RunPreRoundCountdown());
    }

    private void Update()
    {
        if (currentPhase != MatchPhase.CombatActive || roundResolved)
            return;

        remainingRoundTime = Mathf.Max(0f, remainingRoundTime - Time.deltaTime);

        if (remainingRoundTime <= 0f)
        {
            ResolveTimeout();
        }
    }

    private IEnumerator WaitForSecondsPausable(float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (!GameCursorAndPauseManager.IsPaused)
            {
                elapsed += Time.unscaledDeltaTime;
            }
            yield return null;
        }
    }

    private IEnumerator RunPreRoundCountdown()
    {
        currentPhase = MatchPhase.PreRoundCountdown;
        remainingRoundTime = Mathf.Max(1f, roundDuration);
        countdownLabel = "GET READY!";
        NotifyStateChanged();
        yield return WaitForSecondsPausable(getReadyDuration);

        countdownLabel = "3";
        NotifyStateChanged();
        yield return WaitForSecondsPausable(countdownStepDuration);

        countdownLabel = "2";
        NotifyStateChanged();
        yield return WaitForSecondsPausable(countdownStepDuration);

        countdownLabel = "1";
        NotifyStateChanged();
        yield return WaitForSecondsPausable(countdownStepDuration);

        countdownLabel = "BATTLE!";
        currentPhase = MatchPhase.CombatActive;
        NotifyStateChanged();

        var counts = CountAliveTeams();
        Debug.Log($"Knockout Round {currentRoundNumber} started! Blue: {counts.blueAlive} | Red: {counts.redAlive}");

        yield return WaitForSecondsPausable(battleBannerDuration);
        if (currentPhase == MatchPhase.CombatActive)
        {
            countdownLabel = "";
            NotifyStateChanged();
        }
    }

    public void CharacterDied(int teamID)
    {
        if (currentPhase != MatchPhase.CombatActive || roundResolved)
            return;

        var counts = CountAliveTeams();
        if (counts.blueAlive <= 0 && counts.redAlive <= 0)
        {
            ResolveRound(RoundOutcome.Draw);
        }
        else if (counts.redAlive <= 0)
        {
            ResolveRound(RoundOutcome.BlueWin);
        }
        else if (counts.blueAlive <= 0)
        {
            ResolveRound(RoundOutcome.RedWin);
        }
    }

    private void ResolveTimeout()
    {
        if (roundResolved || currentPhase != MatchPhase.CombatActive)
            return;

        remainingRoundTime = 0f;
        var counts = CountAliveTeams();

        // 1. Compare surviving counts
        if (counts.blueAlive > counts.redAlive)
        {
            ResolveRound(RoundOutcome.BlueWin);
            return;
        }
        if (counts.redAlive > counts.blueAlive)
        {
            ResolveRound(RoundOutcome.RedWin);
            return;
        }

        // 2. Compare total remaining health of living team members
        float hpDiff = counts.blueTotalHp - counts.redTotalHp;
        if (hpDiff > healthTieTolerance)
        {
            ResolveRound(RoundOutcome.BlueWin);
            return;
        }
        if (hpDiff < -healthTieTolerance)
        {
            ResolveRound(RoundOutcome.RedWin);
            return;
        }

        // 3. Equal survivors & equal total health -> Draw (replay round, no score, no XP)
        ResolveRound(RoundOutcome.Draw);
    }

    private void ResolveRound(RoundOutcome outcome)
    {
        if (roundResolved)
            return;

        roundResolved = true;
        lastRoundOutcome = outcome;
        completedRoundNumber = currentRoundNumber;
        currentPhase = MatchPhase.RoundResult;
        countdownLabel = "";

        StopCombat();

        if (outcome == RoundOutcome.BlueWin)
        {
            blueRoundWins++;
            resultMessage = "ROUND WON!";
        }
        else if (outcome == RoundOutcome.RedWin)
        {
            redRoundWins++;
            resultMessage = "ROUND LOST!";
        }
        else
        {
            resultMessage = "ROUND DRAW!";
        }

        NotifyStateChanged();

        bool matchFinished = blueRoundWins >= TargetRoundWins || redRoundWins >= TargetRoundWins;
        if (matchFinished)
        {
            StartCoroutine(TransitionToFinalResult());
        }
        else
        {
            if (outcome != RoundOutcome.Draw)
                currentRoundNumber++;
            StartCoroutine(StartNextRoundAfterDelay());
        }
    }

    private IEnumerator TransitionToFinalResult()
    {
        yield return new WaitForSecondsRealtime(finalRoundBeatDuration);

        // Apply persistent XP change EXACTLY ONCE per completed match!
        bool playerWon = blueRoundWins >= TargetRoundWins;
        resultMessage = playerWon ? "VICTORY!" : "DEFEAT!";

        if (!matchXpAwarded)
        {
            matchXpAwarded = true;
            int xpDelta = playerWon ? GameSessionData.VictoryXpReward : GameSessionData.DefeatXpPenalty;
            lastMatchXpSummary = GameSessionData.ApplyMatchXpDelta(xpDelta);
            Debug.Log($"MATCH ENDED: {resultMessage} | XP {lastMatchXpSummary.BeforeTotalXp} -> {lastMatchXpSummary.AfterTotalXp} (delta {xpDelta:+#;-#;0})");
        }

        currentPhase = MatchPhase.MatchComplete;
        GameCursorAndPauseManager.ForceClearPauseForTransition(true);
        NotifyStateChanged();
    }

    private IEnumerator StartNextRoundAfterDelay()
    {
        yield return new WaitForSecondsRealtime(roundResultDisplayDuration);
        if (isTransitioning) yield break;
        isTransitioning = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void PlayAgain()
    {
        if (isTransitioning) return;
        isTransitioning = true;
        PrettyBattleAudioManager.StopResultAudio();
        GameCursorAndPauseManager.ForceClearPauseForTransition(false);
        ResetMatchState();
        SceneManager.LoadScene(GameSessionData.SceneCrystalGarden);
    }

    public void ReturnToMainMenu()
    {
        if (isTransitioning) return;
        isTransitioning = true;
        PrettyBattleAudioManager.StopResultAudio();
        GameCursorAndPauseManager.ForceClearPauseForTransition(true);
        ResetMatchState();
        SceneManager.LoadScene(GameSessionData.SceneMainMenu);
    }

    private (int blueAlive, int redAlive, float blueTotalHp, float redTotalHp) CountAliveTeams()
    {
        int bAlive = 0, rAlive = 0;
        float bHp = 0f, rHp = 0f;
        TeamMember[] members = FindObjectsByType<TeamMember>(FindObjectsSortMode.None);
        foreach (TeamMember tm in members)
        {
            if (tm == null || !tm.gameObject.activeInHierarchy) continue;
            Health h = tm.GetComponent<Health>();
            if (h == null || h.CurrentHealth <= 0f) continue;

            if (tm.teamID == 1)
            {
                bAlive++;
                bHp += h.CurrentHealth;
            }
            else if (tm.teamID == 2)
            {
                rAlive++;
                rHp += h.CurrentHealth;
            }
        }
        return (bAlive, rAlive, bHp, rHp);
    }

    private void StopCombat()
    {
        EnemyAI[] bots = FindObjectsByType<EnemyAI>(FindObjectsSortMode.None);
        foreach (EnemyAI bot in bots)
        {
            if (bot == null) continue;
            bot.enabled = false;
            NavMeshAgent agent = bot.GetComponent<NavMeshAgent>();
            if (agent != null && agent.isOnNavMesh)
                agent.isStopped = true;
        }

        // Destroy any in-flight projectiles cleanly
        foreach (Projectile p in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
            if (p != null) Destroy(p.gameObject);
        foreach (LumiEnergyBolt b in FindObjectsByType<LumiEnergyBolt>(FindObjectsSortMode.None))
            if (b != null) Destroy(b.gameObject);
        foreach (SnowballProjectile s in FindObjectsByType<SnowballProjectile>(FindObjectsSortMode.None))
            if (s != null) Destroy(s.gameObject);
    }

    private void NotifyStateChanged()
    {
        OnStateChanged?.Invoke();
    }
}
