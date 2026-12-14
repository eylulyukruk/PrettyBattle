using UnityEngine;

namespace PrettyBattle.UI
{
    public enum FighterId
    {
        Lumi = 0,
        Blizz = 1,
        Nyx = 2
    }

    public struct FighterMetadata
    {
        public FighterId Id;
        public string DisplayName;
        public string Role;
        public string Description;
        public int Health;
        public string DamageLabel;
        public bool UsesAmmo;
        public int MaxAmmo;
        public string Stat3Title;
        public string Stat3Value;
        public string Stat4Title;
        public string Stat4Value;
        public string ReloadLabel;
        public string FireRateLabel;
        public int RangeBars; // out of 5
        public string RangeLabel;
        public string AttackName;
        public string AttackDescription;
        public Color AccentColor;
    }

    public struct XpChangeSummary
    {
        public int BeforeTotalXp;
        public int AfterTotalXp;
        public int RequestedDelta;
        public int AppliedDelta;
        public int BeforeLevel;
        public int AfterLevel;
        public int BeforeLevelXp;
        public int AfterLevelXp;
    }

    public static class GameSessionData
    {
        public const string SceneMainMenu = "MainMenu";
        public const string SceneCharacterSelection = "CharacterSelection";
        public const string SceneCrystalGarden = "Arena_CrystalGarden";

        public const int XpPerLevel = 100;
        public const int InitialDefaultTotalXp = 30; // Level 1, 30/100 XP for fresh profile
        public const int VictoryXpReward = 50;
        public const int DefeatXpPenalty = -20;

        private const string PrefFighterKey = "PrettyBattle_SelectedFighter";
        private const string PrefVolumeKey = "PrettyBattle_MasterVolume";
        private const string PrefFullscreenKey = "PrettyBattle_Fullscreen";
        private const string PrefTotalXpKey = "PrettyBattle_TotalXP";

        private static bool initialized;
        private static FighterId selectedFighter = FighterId.Lumi;
        private static float masterVolume = 0.85f;
        private static bool isFullscreen = true;
        private static int totalXp = InitialDefaultTotalXp;

        // Persistent local player profile
        public static string PlayerName => "eyll";
        public static int TotalXp
        {
            get { EnsureInitialized(); return totalXp; }
        }
        public static int PlayerLevel => (TotalXp / XpPerLevel) + 1;
        public static int PlayerXp => TotalXp % XpPerLevel;
        public static int PlayerMaxXp => XpPerLevel;

        public static XpChangeSummary ApplyMatchXpDelta(int delta)
        {
            EnsureInitialized();
            int before = totalXp;
            int after = Mathf.Max(0, before + delta);
            totalXp = after;
            PlayerPrefs.SetInt(PrefTotalXpKey, totalXp);
            PlayerPrefs.Save();

            return new XpChangeSummary
            {
                BeforeTotalXp = before,
                AfterTotalXp = after,
                RequestedDelta = delta,
                AppliedDelta = after - before,
                BeforeLevel = (before / XpPerLevel) + 1,
                AfterLevel = (after / XpPerLevel) + 1,
                BeforeLevelXp = before % XpPerLevel,
                AfterLevelXp = after % XpPerLevel
            };
        }

        public static FighterId SelectedFighter
        {
            get
            {
                EnsureInitialized();
                return selectedFighter;
            }
            set
            {
                EnsureInitialized();
                selectedFighter = value;
                PlayerPrefs.SetInt(PrefFighterKey, (int)value);
                PlayerPrefs.Save();
            }
        }

        public static float MasterVolume
        {
            get
            {
                EnsureInitialized();
                return masterVolume;
            }
            set
            {
                EnsureInitialized();
                masterVolume = Mathf.Clamp01(value);
                AudioListener.volume = masterVolume;
                PlayerPrefs.SetFloat(PrefVolumeKey, masterVolume);
                PlayerPrefs.Save();
            }
        }

