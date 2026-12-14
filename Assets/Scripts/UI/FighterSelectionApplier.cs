using UnityEngine;
using UnityEngine.AI;

namespace PrettyBattle.UI
{
    /// <summary>
    /// Runs before MatchManager.Start() as the single authoritative match composition bootstrap:
    /// 1. Activates the human-selected fighter (Lumi or Blizz) and binds ThirdPersonCamera.
    /// 2. Ensures MatchManager's match-scoped 5-bot random roster is initialized ONCE per match
    ///    (preserved across rounds; rerolled on PLAY AGAIN and MAIN MENU -> BATTLE!).
    /// 3. Spawns the 5 real character-specific AI fighters (Bot_Lumi or Bot_Blizz) into their
    ///    exact Blue (teamID=1) and Red (teamID=2) slots, replacing legacy capsule placeholders.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class FighterSelectionApplier : MonoBehaviour
    {
        [System.Serializable]
        public struct BotSlotConfig
        {
            public string slotName;
            public int teamID; // 1 = Blue, 2 = Red
            public Transform spawnAnchor;
            public GameObject legacyPlaceholder;
        }

        [Header("Human Fighter References")]
        [SerializeField] private GameObject lumiPlayer;
        [SerializeField] private GameObject blizzPlayer;
        [SerializeField] private GameObject nyxPlayer;
        [SerializeField] private GameObject blizzLandingMarker;
        [SerializeField] private ThirdPersonCamera thirdPersonCamera;

        [Header("Character-Specific AI Bot Prefabs (Lumi, Blizz & Nyx — Fox Excluded)")]
        [SerializeField] private GameObject botLumiPrefab;
        [SerializeField] private GameObject botBlizzPrefab;
        [SerializeField] private GameObject botNyxPrefab;

        [Header("5 Authoritative AI Bot Slots (0-1: Blue Friendly, 2-4: Red Enemy)")]
        [SerializeField] private BotSlotConfig[] botSlots;

        [Header("Optional Editor Debug Seed (Disabled in Production)")]
        [SerializeField] private bool useDebugSeed = false;
        [SerializeField] private int debugSeed = 12345;

        private readonly GameObject[] spawnedBots = new GameObject[MatchManager.BotSlotCount];

        public GameObject BotLumiPrefab => botLumiPrefab;
        public GameObject BotBlizzPrefab => botBlizzPrefab;
        public GameObject BotNyxPrefab => botNyxPrefab;
        public BotSlotConfig[] BotSlots => botSlots;

        private void Awake()
        {
            GameSessionData.ApplyAudioSettingsOnly();
            FighterId humanFighter = GameSessionData.SelectedFighter;

            // 1. Apply human player fighter
            ApplySelectedFighter(humanFighter);

            // 2. Initialize or reuse authoritative match-scoped 5-bot random roster
            int? seed = null;
#if UNITY_EDITOR
            if (useDebugSeed) seed = debugSeed;
#endif
            FighterId[] assignedBots = MatchManager.EnsureMatchRosterInitialized(humanFighter, seed);

            // 3. Spawn real character-specific AI fighters into all 5 slots
            SpawnRosterBots(assignedBots);
        }

        public void ApplySelectedFighter(FighterId fighter)
        {
            bool useNyx = fighter == FighterId.Nyx && nyxPlayer != null;
            bool useBlizz = !useNyx && fighter == FighterId.Blizz && blizzPlayer != null;
            bool useLumi = !useNyx && !useBlizz;

            if (lumiPlayer != null)
                lumiPlayer.SetActive(useLumi);

            if (blizzPlayer != null)
                blizzPlayer.SetActive(useBlizz);

            if (blizzLandingMarker != null)
                blizzLandingMarker.SetActive(useBlizz);

            if (nyxPlayer != null)
                nyxPlayer.SetActive(useNyx);

            GameObject activePlayer = useNyx ? nyxPlayer : (useBlizz ? blizzPlayer : lumiPlayer);

            if (thirdPersonCamera == null && Camera.main != null)
                thirdPersonCamera = Camera.main.GetComponent<ThirdPersonCamera>();

            if (thirdPersonCamera != null && activePlayer != null)
                thirdPersonCamera.target = activePlayer.transform;

            if (activePlayer != null && Camera.main != null)
            {
                PlayerMovement pm = activePlayer.GetComponent<PlayerMovement>();
                if (pm != null && pm.cameraTransform == null)
                    pm.cameraTransform = Camera.main.transform;
            }
        }

        private void SpawnRosterBots(FighterId[] assignedBots)
        {
            if (botSlots == null || botSlots.Length == 0)
                return;

            for (int i = 0; i < botSlots.Length && i < MatchManager.BotSlotCount; i++)
            {
                BotSlotConfig slot = botSlots[i];

                // Disable legacy placeholder capsule non-destructively so it never counts as an active combatant
                if (slot.legacyPlaceholder != null && slot.legacyPlaceholder.activeSelf)
                    slot.legacyPlaceholder.SetActive(false);

                FighterId assigned = (assignedBots != null && i < assignedBots.Length)
                    ? assignedBots[i]
                    : FighterId.Lumi;

                GameObject prefab = assigned == FighterId.Nyx
                    ? botNyxPrefab
                    : (assigned == FighterId.Blizz ? botBlizzPrefab : botLumiPrefab);
                if (prefab == null)
                {
                    Debug.LogError($"[PrettyBattle] Missing AI prefab for {assigned} in slot {slot.slotName}!");
                    continue;
                }

                Vector3 spawnPos = slot.spawnAnchor != null ? slot.spawnAnchor.position : Vector3.zero;
                // Blue team faces North (+Z); Red team faces South (-Z)
                Quaternion spawnRot = slot.teamID == 1
                    ? Quaternion.identity
                    : Quaternion.Euler(0f, 180f, 0f);

                // Snap safely onto NavMesh if available
                if (NavMesh.SamplePosition(spawnPos, out NavMeshHit navHit, 2.5f, NavMesh.AllAreas))
                {
                    spawnPos = new Vector3(navHit.position.x, spawnPos.y, navHit.position.z);
                }

                GameObject botInstance = Instantiate(prefab, spawnPos, spawnRot);
                botInstance.name = $"{slot.slotName}_{assigned}";

                TeamMember tm = botInstance.GetComponent<TeamMember>();
                if (tm != null) tm.teamID = slot.teamID;

                HealthBar hb = botInstance.GetComponentInChildren<HealthBar>(true);
                if (hb != null) hb.RefreshTeamColor();

                spawnedBots[i] = botInstance;
            }
        }
    }
}
