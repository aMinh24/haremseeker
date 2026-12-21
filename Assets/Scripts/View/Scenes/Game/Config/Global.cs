using System.Collections.Generic;

namespace Game
{
    public class GameGlobalConfig
    {
        public readonly string WIN = "win";
        public readonly string LOSE = "lose";
        // public readonly string FORFEIT = "forfeit";
        public readonly string DRAW = "draw";
        public readonly string NOT_END = "none";

        public readonly int MAX_TURN_DRAW_ALERT =10;
        public readonly int MAX_TURN_DRAW = 12;
        public readonly Dictionary<GamePhases, string> AddressableKeyStringByPhases = 
            new Dictionary<GamePhases, string>()
            {
                { GamePhases.ActionPhase , AddressableKeyStrings.ActionPhase}, 
                { GamePhases.CommandPhase , AddressableKeyStrings.CommandPhase}, 
                { GamePhases.BossPhase , AddressableKeyStrings.BossPhase}, 
                { GamePhases.VictoryPhase , AddressableKeyStrings.VictoryPhase}, 
                { GamePhases.DefeatPhase , AddressableKeyStrings.DefeatPhase}, 
                { GamePhases.WaveClearedPhase , AddressableKeyStrings.WaveClearedPhase}, 
            };
        
        public readonly float boxSideX = 1.02f;
        public readonly float boxSideY = 0.92f;
        public readonly float offsetX = 0.05f;
        public readonly float offsetY = 0.448f;

        //key: UnitId  - value: AttackActionType
        /// <summary>
        /// List các unit skill ngoại lệ như buff/ triệu hồi troop để handle process animation
        /// </summary>
        public readonly List<(string UnitID, int AttackIndex)> EXCEPTION_SKILL = new List<(string, int)>
        {
            #region Skill 1
            ("U-05", 1),
            ("U-18", 1),
            ("U-51", 1),
            ("U-71", 1),
            #endregion

            #region  Skill 2
            ("U-18", 2),
            ("U-76", 2),
            ("U-79", 2),
            ("U-72", 2),
            ("U-82", 2),
            ("U-52", 2),
            ("U-71", 2),
            ("U-86", 2),
            ("U-51", 2),
            #endregion
                
            #region  Skill 3
            ("U-52", 3),
            ("U-81", 3),
            ("U-47", 3),
            ("U-73", 3),
            ("U-74", 3),
            ("U-83", 3),
            ("U-84", 3),
            #endregion
            
            #region  Skill 4
            ("U-76", 4),
            ("U-68", 4)
            #endregion
        };

        public readonly List<string> EXCEPTION_SHOW_UNIT_ON_CELL = new List<string>()
        {
            "T-01",
            "T-02",
            "T-03",
            "T-04",
            "T-05",
            "T-06",
            "T-07",
            "T-08",
            "T-09",
            "T-10",
            "T-11",
            "T-12",
            "T-13",
        };

    }
    public class AddressableKeyStrings
    {
        public const string GameHud = "GameHud";
        public const string GameReplayHud = "GameReplayHud";
        public const string Unit = "BattleUnit";
        public const string Troop = "BattleTroop";

        public const string CommandPhase = "CommandPhase";
        public const string ActionPhase = "";
        public const string BossPhase = "";
        public const string VictoryPhase = "";
        public const string DefeatPhase = "";
        public const string WaveClearedPhase = "";
    }
}