using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    public enum BonusReason
    {
        FireDjinn,
        TrailBlazer,
        WeddingVow,
    }

    public enum DamageReason
    {
        PhysicalAttack = 0,
        Poison = 1,
        PoisonedBlock = 2,
        WaterTerrain = 3,
        Turtle = 4,
        BearIce = 5,
        BearIce2 = 6,
        FireBall = 7,
        WindDamage = 8,
        FireDamage = 9,
        ThunderRod = 10,
        Astronomy = 11,
        U_67_Skill2 = 12,
        U_67_Skill3 = 13,
        SlashAtk = 14,
        CrawlAtk = 15,
        M_06_Atk = 16,
        FireTornado = 17,
        QuickPoison = 18,
        QuickThunderFlash = 19,
        T_01_Atk = 20,
        T_02_Atk = 21,
        T_03_Atk = 22,
        T_04_Atk = 23,
        EldursEyes = 24,
        Spray = 25,
        LightOut = 26,
        RedBlash=27,
        WhiteBlash=28,
        GreenBlash=29,
        YellowBlash=30,
        WindSkillFX=31,
        FireSwoosh=32,
        JungleTieUpFX=33,
        WhirlwindFX=34,
        PowerBash=35,
        T_10_Atk = 36,
        T_11_Atk = 37,
        None = 99
    }

    public enum AttackActionType
    {
        Normal,
        Skill1,
        Skill2,
        Skill3,
        Buff
    }

    public enum UnitAttackAction
    {
        DefaultAction = 0,
        Passive,
        RuneAction1,
        RuneAction2,
        RuneAction3,
        Buff
    }

    public enum UnitInitType
    {
        Default,
        Campaign,
        WaveDefense,
        PvpHost,
        PvpGuest,
        Roguelike,
        Simulation
    }

    public enum StatusEffectAssetType
    {
        Staggered,
        Sleep,
    }


    public enum UnitActionFx
    {
        Idle,
        Damage,
        In,
        Out,
        Attack
    }


    public enum UnitStatusFXs
    {
        Vengeance = 1,
        Warcry = 2,
        HadesOrder = 3,
        Slow = 4,
        Taunt = 5,
        Haste = 6,
        Block = 7,
        Steel = 8,
        Disarm = 9,
        Poison = 10,
        Cover = 11,
        Regen = 12,
        Invincible = 13,
        BombTrap = 14,
        Daze = 15,
        Critical = 16,
        Weak = 17,
        Combust = 18,
        HpConnection = 19,
        Possessed = 20,
        BirdServant = 21,
        Reflect = 22,
        Isolation = 23,
        BodyBomb = 24,
        BodySwap = 25,
        ShadowCloak = 26,
        InfernalCreed = 27,
        PrimalFear = 28,
        Silence = 29,
        Frostbite = 30,
        HealingOrb = 31,
        Fury = 32,
        DarkFlame = 33,
        Camouflaged = 34,
        NonElemental = 35,
        Sleep = 36,
        Spiderweb = 37,
        Venom = 38,
        Confused = 39,
        Shutdown = 40,
        Wounded = 41,
        Immune = 42,
        Staggered = 43,
        Dull = 44,
        Berserk = 45,
        Barricaded = 46,
        Evasion = 47,
        Marked = 48,
        Deaf = 49,
        Riposte = 50
    }

    public enum UnitSkillType
    {
        MountainGod = 239,
        WeddingVow = 238,
        GeoPillars = 237,
        Typhoon = 236,
        Heartbreak = 235,
        HydroAttack = 234,
        Overload = 233,
        ReflectUp = 232,
        NonAbsorbent = 231,
        Foliage = 230,
        Photosynthesis = 229,
        RazorLeaf = 228,
        ColdWind = 227,
        FreezingCry = 226,
        FrozenHeart = 225,
        Bombard = 224,
        PowerSurge = 223,
        TrackingBug = 222,
        WillToFight = 218,
        GoldenBridle = 217,
        HorseArmor = 216,
        CombatStim = 215,
        CeramicArmor = 214,
        HardenedFlesh = 213,
        Earthling = 212,
        DulledSenses = 211,
        SolidCloud = 210,
        Transparency = 209,
        RealityBending = 208,
        PhantomImage = 207,
        SonOfTheForest = 206,
        Whistle = 205,
        SwiftWind = 204,
        SleepMist = 203,
        GasMask = 202,
        SleepingPill = 201,
        VenomStrike = 200,
        ToxicMist = 199,
        PoisonBite = 198,
        Aquablast = 197,
        TroubledWater = 196,
        TidalForce = 195,
        Waterling = 194,
        Siren = 193,
        Lighthouse = 192,
        AntiGravity = 191,
        Mudbinding = 190,
        Mudshot = 189,
        Aquaform = 188,
        ScubaDiving = 187,
        HealingSalt = 186,
        DarkTransform = 185,
        DarkEyes = 184,
        DarkWarp = 183,
        FireServant = 182,
        CloseEncounters = 181,
        EyesForEyes = 180,
        Sacrifire = 179,
        FireHeal = 178,
        FireCleanse = 177,
        Hellfire = 176,
        DragonEyes = 175,
        Fireblood = 174,
        Tsunami = 173,
        TidalWave = 172,
        OceanBlessing = 171,
        SparrowShot = 170,
        LightArrow = 169,
        QuickEyes = 168,
        DeepCut = 167,
        AxeSwing = 166,
        EarthbornBlood = 165,
        TongueSplitter = 164,
        IronClaw = 163,
        LoyalSerf = 162,
        NorthWind = 161,
        MadSlap = 160,
        BlizzardCoat = 159,
        MindSpinner = 158,
        MagicSling = 157,
        GreatTree = 156,
        MagicBubble = 155,
        MagicBeam = 154,
        MagicBarrier = 153,
        Lancelot = 152,
        Phalanx = 151,
        QueensBlessing = 150,
        WolfenBite = 149,
        MagicalChant = 148,
        WolfenBeads = 147,
        StripofFlesh = 146,
        Backsplitter = 145,
        SharpKnives = 144,
        TimeBender = 143,
        Flurry = 142,
        Trailblazer = 141,
        Kneedrop = 140,
        FuryStrike = 139,
        HardenedSkin = 138,
        WidowsTear = 137,
        WidowsEmbrace = 136,
        WidowsKiss = 135,
        WrathoftheSea = 134,
        GodoftheWaters = 133,
        HighTides = 132,
        HighAlert = 131,
        Xenophobia = 130,
        Ambush = 129,
        WealthAbundance = 128,
        EarthsProtection = 127,
        NurturingNature = 126,
        MothersEmbrace = 124,
        MoonsBlessing = 123,
        CalloftheWind = 122,
        SweetDreams = 121,
        ExplosiveBang = 120,
        BatteringRam = 119,
        Besiege = 118,
        BloodCall = 117,
        OgreSmash = 116,
        Transcendence = 115,
        NonElemental = 114,
        Flare = 113,
        PoisonArrow = 112,
        Bandage = 111,
        Cryomancy = 110,
        WaterCatalyst = 109,
        Pyromaniac = 108,
        FireCatalyst = 107,
        Camouflage = 106,
        SurvivalInstinct = 105,
        ThousandSuns = 104,
        PhoenixRise = 103,
        RingsofFire = 102,
        Frostbite = 101,
        GazeofFrenzy = 100,
        FrostBreath = 99,
        MountainEngineer = 98,
        IronBeard = 97,
        Wondersmithing = 96,
        SplitFlesh = 95,
        DarkFlame = 94,
        Grit = 93,
        Endure = 92,
        FistComets = 91,
        MarkOfTrueWarriors = 90,
        GraceOfTheSun = 89,
        PoisonTouch = 88,
        MorningDew = 87,
        LotusFirewhip = 86,
        LotusDance = 85,
        BloodPrice = 84,
        ShadesofDark = 83,
        RaysofLight = 82,
        Unperson = 81,
        CallofDuty = 80,
        GoldenFlock = 79,
        InstantEvaporation = 78,
        FinnegansWake = 77,
        DivineChain = 76,
        AbsolutePayback = 75,
        HeavenlyNectar = 74,
        Preprogramming = 73,
        BombTraps = 72,
        ZealotStrike = 71,
        Spark = 70,
        InfernalCreed = 69,
        Hyperfocus = 68,
        HolyPassage = 67,
        SuppressthePain = 66,
        ShadowCloak = 65,
        KnightsCreed = 64,
        ReadytoGo = 63,
        DominanceAssertion = 62,
        BabyNap = 61,
        BodySwap = 60,
        SelfHarm = 59,
        ThreadsNeedle = 58,
        SuicideCharge = 57,
        GetArmed = 56,
        TeethTrigger = 55,
        SuddenBurst = 54,
        IsolationPod = 53,
        HoldYourBreath = 52,
        Bloodthirst = 51,
        VampiricClaws = 50,
        BloodFury = 49,
        TasteThePain = 48,
        Painkiller = 47,
        HideThePain = 46,
        SweetNectar = 45,
        SkyCalling = 44,
        WhiteFlock = 43,
        Possession = 42,
        DemonicAnger = 41,
        MaskThrow = 40,
        Fellowship = 39,
        Prayer = 38,
        DivineWater = 37,
        NukeButton = 36,
        BombDisposal = 35,
        BombTrap = 34,
        Mug = 33,
        Stealth = 32,
        KnivesOut = 31,
        CallOfIsothorpe = 30,
        SomethingWicked = 29,
        CultistAttack = 28,
        BannerOfWar = 27,
        BloodOath = 26,
        KnightsResolve = 25,
        LotusBlade = 24,
        Unsheathe = 23,
        Seppuku = 22,
        LightningChain = 21,
        LightningStorm = 20,
        Flash = 19,
        ChopChop = 18,
        NotsoFast = 17,
        WarmUp = 16,
        Exhale = 15,
        ChestBeater = 14,
        Inhale = 13,
        TrueFace = 12,
        RestorationMist = 11,
        FetalPosture = 10,
        LastWords = 9,
        ChainOfDeath = 8,
        Warcry = 7,
        HadesOrder = 6,
        EyeforanEye = 5,
        MarkofVengeance = 4,
        ThousandBlades = 3,
        Overflow = 2,
        Assassinate = 1,
    }


    [Serializable]
    public class ColorSer
    {
        public float r, g, b, a;

        public ColorSer(Color color)
        {
            r = color.r;
            g = color.g;
            b = color.b;
            a = color.a;
        }

        public Color color()
        {
            return new Color(r, g, b, a);
        }
    }

    [Serializable]
    public class BattleUnitData
    {
        public string uniqueId;
        public string privateId;
        public string clientId;
        public string id;
        public int hp;
        public int atk;
        public int spd;
        public int eql;
        public int liveHp;
        public int liveBlk;
        public RSPoint location;
        public BattleUnit.UnitDeathType? deathType = null;
        public Dictionary<UnitStatusFXs, RSBattleUnitApplyingStatus> applyingStatus;
        public bool isEnemy;
    }

    [Serializable]
    public class InitUnitData
    {
        public string privateId = Common.genGameId();
        public string unitId;
        public UnitConfig unitConfig;
        public UnitInitType initType;
        public PublicStorage customStorage = null;
        public float powerMultipler = 1;

        /// <summary>
        /// Buffed by multipler
        /// </summary>
        public float increasedAtkMultipler = 0;

        public float increasedMaxHpMultipler = 0;
        public float increasedSpdMultiplier = 0;
        public bool isEnemy;
        public RSPoint? location = null;
        public float? customHpPercentage = null;

        public readonly Dictionary<UnitStatusFXs, RSBattleUnitApplyingStatus> initStatusFxs =
            new Dictionary<UnitStatusFXs, RSBattleUnitApplyingStatus>();
    }


    [Serializable]
    public class StackableStatusData
    {
        public int maxCount = -1;
        public int currentCount = 0;

        public void Add(int quantity = 1)
        {
            if (maxCount < 0) currentCount += quantity;
            else currentCount = Math.Clamp(quantity + currentCount, 0, maxCount);
        }

        public void Pop()
        {
            currentCount = 0;
        }

        public bool CanAddMore => maxCount == -1 || currentCount < maxCount;
    }

    public enum UnitStackableStatus
    {
        Fury = 0,
        HealingOrb = 1,
    }

    public enum StackableStatusActionType
    {
        Pop,
        Set
    }
}