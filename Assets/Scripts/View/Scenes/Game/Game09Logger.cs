using System;
using System.Collections.Generic;
using System.Linq;
using GameLogger;

namespace Game
{
    public partial

    class Game01
    {
        public GameActionLogger ActionLogger { get; private set; }
        public GameLogData LogData { get; private set; }

        private void InitLogger()
        {
            ActionLogger = new GameActionLogger(Common.gameConfig.Owner?.id);
            ActionLogger.Info("/////////////////////////////////////////////////");
            ActionLogger.Info($"[MATCH_START] (started at = {LogData.startedAt})");
            ActionLogger.Info("/////////////////////////////////////////////////");
        }

        private void InitLogData()
        {
            LogData = new GameLogData
            {
                gameMode = GetGameMode()
            };
            LogData.matchId = LogData.startedAt.ToString("yyyyMMddHHmmss");
            GetGameModeData();
        }

        private string GetElement(ElementType? element = null)
        {
            if (element == null) return null;
            return Common.GetValueOrDefault(new Dictionary<ElementType, string>()
            {
                { ElementType.Earth, Element.Earth },
                { ElementType.Fire, Element.Fire },
                { ElementType.Wind, Element.Wind },
                { ElementType.Water, Element.Water },
                { ElementType.None, Element.None },
            }, element ?? ElementType.None);
        }

        private string GetGameMode()
        {
            return Common.GetValueOrDefault(new Dictionary<GameMode, string>()
            {
                { GameMode.Campaign, GameLogger.GameMode.Campaign },
                { GameMode.Client, GameLogger.GameMode.Arena },
                { GameMode.Host, GameLogger.GameMode.Arena },
                { GameMode.Watcher, GameLogger.GameMode.Arena },
                { GameMode.WaveDefense, GameLogger.GameMode.WaveDefense },
                { GameMode.Tower, GameLogger.GameMode.Tower },
                { GameMode.RogueLike, GameLogger.GameMode.RougeLike }
            }, Mode);
        }

        private void GetGameModeData()
        {
            switch (Mode)
            {
                case GameMode.Watcher:
                case GameMode.Client:
                case GameMode.Host:
                {
                    LogData.type = Common.GetValueOrDefault(new Dictionary<RSInitArenaModeType, string>()
                    {
                        { RSInitArenaModeType.Custom, ArenaGameType.Custom },
                        { RSInitArenaModeType.MatchMaking, ArenaGameType.Matchmaking }
                    }, Common.LoadSceneData?.initGameData?.arenaData?.type ?? RSInitArenaModeType.Custom);
                    break;
                }
                case GameMode.Campaign:
                {
                    LogData.stageId = Common.gameConfig.Campaign?.PlayingStage?.id;
                    LogData.chapterId = Common.gameConfig.Campaign?.CurrentMap?.id;
                    LogData.level = Common.GetValueOrDefault(new Dictionary<RSInitCampaignModeType, string>()
                    {
                        { RSInitCampaignModeType.Easy, CampaignGameType.Easy },
                        { RSInitCampaignModeType.Normal, CampaignGameType.Normal },
                        { RSInitCampaignModeType.Hard, CampaignGameType.Hard }
                    }, Common.LoadSceneData?.initGameData?.campaignStageData?.type ?? RSInitCampaignModeType.Easy);
                    break;
                }
                case GameMode.RogueLike:
                default:
                {
                    return;
                }
            }
        }

        public void GetCardData()
        {
            LogData.runes = _unusedCards.Select(c => new PlayedRune()
            {
                id = c.cardId.Replace($"{c.cardConfig.resource?.Id}|", ""),
                resourceId = c.cardConfig.resource?.Id
            }).ToList();
        }

        public void GetUnitData()
        {
            Logger.Info("Getting units", units.Count.ToString());
            LogData.units = GetAllyUnits(true, true, includeSubUnits: false).Select(u => new PlayedUnit()
            {
                ingameUniqueId = u.UniqueId,
                id = u.UnitConfig.unitInfo.id,
                resourceId = u.UnitConfig.resource?.Id
            }).ToList();
            LogData.enemyUnits = GetEnemyUnits(true, true, includeSubUnits: false).Select(u => new PlayedUnit()
            {
                ingameUniqueId = u.UniqueId,
                id = u.UnitConfig.unitInfo.id,
                resourceId = u.UnitConfig.resource?.Id
            }).ToList();
        }

        public void EndGame(bool hasWon = false)
        {
            LogData.wavePassedCount = CurrentWave - 1;
            LogData.turnPassedCount = CurrentTurn - 1;
            LogData.endedAt = DateTime.Now;
            LogData.result = hasWon ? GameResult.Win : GameResult.Lose;
        }

        public void Crit(int dmg = 0, BattleUnit attacker = null)
        {
            LogData.critDealed.Add(new CritDealedData()
            {
                element = GetElement(attacker?.Element) ?? Element.None,
                dmg = dmg
            });
        }

        public void Evade(int dmg = 0, BattleUnit attacker = null)
        {
            LogData.evaded.Add(new EvadedData()
            {
                element = GetElement(attacker?.Element) ?? Element.None,
                dmg = dmg
            });
        }

        public void Kill(BattleUnit unit)
        {
            LogData.enemyKilled.Add(new EnemyKilledData()
            {
                uniqueId = unit.UniqueId,
                element = GetElement(unit.Element) ?? Element.None,
                unitId = unit.UnitConfig.unitInfo.id,
                isBoss = unit.UnitConfig.unitInfo.isBoss,
            });
            if (unit.UnitConfig.unitInfo.isBoss) LogData.bossPassedCount++;
        }

        private void UseRuneShard(string shardId, bool isUnitShard = true)
        {
            LogData.runeShardUsed.Add(new ShardUsedData()
            {
                shardId = shardId,
                runeType = isUnitShard ? RuneType.Unit : RuneType.Terrain
            });
        }

        private void FormTerrainLevel3(string id, ElementType element = ElementType.None)
        {
            LogData.greatTerrainFormed.Add(new GreatTerrainFormedData()
            {
                terrainInfoId = id,
                element = GetElement(element)
            });
        }
    }
}