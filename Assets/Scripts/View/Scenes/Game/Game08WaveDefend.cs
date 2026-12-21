using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Constants;
using Newtonsoft.Json;
using UnityEngine;
using Game.WaveDefense.Entities;
using NaughtyAttributes;
using UnityEngine.Serialization;
using Resources = UnityEngine.Resources;

/// <summary>
/// Logics for Wave-defense-mode gameplay
/// </summary>
namespace Game
{
    public partial

    class Game01 : MonoBehaviour
    {
        [Header("[DEBUG] Wave defense")] [SerializeField, ReadOnly]
        public int CurrentWave = 0;

        [SerializeField, ReadOnly] public int WaveDefenseTotalTurn = 0;

        public string DefaultEnemyWaveDefendClientId => $"Wave{CurrentWave}_Enemy";
        private readonly List<CardInfo> _currentCardPool = new List<CardInfo>();
        private readonly List<CardInfo> _currentEnemyCardPool = new List<CardInfo>();

        public static List<UnitConfig> GetWaveDefenseDemoUnits()
        {
            var allUnits = Common.gameConfig?.Units ?? new List<UnitConfig>();
            var picks = new List<UnitConfig>();
            foreach (var id in new[] { "U-69", "U-01", "U-03" })
            {
                var found = allUnits.FirstOrDefault(x => x?.unitInfo?.id == id);
                if (found != null) picks.Add(found);
            }
            if (picks.Count < 3)
            {
                foreach (var u in allUnits.Where(x => x?.unitInfo != null && !picks.Contains(x)))
                {
                    picks.Add(u);
                    if (picks.Count >= 3) break;
                }
            }
            return picks;
        }

        private IEnumerator InitWaveDefenseMap()
        {
            yield return GameTheme.Set(InGameMap.Dungeon);
        }

        public IEnumerator StartNextWave(Action onFailed = null, bool force = false)
        {
            if (GetEnemyUnits(isAliveOnly: true, includeSubUnits: false).Any() && !force)
            {
                Logger.InvalidInfo("Start next wave", "FAILED!");
                onFailed?.Invoke();
                yield break;
            }
            else
            {
                Stack<BattleUnit> unitAltarStack = new Stack<BattleUnit>();
                foreach (var altar in units)
                {
                    if (altar.IsSubUnit)
                    {
                        unitAltarStack.Push(altar);
                    }
                }
                while(unitAltarStack.Count > 0)
                {
                    BattleUnit unit = unitAltarStack.Pop();
                    //units.Remove(unit);
                    yield return unit.EndActionPhase();
                }
                // End action phase
                foreach (var unit in units)
                {
                    unit.PostEndActionPhase();
                    yield return unit.EndActionPhase();
                }
                foreach (var item in battleCells)
                {
                    yield return item.EndActionPhase();
                }
               
                // Clean up all spawned objects
                // Clean up all spirits
                foreach (var cell in battleCells.FindAll(x =>
                             x.HasSpawnedObject || x.Spirit || (x.HasValidUnit && x.Unit.IsSubUnit)))
                {
                    if (cell.HasSpawnedObject)
                    {
                        yield return cell.TryDestroySpawnedObject(force: true);

                    }
                    else if (cell.Spirit != null)
                    {
                        StartCoroutine(cell.Spirit.EndPhase(force: true));
                        yield return Helper.Delay(0.2f);
                    }
                    else if (cell.Unit != null)
                    {
                        yield return cell.Unit.ForceDie();
                    }
                }

                yield return CleanUpEnemies();

                AddWave();

                WaveDefenseTotalTurn += CurrentTurn;
                CurrentTurn = 0;
                // Khi Wave mới bắt đầu, các Unit đối thủ sẽ được spawn vào các ô ngẫu nhiên bên phần sân đối thủ.
                // Đồng thời, có tối đa 6 ô Địa hình ở các vị trí ngẫu nhiên bên sân đối thủ sẽ được thay đổi sang các Địa hình ngẫu nhiên khác.
                // Các ô này đã bao gồm tối đa 3 ô mà các Unit đối thủ ở Wave trước đã đứng).
                Logger.NotificationInfo("Next wave", "Init");
                yield return Helper.Delay(1f);


                var hasBoss = false;
                // Spawn units
                yield return SpawnWaveDefenseEnemies(() => { hasBoss = true; });

                // Transform (max) 6 cells on enemy side
                const int MAX_CELL_COUNT = 6;
                var availableEnemyCells = GetEnemyCells(isAvailableOnly: true);
                var selectedCells = availableEnemyCells != null
                    ? Common.GetSampleFromList(availableEnemyCells, MAX_CELL_COUNT)
                    : new List<BattleCell>();
                foreach (var c in selectedCells)
                {
                    var availableElementals = Enum.GetValues(typeof(ElementType)).Cast<ElementType>()
                        .ToList()
                        .FindAll(x => x != ElementType.None && x != c.Element);
                    if (availableElementals.Count == 0) continue;
                    c.Transform(Common.GetSampleFromList(availableElementals, 1).First());
                    yield return Helper.Delay(0.2f);
                }

                yield return ShowWaveIntro();

                if (HasExternalBuff(WaveDefenseBuff.TriggerAllUnit15P_HpEachWave))
                {
                    var availableUnits = GetAllyUnits(true);
                    for (var i = 0; i < availableUnits.Count(); i++)
                    {
                        StartCoroutine(TriggerBuffAction(WaveDefenseBuff.TriggerAllUnit15P_HpEachWave,
                            availableUnits[i]));
                        yield return Helper.Delay(0.2f);
                    }

                }

                if (hasBoss)
                    // yield return gameHID.ChangePhase(GamePhases.BossPhase);
                    yield return SetPhase(GamePhases.BossPhase);
                yield return StartCommandPhase(skipEndPhase: true);
            }
        }

