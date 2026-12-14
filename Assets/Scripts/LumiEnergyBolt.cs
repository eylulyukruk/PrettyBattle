
using PrettyBattle.Audio;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class LumiEnergyBolt : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float speed = 25f;
    [SerializeField] private float lifetime = 3f;

    private Rigidbody rb;
    private int ownerTeamID;
    private Transform owner;


    public void Initialize(int teamID, Transform shooter)
    {
        ownerTeamID = teamID;
        owner = shooter;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.isKinematic = true;
    }

    private void Start()
    {
        Destroy(gameObject, lifetime);
    }

    private void FixedUpdate()
    {
        Vector3 nextPosition =
            rb.position + transform.forward * speed * Time.fixedDeltaTime;

        rb.MovePosition(nextPosition);
    }

    private void OnTriggerEnter(Collider other)
    {
        // Ignore the character who fired the projectile.
        if (owner != null &&
            other.transform.IsChildOf(owner))
        {
            return;
        }

        TeamMember targetTeam =
            other.GetComponentInParent<TeamMember>();

        // Ignore teammates.
        if (targetTeam != null &&
            targetTeam.teamID == ownerTeamID)
        {
            return;
        }

        Health targetHealth =
            other.GetComponentInParent<Health>();

        // Damage an enemy if it has a Health component.
        if (targetHealth != null)
        {
            if (targetHealth.CurrentHealth > 0f &&
                (MatchManager.Instance == null || MatchManager.Instance.IsCombatActive))
            {
                PrettyBattleAudioManager.PlayLumiImpact(transform.position);
            }

            targetHealth.TakeDamage(25f);
        }

        // Destroy the projectile after hitting an object.
        Destroy(gameObject);
    }

}
