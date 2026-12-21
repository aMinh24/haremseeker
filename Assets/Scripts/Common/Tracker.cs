using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Game;
using Newtonsoft.Json;
using UnityEngine;

public enum EventName
{
        applicationClosed, changeAvatar, changeAvatarFrame, changeName, gameDropCardOnCell, goToScene, logOut, newRegister, placeRuneCardInUnit, 
        pveFinishMatch, pveStartMatch, pveStartCommandPhase, 
        pvpArenaUnitsReady, pvpChallengeAccepted, pvpChallengeOpponent, pvpChallengeRejected, pvpFindOpponents, pvpFinishMatch, pvpStartCommandPhase, pvpStartMatch, pvpTowerChallengePlayer, pvpTowerUnitsReady, 
        quitBattle, removeRuneCardFromUnit, resetPassword, saveRuneCardConfig, sendOtp
}

public class Tracker: MonoBehaviour
{
        public static Tracker Instance
        {
                get;
                private set;
        }

        private List<Action<string, Dictionary<string, object>>> _trackerHandlers = new List<Action<string, Dictionary<string, object>>>();
        
        private void Awake()
        {
                if (Instance == null)
                {
                        Instance = this;
                } else if (Instance != this)
                {
                        Destroy(gameObject);
                        return;
                }
                
                DontDestroyOnLoad(gameObject);
                
                _trackerHandlers.Clear();
        }
        
        public void Init(ServerConfig serverConfig)
        {
                Logger.Info("Tracker Debug", "Init (offline no-op)");
                _trackerHandlers.Clear();
        }

        public void SetUserCustomId(string userId)
        {
                Logger.ValidInfo("[Tracker] Offline custom id set", userId);
        }

        void OnApplicationPause(bool pauseStatus)
        {
        }

        private void ExecuteHandlers(string eventName, Dictionary<string, object> data = null)
        {
                try
                {
                        if (_trackerHandlers.Count > 0)
                        {
                                foreach (var handler in _trackerHandlers)
                                {
                                        handler?.Invoke(eventName,data);
                                }
                        }
                }
                catch (Exception e)
                {
                   Logger.Exception(e);     
                }
        }
        
        public void TrackScreenEvent(string screenName)
        {
                if (string.IsNullOrEmpty(screenName)) return;
                ExecuteHandlers(EventName.goToScene.ToString(), new Dictionary<string, object>()
                {
                        { "name", screenName }
                });
        }
        
        public void TrackActionEvent(string eventName, Dictionary<string, object> data = null)
        {
                if (string.IsNullOrEmpty(eventName)) return;
                ExecuteHandlers(eventName, data);
        }

        public Task SendData(string eventName, Dictionary<string, object> data = null)
        {
                return Task.CompletedTask;
        }

        public void TrackPVEBattleEvent(string eventName, CampaignController campaign, List<BattleUnitData> battleUnits, string gameId)
        {
                if (string.IsNullOrEmpty(eventName)) return;
                var mapId = campaign?.PlayerData?.currentMapId ?? string.Empty;
                var stageId = campaign?.PlayingStage?.id ?? string.Empty;
                var gameMode = campaign?.PlayerData?.currentPlayingMode.ToString() ?? string.Empty;
                var battleUnitClientIds = battleUnits != null
                        ? battleUnits.Where(unit => unit != null).Select(unit => unit.clientId)
                        : Enumerable.Empty<string>();
                ExecuteHandlers(eventName, new Dictionary<string, object>()
                {
                        {"gameId", gameId ?? string.Empty},
                        {"mapId", mapId},
                        {"stageId", stageId},
                        {"gameMode", gameMode},
                        {"battleUnitClientIds", string.Join(",", battleUnitClientIds)}
                });
        }
        
        public void TrackPVPArenaBattleEvent(
                string eventName, 
                ArenaController arenaController, 
                GameMode mode,
                string gameId
        )
        {
                if (string.IsNullOrEmpty(eventName)) return;
                var me = arenaController?.PlayerData;
                ExecuteHandlers(eventName, new Dictionary<string, object>()
                {
                        {"gameId", gameId ?? string.Empty},
                        {"gameMode", mode},
                        {"meWinCount", me?.winCount ?? 0},
                        {"meLossCount", me?.lossCount ?? 0},
                        {"meStreakCount", me?.streakCount ?? 0},
                        {"meArenaUnitIds", me?.arenaUnitIds != null ? string.Join(",", me.arenaUnitIds) : string.Empty},
                        {"meArenaUnitResourceIds", me?.arenaUnitResourceIds != null ? string.Join(",", me.arenaUnitResourceIds) : string.Empty},
                });
        }
        
