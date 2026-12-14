using PrettyBattle.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PrettyBattle.UI
{
    public class CharacterSelectionController : MonoBehaviour
    {
        [Header("3D Preview")]
        [SerializeField] private CharacterPreviewStage previewStage;

        [Header("Top Navigation")]
        [SerializeField] private Button backButton;
        [SerializeField] private TMP_Text fighterCountText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text xpText;

        [Header("Fighter Cards")]
        [SerializeField] private Button lumiCardButton;
        [SerializeField] private GameObject lumiSelectedBadge;
        [SerializeField] private Image lumiCardOutline;

        [SerializeField] private Button blizzCardButton;
        [SerializeField] private GameObject blizzSelectedBadge;
        [SerializeField] private Image blizzCardOutline;

        [SerializeField] private Button comingSoonCardButton;

        [Header("Center Carousel & Confirmation")]
        [SerializeField] private Button prevFighterButton;
        [SerializeField] private Button nextFighterButton;
        [SerializeField] private Button selectConfirmButton;
        [SerializeField] private TMP_Text selectConfirmLabel;
        [SerializeField] private GameObject selectCheckIcon;

        [Header("Right Info Panel")]
        [SerializeField] private TMP_Text fighterNameText;
        [SerializeField] private TMP_Text fighterRoleText;
        [SerializeField] private TMP_Text fighterDescriptionText;
        [SerializeField] private Image headerAccentImage;
        [SerializeField] private TMP_Text statHealthValue;
        [SerializeField] private TMP_Text statDamageValue;
        [SerializeField] private TMP_Text statAmmoValue;
        [SerializeField] private TMP_Text statReloadValue;
        [SerializeField] private TMP_Text statRangeLabel;
        [SerializeField] private Image[] rangeBarSegments;
        [SerializeField] private TMP_Text attackNameText;
        [SerializeField] private TMP_Text attackDescriptionText;

        [Header("Visual Colors & Button Sprites")]
        [SerializeField] private Color lumiActiveBorderColor = new Color(1.00f, 0.36f, 0.80f, 1f);
        [SerializeField] private Color blizzActiveBorderColor = new Color(0.20f, 0.86f, 1.00f, 1f);
        [SerializeField] private Color inactiveCardBorderColor = new Color(0.24f, 0.30f, 0.60f, 1f);
        [SerializeField] private Sprite selectButtonSprite;
        [SerializeField] private Sprite selectedButtonSprite;
        [SerializeField] private Color rangeBarFilledColor = new Color(1.00f, 0.80f, 0.16f, 1f);
        [SerializeField] private Color rangeBarEmptyColor = new Color(0.24f, 0.28f, 0.44f, 0.9f);

        private FighterId viewedFighter;

        private void Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            GameSessionData.EnsureInitialized();
            PrettyBattleAudioManager.EnsureInstance();
            viewedFighter = GameSessionData.SelectedFighter;

            if (backButton != null) backButton.onClick.AddListener(OnReturnToLobby);
            if (lumiCardButton != null) lumiCardButton.onClick.AddListener(() => { PrettyBattleAudioManager.PlayMenuClick(); ViewFighter(FighterId.Lumi); });
            if (blizzCardButton != null) blizzCardButton.onClick.AddListener(() => { PrettyBattleAudioManager.PlayMenuClick(); ViewFighter(FighterId.Blizz); });
            if (comingSoonCardButton != null) comingSoonCardButton.interactable = false;

            if (prevFighterButton != null) prevFighterButton.onClick.AddListener(OnCycleFighter);
            if (nextFighterButton != null) nextFighterButton.onClick.AddListener(OnCycleFighter);
            if (selectConfirmButton != null) selectConfirmButton.onClick.AddListener(OnConfirmSelection);

            if (fighterCountText != null) fighterCountText.text = "2 OF 3 AVAILABLE";
            if (levelText != null) levelText.text = $"LV. {GameSessionData.PlayerLevel}";
            if (xpText != null) xpText.text = $"{GameSessionData.PlayerXp} / {GameSessionData.PlayerMaxXp} XP";

            RefreshView();
        }

        public void ViewFighter(FighterId id)
        {
            viewedFighter = id;
            RefreshView();
        }

        private void OnCycleFighter()
        {
            PrettyBattleAudioManager.PlayMenuClick();
            viewedFighter = viewedFighter == FighterId.Lumi ? FighterId.Blizz : FighterId.Lumi;
            RefreshView();
        }

        private void OnConfirmSelection()
        {
            GameSessionData.SelectedFighter = viewedFighter;
            OnReturnToLobby();
        }

        private void OnReturnToLobby()
        {
            PrettyBattleAudioManager.PlayMenuClick();
            SceneManager.LoadScene(GameSessionData.SceneMainMenu);
        }

        public void RefreshView()
        {
            FighterMetadata meta = GameSessionData.GetMetadata(viewedFighter);
            FighterId selected = GameSessionData.SelectedFighter;

            if (previewStage != null)
                previewStage.ShowFighter(viewedFighter);

            if (lumiSelectedBadge != null) lumiSelectedBadge.SetActive(selected == FighterId.Lumi);
            if (blizzSelectedBadge != null) blizzSelectedBadge.SetActive(selected == FighterId.Blizz);
            if (lumiCardOutline != null) lumiCardOutline.color = viewedFighter == FighterId.Lumi ? lumiActiveBorderColor : inactiveCardBorderColor;
            if (blizzCardOutline != null) blizzCardOutline.color = viewedFighter == FighterId.Blizz ? blizzActiveBorderColor : inactiveCardBorderColor;

            bool isCurrentlySelected = viewedFighter == selected;
            if (selectConfirmLabel != null)
            {
                selectConfirmLabel.text = isCurrentlySelected ? "SELECTED" : "SELECT";
                selectConfirmLabel.rectTransform.anchoredPosition = new Vector2(isCurrentlySelected ? 22f : 0f, 3f);
            }
            if (selectCheckIcon != null)
                selectCheckIcon.SetActive(isCurrentlySelected);
            if (selectConfirmButton != null)
            {
                var btnImg = selectConfirmButton.GetComponent<Image>();
                if (btnImg != null)
                {
                    if (isCurrentlySelected && selectedButtonSprite != null) btnImg.sprite = selectedButtonSprite;
                    else if (!isCurrentlySelected && selectButtonSprite != null) btnImg.sprite = selectButtonSprite;
                }
            }

            if (fighterNameText != null) fighterNameText.text = meta.DisplayName;
            if (fighterRoleText != null) fighterRoleText.text = meta.Role;
            if (fighterDescriptionText != null) fighterDescriptionText.text = meta.Description;
            if (headerAccentImage != null) headerAccentImage.color = meta.AccentColor;

            if (statHealthValue != null) statHealthValue.text = meta.Health.ToString();
            if (statDamageValue != null) statDamageValue.text = meta.DamageLabel;
            if (statAmmoValue != null) statAmmoValue.text = meta.MaxAmmo.ToString();
            if (statReloadValue != null) statReloadValue.text = meta.ReloadLabel;
            if (statRangeLabel != null) statRangeLabel.text = meta.RangeLabel;

            if (rangeBarSegments != null)
            {
                for (int i = 0; i < rangeBarSegments.Length; i++)
                {
                    if (rangeBarSegments[i] != null)
                        rangeBarSegments[i].color = i < meta.RangeBars ? rangeBarFilledColor : rangeBarEmptyColor;
                }
            }

            if (attackNameText != null) attackNameText.text = meta.AttackName;
            if (attackDescriptionText != null) attackDescriptionText.text = meta.AttackDescription;
        }
    }
}
