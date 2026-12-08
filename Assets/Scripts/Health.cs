
using UnityEngine;

public class Health : MonoBehaviour
{
    [Header("Health")]
    public float maxHealth = 100f;

    [Header("Health Regeneration")]
    public bool enableRegeneration = true;
    public float regenerationDelay = 3f;
    public float regenerationRate = 8f;

    private float currentHealth;
    private bool isDead = false;
    private float lastCombatTime;

    public float CurrentHealth => currentHealth;

    public float HealthPercentage =>
        maxHealth > 0f
            ? Mathf.Clamp01(currentHealth / maxHealth)
            : 0f;

    private void Awake()
    {
        currentHealth = maxHealth;
        lastCombatTime = Time.time;
    }

    private void Update()
    {
        if (!enableRegeneration || isDead)
            return;

        if (MatchManager.Instance != null &&
            MatchManager.Instance.IsMatchOver)
            return;

        if (currentHealth >= maxHealth)
            return;

        if (Time.time - lastCombatTime < regenerationDelay)
            return;

        currentHealth = Mathf.Min(
            maxHealth,
            currentHealth + regenerationRate * Time.deltaTime
        );
    }

    public void NotifyShotFired()
    {
        if (isDead)
            return;

        lastCombatTime = Time.time;
    }

    public void TakeDamage(float damage)
    {
        if (isDead)
            return;

        if (MatchManager.Instance != null &&
            MatchManager.Instance.IsMatchOver)
            return;

        if (damage <= 0f)
            return;

        lastCombatTime = Time.time;

        currentHealth = Mathf.Max(
            0f,
            currentHealth - damage
        );

        Debug.Log(
            gameObject.name +
            " Health: " + currentHealth
        );

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;

        TeamMember team = GetComponent<TeamMember>();

        if (team != null &&
            MatchManager.Instance != null)
        {
            MatchManager.Instance.CharacterDied(team.teamID);
        }

        Debug.Log(gameObject.name + " eliminated!");

        Destroy(gameObject);
    }
}
