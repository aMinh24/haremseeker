using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Constants;
using NaughtyAttributes;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Serialization;
using HaremSeeker.Contracts;
using Resources = UnityEngine.Resources;

namespace Game
{
    public partial

    class Game01 : MonoBehaviour
    {
        public bool CanTriggerDebugButton => !ServerController.IsDevServer && !Application.isEditor;
        public DebugCommandPopUp DebugCommandController;

        [Header("[DEBUG] Tools")] [Range(0.5f, 2.5f)] [SerializeField]
        private float _speed = 1f;
        public float Speed => _speed;
        public bool IsSettingSpeed => _speed != _oldSpeed;

        private float _oldSpeed = 1f;
        [SerializeField, ReadOnly] public bool IsRunningDebugCommand = false;

        private void InitDebugTools()
        {
            DebugCommandController.OnSubmit += ProcessDebugCommand;
            _oldSpeed = _speed = Time.timeScale;
        }

        private void TryUpdateSpeed()
        {
            if (_speed != _oldSpeed)
            {
                Logger.Info("Speed changed", _speed.ToString());
                Time.timeScale = _speed;
                _oldSpeed = _speed;
            }
        }

        private IEnumerator IE_AutoPlaceCards()
        {
            if(Mode is GameMode.Simulation || Application.isEditor)
            {
                yield return AutoPlaceCards();
            }
            
            GameHud.TryTriggerActionBtn(GamePhases.CommandPhase);
        }

        private void TryAutoPlaceCards()
        {
            if (Common.gameConfig.AutoTest && !_isMeReady && !isGameOver)
            {
                _isMeReady = true;
                switch(CurrentPhase)
                {
                    case GamePhases.CommandPhase:
                        StartCoroutine(IE_AutoPlaceCards());
                        break;
                    case GamePhases.BeforeInitPhase:
                        GameHud.TryTriggerActionBtn(GamePhases.BeforeInitPhase);
                        break;
                }
            }
        }

        public void SetSpeed(float speed)
        {
            _speed = speed;
        }
        
        public void SetAuto(bool isAuto)
        {
            Common.gameConfig.AutoTest = isAuto;
        }

        [Button("[GAME] Pause")]
        private void PauseMatch()
        {
            if (CanTriggerDebugButton && !Application.isEditor) return;
            // gameHID.StopTimer();
            TogglePause(true);
        }

        [Button("[GAME] Pause")]
        private void PauseTimer()
        {
            if (CanTriggerDebugButton && !Application.isEditor) return;
            GameHud.StopTimer();
        }

        [Button("[GAME] Restart")]
        private void RestartMatch()
        {
            if (CanTriggerDebugButton) return;
            Common.LoadScene(GameScenes.Game01, Common.LoadSceneData, shouldCleanUpAddressable:true, forceClearPersistentAddressable:true);
        }

        [Button("[GAME] Win now")]
        private void InstantWin()
        {
          //  if (CanTriggerDebugButton) return;
            if (battleGuide != null)
            {
                Destroy(battleGuide.gameObject);
                battleGuide = null;
            }

            StartCoroutine(ShowEnding(Helper.config.WIN));
        }

        [Button("[GAME] Defeat now")]
        private void InstantFail()
        {
            if (CanTriggerDebugButton) return;
            if (battleGuide != null)
            {
                Destroy(battleGuide.gameObject);
                battleGuide = null;
            }

            units.ForEach(item => { item.LiveHP = 0; });

            StartCoroutine(ShowEnding(Helper.config.WIN));
        }

        [Button]
        private void LeaveMatch()
        {
            if (CanTriggerDebugButton) return;
            NetworkGuard.Default.RecordBlocked("Game01Debug.LeaveMatch", "Online Arena disabled in offline mode");
        }

        [Button]
        private void JoinMatch()
        {
            if (CanTriggerDebugButton) return;
            NetworkGuard.Default.RecordBlocked("Game01Debug.JoinMatch", "Online Arena disabled in offline mode");
        }

        [Button]
        private void NetworkDown()
        {
            if (CanTriggerDebugButton) return;
            isNetworkDown = !isNetworkDown;
            print($"NetworkDown: {isNetworkDown}");
        }

        [Button]