        private void AddWave(int step = 1)
        {
            if (step <= 0) return;
            SetWave(CurrentWave + 1);
        }

        public void SetWave(int wave = -1)
        {
            if (wave == -1) return;
            CurrentWave = wave;
            GameHud.SetWave();
        }

        private IEnumerator InitWaveDefenseFirstCommandPhase()
        {
            SetWave(1);
            GameHud.ToggleWaveDefenseCounter(true);

            PreShowAllies();

            CleanUpDraggingUnitCircle();
            LockUnitCircle();
            yield return SetPhase(GamePhases.InitPhase);


            InitUnits(GenerateWaveDefenseEnemies());

            StartCoroutine(ShowAllies());
            yield return ShowEnemies();

            ValidateCellBeforeFirstCommandPhase();

            var randomCell = InitRandomCell();
            yield return ProcessInitRandomCell(randomCell);
            yield return ShowWaveIntro();

            yield return StartCommandPhase(false, true);
        }

        private IEnumerator ClearCachedAssets()
        {
            var handler = Resources.UnloadUnusedAssets();
            GC.Collect();
            yield return handler;
            yield return null;
        }

        private IEnumerator ShowWaveIntro()
        {
            ActionLogger.Info($"Wave {CurrentWave}");
            // yield return ShowInfoText($"Wave {CurrentWave}");
            yield return null;
        }

        // public IEnumerator ShowInfoText(string text)
        // {
        //     yield return gameHID.ToggleBackdrop(true);
        //     gameHID.debugPhaseText.gameObject.SetActive(true);
        //     gameHID.debugPhaseText.text = text;
        //
        //     yield return ClearCachedAssets();
        //
        //     yield return Helper.Delay(1f);
        //     yield return gameHID.ToggleBackdrop(false);
        //     gameHID.debugPhaseText.gameObject.SetActive(false);
        // }

        private IEnumerator ProcessWaveDefensePostCommandPhase()
        {
            yield return AutoPlaceCards(true, true);
            _isOpponentReady = true;
        }

