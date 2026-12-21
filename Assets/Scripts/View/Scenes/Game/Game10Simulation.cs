using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Components;
using Game.Constants;
using Game.Rougelike.Entities;
using Game.Rougelike.Subscenes;
using NaughtyAttributes;
using Newtonsoft.Json;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Serialization;
using Exception = System.Exception;

/// <summary>
/// Logics for Rougelike-mode gameplay
/// </summary>
namespace Game
{
    public partial

    class Game01 : MonoBehaviour
    {
        private IEnumerator InitSimulationMap()
        {
            yield return GameTheme.Set(InGameMap.Earth1);
        }


        private IEnumerator InitSimulationGame()
        {
            _gamePlacedCard = new List<RSCardVersusData>();
            _queueMessages = new Dictionary<string, RSGameSocketMessage>();
            _usedCards2 = new List<BattleCard>();
            _unusedCards2 = new List<BattleCard>();
            _allCards2 = new List<BattleCard>();
            _showingCards2 = new List<BattleCard>();
            _enemyCardData = new List<Dictionary<string, string>>();

            // gameHID.isReadyButton = true;
            // gameHID.buttonClick = OnHIDClick;
            // gameHID.cardClick = OnHIDCardClick;
            GameHud.OnActionBtnClick = TryEndAction;

            

            //init units
            var unitIndexers = new List<InitUnitData>();
            var data = Common.LoadSceneData?.initGameData?.simulationData;
            if (IsTesting && data == null)
            {
                data = new RSInitSimulationData()
                {
                    player1 = new Challenger() { name = "NoobPlayer1" },
                    player2 = new Challenger() { name = "ChadAssGamer" },
                    player1Units = new List<UnitConfig>()
                        {
                            Common.gameConfig.Units.First(x => x.unitInfo.id == "U-69"),
                            Common.gameConfig.Units.First(x => x.unitInfo.id == "U-01"),
                            Common.gameConfig.Units.First(x => x.unitInfo.id == "U-03"),
                        }
                        .Select(u => new UnitInitData()
                        {
                            id = u.unitInfo.id,
                            config = u,
                        })
                        .ToList(),
                    player2Units = new List<UnitConfig>()
                        {
                            Common.gameConfig.Units.First(x => x.unitInfo.id == "U-56"),
                            Common.gameConfig.Units.First(x => x.unitInfo.id == "U-01"),
                            Common.gameConfig.Units.First(x => x.unitInfo.id == "U-02"),
                        }
                        .Select(u => new UnitInitData()
                        {
                            id = u.unitInfo.id,
                            config = u
                        })
                        .ToList(),
                    player1RuneIds = Common.genCardList("NoobPlayer1", 10).Select(c => c.id).ToList(),
                    player2RuneIds = Common.genCardList("ChadAssGamer", 10).Select(c => c.id).ToList(),
                };
            }

            // Init unit/unit hp
            var allyUnitsInitData = data.player1Units.Select(config =>
            {
                var finalHpPercentage = config.currentHpPercentage;
                if (config.customHp != null) finalHpPercentage = config.customHp.Value * 1f / config.config.unitInfo.hp;

                return new InitUnitData()
                {
                    unitId = config.config.unitInfo.id,
                    unitConfig = config.config,
                    initType = UnitInitType.Simulation,
                    customStorage = new PublicStorage()
                        { unitLiveStats = new List<UnitLiveStat>() { config.customSpec } },
                    isEnemy = false,
                    increasedAtkMultipler = config.atkMultiplier - 1,
                    increasedSpdMultiplier = config.spdMultiplier - 1,
                    increasedMaxHpMultipler = config.maxHpMultipler - 1,
                    customHpPercentage = finalHpPercentage
                };

            }).ToList();

            var enemyUnitsInitData = data.player2Units
                .Where(info => !info.config.unitInfo.isBoss)
                .Select(info =>
                {
                    var finalHpPercentage = info.currentHpPercentage;
                    if (info.customHp != null) finalHpPercentage = info.customHp.Value * 1f / info.config.unitInfo.hp;

                    return new InitUnitData()
                    {
                        unitConfig = info.config,
                        unitId = info.config.unitInfo.id,
                        initType = UnitInitType.Simulation,
                        isEnemy = true,
                        increasedAtkMultipler = info.atkMultiplier - 1,
                        increasedSpdMultiplier = info.spdMultiplier - 1,
                        increasedMaxHpMultipler = info.maxHpMultipler - 1,
                        customHpPercentage = finalHpPercentage
                    };
                }).ToList();


            unitIndexers.AddRange(allyUnitsInitData);
            unitIndexers.AddRange(enemyUnitsInitData);


            var initCards = new List<Dictionary<string, string>>();
            initCards.AddRange(GenerateCardDict(data.player1RuneIds));
            initCards.AddRange(GenerateCardDict(data.player2RuneIds));
            yield return LoadGameResources(unitIndexers, initCards);
            
            
            //init game cells
            _battleCellData = GetCellInitDatas();
            InitCells(_battleCellData);
            
            InitUnits(unitIndexers);

            // Init runes
            InitPlayerCards(data.player1RuneIds, _unusedCards);
            // gameHID.cardCounter = _unusedCards.Count;
            GameHud.SetCardCounter(_unusedCards.Count);
            _allCards.Clear();
            _allCards.AddRange(_unusedCards);

            InitPlayerCards(data.player2RuneIds, _unusedCards2, true);
            _allCards2.Clear();
            _allCards2.AddRange(_unusedCards2);
            
            SoundManager.Instance.SetFxVolume(0);
            SoundManager.Instance.SetBGVolume(0);
        }

        private void InitPlayerCards(
            List<string> cards,
            List<BattleCard> pool,
            bool isEnemyCards = false)
        {
            var cardData = GenerateCardDict(cards);
            if (isEnemyCards) _enemyCardData = cardData;
            pool.AddRange(GenerateCards(cardData, isEnemyCards));
        }

        private IEnumerator InitSimulationFirstCommandPhase()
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
            yield return StartCommandPhase(true, true);
        }

        private IEnumerator StartSimulationActionPhase()
        {
            print("StartSimulationActionPhase");

            // TEST(@tung)  
            // if (IsTesting || Application.isEditor)
            // {
            //     LowAllRealEnemyHp();
            //     FillAllAlliesHP();
            // }

            _isEndTurnClicked = true;
            // gameHID.EndTurn();
            SetGameState(GameState.ActionPhase);
            CleanUpBeforeActionPhase();

            while (!_isOpponentReady)
            {
                yield return new WaitForSeconds(0.25f);
            }

            yield return ValidateCardPlaced();


           StartCoroutine( ProcessActionPhase());

            _isEndTurnClicked = false;

            print($"_gamePlacedCard CLEAR");
            _gamePlacedCard.Clear();
        }

        private IEnumerator ProcessSimulationPostCommandPhase()
        {
            yield return AutoPlaceCards(true, true);

            _isOpponentReady = true;
        }
    }
}