        private void TestAction2()
        {
            print("hello");
            var enemies = units.Where(x => x.isEnemy).ToList();
            foreach (var item in enemies)
            {
                // StartCoroutine(item.Recover(100));
                StartCoroutine(item.ApplyStatusFx(UnitStatusFXs.Immune, -1, null, 1));
            }
            
        }

        [Button]

        private void TriggerHc()
        {
            if (CanTriggerDebugButton) return;
            // var unit = units.Last();
            // unit.test();

            IsGamePaused = true;
            Logger.Info(_actionSteps.Count.ToString());

            // StartCoroutine(processTerrainCard(_actionSteps.First().Key, _actionSteps.First().Value));
            // Logger.Info("Next");
            var spiritCell = battleCells.FirstOrDefault(item => item.Spirit != null);
            if (spiritCell == null)
            {
                StartCoroutine(ProcessTerrainCard(_actionSteps.First().Key, _actionSteps.First().Value));
                return;
            }

            Logger.Info("has spirit cell2");
            Logger.Info(spiritCell.Spirit.name);
            StartCoroutine(spiritCell.Spirit.StartPhase());
        }

        [Button]

        private void TriggerUc()
        {
            if (CanTriggerDebugButton) return;
            // var unit = units.Last();
            // unit.test();

            IsGamePaused = true;
            Logger.Info(_actionSteps.Count.ToString());

            // StartCoroutine(processTerrainCard(_actionSteps.First().Key, _actionSteps.First().Value));
            // Logger.Info("Next");
            var spiritCell = battleCells.FirstOrDefault(item => item.Spirit != null);
            if (spiritCell == null)
            {
                StartCoroutine(ProcessUnitCard(_actionSteps.First().Key, _actionSteps.First().Value));
                return;
            }

            Logger.Info("has spirit cell2");
            Logger.Info(spiritCell.Spirit.name);
            StartCoroutine(spiritCell.Spirit.StartPhase());
        }

        [Button]
        private void LowAllEnemiesHp()
        {
            if (CanTriggerDebugButton) return;
            foreach (var item in GetEnemyUnits(true))
            {
                item.LiveHP = 1;
            }
        }

        [Button]
        private void LowAllAlliesHp()
        {
            if (CanTriggerDebugButton) return;
            foreach (var item in GetAllyUnits(true))
            {
                item.LiveHP = 1;
            }
        }

        [Button]
        private void FillAllAlliesHP()
        {
            if (CanTriggerDebugButton) return;
            foreach (var item in GetAllyUnits(isAliveOnly: true))
            {
                item.LiveHP = item.HP;
            }
        }

        [Button]
        private void LowAllSubUnitHp()
        {
            if (CanTriggerDebugButton) return;
            foreach (var item in GetAllyUnits(true))
            {
                if (!item.IsSubUnit) continue;
                item.LiveHP = 1;
            }
        }

        [Button]
        protected void LowAllRealAlliesHp()
        {
            if (CanTriggerDebugButton) return;
            foreach (var item in GetAllyUnits(true, includeSubUnits: false))
            {
                item.LiveHP = 1;
            }
        }

        [Button]
        private void ForceAnEnemyDie()
        {
            if (CanTriggerDebugButton) return;
            var unit = GetEnemyUnits(true).FirstOrDefault();
            if (unit == null) return;
            unit.LiveHP = 0;
            StartCoroutine(unit.DamageEnd());
        }

        [Button]
        private void LowAllRealEnemyHp()
        {
            if (CanTriggerDebugButton) return;
            foreach (var item in GetEnemyUnits(true, includeSubUnits: false))
            {
                item.LiveHP = 1;
            }
        }

        [Button("[UNIT] Low HP of an ally")]
        private void LowAnAllyHp()
        {
            if (CanTriggerDebugButton) return;
            var unit = GetAllyUnits(true).FirstOrDefault();
            if (unit == null) return;
            unit.LiveHP = 1;
        }

        [Button("[UNIT] Low HP of an enemy")]
        private void LowAnEnemyHp()
        {
            if (CanTriggerDebugButton) return;
            var unit = GetEnemyUnits(true).FirstOrDefault();
            if (unit == null) return;
            unit.LiveHP = 1;
        }

        [Button("[CAMERA] Shake on/off")]
        private void ToggleShake()
        {
            if (CanTriggerDebugButton) return;
            _isShakingCamera = !_isShakingCamera;

            if (!_isShakingCamera) return;
            StartCoroutine(ShakeCamera());
        }

