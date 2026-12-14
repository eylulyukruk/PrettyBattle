using PrettyBattle.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PrettyBattle.Audio
{
    /// <summary>
    /// Minimal persistent audio manager for PrettyBattle.
    /// Auto-bootstraps cleanly from PrettyBattleAudioConfig in Resources, survives scene
    /// transitions without duplicates, and uses fixed AudioSource pools to prevent clipping.
    /// </summary>
    public class PrettyBattleAudioManager : MonoBehaviour
    {
        public const string DefaultConfigResourcePath = "PrettyBattleAudioConfig";

        private const int SpatialImpactPoolSize = 4;
        private const int SpatialLaunchPoolSize = 6;

        public static PrettyBattleAudioManager Instance { get; private set; }

        [SerializeField] private PrettyBattleAudioConfig config;

        private AudioSource uiSource;
        private AudioSource resultSource;
        private AudioSource progressionSource;
        private AudioSource playerShotSource;
        private AudioSource[] spatialImpactPool;
        private AudioSource[] spatialLaunchPool;

        private float sfxVolumeScale = 1f;
        private float musicVolumeScale = 1f;
        private float lastImpactPlayTime = -10f;
        private float lastAiLaunchPlayTime = -10f;
        private int impactPoolCursor;
        private int launchPoolCursor;

        public PrettyBattleAudioConfig Config => config;

        public float SfxVolume
        {
            get => sfxVolumeScale;
            set => sfxVolumeScale = Mathf.Clamp01(value);
        }

        public float MusicVolume
        {
            get => musicVolumeScale;
            set => musicVolumeScale = Mathf.Clamp01(value);
        }

        public static PrettyBattleAudioManager EnsureInstance()
        {
            if (!Application.isPlaying)
                return null;

            if (Instance != null)
                return Instance;

            PrettyBattleAudioManager existing = FindFirstObjectByType<PrettyBattleAudioManager>();
            if (existing != null)
            {
                Instance = existing;
                return Instance;
            }

            GameObject go = new GameObject("PrettyBattleAudioManager");
            Instance = go.AddComponent<PrettyBattleAudioManager>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            GameSessionData.ApplyAudioSettingsOnly();

            if (config == null)
            {
                config = Resources.Load<PrettyBattleAudioConfig>(DefaultConfigResourcePath);
            }

            if (config != null)
            {
                sfxVolumeScale = Mathf.Clamp01(config.sfxVolume);
                musicVolumeScale = Mathf.Clamp01(config.musicVolume);
            }
            else
            {
                Debug.LogWarning("[PrettyBattleAudio] PrettyBattleAudioConfig not found in Resources; audio playback will stay silent.");
            }

            InitializeAudioSources();
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
                Instance = null;
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Ensure previous match result stingers never bleed into a newly loaded scene or round.
            StopResultAudioInternal();
            GameSessionData.ApplyAudioSettingsOnly();
        }

        private void InitializeAudioSources()
        {
            uiSource = CreateDedicatedSource("UI_2D_Source", false, 32);
            resultSource = CreateDedicatedSource("Result_2D_Source", false, 16);
            progressionSource = CreateDedicatedSource("Progression_2D_Source", false, 24);
            playerShotSource = CreateDedicatedSource("PlayerShot_2D_Source", false, 48);

            float minDist = config != null ? config.aiCombatMinDistance : 4f;
            float maxDist = config != null ? config.aiCombatMaxDistance : 32f;

            spatialImpactPool = new AudioSource[SpatialImpactPoolSize];
            for (int i = 0; i < SpatialImpactPoolSize; i++)
            {
                spatialImpactPool[i] = CreateSpatialPoolSource($"SpatialImpact_{i}", minDist, maxDist, 96);
            }

            spatialLaunchPool = new AudioSource[SpatialLaunchPoolSize];
            for (int i = 0; i < SpatialLaunchPoolSize; i++)
            {
                spatialLaunchPool[i] = CreateSpatialPoolSource($"SpatialLaunch_{i}", minDist, maxDist, 112);
            }
        }

        private AudioSource CreateDedicatedSource(string childName, bool spatial, int priority)
        {
            GameObject child = new GameObject(childName);
            child.transform.SetParent(transform, false);

            AudioSource src = child.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = false;
            src.spatialBlend = spatial ? 1f : 0f;
            src.dopplerLevel = 0f;
            src.priority = priority;
            return src;
        }

        private AudioSource CreateSpatialPoolSource(string childName, float minDistance, float maxDistance, int priority)
        {
            AudioSource src = CreateDedicatedSource(childName, true, priority);
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = Mathf.Max(0.5f, minDistance);
            src.maxDistance = Mathf.Max(src.minDistance + 1f, maxDistance);
            return src;
        }

        // ---- Static Public API (Safe & Minimal Hook Surface) ----

        public static void PlayMenuClick()
        {
            EnsureInstance()?.PlayMenuClickInternal();
        }

        public static void PlayFighterLaunch(FighterId fighterId, bool isHumanPlayer, Vector3 worldPosition)
        {
            EnsureInstance()?.PlayFighterLaunchInternal(fighterId, isHumanPlayer, worldPosition);
        }

        public static void PlayLumiImpact(Vector3 worldPosition)
        {
            EnsureInstance()?.PlayImpactInternal(FighterId.Lumi, worldPosition);
        }

        public static void PlayBlizzExplosion(Vector3 worldPosition)
        {
            EnsureInstance()?.PlayImpactInternal(FighterId.Blizz, worldPosition);
        }

        public static void PlayNyxSlash(Vector3 worldPosition, bool isHumanPlayer = true)
        {
            EnsureInstance()?.PlayNyxSlashInternal(worldPosition, isHumanPlayer);
        }

        public static void PlayNyxImpact(Vector3 worldPosition)
        {
            EnsureInstance()?.PlayNyxImpactInternal(worldPosition);
        }

        public static void PlayLevelUp()
        {
            EnsureInstance()?.PlayLevelUpInternal();
        }

        public static void PlayVictory()
        {
            EnsureInstance()?.PlayMatchResultInternal(true);
        }

        public static void PlayDefeat()
        {
            EnsureInstance()?.PlayMatchResultInternal(false);
        }

        public static void StopResultAudio()
        {
            if (Instance != null)
            {
                Instance.StopResultAudioInternal();
            }
        }

        // ---- Internal Implementation ----

        private void PlayMenuClickInternal()
        {
            if (config == null || config.menuClickClip == null || uiSource == null)
                return;

            uiSource.pitch = Mathf.Clamp(config.menuClickPitch, 0.5f, 2f);
            float vol = Mathf.Clamp01(config.menuClickVolume * sfxVolumeScale);
            uiSource.PlayOneShot(config.menuClickClip, vol);
        }

        private void PlayFighterLaunchInternal(FighterId fighterId, bool isHumanPlayer, Vector3 worldPosition)
        {
            if (config == null || !config.TryGetFighterProfile(fighterId, out FighterAudioProfile profile))
                return;

            if (profile.launchClip == null)
                return;

            float pitchMin = Mathf.Min(profile.launchPitchMin, profile.launchPitchMax);
            float pitchMax = Mathf.Max(profile.launchPitchMin, profile.launchPitchMax);
            float pitch = Random.Range(Mathf.Clamp(pitchMin, 0.5f, 2f), Mathf.Clamp(pitchMax, 0.5f, 2f));

            if (isHumanPlayer)
            {
                if (playerShotSource == null)
                    return;

                playerShotSource.pitch = pitch;
                float vol = Mathf.Clamp01(profile.playerLaunchVolume * sfxVolumeScale);
                playerShotSource.PlayOneShot(profile.launchClip, vol);
                return;
            }

            // AI spatial launch with light concurrency & interval safeguards
            float now = Time.unscaledTime;
            if (now - lastAiLaunchPlayTime < config.minAiLaunchInterval)
                return;

            AudioSource voice = AcquireSpatialVoice(spatialLaunchPool, ref launchPoolCursor, config.maxConcurrentAiLaunches, worldPosition);
            if (voice == null)
                return;

            lastAiLaunchPlayTime = now;
            PlayOnSpatialVoice(voice, profile.launchClip, worldPosition, profile.aiLaunchVolume * sfxVolumeScale, pitch);
        }

        private void PlayImpactInternal(FighterId fighterId, Vector3 worldPosition)
        {
            if (config == null || !config.TryGetFighterProfile(fighterId, out FighterAudioProfile profile))
                return;

            if (profile.impactClip == null)
                return;

            float now = Time.unscaledTime;
            if (now - lastImpactPlayTime < config.minImpactInterval)
                return;

            AudioSource voice = AcquireSpatialVoice(spatialImpactPool, ref impactPoolCursor, config.maxConcurrentImpacts, worldPosition);
            if (voice == null)
                return;

            lastImpactPlayTime = now;
            float pitch = Mathf.Clamp(profile.impactPitch + Random.Range(-0.03f, 0.03f), 0.5f, 2f);
            PlayOnSpatialVoice(voice, profile.impactClip, worldPosition, profile.impactVolume * sfxVolumeScale, pitch);
        }

        private void PlayLevelUpInternal()
        {
            if (config == null || config.levelUpClip == null || progressionSource == null)
                return;

            progressionSource.pitch = Mathf.Clamp(config.levelUpPitch, 0.5f, 2f);
            float vol = Mathf.Clamp01(config.levelUpVolume * sfxVolumeScale);
            progressionSource.PlayOneShot(config.levelUpClip, vol);
        }

        private void PlayNyxSlashInternal(Vector3 worldPosition, bool isHumanPlayer)
        {
            if (config == null || config.nyxSlashClip == null)
                return;

            float pMin = Mathf.Min(config.nyxSlashPitchMin, config.nyxSlashPitchMax);
            float pMax = Mathf.Max(config.nyxSlashPitchMin, config.nyxSlashPitchMax);
            float pitch = Random.Range(Mathf.Clamp(pMin, 0.5f, 2f), Mathf.Clamp(pMax, 0.5f, 2f));

            if (isHumanPlayer)
            {
                if (playerShotSource == null)
                    return;

                playerShotSource.pitch = pitch;
                float vol = Mathf.Clamp01(config.nyxSlashVolume * sfxVolumeScale);
                playerShotSource.PlayOneShot(config.nyxSlashClip, vol);
                return;
            }

            float now = Time.unscaledTime;
            if (now - lastAiLaunchPlayTime < config.minAiLaunchInterval)
                return;

            AudioSource voice = AcquireSpatialVoice(spatialLaunchPool, ref launchPoolCursor, config.maxConcurrentAiLaunches, worldPosition);
            if (voice == null)
                return;

            lastAiLaunchPlayTime = now;
            PlayOnSpatialVoice(voice, config.nyxSlashClip, worldPosition, config.nyxSlashVolume * 0.72f * sfxVolumeScale, pitch);
        }

        private void PlayNyxImpactInternal(Vector3 worldPosition)
        {
            if (config == null || config.nyxImpactClip == null)
                return;

            float now = Time.unscaledTime;
            if (now - lastImpactPlayTime < config.minImpactInterval)
                return;

            AudioSource voice = AcquireSpatialVoice(spatialImpactPool, ref impactPoolCursor, config.maxConcurrentImpacts, worldPosition);
            if (voice == null)
                return;

            lastImpactPlayTime = now;
            float pitch = Mathf.Clamp(config.nyxImpactPitch + Random.Range(-0.03f, 0.03f), 0.5f, 2f);
            PlayOnSpatialVoice(voice, config.nyxImpactClip, worldPosition, config.nyxImpactVolume * sfxVolumeScale, pitch);
        }

        private void PlayMatchResultInternal(bool isVictory)
        {
            if (config == null || resultSource == null)
                return;

            StopResultAudioInternal();

            AudioClip clip = isVictory ? config.victoryClip : config.defeatClip;
            if (clip == null)
                return;

            float baseVol = isVictory ? config.victoryVolume : config.defeatVolume;
            resultSource.clip = clip;
            resultSource.pitch = 1f;
            resultSource.volume = Mathf.Clamp01(baseVol * sfxVolumeScale);
            resultSource.Play();
        }

        private void StopResultAudioInternal()
        {
            if (resultSource != null && resultSource.isPlaying)
            {
                resultSource.Stop();
            }
        }

        private AudioSource AcquireSpatialVoice(AudioSource[] pool, ref int cursor, int maxActive, Vector3 worldPosition)
        {
            if (pool == null || pool.Length == 0)
                return null;

            int cap = Mathf.Clamp(maxActive, 1, pool.Length);

            // Distance cull beyond maxDistance to save voices for audible combat
            Camera mainCam = Camera.main;
            Vector3 listenerPos = mainCam != null ? mainCam.transform.position : worldPosition;
            float maxDist = config != null ? config.aiCombatMaxDistance : 32f;
            float newDistSqr = (worldPosition - listenerPos).sqrMagnitude;
            if (newDistSqr > maxDist * maxDist * 1.15f)
                return null;

            int activeCount = 0;
            AudioSource freeVoice = null;
            AudioSource farthestActive = null;
            float farthestDistSqr = -1f;

            for (int i = 0; i < pool.Length; i++)
            {
                int idx = (cursor + i) % pool.Length;
                AudioSource src = pool[idx];
                if (src == null)
                    continue;

                if (src.isPlaying)
                {
                    activeCount++;
                    float dSqr = (src.transform.position - listenerPos).sqrMagnitude;
                    if (dSqr > farthestDistSqr)
                    {
                        farthestDistSqr = dSqr;
                        farthestActive = src;
                    }
                }
                else if (freeVoice == null)
                {
                    freeVoice = src;
                    cursor = (idx + 1) % pool.Length;
                }
            }

            if (activeCount < cap && freeVoice != null)
            {
                return freeVoice;
            }

            // If concurrency cap is reached, only steal the farthest voice if the new sound is closer.
            if (farthestActive != null && newDistSqr < farthestDistSqr)
            {
                farthestActive.Stop();
                return farthestActive;
            }

            return null;
        }

        private void PlayOnSpatialVoice(AudioSource voice, AudioClip clip, Vector3 worldPosition, float volume, float pitch)
        {
            voice.transform.position = worldPosition;
            voice.clip = clip;
            voice.volume = Mathf.Clamp01(volume);
            voice.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
            voice.Play();
        }
    }
}
