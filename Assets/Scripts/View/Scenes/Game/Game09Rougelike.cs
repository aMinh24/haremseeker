using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Game.Constants;
using Game.Rougelike.Constants;
using Game.Rougelike.Entities;
using Game.Rougelike.Subscenes;
using Mobile.UI.Roguelike.Subscenes;
using NaughtyAttributes;
using Newtonsoft.Json;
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
        [Header("[ROUGELIKE] Post game sub-scenes")] [SerializeField]
        private Mobile_RoguelikeRelicRewardSelector _relicRewardSubscene;

        [SerializeField] private Mobile_RoguelikeRuneRewardSelector _runeRewardSubscene;
        [SerializeField] private Mobile_RoguelikeSummary _summarySubscene;

        [Header("[DEBUG] Roguelike")] [SerializeField, ReadOnly]
        public int RougelikeTotalTurn = 0;

        [SerializeField, ReadOnly] private List<string> _endGameRoguelikeRewardTypes = new List<string>();

        private IEnumerator InitRougelikeMap()
        {
            yield return GameTheme.Set(InGameMap.Dungeon);
        }

        private static List<UnitInitData> GetRougelikeDemoUnits()
        {
            var unitsData = new List<UnitConfig>()
                {
                    Common.gameConfig.Units.First(x => x.unitInfo.id == "U-69"),
                    Common.gameConfig.Units.First(x => x.unitInfo.id == "U-01"),
                    Common.gameConfig.Units.First(x => x.unitInfo.id == "U-03"),
                }
                .Select(u => new UnitInitData()
                {
                    id = u.unitInfo.id,
                    config = u
                })
                .ToList();
            return unitsData;
        }

        private static Dictionary<string, float> GetRougelikeDemoUnitHps()
        {
            return new Dictionary<string, float>
            {
                { "U-69", 0.5f },
                { "U-01", 0.5f },
                { "U-03", 0.5f },
            };
        }

        private static List<string> GetRougelikeDemoRunes()
        {
            return new List<string>();
        }

        private static List<string> GetRougelikeDemoEnemyRunes()
        {
            return new List<string>();
        }

        private static List<UnitInitData> GetRougelikeDemoEnemies()
        {
            var enemiesData = Common.GetSampleFromList(
                    Common.gameConfig.Units.FindAll(u => u.unitInfo.id.StartsWith("M-") && !u.unitInfo.isBoss),
                    3,
                    true)
                .Select(u => new UnitInitData()
                {
                    id = u.unitInfo.id,
                    config = u
                })
                .ToList();
            enemiesData.Add(GetRougelikeDemoBoss());
            return enemiesData;
        }

        private static UnitInitData GetRougelikeDemoBoss()
        {
            var config = Common.gameConfig.Units.First(u => u.unitInfo.isBoss);
            return new UnitInitData()
            {
                config = config,
                id = config.unitInfo.id
            };
        }

        private IEnumerator InitRougelikeGame()
        {
            RougelikeTotalTurn = Common.gameConfig?.Rougelike?.PlayerData?.turnPassed ?? 0;
            SetStackCounters(Common.gameConfig?.Rougelike?.GetAutoIncreasableStacks() ?? new Dictionary<string, int>());

            _prioritizedCardIds.AddRange(Common.LoadSceneData?.initGameData?.prioritizedCardIds ?? new List<string>());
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
            GameHud.OnDebugBtnClick = OnHIDCardClick;

            

            //init units
            var unitIndexers = new List<InitUnitData>();
            var data = Common.LoadSceneData?.initGameData?.rougelikeData;
            if (data == null)
            {
                data = new RSInitRougelikeData()
                {
                    myUnits = GetRougelikeDemoUnits(),
                    enemyUnits = GetRougelikeDemoEnemies(),
                    myRuneIds = GetRougelikeDemoRunes(),
                    enemyRuneIds = GetRougelikeDemoEnemyRunes()
                };
            }

            // Init buffs/debuffs
            ExternalBuffs = data.buffs ?? new List<string>();
            ExternalDebuffs = data.debuffs ?? new List<string>();
            HasBoss = data.boss != null;
            data.myUnits ??= new List<UnitInitData>();
            data.enemyUnits ??= new List<UnitInitData>();
            data.initStatusFxs ??= new List<IngameStatusFxInitData>();
            data.myRuneIds ??= new List<string>();
            data.enemyRuneIds ??= new List<string>();

            // Init unit/unit hp
            var allyUnitsInitData = data.myUnits.Select(info =>
            {
                Logger.Info(JsonConvert.SerializeObject(info));
                var finalHpPercentage = info.currentHpPercentage;
                if (info.customHp != null) finalHpPercentage = info.customHp.Value * 1f / info.config.unitInfo.hp;

                return new InitUnitData()
                {
                    unitId = info.config.unitInfo.id,
                    unitConfig = info.config,
                    initType = UnitInitType.Roguelike,
                    customStorage =
                        new PublicStorage() { unitLiveStats = new List<UnitLiveStat>() { info.customSpec } },
                    isEnemy = false,
                    increasedAtkMultipler = info.atkMultiplier - 1,
                    increasedSpdMultiplier = info.spdMultiplier - 1,
                    increasedMaxHpMultipler = info.maxHpMultipler - 1,
                    customHpPercentage = finalHpPercentage
                };

            }).ToList();

            for (var i = 0; i < allyUnitsInitData.Count(); i++)
            {
                Logger.Info($"Queued statuses for {allyUnitsInitData[i].unitId}",
                    JsonConvert.SerializeObject(data.initStatusFxs));
                foreach (var statusData in data.initStatusFxs)
                {
                    if (!statusData.applyOnAlly) continue;
                    print(
                        $">>> add unit {allyUnitsInitData[i].unitId} status {statusData.statusFx} {statusData.turn} {statusData.value}");
                    allyUnitsInitData[i].initStatusFxs.ForceAdd(statusData.statusFx, new RSBattleUnitApplyingStatus()
                    {
                        turn = statusData.turn,
                        value = statusData.value
                    }, true);
                }
            }

            var enemyUnitsInitData = data.enemyUnits
                .Select(info =>
                {
                    Logger.Info(JsonConvert.SerializeObject(info));
                    var finalHpPercentage = info.currentHpPercentage;
                    if (info.customHp != null) finalHpPercentage = info.customHp.Value * 1f / info.config.unitInfo.hp;

                    return new InitUnitData()
                    {
                        unitConfig = info.config,
                        unitId = info.config.unitInfo.id,
                        initType = UnitInitType.Roguelike,
                        isEnemy = true,
                        increasedAtkMultipler = info.atkMultiplier - 1,
                        increasedSpdMultiplier = info.spdMultiplier - 1,
                        increasedMaxHpMultipler = info.maxHpMultipler - 1,
                        customHpPercentage = finalHpPercentage
                    };
                }).ToList();


            for (var i = 0; i < enemyUnitsInitData.Count(); i++)
            {
                foreach (var statusData in data.initStatusFxs)
                {
                    if (statusData.applyOnAlly) continue;
                    enemyUnitsInitData[i].initStatusFxs.ForceAdd(statusData.statusFx, new RSBattleUnitApplyingStatus()
                    {
                        turn = statusData.turn,
                        value = statusData.value
                    }, true);
                }
            }

            unitIndexers.AddRange(allyUnitsInitData);
            unitIndexers.AddRange(enemyUnitsInitData);
            
            var initCards = new List<Dictionary<string, string>>();
            initCards.AddRange(GenerateCardDict(data.myRuneIds));
            initCards.AddRange(GenerateCardDict(data.enemyRuneIds));

            yield return LoadGameResources(unitIndexers, initCards);
            
            //init game cells
            _battleCellData = GetCellInitDatas();
            InitCells(_battleCellData);
            
            InitUnits(unitIndexers);

            // Init runes
            InitRougelikeCards(data.myRuneIds, _unusedCards);
            // gameHID.cardCounter = _unusedCards.Count;
            GameHud.SetCardCounter(_unusedCards.Count);
            _allCards.Clear();
            _allCards.AddRange(_unusedCards);


            InitRougelikeCards(data.enemyRuneIds, _unusedCards2, true);
            _allCards2.Clear();
            _allCards2.AddRange(_unusedCards2);
        }

        private void InitRougelikeCards(
            List<string> cards,
            List<BattleCard> pool,
            bool isEnemyCards = false)
        {
            Logger.Info("Init cards (before)", $"{cards.Count} | {pool.Count}");
            var cardData = GenerateCardDict(cards);
            if (isEnemyCards) _enemyCardData = cardData;
            pool.AddRange(GenerateCards(cardData, isEnemyCards));
            Logger.Info("Init cards (after)", $"{cards.Count} | {pool.Count}");

        }

        private IEnumerator ProcessRougelikePostCommandPhase()
        {
            yield return AutoPlaceCards(true, true);
            _isOpponentReady = true;
        }

        private IEnumerator InitRougelikeFirstCommandPhase()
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

        private IEnumerator ProcessRougelikePreActionPhase()
        {
            RougelikeTotalTurn++;
            yield return TriggerBuffAction(RougelikeRelics.BenedictionGrail);
            yield return TriggerBuffAction(RougelikeRelics.InvincibleGauntlet);
            yield return TriggerBuffAction(RougelikeRelics.BlightTome);
            yield return TriggerBuffAction(RougelikeRelics.DarkStar);
            yield return TriggerBuffAction(RougelikeRelics.CelestialHorn);
            yield return TriggerBuffAction(RougelikeRelics.HolyRoot);
            yield return TriggerBuffAction(RougelikeRelics.TitanicStaff);
            yield break;
        }

        private IEnumerator ProcessRougelikePostActionPhase()
        {
            yield break;
        }

        private IEnumerator StartRougelikeActionPhase()
        {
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
                yield return Helper.Delay(0.25f);
            }

            yield return ValidateCardPlaced();
            StartCoroutine(ProcessActionPhase());

            _isEndTurnClicked = false;
            _gamePlacedCard.Clear();
        }

        private InitUnitData GetRoguelikeBoss()
        {
            var bossInfo =
                Common.LoadSceneData?.initGameData?.rougelikeData?.boss;
            if (IsTesting && bossInfo == null)
            {
                bossInfo = GetRougelikeDemoBoss();
            }

            if (bossInfo == null)
            {
                Logger.Error( "Roguelike Boss info is null");
                return null;
            }

            var finalHpPercentage = bossInfo.currentHpPercentage;
            if (bossInfo.customHp != null)
                finalHpPercentage = bossInfo.customHp.Value * 1f / bossInfo.config.unitInfo.hp;
            return new()
            {
                unitConfig = bossInfo.config,
                unitId = bossInfo.config.unitInfo.id,
                initType = UnitInitType.Roguelike,
                isEnemy = true,
                increasedAtkMultipler = bossInfo.atkMultiplier - 1,
                increasedSpdMultiplier = bossInfo.spdMultiplier - 1,
                increasedMaxHpMultipler = bossInfo.maxHpMultipler - 1,
                customHpPercentage = finalHpPercentage
            };
        }

        public async Task<Dictionary<RewardType, List<string>>> GetRoguelikeRewards(
            bool isBossBattle = false)
        {
            var rewards = new Dictionary<RewardType, List<string>>() { };
            var rewardIds = new List<string>() { "relic", "rune", "obol" };
            if (!isBossBattle)
            {
                // Kiểm tra phần thưởng: có 50% khả năng thưởng Rune, và 50% thưởng Common Relic.
                // Chỉ có thể là 1 trong 2 loại phần thưởng này.
                // Không có trường hợp có cả hai và không có trường hợp không có cái nào.
                // 2024/02/28 Thay vì thưởng Obol + Rune/Relic khi chiến thắng, thì giờ sẽ chỉ thưởng ngẫu nhiên 1 trong 3 hạng mục Obol/Rune/Relic.
                rewardIds = Common.GetSampleFromList(rewardIds, 1);
            }

            if (rewardIds.Contains("obol") && Common.gameConfig?.Rougelike != null)
            {
                await Common.gameConfig.Rougelike.GetMatchRewards(isBossBattle);
                rewards = new Dictionary<RewardType, List<string>>()
                {
                    { RewardType.Obol, new List<string>() { "obol" } }
                };
            }

            _endGameRoguelikeRewardTypes = rewardIds;
            Logger.Info("Roguelike rewards received", JsonConvert.SerializeObject(_endGameRoguelikeRewardTypes));

            return rewards;
        }

        public IEnumerator ProcessRougelikePostGame(
            bool isVictory,
            bool isBossBattle = false,
            GameEndScene endScene = null)
        {

            Logger.Info("ProcessRougelikePostGame", JsonConvert.SerializeObject(_endGameRoguelikeRewardTypes));
            // Show summary on run ended
            if (Common.gameConfig?.Rougelike != null && Common.gameConfig.Rougelike.RunEnded)
            {
                if (endScene != null) endScene.gameObject.SetActive(false);
                if (_summarySubscene != null)
                {
                    Instantiate(_summarySubscene, new Vector3(0, 0), Quaternion.identity);
                }
                yield break;
            }

            if (isVictory && Common.gameConfig?.Rougelike != null)
            {
                var hasRewardSelected = false;
                foreach (var rewardId in _endGameRoguelikeRewardTypes)
                {
                    switch (rewardId)
                    {
                        case "relic":
                        {
                            if (_relicRewardSubscene == null) break;
                            Logger.Info("Select relic rewards");
                            // Select relic reward
                            var relicRewardSubscene = Instantiate(_relicRewardSubscene, new Vector3(0, 0),
                                Quaternion.identity);
                            relicRewardSubscene.OnClaimed = () => { hasRewardSelected = true; };
                            var task = Common.gameConfig.Rougelike.GetAfterMatchRelicRewards(isBossBattle);
                            yield return new WaitUntil(() => task.IsCompleted);

                            if (task.IsFaulted || task.Result == null || !task.Result.Any())
                            {
                                Destroy(relicRewardSubscene.gameObject);
                                break;
                            }

                            relicRewardSubscene.ShowAvailableRelicRewards(task.Result);

                            yield return new WaitUntil(() => hasRewardSelected);

                            // Reset flag
                            if (relicRewardSubscene != null) Destroy(relicRewardSubscene.gameObject);
                            hasRewardSelected = false;
                            break;
                        }
                        case "rune":
                        {
                            if (_runeRewardSubscene == null) break;
                            Logger.Info("Select rune rewards");

                            var runeRewardSubscene = Instantiate(_runeRewardSubscene, new Vector3(0, 0),
                                Quaternion.identity);
                            runeRewardSubscene.OnClaimed = () => { hasRewardSelected = true; };
                            var task = Common.gameConfig.Rougelike.GetAfterMatchRuneRewards(isBossBattle);
                            yield return new WaitUntil(() => task.IsCompleted);

                            if (task.IsFaulted || task.Result == null || !task.Result.Any())
                            {
                                Destroy(runeRewardSubscene.gameObject);
                                break;
                            }

                            runeRewardSubscene.ShowAvailableRuneRewards(task.Result);
                            yield return new WaitUntil(() => hasRewardSelected);
                            if (runeRewardSubscene != null) Destroy(runeRewardSubscene.gameObject);
                            hasRewardSelected = false;
                            break;
                        }
                    }

                    Logger.Info("rewardId -> done");
                }
            }

            // Return to map
            Common.LoadScene(GameScenes.Mobile_RoguelikeMapScene, shouldCleanUpAddressable:true, forceClearPersistentAddressable:true);
            yield return null;
        }

    }
}