        [Button("[STATUS FX] Confuse all allies")]
        private void ConfuseAll()
        {
            if (CanTriggerDebugButton) return;
            foreach (var u in GetAllyUnits(true))
            {
                StartCoroutine(u.ApplyStatusFx(UnitStatusFXs.Confused, 1, null));
            }
        }

        [Button("[STATUS FX] Confuse all enemies")]
        private void ConfuseAllEnemies()
        {
            foreach (var u in GetEnemyUnits(true))
            {
                StartCoroutine(u.ApplyStatusFx(UnitStatusFXs.Confused, 1, null));
            }
        }

        [Button("[STATUS FX] Stagger all allies")]
        private void StaggerAll()
        {
            foreach (var u in GetAllyUnits(true))
            {
                StartCoroutine(u.ApplyStatusFx(UnitStatusFXs.Staggered, 1, null));
            }
        }

        [Button("[STATUS FX] Block all allies")]
        private void BlockAll()
        {
            foreach (var u in GetAllyUnits(true))
            {
                StartCoroutine(u.ApplyStatusFx(UnitStatusFXs.Block, -1, null, 10));
            }
        }

        [Button("[STATUS FX] Invincible all allies")]
        private void InvincibleAll()
        {
            if (CanTriggerDebugButton) return;
            foreach (var u in GetAllyUnits(true))
            {
                StartCoroutine(u.ApplyStatusFx(UnitStatusFXs.Invincible, 2, null));
            }
        }

        [Button("[STATUS FX] Poison all allies")]
        private void PoisonAll()
        {
            if (CanTriggerDebugButton) return;
            foreach (var u in GetAllyUnits(true))
            {
                StartCoroutine(u.ApplyStatusFx(UnitStatusFXs.Poison, 1, null));
            }
        }

        [Button("[STATUS FX] Weak all allies")]
        private void WeakAll()
        {
            if (CanTriggerDebugButton) return;
            foreach (var u in GetAllyUnits(true))
            {
                StartCoroutine(u.ApplyStatusFx(UnitStatusFXs.Weak, 2, null));
            }
        }

        [Button("[STATUS FX] Immune to all allies")]
        private void ImmuneAll()
        {
            if (CanTriggerDebugButton) return;
            foreach (var u in GetAllyUnits(true))
            {
                StartCoroutine(u.ApplyStatusFx(UnitStatusFXs.Immune, -1, null, 2));
            }
        }


        [Button("[STATUS FX] Buff crit to all allies")]
        private void CritAll()
        {
            if (CanTriggerDebugButton) return;
            foreach (var u in GetAllyUnits(true))
            {
                StartCoroutine(u.ApplyStatusFx(UnitStatusFXs.Critical, -1, null, 100));
            }
        }

        [Button("[CELL] Transform a cell")]
        private void TransformOneCell()
        {
            if (CanTriggerDebugButton) return;
            var cell = battleCells.First(c => c.IsAvailable);
            // cell.Transform(Common.PickFromList(Common.cellInfoData.cells.Where(cell => cell.level < 3).ToList()));
            cell.Transform(Common.cellInfoData.cells.FirstOrDefault(c => c.id == "H-13"), true, true);
        }

        [Button("[DIALOGUE] Show")]
        private void ShowRandomDialogue()
        {
            if (CanTriggerDebugButton) return;
            StartCoroutine(ShowDialogue(
                new List<BattleUnit>() { units.First(), units.Last() },
                new List<List<string>>()
                {
                    new List<string>() { "Alo", "1,2,3,4" },
                    new List<string>() { "Ola", "4,3,2,1" },
                }));
        }

        [Button("[GAME][HC-60]")]
        private IEnumerator HC60()
        {
            if (CanTriggerDebugButton) yield break;
            var cell = Common.PickFromList(battleCells.FindAll(c => c.IsAvailable));
            // Hoán đổi ngẫu nhiên vị trí của tất cả các ô Địa hình trong AOE.
            // AOE: 0, 1, 3, 5, 7, 9, 11
            var validSurroundingCells = BattleCell.GetAOECells(
                    cell.location, new List<int> { 0, 1, 3, 5, 7, 9, 11 }, battleCells)
                .Values.Where(item => item.location == cell.location || item.IsAvailable);
            // Log valid cell id
            var currentCells = validSurroundingCells.ToList();
            // Remove rune on triggered cell
            var triggeredCellIndex = currentCells.FindIndex(x => x.location == cell.location);
            if (triggeredCellIndex > -1) currentCells[triggeredCellIndex].Rune = null;

            var shuffledCells = Common.Shuffle(currentCells);
            yield return Swap(currentCells, shuffledCells, shouldRelay: true, triggeredCell: cell);
        }

