using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using DG.Tweening;
using UnityEngine;

namespace Game
{
    public partial

    class Game01 : MonoBehaviour
    {
        public Dictionary<string, object> _currentGameBattleUnits;
        private bool _isShakingCamera = false;
        private GameEndScene _prewarmedGameEndScene;
        private bool _hasPrewarmedGameEndScene;

        public void PrewarmGameEndScene()
        {
            GameOverlay?.PrewarmEndPhaseSpines();
            if (_hasPrewarmedGameEndScene || _prewarmedGameEndScene != null || ActiveGameEndScene != null || gameEndScene == null) return;
            if (Mode == GameMode.Playback || Mode == GameMode.Tutorial) return;

            _hasPrewarmedGameEndScene = true;
            var obj = Instantiate(gameEndScene.gameObject, Vector3.zero, Quaternion.identity);
            obj.SetActive(false);
            _prewarmedGameEndScene = obj.GetComponent<GameEndScene>();
        }


        /// <summary>
        /// Bắt đầu giai đoạn tấn công theo lượt của unit/spirit
        /// </summary>
        private IEnumerator StartBattleActions()
        {

            var sortUnitDic = new Dictionary<int, List<BattleUnit>>();
            foreach (var item in units)
            {
                if (item.IsDead) continue;
                var key = item.LiveData().SPD;
                if (sortUnitDic.ContainsKey(key))
                {
                    var temp = sortUnitDic[key];
                    temp.Add(item);
                    sortUnitDic[key] = temp;
                }
                else
                {
                    var temp = new List<BattleUnit> { item };
                    sortUnitDic[key] = temp;
                }
            }

            var keys = sortUnitDic.Keys.ToList();
            keys.Sort();
            keys.Reverse();

            if (IsGamePaused) yield return CheckGamePaused();

            foreach (var key in keys)
            {
                if (IsGamePaused) yield return CheckGamePaused();

                var temp = sortUnitDic[key];

                while (temp.Count > 0)
                {
                    if (IsGamePaused) yield return CheckGamePaused();

                    var item = temp[Common.random.Next(0, temp.Count)];

                    // print("unit " + item.unitConfig.unitInfo.id + " action...");

                    yield return item.PreDefaultAction();
                    yield return item.DefaultAction();
                 //   yield return item.ValidateEnemyAction();

                    if (CanControlGameFlow && CheckEndGame()) yield break;

                    temp.Remove(item);
                }
            }

            if (IsGamePaused) yield return CheckGamePaused();
            if (CanControlGameFlow && CheckEndGame()) yield break;
            if (IsGamePaused) yield return CheckGamePaused();

            StartCoroutine(StartCommandPhase());
        }

        private IEnumerator TriggerSpiritAction()
        {
            foreach (var item in
                     battleCells.Where(item => item.Spirit is not null))
            {
                if (IsGamePaused) yield return CheckGamePaused();
                yield return item.Spirit.StartPhase();
            }
        }

        private IEnumerator KillSpirits()
        {
            //  Validate and kill spirit if possible
            foreach (var item in battleCells)
            {
                if (item.Spirit == null) continue;
                if (IsGamePaused) yield return CheckGamePaused();
                yield return item.Spirit.EndPhase(() => { LogSpiritAction(item.location, isKilled: true); });
            }
        }


