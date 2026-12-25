using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using HaremSeeker.Contracts;


/// <summary>
/// Tower mode
/// </summary>
namespace Game
{
    public partial

    class Game01 : MonoBehaviour
    {
        private bool _isOpponentReady = false;
        private bool _isMeReady = false;

        [Obsolete]
        private IEnumerator InitGameTowerCampaign()
        {
            _gamePlacedCard = new List<RSCardVersusData>();
            _queueMessages = new Dictionary<string, RSGameSocketMessage>();
            _usedCards2 = new List<BattleCard>();
            _unusedCards2 = new List<BattleCard>();
            _allCards2 = new List<BattleCard>();
            _showingCards2 = new List<BattleCard>();
            _enemyCardData = new List<Dictionary<string, string>>();
            var enemyCardList = new List<string>();

            // gameHID.isReadyButton = true;
            // gameHID.buttonClick = OnHIDClick;
            // gameHID.cardClick = OnHIDCardClick;
            if (GameHud != null)
            {
                GameHud.OnActionBtnClick = TryEndAction;
                GameHud.OnDebugBtnClick = OnHIDCardClick;
            }

            //init units
            var unitIndexers = new List<InitUnitData>();
            if (Mode == GameMode.Tower)
            {
                var towerData = Common.LoadSceneData?.initGameData?.towerData;
                var myUnits = (towerData?.myUnits != null && towerData.myUnits.Count > 0)
                    ? towerData.myUnits
                    : ((Common.gameConfig?.AccountUnits != null && Common.gameConfig.AccountUnits.Count >= 3)
                        ? Common.gameConfig.AccountUnits.Take(3).ToList()
                        : (Common.gameConfig?.Units ?? new List<UnitConfig>()).Take(3).ToList());
                var enemyUnits = (towerData?.enemyUnits != null && towerData.enemyUnits.Count > 0)
                    ? towerData.enemyUnits
                    : (Common.gameConfig?.Units ?? new List<UnitConfig>()).Take(3).ToList();

                enemyCardList = towerData?.enemyCards != null ? new List<string>(towerData.enemyCards) : new List<string>();
                _enemyUnitSpecs = towerData?.enemySpecs;

                print($"Unit cards: [{string.Join(",", enemyCardList)}]");
                print($"Unit towerUnits: [{string.Join(",", enemyUnits.Where(x => x?.unitInfo != null).Select(x => x.unitInfo.id))}]");

                unitIndexers.AddRange(myUnits.Where(x => x?.unitInfo != null).Select(x => new InitUnitData()
                    { unitId = x.unitInfo.id, unitConfig = x, initType = UnitInitType.PvpHost, isEnemy = false }));
                unitIndexers.AddRange(enemyUnits.Where(x => x?.unitInfo != null).Select(x =>
                {
                    if (x.resource == null && _enemyUnitSpecs?.unitLiveStats != null)
                    {
                        var matchedSpec = _enemyUnitSpecs.unitLiveStats.FirstOrDefault(s =>
                            s != null && s.id == x.unitInfo.id && !string.IsNullOrEmpty(s.userResourceId));
                        if (matchedSpec != null)
                        {
                            x = new UnitConfig(new HaremSeeker.Contracts.RpcResource
                            {
                                Id = matchedSpec.userResourceId,
                                ResourceId = x.unitInfo.id
                            }, x.unitInfo);
                        }
                    }
                    return new InitUnitData()
                    {
                        unitId = x.unitInfo.id, unitConfig = x, initType = UnitInitType.PvpGuest, isEnemy = true,
                        customStorage = _enemyUnitSpecs
                    };
                }));
            }
            else
            {
                var campaignData = Common.LoadSceneData?.initGameData?.campaignStageData;
                if (campaignData?.myUnits != null)
                {
                    unitIndexers.AddRange(campaignData.myUnits
                        .Select(item => new InitUnitData()
                        {
                            unitId = item.unitInfo.id, unitConfig = item, initType = UnitInitType.Campaign, isEnemy = false
                        })
                        .ToList());
                }
                if (campaignData?.enemyUnits != null)
                {
                    unitIndexers.AddRange(campaignData.enemyUnits
                        .Select(item => new InitUnitData()
                        {
                            unitId = item.unitInfo.id, unitConfig = item, initType = UnitInitType.Campaign, isEnemy = true,
                            powerMultipler = campaignData.increasedPower
                        })
                        .ToList());
                }
                
                if (campaignData?.cards?.terrainShards != null && campaignData.cards.unitShards != null)
                {
                    var tempCards = Common.genCardList("campaign",
                        campaignData.cards.terrainShards.Count,
                        campaignData.cards.unitShards,
                        campaignData.cards.terrainShards);
                    enemyCardList.AddRange(tempCards.Select(x => x.id));
                }
            }
            
            // Prepare units and card metadata upfront so battle resources load in a single parallel pass.
            var enemyCardData = GenerateCardDict(enemyCardList);
            var playerCardList = unitIndexers
                .Where(x => !x.isEnemy && x.unitConfig?.cards != null)
                .SelectMany(x => x.unitConfig.cards)
                .Where(c => !string.IsNullOrEmpty(c?.cardInfo?.id))
                .Select(c => c.cardInfo.id)
                .ToList();
            var initCards = new List<Dictionary<string, string>>(enemyCardData.Count + playerCardList.Count);
            initCards.AddRange(enemyCardData);
            initCards.AddRange(GenerateCardDict(playerCardList));
            yield return LoadGameResources(unitIndexers, initCards);
            
            //init game cells
            _battleCellData = GetCellInitDatas();
            InitCells(_battleCellData);

            InitUnits(unitIndexers);
            
            if (Mode == GameMode.Tower)
            {
                var towerData = Common.LoadSceneData?.initGameData?.towerData;
                if (towerData != null)
                    Tracker.Instance?.TrackPVPTowerBattleEvent("PVP Start Match", Mode, towerData, gameId);
            }
            else
            {
                Tracker.Instance?.TrackPVEBattleEvent(EventName.pveStartMatch.ToString(), Common.gameConfig.Campaign, GetInitUnitDatas(),
                    gameId);
                Logger.Info("InitGameTowerCampaign -> Boss",
                    JsonConvert.SerializeObject(Common.gameConfig.Campaign?.Boss));
                HasBoss = Common.gameConfig.Campaign?.Boss != null;
            }
            
            var playerCards = GenerateCards(true);
            var knownCardIds = new HashSet<string>(initCards.Select(c => c["id"]));
            var missingPlayerCards = playerCards
                .Select(x => $"{x.cardId}")
                .Where(id => !string.IsNullOrEmpty(id) && !knownCardIds.Contains(id))
                .ToList();
            if (missingPlayerCards.Count > 0)
            {
                yield return LoadGameResources(unitIndexers, GenerateCardDict(missingPlayerCards));
            }
            
            _enemyCardData = enemyCardData;
            _unusedCards.AddRange(playerCards);
            // gameHID.cardCounter = _unusedCards.Count;
            GameHud.SetCardCounter(_unusedCards.Count);
            _allCards.AddRange(_unusedCards);
            
            //init card for enemy
            _unusedCards2.AddRange(GenerateCards(_enemyCardData, true));
            _allCards2.AddRange(_unusedCards2);
        }