        private IEnumerator ProcessWaveDefensePreCommandPhase()
        {
            // Mỗi lượt, người chơi sẽ nhận được 04 Rune được generate ngẫu nhiên từ hệ thống.
            yield return SpawnWaveDefenseRunes();
        }

        private IEnumerator StartWaveDefenseActionPhase()
        {
            // TEST(@tung)  
            // if (IsTesting || Application.isEditor)
            // {
            //     LowAllRealEnemyHp();
            //     FillAllAlliesHP();
            // }

            _isEndTurnClicked = true;
            // GameHud.EndTurn();
            SetGameState(GameState.ActionPhase);
            CleanUpBeforeActionPhase();

            var waited = 0f;
            while (!_isOpponentReady && waited < 3f)
            {
                yield return Helper.Delay(0.1f);
                waited += 0.1f;
            }
            if (!_isOpponentReady)
            {
                yield return ProcessWaveDefensePostCommandPhase();
            }

            yield return ValidateCardPlaced();
            StartCoroutine(ProcessActionPhase());

            _isEndTurnClicked = false;
            _gamePlacedCard.Clear();
        }

        private IEnumerator InitWaveDefenseGame()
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
            if (GameHud != null)
            {
                GameHud.OnActionBtnClick = TryEndAction;
                GameHud.OnDebugBtnClick = OnHIDCardClick;
            }

            //init units
            var unitIndexers = new List<InitUnitData>();
            var waveDefendData = Common.LoadSceneData?.initGameData?.waveDefenseData;
            if (waveDefendData == null)
            {
                var fallbackUnits = (Common.gameConfig?.AccountUnits != null && Common.gameConfig.AccountUnits.Count >= 3)
                    ? Common.gameConfig.AccountUnits.Take(3).ToList()
                    : GetWaveDefenseDemoUnits();
                waveDefendData = new RSInitWaveDefenseData()
                {
                    myUnits = fallbackUnits,
                    buffs = new List<string>(),
                    debuffs = new List<string>()
                };
            }

            ExternalBuffs = waveDefendData.buffs ?? new List<string>();
            ExternalDebuffs = waveDefendData.debuffs ?? new List<string>();
            var myUnits = (waveDefendData.myUnits != null && waveDefendData.myUnits.Count > 0)
                ? waveDefendData.myUnits
                : GetWaveDefenseDemoUnits();
            unitIndexers.AddRange(myUnits.Where(x => x?.unitInfo != null).Select(x =>
                new InitUnitData()
                {
                    unitId = x.unitInfo.id,
                    unitConfig = x,
                    initType = UnitInitType.WaveDefense,
                    isEnemy = false,
                    increasedAtkMultipler = GetBuffFloatValue(WaveDefenseBuff.AddFireUnit30P_ATK, x),
                    increasedMaxHpMultipler = GetBuffFloatValue(WaveDefenseBuff.AddWaterUnit30P_MaxHp, x),
                    increasedSpdMultiplier = GetBuffFloatValue(WaveDefenseBuff.AddWindUnit30P_Spd, x)
                }));
            
            yield return LoadGameResources(unitIndexers, new List<Dictionary<string, string>>());
            
            //init game cells
            _battleCellData = GetCellInitDatas();
            InitCells(_battleCellData);

            InitUnits(unitIndexers);
            // TODO (@tung): Tracking
        }

        private IEnumerator SpawnWaveDefenseRunes(bool shouldShowCard = true)
        {
            
            
            var enemiesData = GetWaveDefenseEnemyGenerateData();
            GenerateWaveDefenseRunes();
            
            var initCards = new List<Dictionary<string, string>>();
            var playerCardList = _unusedCards.Select(x => $"{x.cardId}").ToList();
            initCards.AddRange(GenerateCardDict(playerCardList));
            
            if (enemiesData.canUseCard)
            {
                GenerateWaveDefenseEnemyRunes();
                
                var enemyCardList = _unusedCards2.Select(x => $"{x.cardId}").ToList();
                initCards.AddRange(GenerateCardDict(enemyCardList));
            }

            var unitIndexers = units.Select(x => new InitUnitData() { unitId = x.UnitConfig.unitInfo.id }).ToList();
            yield return LoadGameResources(unitIndexers, initCards);

            if (!shouldShowCard) yield break;
            
            StartCoroutine(ShowCards());
        }