        private bool CheckEndGame(bool forceEndOnClear = false)
        {
            if (IsShowingBoss) return true;

            // win, lose, draw, none
            var result = Helper.config.NOT_END;
            var deadUnitCounter = GetAllyUnits(isDeadOnly: true, includeSubUnits: false).Count();
            var totalUnitCounter = GetAllyUnits(true, true, includeSubUnits: false).Count();
            Logger.Info("CheckEndGame -> Unit", $"{deadUnitCounter} | {totalUnitCounter}");
            if (deadUnitCounter >= totalUnitCounter) result = Helper.config.LOSE;

            var deadEnemyCounter = GetEnemyUnits(isDeadOnly: true, includeSubUnits: false).Count();
            var totalEnemyCounter = GetEnemyUnits(true, true, includeSubUnits: false).Count();
            Logger.Info("CheckEndGame -> Enemy", $"{deadEnemyCounter} | {totalEnemyCounter}");
            if (deadEnemyCounter >= totalEnemyCounter)
            {
                if (result == Helper.config.LOSE) result = Helper.config.DRAW;
                else result = Helper.config.WIN;
            }
            
            // if (IsOverplaying)
            // {
            //     var allyUnitCount = totalUnitCounter - deadUnitCounter;
            //     var enemyUnitCount = totalEnemyCounter - deadEnemyCounter;
            //     if (enemyUnitCount == allyUnitCount) result = Helper.config.DRAW;
            //     else
            //     {
            //         result = allyUnitCount > enemyUnitCount ? Helper.config.WIN : Helper.config.LOSE;
            //     }
            // }

            if (result == Helper.config.NOT_END) return false;
            Logger.NotificationInfo($"Match ended with result = {result} ! Process next");
            // Proceed on clear
            if (result == Helper.config.WIN)
            {
                switch (Mode)
                {
                    case GameMode.WaveDefense:
                    {
                        if (forceEndOnClear)
                        {
                            StartCoroutine(StartNextWave(
                                () => StartCoroutine(StartCommandPhase(skipEndPhase: true))
                            ));
                        }

                        return forceEndOnClear;
                    }
                    case GameMode.Demo:
                    {
                        if (!forceEndOnClear) return false;
                        Logger.Info(HasBoss.ToString());
                        if (!HasBoss) break;
                        Logger.Info(GameBattleType.ToString());
                        if (IsBossBattle) break;

                        GameBattleType = GameBattleType.Boss;
                        StartCoroutine(ShowBoss(new ()
                        {
                            unitId = "M-10",
                            initType = UnitInitType.Default,
                            isEnemy = true,
                        }));
                        return true;
                    }
                    case GameMode.Campaign:
                    {
                        if (!forceEndOnClear) return false;

                        Logger.ConditionalInfo("CheckEndGame -> HasBoss", isTrue: HasBoss);
                        Logger.ConditionalInfo("CheckEndGame -> IsBossBattle", isTrue: IsBossBattle);

                        if (!HasBoss) break;
                        if (IsBossBattle) break;

                        GameBattleType = GameBattleType.Boss;
                        IsShowingBoss = true;
                        StartCoroutine(ShowCampaignBoss());
                        return true;
                    }
                    case GameMode.RogueLike:
                    {
                        if (!forceEndOnClear) return false;
                        Logger.Info(HasBoss.ToString());
                        if (!HasBoss) break;
                        Logger.Info(GameBattleType.ToString());
                        if (IsBossBattle) break;

                        GameBattleType = GameBattleType.Boss;
                        StartCoroutine(ShowBoss(GetRoguelikeBoss()));
                        return true;
                    }
                }
            }
            // Fail immediately if not cleared
            StartCoroutine(ShowEnding(result));
            return true;
        }


