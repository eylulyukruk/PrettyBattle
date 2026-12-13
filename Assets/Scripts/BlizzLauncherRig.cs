using UnityEngine;

/// <summary>
/// Controls Blizz's stylized backpack/shoulder snowball launcher alignment,
/// tactical aiming stance (subtle procedural Spine/Chest lean blended cleanly on top
/// of Blizz_Animator), launcher firing recoil, and icy muzzle burst VFX.
/// </summary>
[DefaultExecutionOrder(20)]
public class BlizzLauncherRig : MonoBehaviour
{
    [Header("References")]
    public BlizzAimController aimController;
    public Transform spineBone;
    public Transform chestBone;
    public Transform launcherPivot;
    public Transform barrelRecoilTransform;
    public Transform muzzleFlashQuad;
    public ParticleSystem muzzleBurstParticles;
    public Light muzzleLight;

    [Header("Aiming Stance")]
    public float rootFaceAimSpeed = 7.5f;
    public float upperBodyLeanPitch = 10f;
    public float maxUpperBodyYaw = 32f;
    public float launcherPitchMin = -18f;
    public float launcherPitchMax = 52f;
    public float stanceBlendSpeed = 10f;

    [Header("Firing Recoil & Muzzle Flash")]
    public float barrelRecoilDistance = 0.14f;
    public float shoulderRecoilAngle = 11f;
    public float recoilDuration = 0.24f;
    public float muzzleFlashDuration = 0.16f;
    public float muzzleFlashMaxScale = 1.15f;
    public float muzzleLightPeakIntensity = 4.2f;