        public void TrackPVPTowerBattleEvent(
                string eventName, 
                GameMode mode,
                RSInitGameDataTower towerData,
                string gameId
        )
        {
                if (string.IsNullOrEmpty(eventName)) return;
                ExecuteHandlers(eventName, new Dictionary<string, object>()
                {
                        {"gameId", gameId ?? string.Empty},
                        {"gameMode", mode},
                });
        }
        
        public void TrackBattleEndEvent(
                GameMode mode, 
                string gameId,
                MatchResultInfoTrack result,
                CampaignController campaignController = null,
                ArenaController arenaController = null,
                PlayerTowerModeData myTowerModeData = null,
                PlayerTowerModeData opponentTowerModeData = null
                )
        {
                if (result is null) return;
                
                var eventName = "";
                var resultDict = new Dictionary<string, object>()
                {
                        {"gameId", gameId ?? string.Empty},
                        { "isVictory", result.isVictory },
                        { "rankStr", result.isVictory ? result.rank.ToString() : CampaignRank.F.ToString() },
                        { "matchTime", result.gameTime.ToString() }
                };
                
                switch (mode)
                {
                        case GameMode.Campaign:
                        case GameMode.RogueLike:
                        case GameMode.WaveDefense:
                                eventName = EventName.pveFinishMatch.ToString();
                                resultDict.Add("gameMode", mode.ToString());
                                break;
                        case GameMode.Host:
                        case GameMode.Client:
                        case GameMode.Tower:
                                eventName = EventName.pvpFinishMatch.ToString();
                                resultDict.Add("gameMode", mode.ToString());
                                break;
                        default: 
                                break;
                }
                if (!string.IsNullOrEmpty(eventName)) ExecuteHandlers(eventName, resultDict);
        }

        public void TrackCommandPhaseEvent(
                GameMode gameMode, 
                List<BattleUnitData> battleUnits, 
                List<BattleCell> battleCells, 
                List<BattleCell3> battleCell3s, 
                List<BattleCard> availableCards, 
                string gameId
        )
        {
                var myCells = new List<BattleCellInfoTrack>();
                var myCell3s = new List<BattleCellInfoTrack>();
		
                if (battleCells != null)
                {
                        foreach (var bc in battleCells)
                        {
                                if (bc?.Info == null) continue;
                                myCells.Add(new BattleCellInfoTrack(bc.Info.id, new List<RSPoint>() { bc.location }));
                        }
                }
			
                if (battleCell3s != null)
                {
                        foreach (var bc3 in battleCell3s)
                        {
                                if (bc3?.cellInfo == null) continue;
                                myCell3s.Add(new BattleCellInfoTrack(bc3.cellInfo.id, bc3.Locations));
                        }
                }
		
                var eventName = "";
                switch (gameMode)
                {
                        case GameMode.Campaign:
                                eventName = EventName.pveStartCommandPhase.ToString();
                                break;
                        case GameMode.Host:
                        case GameMode.Client:
                        case GameMode.Tower:
                                eventName = EventName.pvpStartCommandPhase.ToString();
                                break;
                }

                if (string.IsNullOrEmpty(eventName)) return;
                ExecuteHandlers(eventName, new Dictionary<string, object>()
                {
                        {"gameId", gameId ?? string.Empty},
                        {"gameMode", gameMode.ToString()},
                        {"battleUnits", battleUnits},
                        {"battleCells", myCells},
                        {"battleCell3s", myCell3s},
                });
        }
        
        public class Utility
        {
                public static UnitConfigListTrack GetUnitConfigListTrack(List<UnitConfig> units)
                {
                        var unitConfigList = new UnitConfigListTrack();
                        if (units == null) return unitConfigList;
                
                        foreach (var unit in units)
                        {
                                if (unit?.unitInfo == null) continue;
                                var unitConfig = new UnitConfigTrack(
                                        new UnitInfoTrack(
                                                unit.unitInfo.id,
                                                unit.unitInfo.isBoss,
                                                unit.unitInfo.items,
                                                unit.unitInfo.gears
                                        ));
                        
                                if (unit.cards != null)
                                {
                                        foreach (var card in unit.cards)
                                        {
                                                if (card?.cardInfo == null) continue;
                                                unitConfig.cards.Add(new CardConfigTrack(card.cardInfo.id));
                                        }
                                }

                                unitConfigList.unitConfigs.Add(unitConfig);
                        }

                        return unitConfigList;
                }
                
                public static UnitConfigListTrack GetCardListTrack(List<UnitConfig> units)
                {
                        return GetUnitConfigListTrack(units);
                }
                
        }        
}