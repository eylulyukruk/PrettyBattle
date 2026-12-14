using PrettyBattle.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PrettyBattle.UI
{
    public class MainLobbyController : MonoBehaviour
    {
        [Header("3D Preview")]
        [SerializeField] private CharacterPreviewStage previewStage;

        [Header("Profile & Nameplate")]
        [SerializeField] private TMP_Text playerNameText;
        [SerializeField] private TMP_Text playerLevelText;
        [SerializeField] private TMP_Text playerXpText;
        [SerializeField] private Image xpFillImage;
        [SerializeField] private TMP_Text fighterNameText;
        [SerializeField] private TMP_Text fighterRoleText;

        [Header("Main Navigation Buttons")]
        [SerializeField] private Button fightersButton;
        [SerializeField] private Button startBattleButton;
        [SerializeField] private Button settingsButton;

        [Header("Game Mode Selector")]
        [SerializeField] private Button knockoutModeButton;
        [SerializeField] private Button gemCollectionModeButton;
        [SerializeField] private GameObject knockoutCheckmark;

        [Header("Settings Modal")]
        [SerializeField] private GameObject settingsOverlay;
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private TMP_Text volumePercentText;
        [SerializeField] private Toggle fullscreenToggle;
        [SerializeField] private Button closeSettingsButton;
        [SerializeField] private Button settingsQuitButton;

        private void Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            GameSessionData.EnsureInitialized();
            PrettyBattleAudioManager.EnsureInstance();

            if (fightersButton != null) fightersButton.onClick.AddListener(OnOpenFighters);
            if (startBattleButton != null) startBattleButton.onClick.AddListener(OnStartBattle);
            if (settingsButton != null) settingsButton.onClick.AddListener(OnOpenSettings);
            if (closeSettingsButton != null) closeSettingsButton.onClick.AddListener(OnCloseSettings);
            if (settingsQuitButton != null) settingsQuitButton.onClick.AddListener(OnQuitGame);

            if (volumeSlider != null)
            {
                volumeSlider.SetValueWithoutNotify(GameSessionData.MasterVolume);
                volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
            }

            if (fullscreenToggle != null)
            {
                fullscreenToggle.SetIsOnWithoutNotify(GameSessionData.IsFullscreen);
                fullscreenToggle.onValueChanged.AddListener(OnFullscreenChanged);
            }

            if (gemCollectionModeButton != null)
                gemCollectionModeButton.interactable = false;

            if (knockoutModeButton != null)
                knockoutModeButton.onClick.AddListener(OnSelectKnockout);

            if (settingsOverlay != null)
                settingsOverlay.SetActive(false);

            RefreshUI();
        }

        public void RefreshUI()
        {
            if (playerNameText != null) playerNameText.text = GameSessionData.PlayerName;
            if (playerLevelText != null) playerLevelText.text = $"LV. {GameSessionData.PlayerLevel}";
            if (playerXpText != null) playerXpText.text = $"{GameSessionData.PlayerXp} / {GameSessionData.PlayerMaxXp} XP";
            if (xpFillImage != null) xpFillImage.fillAmount = Mathf.Clamp01((float)GameSessionData.PlayerXp / GameSessionData.PlayerMaxXp);

            FighterMetadata meta = GameSessionData.GetMetadata(GameSessionData.SelectedFighter);
            if (fighterNameText != null) fighterNameText.text = meta.DisplayName;
            if (fighterRoleText != null) fighterRoleText.text = meta.Role;

            if (previewStage != null)
                previewStage.ShowFighter(meta.Id);

            if (knockoutCheckmark != null)
                knockoutCheckmark.SetActive(true);

            UpdateVolumeLabel(GameSessionData.MasterVolume);
        }

        private void OnOpenFighters()
        {
            PrettyBattleAudioManager.PlayMenuClick();
            SceneManager.LoadScene(GameSessionData.SceneCharacterSelection);
        }

        private void OnStartBattle()
        {
            PrettyBattleAudioManager.PlayMenuClick();
            MatchManager.ResetMatchState();
            SceneManager.LoadScene(GameSessionData.SceneCrystalGarden);
        }

        private void OnSelectKnockout()
        {
            PrettyBattleAudioManager.PlayMenuClick();
            if (knockoutCheckmark != null)
                knockoutCheckmark.SetActive(true);
        }

        private void OnOpenSettings()
        {
            PrettyBattleAudioManager.PlayMenuClick();
            if (settingsOverlay != null)
                settingsOverlay.SetActive(true);
        }

        private void OnCloseSettings()
        {
            PrettyBattleAudioManager.PlayMenuClick();
            if (settingsOverlay != null)
                settingsOverlay.SetActive(false);
        }

        private void OnVolumeChanged(float value)
        {
            GameSessionData.MasterVolume = value;
            UpdateVolumeLabel(value);
        }

        private void UpdateVolumeLabel(float value)
        {
            if (volumePercentText != null)
                volumePercentText.text = $"{Mathf.RoundToInt(value * 100f)}%";
        }

        private void OnFullscreenChanged(bool fullscreen)
        {
            GameSessionData.IsFullscreen = fullscreen;
        }

        private void OnQuitGame()
        {
            PrettyBattleAudioManager.PlayMenuClick();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
