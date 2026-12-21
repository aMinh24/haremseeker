using System;

namespace HaremSeeker.Core.State
{
    public sealed class EconomyStateSlice
    {
        public static readonly EconomyStateSlice Empty = new EconomyStateSlice(0, 0, 0, 0);

        /// <summary>Gold currency count (resource ID R-01).</summary>
        public int Gold { get; }

        /// <summary>Crystal currency count (resource ID R-02).</summary>
        public int Crystal { get; }

        /// <summary>Key / Rune Ticket currency count (resource ID R-31).</summary>
        public int KeyCount { get; }

        /// <summary>Total non-null entries stored in offline_state.json Resources.</summary>
        public int TotalResourceEntries { get; }

        public EconomyStateSlice(int gold, int crystal, int keyCount, int totalResourceEntries)
        {
            Gold = gold;
            Crystal = crystal;
            KeyCount = keyCount;
            TotalResourceEntries = totalResourceEntries;
        }
    }

    public sealed class RosterStateSlice
    {
        public static readonly RosterStateSlice Empty = new RosterStateSlice(0, 0, 0, 0);

        public int UnitCount { get; }
        public int GearCount { get; }
        public int CardCount { get; }
        public int DeckAssignedCount { get; }

        public RosterStateSlice(int unitCount, int gearCount, int cardCount, int deckAssignedCount)
        {
            UnitCount = unitCount;
            GearCount = gearCount;
            CardCount = cardCount;
            DeckAssignedCount = deckAssignedCount;
        }
    }

    public sealed class BaseStateSlice
    {
        public static readonly BaseStateSlice Empty = new BaseStateSlice(0, 0, 0);

        public int BuildingCount { get; }
        public int PlacedBuildingCount { get; }
        public int CivicCentreLevel { get; }

        public BaseStateSlice(int buildingCount, int placedBuildingCount, int civicCentreLevel)
        {
            BuildingCount = buildingCount;
            PlacedBuildingCount = placedBuildingCount;
            CivicCentreLevel = civicCentreLevel;
        }
    }

    public sealed class CampaignStateSlice
    {
        public static readonly CampaignStateSlice Empty = new CampaignStateSlice(string.Empty, -1, 0, 0, 0);

        public string CurrentMapId { get; }
        public int CurrentStageIndex { get; }
        public int ClearedStageCount { get; }
        public int TotalStars { get; }
        public int ClaimedRewardCount { get; }

        public CampaignStateSlice(
            string currentMapId,
            int currentStageIndex,
            int clearedStageCount,
            int totalStars,
            int claimedRewardCount)
        {
            CurrentMapId = currentMapId ?? string.Empty;
            CurrentStageIndex = currentStageIndex;
            ClearedStageCount = clearedStageCount;
            TotalStars = totalStars;
            ClaimedRewardCount = claimedRewardCount;
        }
    }

    public sealed class RoguelikeStateSlice
    {
        public static readonly RoguelikeStateSlice Empty =
            new RoguelikeStateSlice(string.Empty, string.Empty, false, false, false, 0, 0, 0, 0);

        public string ActiveRunId { get; }
        public string Status { get; }
        public bool BossDefeated { get; }
        public bool Ended { get; }
        public bool Victory { get; }
        public int RelicsCount { get; }
        public int RunesCount { get; }
        public int ClaimedNodeCount { get; }
        public int TotalRuns { get; }

        public RoguelikeStateSlice(
            string activeRunId,
            string status,
            bool bossDefeated,
            bool ended,
            bool victory,
            int relicsCount,
            int runesCount,
            int claimedNodeCount,
            int totalRuns)
        {
            ActiveRunId = activeRunId ?? string.Empty;
            Status = status ?? string.Empty;
            BossDefeated = bossDefeated;
            Ended = ended;
            Victory = victory;
            RelicsCount = relicsCount;
            RunesCount = runesCount;
            ClaimedNodeCount = claimedNodeCount;
            TotalRuns = totalRuns;
        }
    }

    public sealed class ModesStateSlice
    {
        public static readonly ModesStateSlice Empty = new ModesStateSlice(0, 0, 0, 0);

        public int WaveDefenseMaxWave { get; }
        public int WaveDefenseTickets { get; }
        public int TowerOwnerRank { get; }
        public int TowerEntryCount { get; }

        public ModesStateSlice(
            int waveDefenseMaxWave,
            int waveDefenseTickets,
            int towerOwnerRank,
            int towerEntryCount)
        {
            WaveDefenseMaxWave = waveDefenseMaxWave;
            WaveDefenseTickets = waveDefenseTickets;
            TowerOwnerRank = towerOwnerRank;
            TowerEntryCount = towerEntryCount;
        }
    }

    public sealed class GameStateSnapshot
    {
        public static readonly GameStateSnapshot Empty = new GameStateSnapshot(
            DateTime.MinValue,
            EconomyStateSlice.Empty,
            RosterStateSlice.Empty,
            BaseStateSlice.Empty,
            CampaignStateSlice.Empty,
            RoguelikeStateSlice.Empty,
            ModesStateSlice.Empty);

        public DateTime CapturedAtUtc { get; }
        public EconomyStateSlice Economy { get; }
        public RosterStateSlice Roster { get; }
        public BaseStateSlice Base { get; }
        public CampaignStateSlice Campaign { get; }
        public RoguelikeStateSlice Roguelike { get; }
        public ModesStateSlice Modes { get; }

        public GameStateSnapshot(
            DateTime capturedAtUtc,
            EconomyStateSlice economy,
            RosterStateSlice roster,
            BaseStateSlice baseSlice,
            CampaignStateSlice campaign,
            RoguelikeStateSlice roguelike,
            ModesStateSlice modes)
        {
            CapturedAtUtc = capturedAtUtc;
            Economy = economy ?? EconomyStateSlice.Empty;
            Roster = roster ?? RosterStateSlice.Empty;
            Base = baseSlice ?? BaseStateSlice.Empty;
            Campaign = campaign ?? CampaignStateSlice.Empty;
            Roguelike = roguelike ?? RoguelikeStateSlice.Empty;
            Modes = modes ?? ModesStateSlice.Empty;
        }
    }
}
