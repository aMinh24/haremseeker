using System.Collections.Generic;
using System.Linq;
using Game.Rougelike.Entities;
using JetBrains.Annotations;

namespace Game.Rougelike.Constants
{

    public class RoguelikeConfig
    {
        public readonly string DEFAULT_MAP_ID = "Library";
        public readonly string DEFAULT_PLATE_PATH = "Path";
        public readonly string DEFAULT_PARTICLE_PATH = "Path";
        public readonly string DEFAULT_WALL_PATH = "Wall";
        public readonly string DEFAULT_1X1_PATH = "1x1";
        public readonly string DEFAULT_1X2_PATH = "1x2";
        public readonly string DEFAULT_2X1_PATH = "2x1";
        public readonly string DEFAULT_2X2_PATH = "2x2";
        public readonly int MAX_UNIT_SELECTION = 5;
        public readonly int MAX_POTION = 3;
        public readonly int MAX_CLAIMABLE_RELIC = 3;
        public readonly int MAX_CLAIMABLE_POTION = 3;
        public readonly int MAX_RUNE_SKULL_IN_BOSS_BATTLE_REWARD = -1;
        public readonly int MIN_RUNE_SKULL_IN_BOSS_BATTLE_REWARD = 5;
        public readonly int MIN_RUNE_SKULL_IN_BATTLE_REWARD = -1;
        public readonly int MAX_RUNE_SKULL_IN_BATTLE_REWARD = 4;
        public readonly int MAX_CLAIMABLE_RUNE = 3;
        public readonly int MAX_TORCH = 72;
        public readonly int REMOVE_RUNE_BASE_PRICE = 10;
        public readonly int MAX_SHOP_POTION = 5;
        public readonly int MAX_SHOP_RELIC = 5;
        public readonly int MAX_SHOP_RUNE = 5;
        public readonly string END_RUN_KEY = "FINALBOSS";
        public readonly int SHOP_RUNE_PRICE_PER_SKULL = 30;
        // 2024/02/27 Hồi máu: Hồi phục 40% MaxHP (thay vì 50% như cũ) cho tất cả Unit còn sống của người chơi.
        public readonly float BONFIRE_HEAL_AMOUNT = 0.4f;
        public readonly float BONFIRE_HEAL_AMOUNT_AFTER_REVIVE = 0.2f;
        public readonly int BONFIRE_REVIVE_BASE_PRICE = 30;
        public readonly List<string> MapIds;
        public  readonly Dictionary<string, List<string>> PrefabNamesByTypes =
            new()
            {
                {"shop", new List<string>() {"Shop"}},
                {"treasure", new List<string>() {"Chest"} },
                {"gate_locked", new List<string>() {"GateLocked"}},
                {"gate_unlocked", new List<string>() {"GateUnlocked"}},
                {"story", new List<string>() {"StoryBox"}},
                {"explosion_fx", new List<string>() {"Roguelike Explosion"}}, 
                {"bonfire", new List<string>() {"Bonfire"}}
            };
        public readonly Dictionary<RelicRarity, int> ShopRelicPriceByRarities = 
            new Dictionary<RelicRarity, int>()
            {
                { RelicRarity.Common , 100}, 
                { RelicRarity.Rare , 200}, 
                { RelicRarity.Epic , 300}, 
            };
        public readonly Dictionary<PotionRarity, int> ShopPotionPriceByRarities = 
            new Dictionary<PotionRarity, int>()
            {
                { PotionRarity.Common , 50}, 
                { PotionRarity.Rare , 80}, 
                { PotionRarity.Epic , 120}, 
            };
        public readonly string IMG_ROOT_PATH = "Assets/Images/RougelikeMode";
        public readonly string POTION_IMG_PATH = "Potions";
        public readonly string MAP_IMG_PATH = "Maps";
        public readonly string STORY_IMG_PATH = "Events";
        public readonly string RELIC_IMG_PATH = "Relics";
        public readonly string PREFAB_ROOT_PATH = "Prefabs/Roguelike";

        public RoguelikeConfig()
        {
            MapIds = Common.RougelikeItemsData.MapAssetsByIds.Keys.Where(k => !Common.RougelikeItemsData.MapAssetsByIds[k].notAvailable).ToList();
        }

    }
    
