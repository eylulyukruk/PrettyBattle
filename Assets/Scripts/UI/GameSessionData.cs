using UnityEngine;

namespace PrettyBattle.UI
{
    public enum FighterId
    {
        Lumi = 0,
        Blizz = 1
    }

    public struct FighterMetadata
    {
        public FighterId Id;
        public string DisplayName;
        public string Role;
        public string Description;
        public int Health;
        public string DamageLabel;
        public int MaxAmmo;
        public string ReloadLabel;
        public string FireRateLabel;
        public int RangeBars; // out of 5
        public string RangeLabel;
        public string AttackName;
        public string AttackDescription;
        public Color AccentColor;
    }

    public static class GameSessionData
    {
        public const string SceneMainMenu = "MainMenu";
        public const string SceneCharacterSelection = "CharacterSelection";
        public const string SceneCrystalGarden = "Arena_CrystalGarden";

        private const string PrefFighterKey = "PrettyBattle_SelectedFighter";
        private const string PrefVolumeKey = "PrettyBattle_MasterVolume";
        private const string PrefFullscreenKey = "PrettyBattle_Fullscreen";

        private static bool initialized;
        private static FighterId selectedFighter = FighterId.Lumi;
        private static float masterVolume = 0.85f;
        private static bool isFullscreen = true;

        // Local placeholder player profile matching Lobby visual reference
        public static string PlayerName => "eyll";
        public static int PlayerLevel => 1;
        public static int PlayerXp => 30;
        public static int PlayerMaxXp => 100;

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
                case FighterId.Blizz:
                    return new FighterMetadata
                    {
                        Id = FighterId.Blizz,
                        DisplayName = "BLIZZ",
                        Role = "Kontrol / Alan Hasarı",
                        Description = "Kavisli kar toplarıyla alan hasarı veren ve rakipleri yavaşlatan taktiksel savaşçı.",
                        Health = 100,
                        DamageLabel = "15 (Alan)",
                        MaxAmmo = 4,
                        ReloadLabel = "2.0 sn",
                        FireRateLabel = "0.8 sn",
                        RangeBars = 3,
                        RangeLabel = "18 m",
                        AttackName = "Kar Topu Patlaması",
                        AttackDescription = "18 m menzile fırlatılan, 2 m alanda 15 hasar verip rakipleri %25 yavaşlatan kar topu.",
                        AccentColor = new Color(0.24f, 0.78f, 1.00f, 1f)
                    };

                case FighterId.Lumi:
                default:
                    return new FighterMetadata
                    {
                        Id = FighterId.Lumi,
                        DisplayName = "LUMI",
                        Role = "Keskin Nişancı",
                        Description = "Uzaktan isabetli atışlar yapan, hızlı ve etkili bir enerji savaşçısı.",
                        Health = 100,
                        DamageLabel = "25",
                        MaxAmmo = 6,
                        ReloadLabel = "1.5 sn",
                        FireRateLabel = "0.3 sn",
                        RangeBars = 5,
                        RangeLabel = "Uzun",
                        AttackName = "Enerji Mermisi",
                        AttackDescription = "Düz ilerleyen, isabet ettiği rakibe 25 hasar veren hızlı enerji atışı.",
                        AccentColor = new Color(0.95f, 0.25f, 0.64f, 1f)
                    };
            }
        }
    }
}
