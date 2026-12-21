using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using Game.Rougelike.Entities;
using Newtonsoft.Json;

namespace Game
{
    public enum InGameMap
    {
        Earth1 = 0,
        Water1 = 1,
        Water2 = 2,
        Fire1 = 3,
        Wind1 = 4,
        Neutral1 = 5,
        Dungeon = 6
    }

    [Serializable]
    public class RSInitGameData
    {
        public GameMode gameMode;
        public InGameMap map;
        public string logFileName;
        public RSInitGameDataTower towerData;
        public RSInitCampaignData campaignStageData;
        public RSInitWaveDefenseData waveDefenseData;
        public RSInitRougelikeData rougelikeData;
        public RSInitSimulationData simulationData;
        public RSInitPlaybackData playbackData;
        public RSInitArenaData arenaData;

        public List<string>
            prioritizedCardIds = new List<string>(); // Ưu tiên những card này vào các turn đầu tiên của ván đấu
    }

    public class RSInitPlaybackData
    {
        public Challenger player1;
        public Challenger player2;
        public GameReplayData gameData = null;
        public string resultGame;
    }

    [Serializable]
    public class RSInitSimulationData
    {
        public Challenger player1;
        public Challenger player2;
        public List<UnitInitData> player1Units;
        public List<UnitInitData> player2Units;
        public List<string> player1RuneIds = new List<string>();
        public List<string> player2RuneIds = new List<string>();
        public string pipeline = "";
    }

    public enum RSInitCampaignModeType
    {
        Easy,
        Normal,
        Hard
    }

    public enum RSInitArenaModeType
    {
        Custom,
        MatchMaking
    }

    [Serializable]
    public class RSInitCampaignData
    {
        public RSInitCampaignModeType type = RSInitCampaignModeType.Easy;
        public List<UnitConfig> myUnits;
        public List<UnitConfig> enemyUnits;
        public float increasedPower = 0;
        public CampaignStageModeDataCard cards;
    }

    [Serializable]
    public class RSInitArenaData
    {
        public RSInitArenaModeType type = RSInitArenaModeType.Custom;
        public Challenger player1;
        public Challenger player2;
        public List<UnitConfig> player1Units;
        public List<UnitConfig> player2Units;
    }

    [Serializable]
    public class RSInitWaveDefenseData
    {
        public List<UnitConfig> myUnits;
        public List<string> buffs = new List<string>();
        public List<string> debuffs = new List<string>();
    }

    [Serializable]
    public class RSInitRougelikeData
    {
        public List<UnitInitData> myUnits;
        public List<UnitInitData> enemyUnits;
        public UnitInitData boss = null;
        public List<string> buffs = new List<string>();
        public List<string> debuffs = new List<string>();
        public List<IngameStatusFxInitData> initStatusFxs = new List<IngameStatusFxInitData>();
        public List<string> myRuneIds = new List<string>();
        public List<string> enemyRuneIds = new List<string>();
    }

    [Serializable]
    public class RSInitGameDataTower
    {
        public List<UnitConfig> myUnits;
        public List<UnitConfig> enemyUnits;
        public List<string> enemyCards;
        public PublicStorage enemySpecs;
        public PlayerTowerModeData myTowerData;
        public PlayerTowerModeData enemyTowerData;
    }

    public class PostGameData
    {
        public int totalWaveCount = 0;
        public int totalTurnCount = 0;
    }

    public class GameReplayData
    {
        public enum DataType
        {
            [EnumMember(Value = "desc")] Describe,
            [EnumMember(Value = "log")] ActionLog,
        }

        public class ActionData
        {
            public DataType type;
            public string data = null;
        }

        public DateTime createAt = DateTime.Now;
        public string id;
        public Dictionary<string, object> initData = null;
        public bool shouldReverse = false;
        public List<ActionData> actions = new List<ActionData>();
        public string statusMgs; //win or lose
        public void AddAction(DataType type, string data = null)
        {
            actions.Add(new ActionData() { type = type, data = data });
        }
    }


    public enum GameState
    {
        Ready,
        CommandPhase,
        ActionPhase,
        GameOver,
        UnInteractable
    }


    public enum GameMode
    {
        None = -1,
        Demo = 0,
        Campaign,
        WaveDefense,
        Host,
        Client,
        Playback,
        Tower,
        Tutorial,
        Sandbox,
        RogueLike,
        Watcher,
        Simulation
    }

    public enum GameBattleType
    {
        Default,
        Boss
    }
}