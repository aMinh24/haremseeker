using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Firebase.Analytics;
using Game;
using Newtonsoft.Json;
using Unity.Services.Analytics;
using Unity.Services.Core;
using UnityEngine;
using UnityEvent = Unity.Services.Analytics.Event;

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
      //  private BaseTenjin _tenjin;
        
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
                Logger.Info("Tracker Debug", "Init");
                // switch (Application.platform)
                // {
                //         #if UNITY_EDITOR
                //         case RuntimePlatform.OSXEditor:
                //                 if (serverConfig.unityAnalytics.enabled && serverConfig.unityAnalytics.macOSEnabled)
                //                 {
                //                         _trackerHandler = UseUnityAnalytic;
                //                 }
                //                 break;   
                //         #endif
                //         case RuntimePlatform.OSXPlayer:
                //         case RuntimePlatform.LinuxPlayer:
                //                 if (serverConfig.unityAnalytics.enabled && serverConfig.unityAnalytics.macOSEnabled)
                //                 {
                //                         _trackerHandler = UseUnityAnalytic;
                //                 }
                //                 break;
                //         case RuntimePlatform.WindowsPlayer:
                //                 if (serverConfig.unityAnalytics.enabled && serverConfig.unityAnalytics.windowsEnabled)
                //                 {
                //                         _trackerHandler = UseUnityAnalytic;
                //                 }
                //                 break;
                //         case RuntimePlatform.IPhonePlayer:
                //                 if (serverConfig.unityAnalytics.enabled && serverConfig.unityAnalytics.iOSEnabled)
                //                 {
                //                         _trackerHandler =  UseFireBaseAnalytic;
                //                 }
                //                 break;
                //         case RuntimePlatform.Android:
                //                 if (serverConfig.unityAnalytics.enabled && serverConfig.unityAnalytics.androidEnabled)
                //                 {
                //                         _trackerHandler =  UseFireBaseAnalytic;
                //                 }
                //                 break;
                //         default: break;
                // }

                if (IsUsingUnityAnalytics(serverConfig))
                {
                        _trackerHandlers.Add(UseUnityAnalytic);    
                }
                if (IsUsingFirebaseAnalytics(serverConfig))
                {
                        _trackerHandlers.Add(UseFireBaseAnalytic);    
                }
                /*if (IsUsingAppflyers(serverConfig))
                {
                        _trackerHandlers.Add(UseAppFlyersAnalytic);    
                }
                if (IsUsingTenjin(serverConfig))
                {
                        _trackerHandlers.Add(UseTenjin);
                }*/
                
                Logger.Info("Tracker Debug", $"platform: {Application.platform} | Tools: {JsonConvert.SerializeObject(_trackerHandlers?.Select(method => method.GetMethodInfo().Name))}");
        }

        private bool IsUsingUnityAnalytics(ServerConfig serverConfig)
        {
                switch (Application.platform)
                {
                        case RuntimePlatform.OSXPlayer:
                        case RuntimePlatform.LinuxPlayer:
                                return serverConfig.unityAnalytics.enabled && serverConfig.unityAnalytics.macOSEnabled;
                        case RuntimePlatform.WindowsPlayer:
                                return serverConfig.unityAnalytics.enabled &&
                                       serverConfig.unityAnalytics.windowsEnabled;
                        case RuntimePlatform.IPhonePlayer:
                                return serverConfig.unityAnalytics.enabled && serverConfig.unityAnalytics.iOSEnabled;
                        case RuntimePlatform.Android:
                                return serverConfig.unityAnalytics.enabled &&
                                       serverConfig.unityAnalytics.androidEnabled;
                        default:
                                return serverConfig.unityAnalytics.enabled && Application.isEditor;
                }  
        }
        
        private bool IsUsingFirebaseAnalytics(ServerConfig serverConfig)
        {
                switch (Application.platform)
                {
                        case RuntimePlatform.OSXPlayer:
                        case RuntimePlatform.LinuxPlayer:
                                return serverConfig.firebaseAnalytics.enabled && serverConfig.firebaseAnalytics.macOSEnabled;
                        case RuntimePlatform.WindowsPlayer:
                                return serverConfig.firebaseAnalytics.enabled &&
                                       serverConfig.firebaseAnalytics.windowsEnabled;
                        case RuntimePlatform.IPhonePlayer:
                                return serverConfig.firebaseAnalytics.enabled && serverConfig.firebaseAnalytics.iOSEnabled;
                        case RuntimePlatform.Android:
                                return serverConfig.firebaseAnalytics.enabled &&
                                       serverConfig.firebaseAnalytics.androidEnabled;
                        default:
                                return serverConfig.firebaseAnalytics.enabled && Application.isEditor;
                }  
        }
        
        private bool IsUsingAppflyers(ServerConfig serverConfig)
        {
                switch (Application.platform)
                {
                        case RuntimePlatform.OSXPlayer:
                        case RuntimePlatform.LinuxPlayer:
                        case RuntimePlatform.WindowsPlayer:
                                return false;
                        case RuntimePlatform.IPhonePlayer:
                        case RuntimePlatform.Android:
                                return true;
                        default:
                                return Application.isEditor;
                }  
        }
        
        private bool IsUsingTenjin(ServerConfig serverConfig)
        {
                switch (Application.platform)
                {
                        case RuntimePlatform.OSXPlayer:
                        case RuntimePlatform.LinuxPlayer:
                        case RuntimePlatform.WindowsPlayer:
                                return false;
                        case RuntimePlatform.IPhonePlayer:
                        case RuntimePlatform.Android:
                                return true;
                        default:
                                return Application.isEditor;
                }  
        }

        public void SetUserCustomId(string userId)
        {
              //  AppsFlyer.setCustomerUserId(userId);
                FirebaseAnalytics.SetUserId(userId);
                UnityServices.ExternalUserId = userId;
                Logger.ValidInfo("[Tracker] Service custom id loaded", userId);
        }
        
        /*public void SetTenjin(BaseTenjin tenjin)
        {
                _tenjin = tenjin;
        }*/
        
        void OnApplicationPause(bool pauseStatus)
        {
                if (pauseStatus) return;
                Reconnect();
        }

        /// <summary>
        /// Reconnect alalytics
        /// </summary>
        private void Reconnect()
        {
             //   _tenjin?.Connect();
        }
        
        /*private static void UseTenjin(string eventName, Dictionary<string, object> data = null)
        {
                Logger.Info("Tracker Debug " + $"Tenjin | event {eventName} |data: " + JsonConvert.SerializeObject(data));
                
                if (Instance._tenjin is null)
                {
                        Logger.Warning("Tracker Debug", "Tenjin is null");
                        return;
                }
                
                Instance._tenjin.SendEvent(eventName, JsonConvert.SerializeObject(data));
        }*/
        
        /*private static void UseAppFlyersAnalytic(string eventName, Dictionary<string, object> data = null)
        {
                Logger.Info("Tracker Debug " + $"AppFlyers | event {eventName} |data: " + JsonConvert.SerializeObject(data));
                
                Dictionary<string, string> eventValues = new Dictionary<string, string>();
                if (data != null)
                {
                        data.Keys.ToList().ForEach(key =>
                        {
                                eventValues.Add(key, data[key].ToString());
                        });
                }
                AppsFlyer.sendEvent(eventName, eventValues);
        }*/

        private static void UseUnityAnalytic(string eventName, Dictionary<string, object> data = null)
        {
                Logger.Info("Tracker Debug " + $"UA | event {eventName} |data: " + JsonConvert.SerializeObject(data));

                var customEvent = new CustomEvent(eventName);

                if (data != null)
                {
                        foreach (var item in data)
                        {
                                customEvent.SetCustomParameter(item.Key, item.Value);
                        }
                }

                AnalyticsService.Instance.RecordEvent(customEvent);
        }

        private static void UseFireBaseAnalytic(string eventName, Dictionary<string, object> data = null)
        {
                Logger.Info("Tracker Debug " + $"Firebase | event {eventName}| data: " + JsonConvert.SerializeObject(data));
                
                if (data != null)
                {
                        var eventParameters = new List<Parameter>() {};
                
                        foreach (var item in data)
                        {
                                eventParameters.Add(Fb_CreateCustomParameter(item.Key, item.Value));
                        }
                        
                        FirebaseAnalytics.LogEvent(
                                eventName,
                                eventParameters.ToArray()
                        );
                
                        return;
                }
                
                FirebaseAnalytics.LogEvent(eventName);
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
                // if (ServerController.Instance is null) return;
                if (Common.gameConfig.Session is null) return;
                
                // ServerController.Instance.Tracking.Screen(screenName);
                Logger.Info("Track Screen Event " + JsonConvert.SerializeObject(screenName));

                ExecuteHandlers(EventName.goToScene.ToString(), new Dictionary<string, object>()
                {
                        { "name", screenName }
                });
        }
        
        public void TrackActionEvent(string eventName, Dictionary<string, object> data = null)
        {
                ExecuteHandlers(eventName,data);

                //temp disable

                // if (ServerController.Instance is null) return;
                // if (Common.gameConfig.Session is null) return;

                // if (data != null)
                // {
                //         await SendData(eventName,data);
                // }

        }

        public async Task SendData(string eventName, Dictionary<string, object> data = null)
        {
                if (ServerController.Instance is null) return;
                if (Common.gameConfig.Session is null) return;
                if (data is null) return;
                await ServerController.Instance.Rpc.DataLog(Common.gameConfig.Session, new Dictionary<string,object>()
                {
                        {"event", eventName},
                        {"data",data}
                });
        }

        public void TrackPVEBattleEvent(string eventName, CampaignController campaign, List<BattleUnitData> battleUnits, string gameId)
        {
                if (ServerController.Instance is null) return;
                if (Common.gameConfig.Session is null) return;
                var mapId = campaign.PlayerData.currentMapId;
                var stageId = campaign.PlayingStage.id;
                var gameMode = campaign.PlayerData.currentPlayingMode.ToString();

                var battleUnitClientIds = battleUnits.Select(unit => unit.clientId);
                ExecuteHandlers(eventName,new Dictionary<string, object>()
                {
                        {"gameId", gameId},
                        {"mapId",mapId},
                        {"stageId",stageId},
                        {"gameMode",gameMode},
                        {"battleUnitClientIds", string.Join(",",battleUnitClientIds)}
                });
        }
        
        public void TrackPVPArenaBattleEvent(
                string eventName, 
                ArenaController arenaController, 
                GameMode mode,
                string gameId
        )
        {
                if (ServerController.Instance is null) return;
                if (Common.gameConfig.Session is null) return;
                var me = arenaController.PlayerData;
                // var opponent = arenaController.OpponentPlayerData;
                ExecuteHandlers(eventName,new Dictionary<string, object>()
                {
                        {"gameId", gameId},
                        {"gameMode", mode},
                        {"meWinCount", me.winCount},
                        {"meLossCount", me.lossCount},
                        {"meStreakCount", me.streakCount},
                        {"meArenaUnitIds", string.Join(",",me.arenaUnitIds)},
                        {"meArenaUnitResourceIds",  string.Join(",",me.arenaUnitResourceIds)},
                        // {"opponent", opponent}
                });
        }
        
        public void TrackPVPTowerBattleEvent(
                string eventName, 
                GameMode mode,
                RSInitGameDataTower towerData,
                string gameId
        )
        {
                if (ServerController.Instance is null) return;
                if (Common.gameConfig.Session is null) return;
                var myUnit = Utility.GetUnitConfigListTrack(towerData.myUnits);
                var enemyUnit = Utility.GetUnitConfigListTrack(towerData.enemyUnits);
                ExecuteHandlers(eventName, new Dictionary<string, object>()
                {
                        {"gameId",gameId},
                        {"gameMode", mode},
                        // {"me", new Dictionary<string, object>()
                        // {
                        //         {"towerData", towerData.myTowerData},
                        //         {"units", myUnit},
                        // }},
                        // {"opponent", new Dictionary<string, object>()
                        // {
                        //         {"towerData", towerData.enemyTowerData},
                        //         {"units", enemyUnit},
                        // }}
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
                ){
                
                if (ServerController.Instance is null) return;
                if (Common.gameConfig.Session is null) return;
                
                if(result is null) return;
                
                var eventName = "";

                var resultDict = new Dictionary<string, object>()
                {
                        {"gameId", gameId},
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
                                // resultDict.Add("playerData", campaignController.PlayerData);
                                break;
                        case GameMode.Host:
                        case GameMode.Client:
                                eventName = EventName.pvpFinishMatch.ToString();
                                resultDict.Add("gameMode", mode.ToString());
                                // resultDict.Add("me", arenaController.PlayerData);
                                // resultDict.Add("opponent", arenaController.OpponentPlayerData);
                                break;
                        case GameMode.Tower:
                                eventName = EventName.pvpFinishMatch.ToString();
                                resultDict.Add("gameMode", mode.ToString());
                                // resultDict.Add("me", myTowerModeData);
                                // resultDict.Add("opponent", opponentTowerModeData);
                                break;
                        default: 
                                break;
                }
                ExecuteHandlers(eventName, resultDict);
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
                if (ServerController.Instance is null) return;
                if (Common.gameConfig.Session is null) return;
                
                var battleUnitList = new BattleUnitListTrack();

                foreach (var battleUnit in battleUnits)
                {
                        
                        battleUnitList.battleUnits.Add(battleUnit);
                }

                var myCardList = new List<CardConfigTrack>();
                foreach (var aCard in availableCards)
                {
                        myCardList.Add(new CardConfigTrack(aCard.cardId));
                }

                var myCells = new List<BattleCellInfoTrack>();
                var myCell3s = new List<BattleCellInfoTrack>();
		
                foreach (var bc in battleCells)
                {
                        myCells.Add(new BattleCellInfoTrack(bc.Info.id, new List<RSPoint>() {bc.location}));
                }
			
                foreach (var bc3 in battleCell3s)
                {
                        myCell3s.Add(new BattleCellInfoTrack(bc3.cellInfo.id, bc3.Locations));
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

                ExecuteHandlers(eventName, new Dictionary<string, object>()
                {
                        {"gameId",gameId},
                        {"gameMode",gameMode.ToString()},
                        {"battleUnits", battleUnits},
                        {"battleCells", myCells},
                        {"battleCell3s", myCell3s},
                });
        }
        
        private static Parameter Fb_CreateCustomParameter(string parameterName, object value)
        {
                if (value is string)
                {
                        return new Parameter(parameterName,(string)value);
                }
                if (value is float)
                {
                        
                        return new Parameter(parameterName,(float)value);
                }
                if (value is int){
                        return new Parameter(parameterName,(int)value);
                }
                if (value is bool)
                {
                        return new Parameter(parameterName,Convert.ToInt32(value));
                }

                if (value != null)
                {
                        return new Parameter(parameterName,JsonConvert.SerializeObject(value));
                }

                return null;
        }
        
        public class Utility
        {
                public static UnitConfigListTrack GetUnitConfigListTrack(List<UnitConfig> units)
                {
                        var unitConfigList = new UnitConfigListTrack();
                
                        foreach (var unit in units)
                        {
                                var unitConfig = new UnitConfigTrack(
                                        new UnitInfoTrack(
                                                unit.unitInfo.id,
                                                // unit.unitInfo.height,
                                                // unit.unitInfo.name,
                                                // unit.unitInfo.type,
                                                // unit.unitInfo.element,
                                                unit.unitInfo.isBoss ,
                                                // unit.unitInfo.action,
                                                // unit.unitInfo.atk,
                                                // unit.unitInfo.hp,
                                                // unit.unitInfo.spd,
                                                // unit.unitInfo.eql,
                                                // unit.unitInfo.skills,
                                                unit.unitInfo.items,
                                                unit.unitInfo.gears
                                        ));
                        
                                foreach (var card in unit.cards)
                                {
                                        var cardConfig = new CardConfigTrack(card.cardInfo.id);
                                
                                        unitConfig.cards.Add(cardConfig);
                                }

                                unitConfigList.unitConfigs.Add(unitConfig);
                        }

                        return unitConfigList;
                }
                
                public static UnitConfigListTrack GetCardListTrack(List<UnitConfig> units)
                {
                        var unitConfigList = new UnitConfigListTrack();
                
                        foreach (var unit in units)
                        {
                                var unitConfig = new UnitConfigTrack(
                                        new UnitInfoTrack(
                                                unit.unitInfo.id,
                                                // unit.unitInfo.height,
                                                // unit.unitInfo.name,
                                                // unit.unitInfo.type,
                                                // unit.unitInfo.element,
                                                unit.unitInfo.isBoss ,
                                                // unit.unitInfo.action,
                                                // unit.unitInfo.atk,
                                                // unit.unitInfo.hp,
                                                // unit.unitInfo.spd,
                                                // unit.unitInfo.eql,
                                                // unit.unitInfo.skills,
                                                unit.unitInfo.items,
                                                unit.unitInfo.gears
                                        ));
                        
                                foreach (var card in unit.cards)
                                {
                                        var cardConfig = new CardConfigTrack(card.cardInfo.id);
                                
                                        unitConfig.cards.Add(cardConfig);
                                }

                                unitConfigList.unitConfigs.Add(unitConfig);
                        }

                        return unitConfigList;
                }
                
        }        
}

public class CustomEvent : UnityEvent
{
        public CustomEvent(string name) : base(name)
        {
        }

        public void SetCustomParameter(string parameterName, object value)
        {
                if (value is string)
                {
                        SetParameter(parameterName,(string)value);
                        return;
                }
                if (value is float)
                {
                        SetParameter(parameterName,(float)value);
                        return;
                }
                if (value is int)
                {
                        SetParameter(parameterName,(int)value);
                        return;
                }
                if (value is bool)
                {
                        SetParameter(parameterName,(bool)value);
                        return;
                }

                if (value != null)
                {
                        SetParameter(parameterName,JsonConvert.SerializeObject(value));
                }
        }
}