        private IEnumerator SpawnWaveDefenseEnemies(Action onBossSpawned = null)
        {
            var unitsInitData = GenerateWaveDefenseEnemies();
            yield return LoadGameResources(unitsInitData, new List<Dictionary<string, string>>());

            if (unitsInitData.Any(u => u.unitConfig.unitInfo.isBoss)) onBossSpawned?.Invoke();

            InitUnits(unitsInitData);
            yield return ShowEnemies();
        }

        private void GenerateWaveDefenseEnemyRunes()
        {
            CleanUpShowingCards(false);
            if (_currentEnemyCardPool.Count <= GameConfig.MAX_WAVE_DEFENSE_CARD_PER_WAVE)
                _currentEnemyCardPool.AddRange(
                    Common.genCardList(DefaultEnemyWaveDefendClientId, GameConfig.MAX_WAVE_DEFENSE_CARD_POOL_COUNT,
                        excludedUnitShardIds: new List<string>() { "UC-42", "UC-05", "UC-07", "UC-09", "UC-52" },
                        excludedTerrainShardIds: new List<string>()
                            { "HC-24", "HC-64", "HC-65", "HC-66", "HC-67", "HC-10" }
                    ));

            // Get 4 random from any direction
            var takeCount = Math.Min(GameConfig.MAX_WAVE_DEFENSE_CARD_PER_WAVE, _currentEnemyCardPool.Count);
            if (takeCount <= 0) return;
            _enemyCardData = _currentEnemyCardPool
                .GetRange(0, takeCount)
                .Select(card => new Dictionary<string, string>()
                {
                    // { "tid", "HC-64"}, 
                    { "tid", card.terrainShard.id },
                    { "uid", card.unitShard.id },
                    { "id", card.id }
                })
                .ToList();
            _currentEnemyCardPool.RemoveRange(0, takeCount);
            _unusedCards2.AddRange(GenerateCards(_enemyCardData, true));
            _allCards2.Clear();
            _allCards2.AddRange(_unusedCards2);
        }

        /// <summary>
        /// Generate 4 random runes for each turn
        /// </summary>
        private void GenerateWaveDefenseRunes()
        {
            // Clear all current cards (all unused cards at previous session will be
            // added to `_unusedCards`
            // CleanUpShowingCards();


            if (_currentCardPool.Count <= GameConfig.MAX_WAVE_DEFENSE_CARD_PER_WAVE)
                _currentCardPool.AddRange(
                    Common.genCardList(MyDefaultClientId, GameConfig.MAX_WAVE_DEFENSE_CARD_POOL_COUNT,
                        excludedTerrainShardIds: new List<string>() { "HC-10" }));

            var quantity = Math.Min(GameConfig.MAX_WAVE_DEFENSE_CARD_PER_WAVE - _showingCards.Count, _currentCardPool.Count);
            if (quantity < 1) return;

            // Get 4 random from any direction
            var cardData = _currentCardPool
                .GetRange(0, quantity)
                .Select(card => new Dictionary<string, string>()
                {
                    { "tid", card.terrainShard.id },
                    { "uid", card.unitShard.id },
                    { "id", card.id }
                })
                .ToList();
            _currentCardPool.RemoveRange(0, quantity);
            _unusedCards.AddRange(GenerateCards(cardData, false));
            // gameHID.cardCounter = _unusedCards.Count;
            GameHud.SetCardCounter(_unusedCards.Count);

            Logger.Info("Unused cards", _unusedCards.Count.ToString());
            // _allCards.Clear();
            _allCards.AddRange(_unusedCards);
            Logger.Info("Total cards", _allCards.Count.ToString());
        }

