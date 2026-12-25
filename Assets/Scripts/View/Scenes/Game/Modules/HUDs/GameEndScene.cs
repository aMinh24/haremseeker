using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DG.Tweening;
using dnntung.Tutorial;
using Game.Constants;
using Game.Generator;
using NaughtyAttributes;
using Newtonsoft.Json;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;
using Game.WaveDefense.Entities;
using HaremSeeker.Contracts;

namespace Game
{
    public class GameEndScene : MonoBehaviour
    {
        [Button]
        private void TestAction()
        {
            ToggleAll(false);
        }

        [Button]
        private void CallCardReward()
        {
            ModalController.Instance.ShowRewards(new Dictionary<RewardType, List<string>>
            {
                // {RewardType.Unit, "U-11"},
                { RewardType.Rune, new List<string> { $"{Common.gameConfig.GameStorage.clientId}|UC-01|HC-02" } }
            });
        }

        public GameObject Loader;

        [Header("Victory section")] public SkeletonAnimation victoryBoardSA;
        public EndGameRewards _rewardList;
        public GameObject victoryBox;
        [SerializeField] private GameObject _victoryActionBox;

        [Header("Defeat section")] public SkeletonAnimation deafeatBoardSA;
        public GameObject deafeatBox;
        [SerializeField] private GameObject _defeatActionBox;

        [Header("Rank")] public List<Sprite> rankLetters;
        [SerializeField] private Image _rankImg;

        private CampaignRank _rank = CampaignRank.S;
        [HideInInspector] public Game01 game01;

        [SerializeField, ReadOnly] private bool _hasPostData;
        [SerializeField, ReadOnly] private string _result;

        private Dictionary<string, int> _rewardQuantities = null;
        private bool _isLeavingScene = false;
        private CanvasGroup _rootCanvasGroup;
        private Tween _rootFadeTween;

        public string Result
        {
            get => _result;
            set
            {
                _result = value;
                _rank = (game01?.Helper?.config == null || _result != game01.Helper.config.WIN) ? CampaignRank.F : GetRank();
                ShowResult();
            }
        }

        public bool IsVictory => game01?.Helper?.config != null && Result == game01.Helper.config.WIN;

        private void Awake()
        {
            EnsureRootCanvasGroup();
            if (Loader != null) Loader.SetActive(false);
            if (_rankImg != null) _rankImg.gameObject.SetActive(false);
        }

        private void EnsureRootCanvasGroup()
        {
            if (_rootCanvasGroup != null) return;
            if (!TryGetComponent(out _rootCanvasGroup))
            {
                _rootCanvasGroup = gameObject.AddComponent<CanvasGroup>();
            }
        }

        private void OnDestroy()
        {
            _rootFadeTween?.Kill();
            _rootFadeTween = null;
        }

        private IEnumerator IE_LoadingResult(float delay = 0)
        {
            yield return new WaitForSeconds(delay);
            if (Loader != null) Loader.SetActive(true);
        }

        public async void ShowResult()
        {
            EnsureRootCanvasGroup();
            _rootFadeTween?.Kill();
            _rootCanvasGroup.alpha = 0f;
            _rootFadeTween = _rootCanvasGroup.DOFade(1f, 0.18f)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true);

            MouseMgr.Instance?.setVisible(true);

            // Yield one frame so GameEndScene activates and begins fading immediately before sync PostGame work runs.
            await Task.Yield();
            if (this == null || !gameObject.activeInHierarchy) return;

            // game01.blurCameras.ToggleCameras(false);
            if (game01 is not null)
            {
                var loadingProgressor = StartCoroutine(IE_LoadingResult(2));
                try
                {
                    await PostGame(IsVictory, _rank, new PostGameData()
                    {
                        totalWaveCount = Math.Max(0, game01.CurrentWave - 1),
                        totalTurnCount = game01.WaveDefenseTotalTurn + game01.CurrentTurn
                    });
                    // Testing on slow connection
                    // await Task.Delay(5000);
                }
                catch (Exception e)
                {
                    Logger.Exception(e);
                    ModalController.Instance?.ShowAlert("Error", "Something wrong. Try again!",
                        onOk: () => { UnityThread.executeInUpdate(() => Common.LoadPreviousScene(shouldCleanUpAddressable:true, forceClearPersistentAddressable:true)); },
                        okText: "Return"
                    );
                }
                finally
                {
                    if (loadingProgressor != null) StopCoroutine(loadingProgressor);
                    if (Loader != null) Loader.SetActive(false);
                }
            }

