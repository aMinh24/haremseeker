using System;
using System.Collections.Generic;

namespace HaremSeeker.Core.State
{
    public enum GameFlowPhase
    {
        Uninitialized = 0,
        Booting = 1,
        BaseHub = 2,
        CardDesk = 3,
        BuildingMeta = 4,
        CampaignMap = 5,
        RoguelikeInit = 6,
        RoguelikeMap = 7,
        WaveDefenseInit = 8,
        TowerInit = 9,
        Battle = 10,
        Loading = 11
    }

    public readonly struct GameFlowTransition
    {
        public GameFlowPhase FromPhase { get; }
        public GameFlowPhase ToPhase { get; }
        public string SceneName { get; }
        public string BattleMode { get; }
        public DateTime TimestampUtc { get; }

        public GameFlowTransition(
            GameFlowPhase fromPhase,
            GameFlowPhase toPhase,
            string sceneName,
            string battleMode,
            DateTime timestampUtc)
        {
            FromPhase = fromPhase;
            ToPhase = toPhase;
            SceneName = sceneName ?? string.Empty;
            BattleMode = battleMode ?? string.Empty;
            TimestampUtc = timestampUtc;
        }

        public override string ToString()
        {
            return $"{FromPhase} -> {ToPhase} (scene='{SceneName}', mode='{BattleMode}', at={TimestampUtc:O})";
        }
    }

    public static class GameFlowPhaseMapper
    {
        private static readonly Dictionary<string, GameFlowPhase> SceneToPhase =
            new Dictionary<string, GameFlowPhase>(StringComparer.OrdinalIgnoreCase)
            {
                { "SplashScene", GameFlowPhase.Booting },
                { "BaseScene", GameFlowPhase.BaseHub },
                { "CardDesk", GameFlowPhase.CardDesk },
                { "BrokkForgeUI", GameFlowPhase.BuildingMeta },
                { "InventoryUI", GameFlowPhase.BuildingMeta },
                { "CivicCentreUI", GameFlowPhase.BuildingMeta },
                { "ArtworkConstructionUI", GameFlowPhase.BuildingMeta },
                { "ProductionBuildingUI", GameFlowPhase.BuildingMeta },
                { "HatchingEggUI", GameFlowPhase.BuildingMeta },
                { "Mobile_CampaignMapScene", GameFlowPhase.CampaignMap },
                { "Mobile_RoguelikeInitScene", GameFlowPhase.RoguelikeInit },
                { "Mobile_RoguelikeMapScene", GameFlowPhase.RoguelikeMap },
                { "Mobile_WaveDefenseInitScene", GameFlowPhase.WaveDefenseInit },
                { "Mobile_TowerModeInitScene", GameFlowPhase.TowerInit },
                { "Game01", GameFlowPhase.Battle },
                { "VideoPlayer", GameFlowPhase.Loading }
            };

        public static GameFlowPhase FromSceneName(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                return GameFlowPhase.Uninitialized;
            }

            return SceneToPhase.TryGetValue(sceneName.Trim(), out var phase)
                ? phase
                : GameFlowPhase.Uninitialized;
        }
    }

    public sealed class GameFlowStateMachine
    {
        public const int MaxHistoryCount = 32;

        private readonly object _lock = new object();
        private readonly GameFlowTransition[] _historyBuffer = new GameFlowTransition[MaxHistoryCount];
        private int _historyStart;
        private int _historyCount;

        private GameFlowPhase _currentPhase = GameFlowPhase.Uninitialized;
        private GameFlowPhase _previousPhase = GameFlowPhase.Uninitialized;
        private string _currentSceneName = string.Empty;
        private string _activeBattleMode = string.Empty;

        public GameFlowPhase CurrentPhase
        {
            get
            {
                lock (_lock)
                {
                    return _currentPhase;
                }
            }
        }

        public GameFlowPhase PreviousPhase
        {
            get
            {
                lock (_lock)
                {
                    return _previousPhase;
                }
            }
        }

        public string CurrentSceneName
        {
            get
            {
                lock (_lock)
                {
                    return _currentSceneName;
                }
            }
        }

        public string ActiveBattleMode
        {
            get
            {
                lock (_lock)
                {
                    return _activeBattleMode;
                }
            }
        }

        public IReadOnlyList<GameFlowTransition> History
        {
            get
            {
                lock (_lock)
                {
                    var snapshot = new GameFlowTransition[_historyCount];
                    for (int i = 0; i < _historyCount; i++)
                    {
                        snapshot[i] = _historyBuffer[(_historyStart + i) % MaxHistoryCount];
                    }
                    return Array.AsReadOnly(snapshot);
                }
            }
        }

        public event Action<GameFlowTransition> OnPhaseChanged;

        public GameFlowTransition TransitionToScene(string sceneName, string battleMode = null)
        {
            var normalizedScene = sceneName ?? string.Empty;
            var phase = GameFlowPhaseMapper.FromSceneName(normalizedScene);
            return TransitionTo(phase, normalizedScene, battleMode);
        }

        public GameFlowTransition TransitionTo(GameFlowPhase phase, string sceneName = null, string battleMode = null)
        {
            GameFlowTransition transition;
            Action<GameFlowTransition> handler;

            lock (_lock)
            {
                var fromPhase = _currentPhase;
                _previousPhase = fromPhase;
                _currentPhase = phase;

                if (sceneName != null)
                {
                    _currentSceneName = sceneName;
                }

                _activeBattleMode = battleMode ?? string.Empty;

                transition = new GameFlowTransition(
                    fromPhase,
                    phase,
                    _currentSceneName,
                    _activeBattleMode,
                    DateTime.UtcNow);

                AppendHistoryLocked(transition);
                handler = OnPhaseChanged;
            }

            handler?.Invoke(transition);
            return transition;
        }

        public void Reset()
        {
            lock (_lock)
            {
                _currentPhase = GameFlowPhase.Uninitialized;
                _previousPhase = GameFlowPhase.Uninitialized;
                _currentSceneName = string.Empty;
                _activeBattleMode = string.Empty;
                _historyStart = 0;
                _historyCount = 0;
                Array.Clear(_historyBuffer, 0, _historyBuffer.Length);
            }
        }

        private void AppendHistoryLocked(GameFlowTransition transition)
        {
            if (_historyCount < MaxHistoryCount)
            {
                _historyBuffer[(_historyStart + _historyCount) % MaxHistoryCount] = transition;
                _historyCount++;
            }
            else
            {
                _historyBuffer[_historyStart] = transition;
                _historyStart = (_historyStart + 1) % MaxHistoryCount;
            }
        }
    }
}