        [Button]
        private void ClearCache()
        {
            if (CanTriggerDebugButton) return;
            Common.ClearCache();
        }

        //================

        void OnHIDCardClick()
        {
            ShowMenu();
        }

        private async void ShowMenu()
        {
            if (CanTriggerDebugButton) return;

            if (!Application.isEditor && !ServerController.IsDevServer)
            {
                var serverConfig = await GameStorage.GetServerConfig();
                if (!serverConfig.debugMode) return;
            }
            
            Common.gameConfig.Debug = true;

            ShowDebugMenu();
        }

        private void ToggleDebugMenu()
        {
            if (CanTriggerDebugButton) return;

            var modalCtrl = ModalController.Instance;
            if (modalCtrl != null && modalCtrl.OpeningModalConfigs != null)
            {
                var existing = modalCtrl.OpeningModalConfigs.FirstOrDefault(c =>
                    c != null && c.modalInstance != null && c.modalInstance.GetComponent<GameDebugMenu>() != null);
                if (existing != null)
                {
                    modalCtrl.CloseModal(existing.modalInstance);
                    return;
                }
            }

            ShowMenu();
        }

        public void ShowMenuDebug()
        {
            ShowDebugMenu();
        }

        private void ShowDebugMenu(GameDebugMenuType menuType = GameDebugMenuType.MainMenu)
        {
            if (CanTriggerDebugButton) return;
            var backdropType = ModalBackdropType.Blur;
            if (menuType == GameDebugMenuType.CardMenu) backdropType = ModalBackdropType.None;

            ModalController.Instance?.OpenModal(debugMenuPrefab.gameObject, modal =>
            {
                var controller = modal.GetComponent<GameDebugMenu>();
                controller.gameController = this;
                controller.menuType = menuType;
                controller.showMenu = ShowDebugMenu;
                controller.gamePause = PauseTimer;
                controller.restartGame = RestartMatch;
                controller.showCard = () =>
                {
                    // gameHID.cardCounter = _unusedCards.Count;
                    GameHud.SetCardCounter(_unusedCards.Count);
                    CleanUpShowingCards();
                    StartCoroutine(ShowCards());
                };
                controller.instantWin = InstantWin;
                controller.instantLose = InstantFail;
                controller.triggerTerrainShard = TriggerHc;
                controller.triggerUnitShard = TriggerUc;
                controller.lowAllAlliesHP = LowAllAlliesHp;
                controller.fillAllAlliesHP = FillAllAlliesHP;
                controller.lowAllEnemyHP = LowAllEnemiesHp;
                controller.lowAllSubUnitHP = LowAllSubUnitHp;
                controller.clearCache = ClearCache;
                controller.autoPlaceCard = (bool isEnemyCard, int index) =>
                {
                    StartCoroutine(AutoPlaceCards(true, isEnemyCard, placeCardAtIndex: index));
                };

                controller.rollbackCard = () =>
                {
                    foreach (var (card, cell) in _actionSteps)
                    {
                        _lastClosestCell = cell;
                        draggingCard = card;

                        print(_usedCards.Contains(card));
                        print(_showingCards.Contains(card));
                        print(_unusedCards.Contains(card));
                        print(_allCards.Contains(card));



                        card.gameObject.SetActive(true);
                        card.ReturnToDeck();
                        StartCoroutine(StakeCard(false));
                        if (cell.Rune is null) continue;
                        StartCoroutine(cell.Rune.ConsumeRune());
                        cell.Rune = null;
                        _showingCards.Add(card);
                    }

                    for (var i = 0; i < _showingCards.Count; i++)
                    {
                        var card = _showingCards[i];
                        card.ResetPosition(true, i);
                        card.ActiveCard(false);
                        card.isDragged = false;
                    }

                    draggingCard = null;

                    _actionSteps.Clear();
                };
            }, backdropType: backdropType, showPopupAnimation: false);
        }