    private Vector3 barrelRestLocalPos;
    private Quaternion launcherRestLocalRot;
    private bool initializedRest;
    private float stanceWeight;
    private float recoilTimer;
    private float flashTimer;
    private CharacterController characterController;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        CacheRestTransforms();
        HideMuzzleFlash();
    }

    private void OnDisable()
    {
        HideMuzzleFlash();
    }

    private void CacheRestTransforms()
    {
        if (initializedRest) return;
        initializedRest = true;

        if (barrelRecoilTransform != null)
            barrelRestLocalPos = barrelRecoilTransform.localPosition;
        if (launcherPivot != null)
            launcherRestLocalRot = launcherPivot.localRotation;
    }

    /// <summary>
    /// Called by BlizzShootEvent immediately when a real snowball projectile spawns.
    /// </summary>
    public void TriggerFireEffects()
    {
        CacheRestTransforms();
        recoilTimer = recoilDuration;
        flashTimer = muzzleFlashDuration;

        if (muzzleFlashQuad != null)
        {
            muzzleFlashQuad.gameObject.SetActive(true);
            muzzleFlashQuad.localScale = Vector3.one * (muzzleFlashMaxScale * 0.55f);
        }

        if (muzzleBurstParticles != null)
        {
            muzzleBurstParticles.Play(true);
        }

        if (muzzleLight != null)
        {
            muzzleLight.enabled = true;
            muzzleLight.intensity = muzzleLightPeakIntensity;
        }
    }

    private void LateUpdate()
    {
        CacheRestTransforms();
        float dt = Time.deltaTime;

        bool aiming = aimController != null && aimController.IsAimingActive && aimController.HasValidImpact;
        float targetWeight = aiming ? 1f : 0f;
        stanceWeight = Mathf.MoveTowards(stanceWeight, targetWeight, stanceBlendSpeed * dt);

        // 1. Update firing recoil & icy muzzle flash
        float recoilFactor = 0f;
        if (recoilTimer > 0f)
        {
            recoilTimer = Mathf.Max(0f, recoilTimer - dt);
            float norm = recoilTimer / Mathf.Max(0.01f, recoilDuration);
            // Quick kickback peak then smooth spring recovery
            recoilFactor = Mathf.Sin(norm * Mathf.PI * 0.5f) * norm;
        }

        if (barrelRecoilTransform != null)
        {
            barrelRecoilTransform.localPosition = barrelRestLocalPos - new Vector3(0f, 0f, barrelRecoilDistance * recoilFactor);
        }

        UpdateMuzzleFlash(dt);

        if (stanceWeight <= 0.001f || aimController == null)
            return;

        // 2. Compute horizontal aim direction toward predicted impact
        Vector3 toTarget = aimController.PredictedImpactPoint - transform.position;
        Vector3 flatDir = new Vector3(toTarget.x, 0f, toTarget.z);
        if (flatDir.sqrMagnitude < 0.01f)
            return;
        flatDir.Normalize();

        // Gently face Blizz toward the aim direction when idle/slow-moving (never fights PlayerMovement while sprinting!)
        bool isStationary = characterController == null ||
            new Vector2(characterController.velocity.x, characterController.velocity.z).sqrMagnitude < 0.25f;
        if (isStationary)
        {
            Quaternion desiredRootRot = Quaternion.LookRotation(flatDir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRootRot, rootFaceAimSpeed * dt);
        }

        // 3. Apply tactical upper-body aiming stance (subtle forward lean + twist toward target + recoil kick)
        float signedYaw = Vector3.SignedAngle(transform.forward, flatDir, Vector3.up);
        float clampedYaw = Mathf.Clamp(signedYaw, -maxUpperBodyYaw, maxUpperBodyYaw) * stanceWeight;
        float leanPitch = (upperBodyLeanPitch * stanceWeight) - (shoulderRecoilAngle * recoilFactor);

        if (spineBone != null)
        {
            spineBone.rotation = Quaternion.AngleAxis(clampedYaw * 0.45f, Vector3.up) * spineBone.rotation;
            spineBone.rotation = Quaternion.AngleAxis(leanPitch * 0.45f, transform.right) * spineBone.rotation;
        }

        if (chestBone != null)
        {
            chestBone.rotation = Quaternion.AngleAxis(clampedYaw * 0.55f, Vector3.up) * chestBone.rotation;
            chestBone.rotation = Quaternion.AngleAxis(leanPitch * 0.55f, transform.right) * chestBone.rotation;
        }

        // 4. Pitch the backpack snowball launcher barrel cleanly along the actual initial launch arc!
        if (launcherPivot != null)
        {
            Vector3 launchDir = aimController.LaunchVelocity;
            if (launchDir.sqrMagnitude > 0.01f)
            {
                Vector3 localLaunch = launcherPivot.parent != null
                    ? launcherPivot.parent.InverseTransformDirection(launchDir.normalized)
                    : launchDir.normalized;

                float horiz = Mathf.Max(0.01f, new Vector2(localLaunch.x, localLaunch.z).magnitude);
                float pitchDeg = Mathf.Clamp(Mathf.Atan2(localLaunch.y, horiz) * Mathf.Rad2Deg, launcherPitchMin, launcherPitchMax);

                Quaternion targetLauncherRot = launcherRestLocalRot * Quaternion.Euler(-pitchDeg * 0.65f, 0f, 0f);
                launcherPivot.localRotation = Quaternion.Slerp(launcherPivot.localRotation, targetLauncherRot, 14f * dt);
            }
        }
    }

    private void UpdateMuzzleFlash(float dt)
    {
        if (flashTimer > 0f)
        {
            flashTimer = Mathf.Max(0f, flashTimer - dt);
            float t = 1f - (flashTimer / Mathf.Max(0.01f, muzzleFlashDuration));

            if (muzzleFlashQuad != null)
            {
                float s = Mathf.Lerp(muzzleFlashMaxScale * 0.55f, muzzleFlashMaxScale, Mathf.Sin(t * Mathf.PI));
                muzzleFlashQuad.localScale = Vector3.one * Mathf.Max(0.05f, s);
                Camera cam = Camera.main;
                if (cam != null)
                    muzzleFlashQuad.rotation = Quaternion.LookRotation(muzzleFlashQuad.position - cam.transform.position) * Quaternion.Euler(0f, 0f, t * 55f);
            }

            if (muzzleLight != null)
            {
                muzzleLight.intensity = muzzleLightPeakIntensity * (1f - t);
            }

            if (flashTimer <= 0f)
            {
                HideMuzzleFlash();
            }
        }
    }

    private void HideMuzzleFlash()
    {
        if (muzzleFlashQuad != null)
            muzzleFlashQuad.gameObject.SetActive(false);
        if (muzzleLight != null)
            muzzleLight.enabled = false;
    }

    public void SetEditorMuzzleFlashPreview(bool visible, Camera viewCam)
    {
        if (muzzleFlashQuad != null)
        {
            muzzleFlashQuad.gameObject.SetActive(visible);
            if (visible)
            {
                muzzleFlashQuad.localScale = Vector3.one * (muzzleFlashMaxScale * 0.92f);
                if (viewCam != null)
                    muzzleFlashQuad.rotation = Quaternion.LookRotation(muzzleFlashQuad.position - viewCam.transform.position);
            }
        }
        if (muzzleLight != null)
        {
            muzzleLight.enabled = visible;
            muzzleLight.intensity = visible ? muzzleLightPeakIntensity * 0.85f : 0f;
        }
    }
}