            game01?.GameHud?.SetInteractable(false);
            game01?.GameOverlay?.ToggleBlur(false, duration: 0.3f, shouldDisableOverlayCamera: false);
            // game01.gameHID.HidePhase(shouldDestroy: true);
            game01?.GameOverlay?.HidePhase(shouldDestroy: true);

            if (_rankImg != null && rankLetters != null && (int)_rank >= 0 && (int)_rank < rankLetters.Count)
            {
                _rankImg.gameObject.SetActive(true);
                _rankImg.sprite = rankLetters[(int)_rank];
                _rankImg.transform.DOScale(new Vector3(1, 1, 1), 0.3f).SetDelay(0.2f).SetEase(Ease.OutExpo);
                _rankImg.DOColor(Color.white, 0.3f).SetDelay(0.2f);
            }

            SoundManager.Instance?.StopBgMusic();
            SoundManager.Instance?.PlaySfx(IsVictory ? SfxClips.VictorySound : SfxClips.DefeatSound);

            var skeleton = IsVictory ? victoryBoardSA : deafeatBoardSA;
            if (skeleton != null)
            {
                var spine = new SpineAnimator(skeleton);
                spine.SetAnimation("show", false);
                spine.addAnimation("idle", true);
                spine.setSkin(0);
                spine.Reload();
            }

            if (victoryBox != null) victoryBox.SetActive(IsVictory);
            if (deafeatBox != null) deafeatBox.SetActive(!IsVictory);

            if (_victoryActionBox != null) _victoryActionBox.SetActive(IsVictory);
            if (_defeatActionBox != null) _defeatActionBox.SetActive(!IsVictory);

            var tutorialHandler = game01 != null ? game01.GetComponent<TutorialSignalHandler>() : null;
            if (tutorialHandler != null)
            {
                tutorialHandler.enabled = true;
            }
        }

        private Dictionary<RewardType, List<string>> rewardByType = null;

        public void RenderRewards(Dictionary<RewardType, List<string>> rewardByTypes)
        {
            RenderRewards(rewardByTypes, _rewardQuantities);
        }

        public void RenderRewards(Dictionary<RewardType, List<string>> rewardByTypes, Dictionary<string, int> rewardQuantities)
        {
            if (rewardByTypes == null || _rewardList == null) return;

            var showableRewards = new Dictionary<string, int>();
            foreach (var kvp in rewardByTypes)
            {
                if (kvp.Value == null) continue;

                if (kvp.Key == RewardType.Rune)
                {
                    var count = kvp.Value.Count(id => !string.IsNullOrEmpty(id));
                    if (count <= 0) continue;
                    AccumulateReward(showableRewards, "R-31", count);
                }
                else if (kvp.Key == RewardType.Unit)
                {
                    var count = kvp.Value.Count(id => !string.IsNullOrEmpty(id));
                    if (count <= 0) continue;
                    AccumulateReward(showableRewards, "R-29", count);
                }
                else
                {
                    foreach (var rewardId in kvp.Value)
                    {
                        if (string.IsNullOrEmpty(rewardId)) continue;
                        AccumulateReward(showableRewards, rewardId, 0);
                    }
                }
            }

            if (rewardQuantities != null)
            {
                foreach (var kvp in rewardQuantities)
                {
                    if (string.IsNullOrEmpty(kvp.Key) || kvp.Value <= 0) continue;
                    if (showableRewards.ContainsKey(kvp.Key))
                    {
                        showableRewards[kvp.Key] = Math.Max(showableRewards[kvp.Key], kvp.Value);
                    }
                    else
                    {
                        showableRewards[kvp.Key] = kvp.Value;
                    }
                }
            }

            _rewardList.SetRewards(showableRewards);
        }

        private static void AccumulateReward(Dictionary<string, int> target, string rewardId, int quantity)
        {
            if (string.IsNullOrEmpty(rewardId)) return;
            if (target.ContainsKey(rewardId))
            {
                target[rewardId] += quantity;
            }
            else
            {
                target[rewardId] = quantity;
            }
        }

        private IEnumerator RenderResourceIconInRewardTile(string rewardId, Image imgObj)
        {
            yield return StartCoroutine(Common.RenderResourceIcon(rewardId, imgObj));
            if (imgObj != null && imgObj.sprite != null)
            {
                imgObj.gameObject.SetActive(true);
            }
        }