        private IEnumerator ShowCampaignBoss()
        {
            yield return CleanUpEnemies();
            LogGamePhase(GamePhases.BossPhase);
            yield return ProcessTryEndActionPhaseBoss();
            var bossId = Common.gameConfig.Campaign?.Boss?.unitInfo?.id;
            if (string.IsNullOrEmpty(bossId))
            {
                IsShowingBoss = false;
                yield break;
            }

            SoundManager.Instance?.SetBgVolumeFade(0, 1.5f);
            SoundManager.Instance?.PlayBgMusic(BgAudios.Boss, true);

            if (Mode != GameMode.Playback)
            {
                yield return Helper.Delay(0.5f);
                StartCoroutine(ShakeCamera());

                yield return Helper.Delay(1.0f);
            }

            // Select spawn location
            var listBossLocations = new List<RSPoint>
            {
                new RSPoint(2, 0),
                // new RSPoint(0, 0),
                new RSPoint(6, 0),
                new RSPoint(3, 0),
                new RSPoint(3, -1)
            };
            var bossCellLocation = new RSPoint(4, 0);

            // Default cell location
            var bossCell = battleCells.FirstOrDefault(x => x.location.Equals(bossCellLocation) && x.IsAvailable);
            // Default cell locations
            if (bossCell == null)
            {
                bossCell = battleCells.FirstOrDefault(x =>
                    listBossLocations.Any(pos => x.location.Equals(pos)) && x.IsAvailable);
            }
            // Default enemy cells locations
            if (bossCell == null)
            {
                bossCell = battleCells.FirstOrDefault(x => x.location.X > 0 && x.IsAvailable);
            }

            var enemies = GetEnemyUnits();
            // Transform enemies cell to cell corresponding to boss's elements 
            var cellInfos = Common.cellInfoData.cells
                .Where(x => x.element == Common.gameConfig.Campaign.Boss.unitInfo.element && x.level != 3)
                .ToList();

            var enemyCells = new List<BattleCell>();
            foreach (var item in enemies)
            {
                var cell = item.CurrentCell;
                cell.Unit = null;
                item.DestroyInGame();
                Destroy(item.gameObject);

                units.Remove(item);

                if (cell.location.Equals(bossCellLocation)) continue;
                if (cell.Info.id != "H-01") continue;

                cell.Transform(cellInfos[Common.random.Next(0, cellInfos.Count)], skipDuplicate: true);
                enemyCells.Add(cell);
                yield return Helper.Delay(0.2f);
            }

            // Reset the cell at boss position to default cell
            bossCell.Transform(Common.cellInfoData.cells.First(x => x.id == "H-01"), skipDuplicate: true);
            yield return Helper.Delay(0.4f);

            //kill spirit if on boss cell
            if (bossCell.Spirit != null)
            {
                yield return bossCell.Spirit.KillSpirit();
            }

            yield return Helper.Delay(0.5f);
            
            var objUc = InitUnitCircle(true, false);
            var objBu = InitBattleUnit(
                new InitUnitData()
                {
                    unitId = bossId,
                    initType = UnitInitType.Campaign,
                    isEnemy = true,
                    powerMultipler = Common.LoadSceneData.initGameData.campaignStageData.increasedPower
                },
                objUc,
                EnemyDefaultClientId
            );
            
            units.Add(objBu);

            ShowUnitOnCell(objBu, bossCell);
            bossCell.ResetPlain();
            
            //validate link watchtower to it made damage boss
            foreach (var cell in battleCells)
            {
                cell.WatchTower?.Validate();
            }

            yield return Helper.Delay(0.5f);

            objBu.TryResetBlockHP();
            yield return PerformBossPreAction(bossCell, enemyCells);
          
            IsShowingBoss = false;
            
            if (Mode == GameMode.Playback)
                // yield return gameHID.ChangePhase(GamePhases.BossPhase);
                yield return SetPhase(GamePhases.BossPhase);
            else
            {

                yield return ShowCampaignChat(true);
                _isShakingCamera = false;
                // yield return gameHID.ChangePhase(GamePhases.BossPhase);
                yield return SetPhase(GamePhases.BossPhase);
                yield return Helper.Delay(0.4f);

                yield return StartCommandPhase(skipEndPhase: true);
            }
        }

        private IEnumerator ProcessTryEndActionPhaseBoss()
        {
            Logger.Info("ProcessTryEndActionPhaseBoss", "Starting phase on cells");
            foreach (var item in battleCells)
            {
                if (IsGamePaused) yield return CheckGamePaused();
                yield return item.EndActionPhase();
            }
            
            // Validate and kill spirits 
            yield return KillSpirits();
            foreach (var item in units)
            {
                item.PostEndActionPhase();
            }
            Logger.Info("ProcessTryEndActionPhaseBoss", "End phase on cells");
        }
        private IEnumerator PerformBossPreAction(BattleCell cell, List<BattleCell> enemyCells)
        {
            var bossData = cell.Unit;
            switch (bossData.UnitConfig.unitInfo.id)
            {
                case "M-12":
                {
                    // Transform all surrounding cells to Water cells
                    // Get surrounding cells
                    var surroundingCells = cell.GetSurroundingCells().FindAll(x => x.IsAvailable);
                    var acceptedTerrainIds = new List<string> { "H-07" };
                    var transformableCellInfos =
                        Common.cellInfoData.cells.Where(x => x.id == acceptedTerrainIds[0]).ToList();

                    foreach (var item in surroundingCells)
                    {
                        if (!item.gameObject.activeSelf) continue;

                        var shouldTransform = !acceptedTerrainIds.Contains(item.Info.id);
                        if (!shouldTransform) continue;
                        var hasEnemyOnCell =
                            enemyCells.FirstOrDefault(enemyCell => enemyCell.location.Equals(item.location)) != null;
                        if (hasEnemyOnCell) continue;

                        item.Transform(transformableCellInfos[Common.random.Next(0, transformableCellInfos.Count)],
                            skipDuplicate: true);
                        yield return Helper.Delay(0.25f);
                    }

                    yield break;
                }
            }
        }

        public IEnumerator Forfeit()
        {
            isGameOver = true;
            IsGamePaused = true;
            
            if (Mode == GameMode.RogueLike)
            {
                foreach (var unit in units.Where(x => !x.isEnemy))
                {
                    unit.LiveHP = 0;
                }
            }
            yield return ShowEnding(Helper.config.LOSE,IsForfeit: true);
        }
 