        private WaveDefenseEnemyGenerateData GetWaveDefenseEnemyGenerateData()
        {
            if (CurrentWave < 1) throw new Exception("Invalid wave");
            return Common.WaveDefenseEnemyGenerateDatas.FirstOrDefault(item => item.wave == CurrentWave)
                   ?? Common.WaveDefenseEnemyGenerateDatas.FirstOrDefault(item => item.isLast);

        }

        private string GetDifficulty()
        {
            // Wave 1-5: Chỉ dùng enemy từ Pool Easy.
            // Wave 5-10: Chỉ dùng enemy từ Pool Normal.
            // Wave 10+: Chỉ dùng enemy từ Pool Hard.
            if (CurrentWave <= 5) return "easy";
            if (CurrentWave > 5 && CurrentWave <= 10) return "normal";
            return "hard";
        }

        /// <summary>
        /// Generate enemies for corresponding wave
        /// </summary>
        private List<InitUnitData> GenerateWaveDefenseEnemies()
        {
            var rs = new List<InitUnitData>();
            var enemiesData = GetWaveDefenseEnemyGenerateData();
            if (enemiesData == null) throw new Exception("Invalid data");

            Logger.Info("Generating data", JsonConvert.SerializeObject(enemiesData));
            switch (enemiesData.enemiesType)
            {
                case (EnemiesType.Standard):
                {
                    var selectedUnitIds = GameStorage.GetEnemyIdByDifficulty(GetDifficulty(), Common.gameConfig.Units
                        .Where(u => u.unitInfo.isBoss)
                        .Select(u => u.unitInfo.id)
                        .ToList());
                    Logger.Info(JsonConvert.SerializeObject(selectedUnitIds));
                    // Select random 3 normal units
                    const int MAX_GENERATED_COUNT = 3;
                    rs.AddRange(Common.GetSampleFromList(
                            Common.gameConfig.Units.FindAll(
                                x => selectedUnitIds.Contains(x.unitInfo.id)),
                            MAX_GENERATED_COUNT, true)
                        .Select(u => new InitUnitData()
                        {
                            unitConfig = u,
                            isEnemy = true,
                            powerMultipler = enemiesData.powerModifier,
                            increasedAtkMultipler = GetDebuffValue(WaveDefenseDebuff.AddAllEnemy15P_ATK, u, true),
                            increasedSpdMultiplier = GetDebuffValue(WaveDefenseDebuff.AddAllEnemy15P_Spd, u, true),
                            increasedMaxHpMultipler = GetDebuffValue(WaveDefenseDebuff.AddAllEnemy15P_MaxHp, u, true)
                        }));
                    break;
                }
                default:
                {
                    // Select custom unit from list
                    Logger.NotificationInfo("Current enemies id", Common.GetListOfStringInString(enemiesData.unitIds));
                    if (enemiesData.unitIds != null)
                    {
                        enemiesData.unitIds.ForEach(id =>
                        {
                            var u = Common.gameConfig.Units.FirstOrDefault(item => item.unitInfo.id == id);
                            if (u == null)
                            {
                                Logger.InvalidInfo("WaveDefense enemy", $"Missing unit id {id}");
                                return;
                            }
                            rs.Add(new InitUnitData()
                            {
                                unitConfig = u,
                                isEnemy = true,
                                powerMultipler = enemiesData.powerModifier,
                                increasedAtkMultipler = GetDebuffValue(WaveDefenseDebuff.AddAllEnemy15P_ATK, u, true),
                                increasedSpdMultiplier = GetDebuffValue(WaveDefenseDebuff.AddAllEnemy15P_Spd, u, true),
                                increasedMaxHpMultipler = GetDebuffValue(WaveDefenseDebuff.AddAllEnemy15P_MaxHp, u, true)
                            });
                        });
                    }
                    break;
                }
            }

            return rs;
        }
    }
}