    public class RougelikeTraps
    {
        public const string BearTrap = "RT-01";
        public const string Bandit = "RT-05";
        public const string Mud = "RT-02";
        public const string Snare = "RT-03";
        public const string Snakebite = "RT-04";
    }

    public class RoguelikeScoreCriteria
    {
        public const string FloorClimbed = "RSC-01";
        public const string BattleWons = "RSC-02";
        public const string BossKiller = "RSC-03";
        public const string BossSlayer = "RSC-04";
        public const string BossChampion = "RSC-05";
        public const string Warrior = "RSC-06";
        public const string Librarian = "RSC-07";
        public const string Encyclopedia = "RSC-08";
        public const string Overkill = "RSC-09";
        public const string Collector = "RSC-10";
        public const string Bourgeois = "RSC-11";
        public const string MoneyElite = "RSC-12";
    }

    public class RougelikePotions
    {
        public const string Regen = "RP-01";
        public const string SmokeBomb = "RP-02";
        public const string FruitJuice = "RP-03";
        public const string EnergyDrink = "RP-04";
        public const string Ambrosia = "RP-05";
        public const string Attack = "RP-06";
        public const string Rebirth = "RP-07";
        public const string RedKey = "RP-08";
        public const string BlueKey = "RP-09";
        public const string YellowKey = "RP-10";
        public const string Revive = "RP-11";
    }
    
    public class RougelikeRelics
    {
        public const string SacredTiara = "RR-33";
        public const string OldGinger = "RR-39";
        public const string BoxingGloves = "RR-53";
        public const string Skateboard = "RR-54";
        public const string DamnationShard = "RR-58";
        public const string SpiritboundSkull = "RR-01";
        public const string CrownOfEvil = "RR-12";
        public const string ParadiseCrown = "RR-24";
        public const string HolyRoot = "RR-03";
        public const string TitanicStaff = "RR-20";
        public const string DarkStar = "RR-25";
        public const string CelestialHorn = "RR-30";
        public const string InvincibleGauntlet = "RR-32";
        public const string Apple = "RR-15";
        public const string StrongRope = "RR-26";
        public const string Cheesecake = "RR-27";
        public const string GoldenLeaf = "RR-42";
        public const string Pizza = "RR-61";
        public const string DominionArk = "RR-02";
        public const string RunedBox = "RR-05"; 
        public const string VenomHand = "RR-08";
        public const string RustedCoin = "RR-45";
        public const string FrozenFossil = "RR-31";
        public const string StormSkull = "RR-19";
        public const string CageOfSouls ="RR-60";
        public const string DemonsGrimoire = "RR-34";
        public const string SparrowUrn ="RR-36";
        public const string InfinityCrown = "RR-59";
        public const string BenedictionGrail = "RR-06";
        public const string AngelicSymbol = "RR-16";
        public const string ShieldInsignia = "RR-44";
        public const string SymbolsOfProtection = "RR-04";
        public const string BlightTome = "RR-21";
        public const string DiabloicGrail = "RR-57";
        public const string CuriousityBox = "RR-38";
        public const string GobletOfProsperity = "RR-29";
        public const string AthanasiaMirror = "RR-07";
        public const string PotionBelt ="RR-11";
        public const string AlchemySeal = "RR-55";
        public const string FourLeftClover = "RR-48";
        public const string AzureSphere = "RR-51";
        public const string SancitifyingLamp = "RR-18";
        public const string RecycleBin = "RR-46";
        public const string AnarchySword = "RR-56";
        public const string EternityStatutte = "RR-10";
        public const string LibertyTiara = "RR-13";
        public const string ParagonRing = "RR-17";
        public const string LuckyTablet = "RR-22";
        public const string LuckyCube = "RR-23";
        public const string GoldenShovel = "RR-35";
        public const string CrackedBiscuit = "RR-49";
        public const string MummifiedHand = "RR-43";
        public const string RobesOfTruth = "RR-47";
        public const string FlameGrimoire = "RR-50";
        public const string PhilosophersStaff = "RR-52";
        public const string DemonicIchor = "RR-40";
        public const string JeweledGrail = "RR-09";
        public const string CupOfSpeels = "RR-14";
        public const string TruthGem = "RR-28";
        public const string MembershipCard = "RR-41";

    }
}