        /// <summary>
        /// 
        /// </summary>
        /// <param name="result">win, lose</param>
        /// <returns></returns>
        public IEnumerator ShowEnding(string result, bool shoulRelay = true, bool IsForfeit = false)
        {
            if (IsShowingBoss) yield break;
            TogglePause(false);
            IsGamePaused = true;

            GamePhases phase;
            isGameOver = true;
            IsGamePaused = true;



            var victoryTotalSw = System.Diagnostics.Stopwatch.StartNew();
            var endLogMs = 0.0;
            var postChatMs = 0.0;

            switch (Mode)
            {
                case GameMode.WaveDefense:
                {
                    if (CurrentWave > 1) result = Helper.config.WIN;
                    phase = result == Helper.config.WIN
                        ? GamePhases.WaveClearedPhase
                        : GamePhases.DefeatPhase;
                    break;
                }
                default:
                {
                    if(shoulRelay && Mode == GameMode.Host || Mode == GameMode.Client){
                        if(IsForfeit){
                        LogGameForfeit();
                        }else{
                            if(Mode == GameMode.Host){
                        var ownerName = Common.gameConfig.Owner?.name ?? Player1?.name ?? "Player 1";
                        string winName = result == Helper.config.WIN ? ownerName : (Player1?.name == ownerName ? Player2?.name : Player1?.name);
                        LogGameOver(result, winName);
                            }
                        }
                    }

                    
                    if (Mode != GameMode.Watcher && Mode != GameMode.Playback)
                    {
                        var endLogSw = System.Diagnostics.Stopwatch.StartNew();
                        EndLogData();
                        endLogSw.Stop();
                        endLogMs = endLogSw.Elapsed.TotalMilliseconds;
                    }
                    if (Mode == GameMode.Campaign && Common.gameConfig?.Campaign?.PlayingStage?.script?.postBattle != null)
                    {
                        var postChatSw = System.Diagnostics.Stopwatch.StartNew();
                        yield return ShowCampaignPostChat(result == Helper.config.WIN);
                        postChatSw.Stop();
                        postChatMs = postChatSw.Elapsed.TotalMilliseconds;
                    }

                    // TODO: Draw? 🤔
                    phase = result == Helper.config.WIN
                        ? GamePhases.VictoryPhase
                        : GamePhases.DefeatPhase;
                    break;
                }
            }

            // PauseMatch();
            SetGameState(GameState.GameOver);
            var setPhaseSw = System.Diagnostics.Stopwatch.StartNew();
            CurrentPhase = phase;
            SoundManager.Instance?.PlaySfx(phase == GamePhases.CommandPhase
                ? SfxClips.CommandPhase
                : SfxClips.ActionPhase);
            GameOverlay?.SetPhaseEndImmediate(phase, turn: CurrentTurn);
            GameHud?.SetPhaseAction(phase);
            setPhaseSw.Stop();
            var setPhaseMs = setPhaseSw.Elapsed.TotalMilliseconds;

            switch (Mode)
            {
                case GameMode.Playback:
                    Common.LoadScene(GameScenes.BaseScene, shouldCleanUpAddressable:true, forceClearPersistentAddressable:true);
                    yield break;
                case GameMode.Tutorial:
                {
                    battleGuide.gameObject.SetActive(true);
                    battleGuide.NextAction(30);
                    while (true)
                    {
                        if (battleGuide.stepIndex < 31) yield return new WaitForSeconds(0.5f);
                        else break;
                    }

                    //save tutorial config
                    FinishTutorialAndLoadVideoIntro();
                    
                    yield break;
                }
            }

            DebugCommandController.CanCommand = false;
            if (gameEndScene == null && _prewarmedGameEndScene == null) yield break;
            var preEndSceneActiveMs = victoryTotalSw.Elapsed.TotalMilliseconds;
            var activateSw = System.Diagnostics.Stopwatch.StartNew();
            GameEndScene endScene;
            if (_prewarmedGameEndScene != null)
            {
                endScene = _prewarmedGameEndScene;
                _prewarmedGameEndScene = null;
                endScene.gameObject.SetActive(true);
            }
            else
            {
                var obj = Instantiate(gameEndScene.gameObject, new Vector3(0, 0), Quaternion.identity);
                endScene = obj.GetComponent<GameEndScene>();
            }
            ActiveGameEndScene = endScene;
            endScene.game01 = this;
            activateSw.Stop();
            var activateEndSceneMs = activateSw.Elapsed.TotalMilliseconds;

            var assignResultSw = System.Diagnostics.Stopwatch.StartNew();
            endScene.Result = result;
            assignResultSw.Stop();
            victoryTotalSw.Stop();
            Debug.Log($"[VICTORY-TIMING] endLog={endLogMs:F2}ms, postChat={postChatMs:F2}ms, setPhase={setPhaseMs:F2}ms, preEndSceneActive={preEndSceneActiveMs:F2}ms, activateEndScene={activateEndSceneMs:F2}ms, assignResult={assignResultSw.Elapsed.TotalMilliseconds:F2}ms, total={victoryTotalSw.Elapsed.TotalMilliseconds:F2}ms");
        }

