
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HealthBar : MonoBehaviour
{
    [Header("UI References")]
    public Image fillImage;
    public TMP_Text healthText;

    [Header("Team Colors")]
    public Color blueTeamColor =
        new Color(0.25f, 0.65f, 1f);

    public Color redTeamColor =
        new Color(1f, 0.3f, 0.4f);

    private Health health;
    private TeamMember teamMember;
    private Camera mainCamera;

    void Start()
    {
        health = GetComponentInParent<Health>();
        teamMember = GetComponentInParent<TeamMember>();
        mainCamera = Camera.main;

        RefreshTeamColor();
        UpdateHealthBar();
    }

    public void RefreshTeamColor()
    {
        if (teamMember == null)
            teamMember = GetComponentInParent<TeamMember>();

        if (fillImage != null && teamMember != null)
        {
            fillImage.color = teamMember.teamID == 1
                ? blueTeamColor
                : redTeamColor;
        }
    }

    void LateUpdate()
    {
        if (health == null)
            return;

        UpdateHealthBar();

        if (mainCamera != null)
        {
            transform.rotation =
                mainCamera.transform.rotation;
        }
    }

    private void UpdateHealthBar()
    {
        if (health == null)
            return;

        // Update health bar fill.
        if (fillImage != null)
        {
            fillImage.fillAmount =
                health.HealthPercentage;
        }

        // Update numeric health display.
        if (healthText != null)
        {
            healthText.text =
                Mathf.CeilToInt(
                    health.CurrentHealth
                ).ToString();
        }
    }
}