        private Dictionary<string, object> GetDebugCommandConfigs(List<string> args)
        {
            var rs = new Dictionary<string, object>();
            var pos = 0;
            while (pos < args.Count())
            {
                var config1 = args.ElementAtOrDefault(pos);
                var config2 = args.ElementAtOrDefault(pos + 1);
                if (config1.StartsWith("--"))
                {
                    rs.Add(config1, !string.IsNullOrEmpty(config2) ? config2 : true);
                }

                pos++;
            }

            return rs;
        }

        private void ProcessDebugCommand(string command, List<string> args)
        {
            if (IsRunningDebugCommand)
            {
                DebugCommandController.Write("[WARNING] Another command is running, please wait!", "orange");
                return;
            }

            StartCoroutine(IE_ProcessDebugCommand(command, args));
        }

        private IEnumerator IE_ProcessDebugCommand(string command, List<string> args)
        {
            IsRunningDebugCommand = true;
            var newCommand = command.Replace("/", "");
            switch (newCommand)
            {
                case DebugCommands.IngameSpawnStatusFx:
                {
                    if (args.Count < 2)
                    {
                        DebugCommandController.Write("[ERROR] Invalid command", "red");
                        IsRunningDebugCommand = false;
                        yield break;
                    }

                    var unitId = args[0];
                    var statusFxType = args[1].GetIdType();
                    UnitStatusFXs? statusFxValidType = statusFxType != -1 ? (UnitStatusFXs)statusFxType : null;
                    if (statusFxValidType == null)
                    {
                        DebugCommandController.Write("[ERROR] Invalid Status FX", "red");
                        IsRunningDebugCommand = false;
                        yield break;
                    }

                    var turn = 1;
                    var value = 0;
                    var isEnemy = false;
                    var shouldTriggerAll = false;
                    var customConfigs = args.Skip(2).ToList();
                    var argValues = GetDebugCommandConfigs(customConfigs);

                    foreach (var (arg, argValue) in argValues)
                    {
                        var newArg = arg.Replace("--", "");
                        Logger.Info(arg, argValue.ToString());
                        switch (newArg)
                        {
                            case "turn":
                            {
                                turn = argValue.ToInt(0);
                                break;
                            }
                            case "value":
                            {
                                value = argValue.ToInt(0);
                                break;
                            }
                            case "enemy":
                            {
                                isEnemy = true;
                                break;
                            }
                            case "trigger_all":
                            {
                                shouldTriggerAll = true;
                                break;
                            }
                        }
                    }

                    // PROCESS
                    var targets = isEnemy
                        ? GetEnemyUnits(true, false, true)
                        : GetAllyUnits(true, false, true);
                    targets = targets.FindAll(u => u.UnitConfig.unitInfo.id == unitId);
                    if (targets.Count < 1) break;
                    if (!shouldTriggerAll)
                    {
                        targets = targets.Take(1).ToList();
                    }

                    foreach (var target in targets)
                    {
                        StartCoroutine(target.ApplyStatusFx(statusFxValidType.Value, turn, null, value,
                            isTriggerAttack: true));
                    }

                    DebugCommandController.Write("[DONE] Status FX applied", "green");
                    break;
                }
                case DebugCommands.IngameSpeed:
                {
                    if (args.Count < 1)
                    {
                        DebugCommandController.Write("[ERROR] Invalid command", "red");
                        IsRunningDebugCommand = false;
                        yield break;
                    }

                    var speed = Mathf.Clamp(args[0].ToFloat(-1), 1, 3);

                    // PROCESS
                    Time.timeScale = speed;
                    DebugCommandController.Write($"[DONE] Speed adjusted to {speed}", "green");
                    break;
                }
                case DebugCommands.IngameSetWaitTime:
                {
                    if (args.Count < 1)
                    {
                        DebugCommandController.Write("[ERROR] Invalid command", "red");
                        IsRunningDebugCommand = false;
                        yield break;
                    }

                    var newWaitTime = Math.Max(30, args[0].ToInt(0));
                    // PROCESS
                    _waitTime = newWaitTime;
                    DebugCommandController.Write($"[DONE] Wait time adjusted to {newWaitTime}", "green");
                    break;
                }
                // case DebugCommands.IngamePause:
                // {
                //     gameHID.StopTimer();
                //     DebugCommandController.Write($"[DONE] Timer stopped", "green");
                //     break;
                // }
                case DebugCommands.IngameSpawnUnit:
                {
                    var unitId = args.ElementAtOrDefault(0);
                    if (string.IsNullOrEmpty(unitId))
                    {
                        DebugCommandController.Write("[ERROR] Invalid spawning unit id", "red");
                        IsRunningDebugCommand = false;
                        yield break;
                    }

                    var locationInString = args.ElementAtOrDefault(1);
                    if (string.IsNullOrEmpty(locationInString))
                    {
                        DebugCommandController.Write("[ERROR] Invalid spawning point", "red");
                        IsRunningDebugCommand = false;
                        yield break;
                    }

                    var location = RSPoint.FromString(locationInString);
                    if (location == null)
                    {
                        DebugCommandController.Write("[ERROR] Invalid spawning point", "red");
                        IsRunningDebugCommand = false;
                        yield break;
                    }

                    var cell = battleCells.FirstOrDefault(c => c.location == location && c.IsAvailable);
                    if (cell == null)
                    {
                        DebugCommandController.Write("[ERROR] Invalid spawning point", "red");
                        IsRunningDebugCommand = false;
                        yield break;
                    }

                    var isEnemy = false;
                    var customConfigs = args.Skip(2).ToList();
                    var argValues = GetDebugCommandConfigs(customConfigs);
                    foreach (var (arg, argValue) in argValues)
                    {
                        var newArg = arg.Replace("--", "");
                        Logger.Info(arg, argValue.ToString());
                        switch (newArg)
                        {
                            case "enemy":
                            {
                                isEnemy = true;
                                break;
                            }
                        }
                    }

                    // PROCESS
                    var clientId = isEnemy ? EnemyDefaultClientId : MyDefaultClientId;
                    var spawnedUnit = InitBattleUnit(new InitUnitData
                    {
                        isEnemy = isEnemy,
                        unitId = unitId,
                        privateId = unitId
                    }, clientId: clientId);
                    cell.Unit = spawnedUnit;
                    spawnedUnit.CurrentCell = cell;
                    units.Add(spawnedUnit);
                    ShowUnitOnCell(spawnedUnit, cell);
                    yield return new WaitUntil(() => spawnedUnit.SpineInitialized);

                    DebugCommandController.Write($"[DONE] {unitId} spawned on {location}", "green");
                    break;
                }
                case DebugCommands.IngameCallUnitAction:
                {
                    var unitId = args.ElementAtOrDefault(0);
                    if (string.IsNullOrEmpty(unitId))
                    {
                        DebugCommandController.Write("[ERROR] Invalid unit id", "red");
                        IsRunningDebugCommand = false;
                        yield break;
                    }

                    // PROCESS
                    var unit = units.FirstOrDefault(u => u.UnitConfig.unitInfo.id == unitId);
                    if (unit == null)
                    {
                        DebugCommandController.Write("[ERROR] Invalid unit", "red");
                        IsRunningDebugCommand = false;
                        yield break;
                    }

                    yield return unit.DefaultAction();
                    DebugCommandController.Write($"[DONE] ({unit.UnitConfig.unitInfo.id}) default action triggered",
                        "green");
                    break;
                }
                case DebugCommands.IngameAttackUnit:
                {

                    var attackerId = args.ElementAtOrDefault(0);
                    var targetId = args.ElementAtOrDefault(1);
                    if (string.IsNullOrEmpty(attackerId) || string.IsNullOrEmpty(targetId))
                    {
                        DebugCommandController.Write("[ERROR] Invalid attacker/target id", "red");
                        IsRunningDebugCommand = false;
                        yield break;
                    }

                    // ActionType -> 0 (default), 1 (star), 2 (moon), 3 (sun)
                    var skillAction = 0;
                    var isEnemyAttack = false;
                    var dmg = 1;
                    var customConfigs = args.Skip(2).ToList();
                    var argValues = GetDebugCommandConfigs(customConfigs);
                    foreach (var (arg, argValue) in argValues)
                    {
                        var newArg = arg.Replace("--", "");
                        switch (newArg)
                        {
                            // case "skill_action":
                            // {
                            //     skillAction = argValue.ToInt(skillAction);
                            //     if (skillAction < 0 || skillAction > 3)
                            //     {
                            //         DebugCommandController.Write("[ERROR] Invalid --skill_action", "red");
                            //         IsRunningDebugCommand = false;
                            //         yield break;
                            //     }
                            //     break;
                            // }
                            case "dmg":
                            {
                                dmg = argValue.ToInt(dmg);
                                if (dmg < 1)
                                {
                                    DebugCommandController.Write("[ERROR] Invalid --dmg", "red");
                                    IsRunningDebugCommand = false;
                                    yield break;
                                }

                                break;
                            }
                            case "enemy":
                            {
                                isEnemyAttack = true;
                                break;
                            }
                        }
                    }

                    // PROCESS
                    var attacker = units.FirstOrDefault(u =>
                        u.UnitConfig.unitInfo.id == attackerId && u.isEnemy == isEnemyAttack);
                    if (attacker == null)
                    {
                        DebugCommandController.Write("[ERROR] Invalid attacker", "red");
                        IsRunningDebugCommand = false;
                        yield break;
                    }

                    var target = units.FirstOrDefault(u =>
                        u.UnitConfig.unitInfo.id == targetId && u.isEnemy != attacker.isEnemy);
                    if (target == null)
                    {
                        DebugCommandController.Write("[ERROR] Invalid target", "red");
                        IsRunningDebugCommand = false;
                        yield break;
                    }

                    yield return attacker.Attack(target, dmg);
                    DebugCommandController.Write(
                        $"[DONE] ({attacker.UnitConfig.unitInfo.id}) Attack ({target.UnitConfig.unitInfo.id})",
                        "green");
                    break;
                }
                case DebugCommands.IngameAuto:
                {
                    if (args.Count < 1)
                    {
                        DebugCommandController.Write("[ERROR] Invalid command", "red");
                        IsRunningDebugCommand = false;
                        yield break;
                    }

                    var status = args[0];
                    // PROCESS
                    switch (status)
                    {
                        case "on":
                        {
                            Common.gameConfig.AutoTest = true;
                            break;
                        }
                        case "off":
                        {
                            Common.gameConfig.AutoTest = false;
                            break;
                        }
                        default:
                        {
                            DebugCommandController.Write("[ERROR] Invalid status", "red");
                            IsRunningDebugCommand = false;
                            yield break;
                        }
                    }

                    DebugCommandController.Write($"[DONE] Auto test = {status}", "green");
                    break;
                }
                case DebugCommands.IngameSpawnWatchTower:
                {
                    if (args.Count < 1)
                    {
                        DebugCommandController.Write("[ERROR] Invalid command", "red");
                        IsRunningDebugCommand = false;
                        yield break;
                    }

                    var locationInString = args.ElementAtOrDefault(0);
                    if (string.IsNullOrEmpty(locationInString))
                    {
                        DebugCommandController.Write("[ERROR] Invalid spawning point", "red");
                        IsRunningDebugCommand = false;
                        yield break;
                    }

                    var location = RSPoint.FromString(locationInString);
                    if (location == null)
                    {
                        DebugCommandController.Write("[ERROR] Invalid spawning point", "red");
                        IsRunningDebugCommand = false;
                        yield break;
                    }

                    var cell = battleCells.FirstOrDefault(c => c.location == location && c.IsAvailable);
                    if (cell == null)
                    {
                        DebugCommandController.Write("[ERROR] Invalid spawning point", "red");
                        IsRunningDebugCommand = false;
                        yield break;
                    }

                    var isEnemy = false;
                    var turn = 1;
                    var dmg = 1;
                    var customConfigs = args.Skip(1).ToList();
                    var argValues = GetDebugCommandConfigs(customConfigs);
                    foreach (var (arg, argValue) in argValues)
                    {
                        var newArg = arg.Replace("--", "");
                        Logger.Info(arg, argValue.ToString());
                        switch (newArg)
                        {
                            case "enemy":
                            {
                                isEnemy = true;
                                break;
                            }
                            case "turn":
                            {
                                turn = argValue.ToInt();
                                break;
                            }
                            case "dmg":
                            {
                                dmg = argValue.ToInt();
                                break;
                            }
                        }
                    }

                    // PROCESS
                    StartCoroutine(cell.ApplyWatchTower(true, null, isEnemy, turn, dmg));
                    break;
                }
                default:
                {
                    DebugCommandController.Write($"[ERROR] Invalid command!", "red");
                    break;
                }
            }

            IsRunningDebugCommand = false;
        }
    }
}