        public IEnumerator ShakeCamera(
            float duration = 0,
            float fadeOutDuration = 2f,
            int maxAmplitude = 15,
            bool withStoneRain = true)
        {
            GameObject stoneRain = null;
            if (withStoneRain)
            {
                stoneRain = Common.duplicateObject(sandStoneFallingDownEffect);
                Common.SetSortingLayer(stoneRain, "Popup");
            }

            _isShakingCamera = true;
            if (duration > 0)
            {
                StartCoroutine(Helper.DelayCoroutine(duration, () => { _isShakingCamera = false; }));
            }

            while (_isShakingCamera)
            {
                yield return Common.ShakeCamera(0.25f, maxAmplitude: maxAmplitude);
            }

            if (!withStoneRain) yield break;
            var currentOpacityValue = 1f;
            DOTween.To(() => currentOpacityValue, x => currentOpacityValue = x, 0f, fadeOutDuration)
                .OnUpdate(() => { Common.setObjOpacity(stoneRain, currentOpacityValue); })
                .OnComplete(() => { Destroy(stoneRain); });
        }


        public IEnumerator PlayVideoBattle(
            BattleUnit attackUnit,
            List<BattleUnit> targetUnits,
            int attackIndex,
            RSCheckDamageDie damageData,
            bool animateOnMap = false,
            float delay = 0
        )
        {
            _currentGameBattleUnits = new Dictionary<string, object>
            {
                { "attackUnit", attackUnit },
                { "targetUnits", targetUnits ?? new List<BattleUnit>() }
            };

            yield return processBattleUnit(true);

            var gameBattleObj = Common.duplicateObject(gameBattle.gameObject).GetComponent<GameBattle>();
            gameBattleObj.game01 = this;
         
            gameBattleObj.mapIndex = (int)GameTheme.CurrentMap;
            BattleUnit leftUnit, rightUnit = null;
            if (targetUnits != null && targetUnits.Count > 0)
            {
                leftUnit = attackUnit.isEnemy ? targetUnits[0] : attackUnit;
                rightUnit = !attackUnit.isEnemy ? targetUnits[0] : attackUnit;
            }
            else
            {
                leftUnit = attackUnit.isEnemy ? null : attackUnit;
                rightUnit = !attackUnit.isEnemy ? null : attackUnit;
            }

            var isLeftAttack = leftUnit == attackUnit;

            
            yield return gameBattleObj.InitBattle(leftUnit, rightUnit, isLeftAttack, attackIndex, damageData,BattleCamera: BattleCamera);
            
            yield return gameBattleObj.StartBattle();
            if(attackIndex>0)attackUnit.CleanUpSkillFx(); //chỉ những đòn tấn công skill123 mới clean đi fx
            
        }

        //========================================

        public void PostVideoBattle()
        {
            if (GameConfig.ShouldSkipVisual) return;
            
            StartCoroutine(processBattleUnit(false));
        }

        public void PreVideoBattle()
        {
            if (GameConfig.ShouldSkipVisual) return;
            
            StartCoroutine(processBattleUnit(true));
        }
        public IEnumerator processBattleUnit(bool isStart)
        {
            if (_currentGameBattleUnits.ContainsKey("attackUnit"))
            {
                var attackUnit = (BattleUnit)_currentGameBattleUnits["attackUnit"];
                attackUnit.ToggleForAction(true, isStart);
            }

            if (_currentGameBattleUnits.ContainsKey("targetUnits"))
            {
                var targetUnits = (List<BattleUnit>)_currentGameBattleUnits["targetUnits"];

                if (isStart) yield return Helper.Delay(0.15f);

                foreach (var item in targetUnits)
                {
                    if (item.IsDead) continue;
                    item.ToggleForAction(false, isStart);
                }
            }

            if (isStart) yield return Helper.Delay(0.5f);
        }

    }

}