        private CampaignRank GetRank()
        {
            if (game01?.units == null) return CampaignRank.S;

            var aliveCounter = 0;
            var percentHp = 0.0f;

            foreach (var item in game01.units.Where(item => item != null && !item.IsDead && !item.IsSubUnit && !item.isEnemy))
            {
                aliveCounter++;
                var liveData = item.LiveData();
                if (liveData != null) percentHp += liveData.PercentHP;
            }


            switch (aliveCounter)
            {
                case 1:
                    return CampaignRank.D;
                case 2:
                    return CampaignRank.C;
                case 3:
                {
                    percentHp = percentHp / 3.0f;
                    return percentHp switch
                    {
                        >= 0.8f => CampaignRank.S,
                        >= 0.5f => CampaignRank.A,
                        _ => CampaignRank.B
                    };
                }
                default:{
                    if(IsVictory){
                    return CampaignRank.S;
                    }
                    return CampaignRank.F;
                }
            }
        }

        public async void leftAction()
        {
            if (_isLeavingScene) return;
            _isLeavingScene = true;

            try
            {
                if (!_hasPostData && game01 != null)
                {
                    await PostGame(IsVictory, _rank);
                }
            }
            catch (Exception e)
            {
                Logger.Exception(e);
            }

            if (game01 == null)
            {
                Common.LoadPreviousScene();
                return;
            }

            switch (game01.Mode)
            {
                case GameMode.Client or GameMode.Host or GameMode.Watcher:
                    //Common.LoadScene(GameScenes.BaseScene, shouldCleanUpAddressable:true, forceClearPersistentAddressable:true, showLoading:false);
                    Common.LoadScene(GameScenes.Mobile_ArenaModeScene, forceRestartScene: false);
                    return;
                case GameMode.RogueLike:
                    if (IsVictory) ToggleAll(false);
                    StartCoroutine(game01.ProcessRougelikePostGame(IsVictory, game01.HasBoss, this));
                    return;
                default:
                    Common.LoadPreviousScene();
                    break;
            }
        }

        private void ToggleAll(bool newState)
        {
            if (victoryBox != null) victoryBox.SetActive(newState);
            if (_victoryActionBox != null) _victoryActionBox.SetActive(newState);
            if (deafeatBox != null) deafeatBox.SetActive(newState);
            if (_defeatActionBox != null) _defeatActionBox.SetActive(newState);
            if (_rankImg != null) _rankImg.gameObject.SetActive(newState);
        }

        public void rightAction()
        {
            SoundManager.Instance?.PlaySfx(SfxClips.Click);
        }

        private IEnumerator SubmitSimulationGame(string winUserId)
        {
            NetworkGuard.Default.RecordBlocked("GameEndScene.SubmitSimulationGame", "Offline disabled");
            yield break;
        }