        [Obsolete]
        private IEnumerator InitTowerCampaignFirstCommandPhase()
        {
            PreShowAllies();

            CleanUpDraggingUnitCircle();
            LockUnitCircle();
            yield return SetPhase(GamePhases.InitPhase);


            StartCoroutine(ShowAllies());
            yield return ShowEnemies();

            ValidateCellBeforeFirstCommandPhase();

            var randomCell = InitRandomCell();
            yield return ProcessInitRandomCell(randomCell);

            //generate chat script for campaign
            if (Mode is GameMode.Campaign) yield return ShowCampaignChat(false);

            yield return StartCommandPhase(true);
        }

        [Obsolete]
        private IEnumerator StartActionPhaseTowerCampaign()
        {
            _isEndTurnClicked = true;
            // gameHID.EndTurn();
            SetGameState(GameState.ActionPhase);
            CleanUpBeforeActionPhase();

            var waited = 0f;
            while (!_isOpponentReady && waited < 3f)
            {
                yield return Helper.Delay(0.25f);
                waited += 0.25f;
            }
            if (!_isOpponentReady)
            {
                yield return ProcessTowerCampaignPostCommandPhase();
            }

            yield return ValidateCardPlaced();
            StartCoroutine(ProcessActionPhase());

            _isEndTurnClicked = false;
            _gamePlacedCard.Clear();
        }

        [Obsolete]
        private IEnumerator ProcessTowerCampaignPostCommandPhase()
        {
            yield return AutoPlaceCards(true, true);
            _isOpponentReady = true;
        }
    }
}