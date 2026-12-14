using System;
using PrettyBattle.UI;
using UnityEngine;

namespace PrettyBattle.Audio
{
    [Serializable]
    public struct FighterAudioProfile
    {
        public FighterId fighterId;

        [Header("Projectile Launch")]
        public AudioClip launchClip;
        [Range(0f, 1f)] public float playerLaunchVolume;
        [Range(0f, 1f)] public float aiLaunchVolume;
        [Range(0.5f, 2f)] public float launchPitchMin;
        [Range(0.5f, 2f)] public float launchPitchMax;

        [Header("Impact / Explosion")]
        public AudioClip impactClip;
        [Range(0f, 1f)] public float impactVolume;
        [Range(0.5f, 2f)] public float impactPitch;

        [Header("Footsteps")]
        public AudioClip footstepClip;
        [Range(0f, 1f)] public float playerFootstepVolume;
        [Range(0f, 1f)] public float aiFootstepVolume;
        [Range(0.5f, 2f)] public float footstepPitch;
    }

    [CreateAssetMenu(fileName = "PrettyBattleAudioConfig", menuName = "PrettyBattle/Audio Config")]
    public class PrettyBattleAudioConfig : ScriptableObject
    {
        [Header("Mix Scales (Applied with GameSessionData.MasterVolume)")]
        [Range(0f, 1f)] public float sfxVolume = 1.0f;
        [Tooltip("Reserved for future background music without altering SFX mixing.")]
        [Range(0f, 1f)] public float musicVolume = 1.0f;

        [Header("UI Menu Audio (2D)")]
        public AudioClip menuClickClip;
        [Range(0f, 1f)] public float menuClickVolume = 0.30f;
        [Range(0.5f, 2f)] public float menuClickPitch = 1.0f;

        [Header("Progression / Level-Up Audio (2D)")]
        public AudioClip levelUpClip;
        [Range(0f, 1f)] public float levelUpVolume = 0.40f;
        [Range(0.5f, 2f)] public float levelUpPitch = 1.0f;

        [Header("Final Match Result Audio (2D)")]
        public AudioClip victoryClip;
        [Range(0f, 1f)] public float victoryVolume = 0.58f;

        [Tooltip("LICENSE REVIEW REQUIRED BEFORE PUBLIC RELEASE: Currently wired to brawl-stars-defeat.mp3. Swap or clear this clip in the Inspector before public/commercial distribution — no code changes needed.")]
        public AudioClip defeatClip;
        [Range(0f, 1f)] public float defeatVolume = 0.52f;

        [Header("Character Audio Profiles (Extensible for Future Fighters such as Nyx)")]
        public FighterAudioProfile[] fighterProfiles = new[]
        {
            new FighterAudioProfile
            {
                fighterId = FighterId.Lumi,
                playerLaunchVolume = 0.35f,
                aiLaunchVolume = 0.25f,
                launchPitchMin = 1.10f,
                launchPitchMax = 1.20f,
                impactVolume = 0.20f,
                impactPitch = 1.10f,
                playerFootstepVolume = 0.24f,
                aiFootstepVolume = 0.12f,
                footstepPitch = 1.05f
            },
            new FighterAudioProfile
            {
                fighterId = FighterId.Blizz,
                playerLaunchVolume = 0.40f,
                aiLaunchVolume = 0.30f,
                launchPitchMin = 0.85f,
                launchPitchMax = 0.95f,
                impactVolume = 0.30f,
                impactPitch = 0.85f,
                playerFootstepVolume = 0.24f,
                aiFootstepVolume = 0.12f,
                footstepPitch = 0.95f
            }
        };

        [Header("Nyx Melee Audio (Step 65B — Reusable Existing Clips, Inspector-Swappable)")]
        public AudioClip nyxSlashClip;
        [Range(0f, 1f)] public float nyxSlashVolume = 0.36f;
        [Range(0.5f, 2f)] public float nyxSlashPitchMin = 1.38f;
        [Range(0.5f, 2f)] public float nyxSlashPitchMax = 1.48f;
        public AudioClip nyxImpactClip;
        [Range(0f, 1f)] public float nyxImpactVolume = 0.22f;
        [Range(0.5f, 2f)] public float nyxImpactPitch = 1.22f;
        public AudioClip nyxFootstepClip;
        [Range(0f, 1f)] public float nyxFootstepVolume = 0.24f;
        [Range(0.5f, 2f)] public float nyxFootstepPitch = 1.12f;

        [Header("3D Spatial Attenuation")]
        [Min(0.5f)] public float aiCombatMinDistance = 4.0f;
        [Min(2f)] public float aiCombatMaxDistance = 32.0f;
        [Min(0.5f)] public float aiFootstepMinDistance = 2.5f;
        [Min(2f)] public float aiFootstepMaxDistance = 16.0f;

        [Header("Concurrency & Anti-Clipping Safeguards")]
        [Range(1, 6)] public int maxConcurrentImpacts = 3;
        [Range(0f, 0.25f)] public float minImpactInterval = 0.045f;
        [Range(1, 6)] public int maxConcurrentAiLaunches = 4;
        [Range(0f, 0.25f)] public float minAiLaunchInterval = 0.035f;

        public bool TryGetFighterProfile(FighterId fighterId, out FighterAudioProfile profile)
        {
            if (fighterProfiles != null)
            {
                for (int i = 0; i < fighterProfiles.Length; i++)
                {
                    if (fighterProfiles[i].fighterId == fighterId)
                    {
                        profile = fighterProfiles[i];
                        return true;
                    }
                }

                // Graceful fallback to first available profile for future unconfigured fighters
                if (fighterProfiles.Length > 0)
                {
                    profile = fighterProfiles[0];
                    return true;
                }
            }

            profile = default;
            return false;
        }
    }
}
