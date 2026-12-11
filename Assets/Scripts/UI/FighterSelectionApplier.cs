using UnityEngine;

namespace PrettyBattle.UI
{
    /// <summary>
    /// Runs before MatchManager.Start() so only the selected playable fighter
    /// (Lumi or Blizz) is active and bound to ThirdPersonCamera with zero duplicates.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class FighterSelectionApplier : MonoBehaviour
    {
        [Header("Scene Fighter References")]
        [SerializeField] private GameObject lumiPlayer;
        [SerializeField] private GameObject blizzPlayer;
        [SerializeField] private GameObject blizzLandingMarker;
        [SerializeField] private ThirdPersonCamera thirdPersonCamera;

        private void Awake()
        {
            GameSessionData.ApplyAudioSettingsOnly();
            ApplySelectedFighter(GameSessionData.SelectedFighter);
        }

        public void ApplySelectedFighter(FighterId fighter)
        {
            bool useBlizz = fighter == FighterId.Blizz && blizzPlayer != null;

            if (lumiPlayer != null)
                lumiPlayer.SetActive(!useBlizz);

            if (blizzPlayer != null)
                blizzPlayer.SetActive(useBlizz);

            if (blizzLandingMarker != null)
                blizzLandingMarker.SetActive(useBlizz);

            GameObject activePlayer = useBlizz ? blizzPlayer : lumiPlayer;

            if (thirdPersonCamera == null && Camera.main != null)
                thirdPersonCamera = Camera.main.GetComponent<ThirdPersonCamera>();

            if (thirdPersonCamera != null && activePlayer != null)
                thirdPersonCamera.target = activePlayer.transform;
        }
    }
}
