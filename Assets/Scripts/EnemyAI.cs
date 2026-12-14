using PrettyBattle.Audio;
using PrettyBattle.Nyx;
using PrettyBattle.UI;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAI : MonoBehaviour
{
    [Header("Fighter Identity")]
    public FighterId fighterType = FighterId.Lumi;
    public Transform firePoint;
    public GameObject projectilePrefab;

    [Header("Engagement & Navigation")]
    public float detectionRange = 50f;
    public float attackRange = 16f;
    public float stoppingDistance = 9.5f;
    public float minBallisticRange = 2.8f;
    public float fireInterval = 0.65f;
    public float rotationSpeed = 8f;

    [Header("Ammo & Reload (Preserves Fighter Stats)")]
    [Min(1)] public int maxAmmo = 6;
    [Min(0.1f)] public float ammoRechargeTime = 1.5f;

    [Header("Optional Blizz Backpack Muzzle VFX (No Player Arc/Reticle)")]
    public Transform aiMuzzleFlashQuad;
    public ParticleSystem aiMuzzleBurstParticles;
    public Light aiMuzzleLight;

    public int CurrentAmmo => currentAmmo;
    public int MaxAmmo => Mathf.Max(1, maxAmmo);

    private NavMeshAgent agent;
    private TeamMember teamMember;
    private Health health;
    private Animator animator;
    private NyxMeleeCombat nyxMeleeCombat;
    private Transform target;

    private int currentAmmo;
    private float rechargeTimer;
    private float nextFireTime;
    private float nextTargetSearchTime;
    private bool shotQueued;
    private Vector3 queuedTargetPoint;
    private float shotExpireTime;
    private float muzzleFlashTimer;
    private Vector3[] ballisticSimBuffer;

    private const float MuzzleFlashDuration = 0.14f;
    private const int BallisticSamples = 20;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        teamMember = GetComponent<TeamMember>();
        health = GetComponent<Health>();
        animator = GetComponentInChildren<Animator>();
        nyxMeleeCombat = GetComponent<NyxMeleeCombat>();
        ballisticSimBuffer = new Vector3[BallisticSamples + 2];

        currentAmmo = MaxAmmo;
        rechargeTimer = 0f;
        HideMuzzleFlash();
    }

    private void Start()
    {
        if (agent != null)
            agent.stoppingDistance = stoppingDistance;

        // Slight random stagger so all 5 bots don't fire on the exact same millisecond
        nextFireTime = Time.time + Random.Range(0.25f, 0.70f);
    }

    private void OnDisable()
    {
        shotQueued = false;
        HideMuzzleFlash();
    }

    private void Update()
    {
        if (GameCursorAndPauseManager.IsPaused)
            return;

        UpdateMuzzleFlash(Time.deltaTime);
        UpdateAmmoRecharge();

        if (MatchManager.Instance != null && !MatchManager.Instance.IsCombatActive)
        {
            shotQueued = false;
            if (agent != null && agent.isOnNavMesh && agent.hasPath)
                agent.ResetPath();
            UpdateLocomotionAnimation(0f);
            return;
        }

        if (health != null && health.CurrentHealth <= 0f)
        {
            shotQueued = false;
            return;
        }

        if (teamMember == null ||
            agent == null ||
            !agent.isOnNavMesh)
            return;

        bool isNyxMelee = fighterType == FighterId.Nyx;
        if (isNyxMelee)
        {
            if (nyxMeleeCombat == null)
                return;
        }
        else
        {
            if (firePoint == null || projectilePrefab == null)
                return;

            // Clear stale queued shot if an animation clip was interrupted before its event fired
            if (shotQueued && Time.time >= shotExpireTime)
            {
                ExecuteQueuedShot();
            }
        }

        // Search for closest valid opposing team member every 0.35s
        if (Time.time >= nextTargetSearchTime)
        {
            FindClosestEnemy();
            nextTargetSearchTime = Time.time + 0.35f;
        }

        if (target == null)
        {
            if (agent.hasPath) agent.ResetPath();
            agent.updateRotation = true;
            UpdateLocomotionAnimation(agent.velocity.magnitude);
            return;
        }

        float distance = Vector3.Distance(transform.position, target.position);
        if (distance > detectionRange)
        {
            if (agent.hasPath) agent.ResetPath();
            agent.updateRotation = true;
            UpdateLocomotionAnimation(agent.velocity.magnitude);
            return;
        }

        agent.SetDestination(target.position);
        UpdateLocomotionAnimation(new Vector2(agent.velocity.x, agent.velocity.z).magnitude);

        if (isNyxMelee)
        {
            float meleeRange = nyxMeleeCombat.attackRange;
            Vector3 chestOrigin = transform.position + Vector3.up * nyxMeleeCombat.strikeOriginHeight;
            Collider targetCol = target.GetComponentInChildren<Collider>();
            Vector3 closestPt = targetCol != null ? targetCol.ClosestPoint(chestOrigin) : target.position;
            float meleeDist = Vector3.Distance(chestOrigin, closestPt);

            if (meleeDist <= meleeRange + 0.15f)
            {
                agent.updateRotation = false;
                FaceTarget();

                Vector3 flatToTarget = closestPt - transform.position;
                flatToTarget.y = 0f;
                Vector3 flatForward = transform.forward;
                flatForward.y = 0f;
                float facingAngle = (flatToTarget.sqrMagnitude > 0.001f && flatForward.sqrMagnitude > 0.001f)
                    ? Vector3.Angle(flatForward.normalized, flatToTarget.normalized)
                    : 0f;

                if (meleeDist <= meleeRange &&
                    facingAngle <= 48f &&
                    !nyxMeleeCombat.IsOnCooldown &&
                    HasClearLine(chestOrigin, closestPt))
                {
                    nyxMeleeCombat.TryTriggerMeleeSwing();
                }
            }
            else
            {
                agent.updateRotation = true;
            }

            return;
        }

        bool inRange = fighterType == FighterId.Blizz
            ? (distance <= attackRange && distance >= minBallisticRange)
            : (distance <= attackRange);

        if (inRange)
        {
            agent.updateRotation = false;
            FaceTarget();

            if (!shotQueued && Time.time >= nextFireTime && currentAmmo > 0)
            {
                if (TryAcquireAttackPoint(out Vector3 attackPoint))
                {
                    QueueAttack(attackPoint);
                    nextFireTime = Time.time + fireInterval;
                }
            }
        }
        else
        {
            agent.updateRotation = true;
        }
    }

    private void UpdateLocomotionAnimation(float speed)
    {
        if (animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
        {
            animator.SetFloat("Speed", speed > 0.15f ? 1f : 0f);
        }
    }

    private void UpdateAmmoRecharge()
    {
        if (currentAmmo >= MaxAmmo)
        {
            rechargeTimer = 0f;
            return;
        }

        rechargeTimer += Time.deltaTime;
        float interval = Mathf.Max(0.1f, ammoRechargeTime);

        while (rechargeTimer >= interval && currentAmmo < MaxAmmo)
        {
            rechargeTimer -= interval;
            currentAmmo++;
        }

        if (currentAmmo >= MaxAmmo)
            rechargeTimer = 0f;
    }

    private void QueueAttack(Vector3 attackPoint)
    {
        queuedTargetPoint = attackPoint;
        shotQueued = true;
        shotExpireTime = Time.time + 0.42f;

        if (animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
        {
            animator.SetTrigger("Shoot");
        }
        else
        {
            ExecuteQueuedShot();
        }
    }

    /// <summary>
    /// Invoked by LumiShootEvent.FireLumiShot() or BlizzShootEvent.FireSnowball()
    /// at the exact animation fire frame (or safety timeout if clip interrupted).
    /// </summary>
    public void ExecuteQueuedShot()
    {
        if (!shotQueued)
            return;
        shotQueued = false;

        if (MatchManager.Instance != null && !MatchManager.Instance.IsCombatActive)
            return;

        if (currentAmmo <= 0 || firePoint == null || projectilePrefab == null || teamMember == null)
            return;

        // Refresh aim point slightly right before launch if target still exists
        Vector3 finalTarget = queuedTargetPoint;
        if (target != null)
        {
            finalTarget = fighterType == FighterId.Blizz
                ? ComputeBallisticTargetPoint(target)
                : GetTargetCenter(target);
        }

        Vector3 toTarget = finalTarget - firePoint.position;
        if (toTarget.sqrMagnitude < 0.001f)
            return;

        Vector3 dir = toTarget.normalized;
        GameObject spawned = Instantiate(
            projectilePrefab,
            firePoint.position,
            Quaternion.LookRotation(dir)
        );

        SnowballProjectile snowball = spawned.GetComponent<SnowballProjectile>();
        if (snowball != null)
        {
            snowball.Initialize(finalTarget, teamMember.teamID, transform);
            TriggerMuzzleFlash();
        }
        else if (spawned.TryGetComponent<LumiEnergyBolt>(out LumiEnergyBolt energyBolt))
        {
            energyBolt.Initialize(teamMember.teamID, transform);
        }
        else if (spawned.TryGetComponent<Projectile>(out Projectile legacyProj))
        {
            legacyProj.Initialize(dir, teamMember.teamID, transform);
        }

        currentAmmo--;
        PrettyBattleAudioManager.PlayFighterLaunch(fighterType, false, firePoint.position);
        if (health != null)
            health.NotifyShotFired();
    }

    private bool TryAcquireAttackPoint(out Vector3 attackPoint)
    {
        attackPoint = Vector3.zero;
        if (target == null || firePoint == null)
            return false;

        if (fighterType == FighterId.Blizz)
        {
            SnowballProjectile sbPrefab = projectilePrefab.GetComponent<SnowballProjectile>();
            if (sbPrefab == null)
                return false;

            Vector3 planned = ComputeBallisticTargetPoint(target);
            Vector3 start = firePoint.position;
            float effGrav = sbPrefab.EffectiveGravity;
            float arcH = sbPrefab.arcHeight;
            float colRad = sbPrefab.collisionRadius > 0.005f
                ? sbPrefab.collisionRadius
                : SnowballTrajectory.DefaultCollisionRadius;

            Vector3 vel = SnowballTrajectory.CalculateVelocity(start, planned, arcH, effGrav);
            float flightT = SnowballTrajectory.CalculateFlightTime(start, planned, arcH, effGrav);

            SnowballArcResult sim = SnowballTrajectory.SimulateArc(
                start, vel, flightT, effGrav, colRad, sbPrefab.collisionMask,
                transform, ballisticSimBuffer, BallisticSamples);

            // Allow lobbing cleanly over low cover! Reject only if arc hits solid geometry far from target.
            if (sim.HitSurface)
            {
                float impactToTarget = Vector3.Distance(sim.ImpactPoint, planned);
                if (impactToTarget <= Mathf.Max(3.2f, sbPrefab.explosionRadius * 1.65f))
                {
                    attackPoint = planned;
                    return true;
                }
            }
            return false;
        }
        else
        {
            // Lumi AI: direct ranged shot requiring clear line of sight (avoids shooting into cover walls)
            if (!CanSeeTarget())
                return false;

            attackPoint = GetTargetCenter(target);
            return true;
        }
    }

    private Vector3 ComputeBallisticTargetPoint(Transform t)
    {
        Vector3 pos = t.position;

        // Ground-snap target foot height cleanly so snowball AoE impacts the floor around enemy
        if (Physics.Raycast(pos + Vector3.up * 1.2f, Vector3.down, out RaycastHit hit, 5f, ~(1 << 2 | 1 << 29), QueryTriggerInteraction.Ignore))
        {
            pos = hit.point;
        }

        // Mild movement lead for NavMeshAgent or CharacterController targets (kept tasteful & inexpensive)
        Vector3 targetVel = Vector3.zero;
        if (t.TryGetComponent<NavMeshAgent>(out NavMeshAgent targetAgent))
            targetVel = targetAgent.velocity;
        else if (t.TryGetComponent<CharacterController>(out CharacterController targetCc))
            targetVel = targetCc.velocity;

        targetVel.y = 0f;
        Vector3 predicted = pos + targetVel * 0.35f;

        // Clamp within Blizz's authoritative maxRange (18m)
        Vector3 horiz = predicted - transform.position;
        horiz.y = 0f;
        if (horiz.magnitude > attackRange)
        {
            horiz = horiz.normalized * attackRange;
            predicted = new Vector3(transform.position.x + horiz.x, pos.y, transform.position.z + horiz.z);
        }

        return predicted;
    }

    private static Vector3 GetTargetCenter(Transform t)
    {
        Collider c = t.GetComponentInChildren<Collider>();
        return c != null ? c.bounds.center : (t.position + Vector3.up * 0.8f);
    }

    private void FindClosestEnemy()
    {
        TeamMember[] characters = FindObjectsByType<TeamMember>(FindObjectsSortMode.None);
        float closestDistance = detectionRange;
        target = null;

        foreach (TeamMember character in characters)
        {
            if (character == null || character == teamMember || !character.gameObject.activeInHierarchy)
                continue;

            if (character.teamID == teamMember.teamID)
                continue;

            Health h = character.GetComponent<Health>();
            if (h == null || h.CurrentHealth <= 0f)
                continue;

            bool isPlayer = character.GetComponent<CharacterController>() != null;
            bool isBot = character.GetComponent<NavMeshAgent>() != null;
            if (!isPlayer && !isBot)
                continue;

            float distance = Vector3.Distance(transform.position, character.transform.position);
            if (distance < closestDistance)
            {
                closestDistance = distance;
                target = character.transform;
            }
        }
    }

    private void FaceTarget()
    {
        if (target == null) return;
        Vector3 direction = target.position - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
    }

    private bool CanSeeTarget()
    {
        if (target == null || firePoint == null)
            return false;

        Collider[] nearby = Physics.OverlapSphere(firePoint.position, 0.14f, ~(1 << 2 | 1 << 29), QueryTriggerInteraction.Ignore);
        foreach (Collider col in nearby)
        {
            Transform other = col.transform;
            if (other == transform || other.IsChildOf(transform)) continue;
            if (other == target || other.IsChildOf(target)) continue;
            return false;
        }

        Vector3 targetPoint = GetTargetCenter(target);
        Vector3 bodyEye = transform.position + Vector3.up * 0.9f;
        return HasClearLine(bodyEye, targetPoint) && HasClearLine(firePoint.position, targetPoint);
    }

    private bool HasClearLine(Vector3 origin, Vector3 destination)
    {
        Vector3 direction = destination - origin;
        float distance = direction.magnitude;
        if (distance < 0.001f)
            return false;

        RaycastHit[] hits = Physics.RaycastAll(origin, direction.normalized, distance + 0.1f, ~(1 << 2 | 1 << 29), QueryTriggerInteraction.Ignore);
        float nearestDistance = float.MaxValue;
        Collider nearestCollider = null;

        foreach (RaycastHit hit in hits)
        {
            Transform hitTransform = hit.collider.transform;
            if (hitTransform == transform || hitTransform.IsChildOf(transform))
                continue;

            if (hit.distance < nearestDistance)
            {
                nearestDistance = hit.distance;
                nearestCollider = hit.collider;
            }
        }

        if (nearestCollider == null)
            return false;

        Transform closest = nearestCollider.transform;
        return closest == target || closest.IsChildOf(target);
    }

    private void TriggerMuzzleFlash()
    {
        muzzleFlashTimer = MuzzleFlashDuration;
        if (aiMuzzleFlashQuad != null)
        {
            aiMuzzleFlashQuad.gameObject.SetActive(true);
            aiMuzzleFlashQuad.localScale = Vector3.one * 0.85f;
        }
        if (aiMuzzleBurstParticles != null)
            aiMuzzleBurstParticles.Play(true);
        if (aiMuzzleLight != null)
        {
            aiMuzzleLight.enabled = true;
            aiMuzzleLight.intensity = 3.6f;
        }
    }

    private void UpdateMuzzleFlash(float dt)
    {
        if (muzzleFlashTimer <= 0f)
            return;

        muzzleFlashTimer = Mathf.Max(0f, muzzleFlashTimer - dt);
        float t = 1f - (muzzleFlashTimer / MuzzleFlashDuration);

        if (aiMuzzleFlashQuad != null)
        {
            float s = Mathf.Lerp(0.55f, 1.05f, Mathf.Sin(t * Mathf.PI));
            aiMuzzleFlashQuad.localScale = Vector3.one * Mathf.Max(0.05f, s);
            Camera cam = Camera.main;
            if (cam != null)
                aiMuzzleFlashQuad.rotation = Quaternion.LookRotation(aiMuzzleFlashQuad.position - cam.transform.position);
        }

        if (aiMuzzleLight != null)
            aiMuzzleLight.intensity = 3.6f * (1f - t);

        if (muzzleFlashTimer <= 0f)
            HideMuzzleFlash();
    }

    private void HideMuzzleFlash()
    {
        if (aiMuzzleFlashQuad != null) aiMuzzleFlashQuad.gameObject.SetActive(false);
        if (aiMuzzleLight != null) aiMuzzleLight.enabled = false;
    }
}