        private async Task PostGame(bool isVictory, CampaignRank rank, PostGameData postGameData = null)
        {
            if (_hasPostData) return;

            if (game01 == null)
            {
                if (Common.gameConfig != null)
                {
                    Common.gameConfig.IsInBattle = false;
                    Common.gameConfig.PlayingMode = null;
                }
                _hasPostData = true;
                return;
            }

            try
            {
                game01.EndGame(isVictory);
                var shouldSavePlay = new List<GameMode>() { GameMode.Watcher, GameMode.Playback, GameMode.Demo, GameMode.Simulation }.Contains(game01.Mode) == false;
                var logData = game01.LogData;
                var startedAt = logData?.startedAt ?? DateTime.UtcNow;
                var endedAt = logData?.endedAt ?? startedAt;
                var gameTime = endedAt - startedAt;
                var gameMode = game01.Mode;
                var mapIndex = (int)(Common.LoadSceneData?.initGameData?.map ?? InGameMap.Earth1);
                var mapId = logData?.chapterId;
                var stageId = logData?.stageId;
                var userId = game01.Player1?.id;
                var opponentUserId = game01.Player2?.id;
                var matchId = logData?.matchId;
                _rewardQuantities = new Dictionary<string, int>();

                if (logData?.units != null && game01.units != null)
                {
                    foreach (var u in logData.units)
                    {
                        if (u == null) continue;
                        var unit = game01.units.FirstOrDefault(u2 => u2 != null && u2.UniqueId == u.ingameUniqueId);
                        if (unit == null) continue;
                        u.hpLeft = unit.IsDead ? 0 : (unit.LiveData()?.PercentHP ?? 0);
                    }
                }

                if (logData?.enemyUnits != null && game01.units != null)
                {
                    foreach (var u in logData.enemyUnits)
                    {
                        if (u == null) continue;
                        var unit = game01.units.FirstOrDefault(u2 => u2 != null && u2.UniqueId == u.ingameUniqueId);
                        if (unit == null) continue;
                        u.hpLeft = unit.IsDead ? 0 : (unit.LiveData()?.PercentHP ?? 0);
                    }
                }

                if (logData != null)
                {
                    if (logData.wavePassedCount == -1) logData.wavePassedCount = 0;
                    if (logData.turnPassedCount == -1) logData.turnPassedCount = 0;
                }
                var metadata = logData != null ? JsonConvert.SerializeObject(logData) : "{}";

                try
                {
                    switch (game01.Mode)
                    {
                        case GameMode.Simulation:
                        {
                            NetworkGuard.Default.RecordBlocked("GameEndScene.SimulationSubmit", "Offline disabled");
                            break;
                        }
                        case GameMode.RogueLike:
                        {
                            if (Common.gameConfig?.Rougelike == null) break;

                            var unitHpPercentages = new Dictionary<string, float>();
                            var units = game01.GetAllyUnits(true, true, false);
                            if (units != null)
                            {
                                foreach (var unit in units)
                                {
                                    var unitId = unit?.UnitConfig?.unitInfo?.id;
                                    if (string.IsNullOrEmpty(unitId)) continue;
                                    var hpPercent = unit.MaxHp > 0 ? unit.LiveHP * 1f / unit.MaxHp : 0f;
                                    unitHpPercentages[unitId] = hpPercent;
                                }
                            }

                            var rlData = Common.LoadSceneData?.initGameData?.rougelikeData;
                            var enemyIds = rlData?.enemyUnits?
                                .Where(u => u?.config?.unitInfo != null && !string.IsNullOrEmpty(u.config.unitInfo.id))
                                .Select(u => u.config.unitInfo.id)
                                .ToList() ?? new List<string>();
                            var bossId = rlData?.boss?.id;

                            if (Common.gameConfig.Rougelike.PlayerData != null)
                            {
                                Common.gameConfig.Rougelike.PlayerData.turnPassed = game01.RougelikeTotalTurn;
                            }
                            await Common.gameConfig.Rougelike.SetStack(game01.StackCounter);
                            await Common.gameConfig.Rougelike.RemoveRelics(game01.UsedExternalBuffs);
                            await Common.gameConfig.Rougelike.SummarizeMatch(
                                isVictory,
                                unitHpPercentages,
                                enemyIds,
                                bossId);
                            if (!isVictory) break;
                            rewardByType = await game01.GetRoguelikeRewards(game01.HasBoss);
                            break;
                        }
                        case GameMode.WaveDefense:
                        {
                            if (Common.gameConfig?.WaveDefense == null) break;
                            var totalWaveCount = postGameData?.totalWaveCount ?? Math.Max(0, game01.CurrentWave - 1);
                            var totalTurnCount = postGameData?.totalTurnCount ?? (game01.WaveDefenseTotalTurn + game01.CurrentTurn);
                            await Common.gameConfig.WaveDefense.SummarizeMatch(
                                isVictory,
                                totalWaveCount,
                                totalTurnCount);
                            if (!isVictory) break;
                            rewardByType = await Common.gameConfig.WaveDefense.GetRewards(totalWaveCount);
                            break;
                        }
                        case GameMode.Campaign:
                            if (isVictory)
                            {
                                if (Common.gameConfig?.Campaign?.CurrentMap != null && Common.gameConfig?.Campaign?.PlayingStage != null)
                                {
                                    rewardByType = await Common.gameConfig.Campaign.GetRewards(rank);
                                }
                                if (ServerController.Instance?.RpcClient != null && Common.gameConfig?.Session != null)
                                {
                                    await Common.UpdateXp(UpdateXPKeys.WinPve, new Dictionary<string, object>()
                                    {
                                        { "game_mode", game01.Mode },
                                        { "game_id", game01.gameId },
                                        { "units", game01.units?.Where(x => x != null).Select(x => x.UniqueId) ?? Enumerable.Empty<string>() },
                                        { "map_index", mapIndex },
                                        { "match_id", matchId },
                                        { "opponent_id", opponentUserId },
                                        { "is_victory", isVictory },
                                    });
                                }
                            }

                            if (Common.gameConfig?.Campaign != null)
                            {
                                await Common.gameConfig.Campaign.SummarizeMatch(isVictory, rank);
                                Tracker.Instance?.TrackBattleEndEvent(
                                    game01.Mode,
                                    game01.gameId,
                                    new MatchResultInfoTrack(isVictory, this._rank, gameTime),
                                    campaignController: Common.gameConfig.Campaign
                                );
                                await Common.gameConfig.Campaign.CleanUp();
                            }
                            break;
                        case GameMode.Client:
                        case GameMode.Host:
                            NetworkGuard.Default.RecordBlocked("GameEndScene.ArenaSummarizeMatch", "Online Arena disabled in offline mode");
                            break;
                        case GameMode.Tower:
                            var opponent = Common.LoadSceneData?.initGameData?.towerData?.enemyTowerData;
                            opponentUserId = opponent?.id;
                            if (opponent != null && Common.gameConfig?.Tower != null)
                            {
                                await Common.gameConfig.Tower.SummarizeMatch(isVictory, opponent);
                                Tracker.Instance?.TrackBattleEndEvent(
                                    game01.Mode,
                                    game01.gameId,
                                    new MatchResultInfoTrack(isVictory, this._rank, gameTime),
                                    myTowerModeData: Common.gameConfig.Tower.PlayerData,
                                    opponentTowerModeData: opponent
                                );
                            }
                            break;
                    }
                }
                catch (Exception e)
                {
                    Logger.Exception(e);
                }

                if (shouldSavePlay)
                {
                    // Tutorial
                    if (isVictory && Common.gameConfig?.Tutorial != null)
                    {
                        switch (gameMode)
                        {
                            case GameMode.Tower:
                                Common.gameConfig.Tutorial.Do("NV8_1");
                                break;
                            case GameMode.WaveDefense:
                                Common.gameConfig.Tutorial.Do("NV11_1");
                                break;
                            case GameMode.Campaign:
                                switch (mapId)
                                {
                                    case "1":
                                        switch (stageId)
                                        {
                                            case "MS-01":
                                                Common.gameConfig.Tutorial.Do("NV1_2");
                                                break;
                                            case "MS-03":
                                                Common.gameConfig.Tutorial.Do("NV4_1");
                                                break;
                                            case "MS-06":
                                                Common.gameConfig.Tutorial.Do("NV7_1");
                                                break;
                                            case "MS-10":
                                                Common.gameConfig.Tutorial.Do("NV9_1");
                                                break;
                                        }
                                        break;
                                    case "2":
                                        if (stageId == "MS-13")
                                        {
                                            Common.gameConfig.Tutorial.Do("NV10_1");
                                        }
                                        break;
                                }
                                break;
                        }
                    }

                    try
                    {
                        if (Common.gameConfig?.ActionHistory != null)
                        {
                            await Common.gameConfig.ActionHistory.Play(
                                gameMode,
                                isVictory,
                                mapIndex,
                                mapId,
                                stageId,
                                rank,
                                opponentUserId,
                                startedAt,
                                endedAt,
                                matchId,
                                metadata);
                        }

                        // Get match rewards
                        if (ServerController.Instance?.RpcClient != null && Common.gameConfig?.Session != null && !string.IsNullOrEmpty(matchId))
                        {
                            var matchRewards = await ServerController.Instance.RpcClient.MatchReward(Common.gameConfig.Session, matchId);
                            if (matchRewards != null)
                            {
                                if (rewardByType == null)
                                {
                                    rewardByType = new Dictionary<RewardType, List<string>>();
                                }
                                if (!rewardByType.ContainsKey(RewardType.Resource) || rewardByType[RewardType.Resource] == null)
                                {
                                    rewardByType[RewardType.Resource] = new List<string>();
                                }

                                foreach (var rewardItem in matchRewards)
                                {
                                    if (rewardItem == null || string.IsNullOrEmpty(rewardItem.Id)) continue;
                                    if (!rewardByType[RewardType.Resource].Contains(rewardItem.Id))
                                    {
                                        rewardByType[RewardType.Resource].Add(rewardItem.Id);
                                    }
                                    AccumulateReward(_rewardQuantities, rewardItem.Id, Math.Max(0, rewardItem.Quantity));
                                }
                            }
                        }
                    }
                    catch (Exception e)
                    {
                        Debug.LogError(e.Message);
                    }
                }

                if (rewardByType != null)
                {
                    RenderRewards(rewardByType, _rewardQuantities);
                }
            }
            finally
            {
                if (Common.gameConfig != null)
                {
                    Common.gameConfig.IsInBattle = false;
                    Common.gameConfig.PlayingMode = null;
                }
                _hasPostData = true;
            }
        }

        
        
    }
}