        public static bool IsFullscreen
        {
            get
            {
                EnsureInitialized();
                return isFullscreen;
            }
            set
            {
                EnsureInitialized();
                isFullscreen = value;
                Screen.fullScreen = isFullscreen;
                PlayerPrefs.SetInt(PrefFullscreenKey, isFullscreen ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static void EnsureInitialized()
        {
            if (initialized)
                return;

            initialized = true;
            int savedFighter = PlayerPrefs.GetInt(PrefFighterKey, (int)FighterId.Lumi);
            selectedFighter = System.Enum.IsDefined(typeof(FighterId), savedFighter)
                ? (FighterId)savedFighter
                : FighterId.Lumi;

            masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefVolumeKey, 0.85f));
            AudioListener.volume = masterVolume;

            isFullscreen = PlayerPrefs.GetInt(PrefFullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
            totalXp = Mathf.Max(0, PlayerPrefs.GetInt(PrefTotalXpKey, InitialDefaultTotalXp));
        }

        public static void ApplyAudioSettingsOnly()
        {
            EnsureInitialized();
            AudioListener.volume = masterVolume;
        }

        /// <summary>
        /// Verified directly from Arena_CrystalGarden.unity & gameplay scripts
        /// (Health.cs, PlayerShooting.cs, LumiEnergyBolt.cs, SnowballProjectile.cs, BlizzAimController.cs).
        /// </summary>
        public static FighterMetadata GetMetadata(FighterId id)
        {
            switch (id)
            {
                case FighterId.Nyx:
                    return new FighterMetadata
                    {
                        Id = FighterId.Nyx,
                        DisplayName = "NYX",
                        Role = "ASSASSIN",
                        Description = "A swift close-range assassin who dashes in with fast, high-damage dagger strikes.",
                        Health = 80,
                        DamageLabel = "35",
                        UsesAmmo = false,
                        MaxAmmo = 0,
                        Stat3Title = "ATTACK TYPE",
                        Stat3Value = "MELEE",
                        Stat4Title = "SPEED",
                        Stat4Value = "FAST",
                        ReloadLabel = "FAST",
                        FireRateLabel = "0.6 s",
                        RangeBars = 1,
                        RangeLabel = "SHORT",
                        AttackName = "SHADOW SLASH",
                        AttackDescription = "Strikes nearby enemies with a fast right-hand dagger slash for 35 melee damage.",
                        AccentColor = new Color(0.68f, 0.36f, 0.98f, 1f)
                    };

                case FighterId.Blizz:
                    return new FighterMetadata
                    {
                        Id = FighterId.Blizz,
                        DisplayName = "BLIZZ",
                        Role = "AREA CONTROL",
                        Description = "A tactical fighter who uses explosive snowballs to damage and slow enemies.",
                        Health = 100,
                        DamageLabel = "15 (AoE)",
                        UsesAmmo = true,
                        MaxAmmo = 4,
                        Stat3Title = "AMMO CAPACITY",
                        Stat3Value = "4",
                        Stat4Title = "RELOAD TIME",
                        Stat4Value = "2.0 s",
                        ReloadLabel = "2.0 s",
                        FireRateLabel = "0.8 s",
                        RangeBars = 3,
                        RangeLabel = "18 m",
                        AttackName = "SNOWBALL BURST",
                        AttackDescription = "Throws an explosive snowball that damages and slows nearby enemies.",
                        AccentColor = new Color(0.24f, 0.78f, 1.00f, 1f)
                    };

                case FighterId.Lumi:
                default:
                    return new FighterMetadata
                    {
                        Id = FighterId.Lumi,
                        DisplayName = "LUMI",
                        Role = "SHARPSHOOTER",
                        Description = "A precise ranged fighter who fires fast energy projectiles.",
                        Health = 100,
                        DamageLabel = "25",
                        UsesAmmo = true,
                        MaxAmmo = 6,
                        Stat3Title = "AMMO CAPACITY",
                        Stat3Value = "6",
                        Stat4Title = "RELOAD TIME",
                        Stat4Value = "1.5 s",
                        ReloadLabel = "1.5 s",
                        FireRateLabel = "0.3 s",
                        RangeBars = 5,
                        RangeLabel = "Long",
                        AttackName = "ENERGY BOLT",
                        AttackDescription = "Fires a fast energy projectile that deals 25 damage on hit.",
                        AccentColor = new Color(0.95f, 0.25f, 0.64f, 1f)
                    };
            }
        }
    }
}
