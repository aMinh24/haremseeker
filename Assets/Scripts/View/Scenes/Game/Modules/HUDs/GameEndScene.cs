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
using HaremSeeker.Offline;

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

        public string Result
        {
            get => _result;
            set
            {
                _result = value;
                _rank = (_result != game01.Helper.config.WIN) ? CampaignRank.F : GetRank();
                ShowResult();
            }
        }

        public bool IsVictory => Result == game01.Helper.config.WIN;

        private void Awake()
        {
            Loader.SetActive(false);
            _rankImg.gameObject.SetActive(false);
        }

        private IEnumerator IE_LoadingResult(float delay = 0)
        {
            yield return new WaitForSeconds(delay);
            Loader.SetActive(true);
        }

        public async void ShowResult()
        {
            MouseMgr.Instance?.setVisible(true);
            // game01.blurCameras.ToggleCameras(false);
            if (game01 is not null)
            {
                var loadingProgressor = StartCoroutine(IE_LoadingResult(2));
                try
                {
                    await PostGame(IsVictory, _rank, new PostGameData()
                    {
                        totalWaveCount = game01.CurrentWave - 1,
                        totalTurnCount = game01.WaveDefenseTotalTurn + game01.CurrentTurn
                    });
                    // Testing on slow connection
                    // await Task.Delay(5000);
                }
                catch (Exception e)
                {
                    Logger.Exception(e);
                    ModalController.Instance.ShowAlert("Error", "Something wrong. Try again!",
                        onOk: () => { UnityThread.executeInUpdate(() => Common.LoadPreviousScene(shouldCleanUpAddressable:true, forceClearPersistentAddressable:true)); },
                        okText: "Return"
                    );
                }

                StopCoroutine(loadingProgressor);
                Loader.SetActive(false);
            }

            game01?.GameHud.SetInteractable(false);
            game01?.GameOverlay.ToggleBlur(false, duration: 0.3f, shouldDisableOverlayCamera: false);
            // game01.gameHID.HidePhase(shouldDestroy: true);
            game01.GameOverlay.HidePhase(shouldDestroy: true);

            _rankImg.gameObject.SetActive(true);
            _rankImg.sprite = rankLetters[(int)_rank];
            _rankImg.transform.DOScale(new Vector3(1, 1, 1), 0.3f).SetDelay(0.2f).SetEase(Ease.OutExpo);
            _rankImg.DOColor(Color.white, 0.3f).SetDelay(0.2f);

            SoundManager.Instance.StopBgMusic();
            SoundManager.Instance.PlaySfx(IsVictory ? SfxClips.VictorySound : SfxClips.DefeatSound);

            var skeleton = IsVictory ? victoryBoardSA : deafeatBoardSA;

            var spine = new SpineAnimator(skeleton);
            spine.SetAnimation("show", false);
            spine.addAnimation("idle", true);
            spine.setSkin(0);
            spine.Reload();

            victoryBox.SetActive(IsVictory);
            deafeatBox.SetActive(!IsVictory);

            _victoryActionBox.SetActive(IsVictory);
            _defeatActionBox.SetActive(!IsVictory);

            var tutorialHandler = game01.GetComponent<TutorialSignalHandler>();
            if (tutorialHandler != null)
            {
                tutorialHandler.enabled = true;
            }
        }

        private Dictionary<RewardType, List<string>> rewardByType = null;

        public void RenderRewards(Dictionary<RewardType, List<string>> rewardByTypes)
        {
            // var index = 0;
            var rewardIds = new List<string>();
            foreach (var key in rewardByTypes.Keys)
            {
                if (key == RewardType.Rune)
                {
                    rewardIds.Add("R-31");
                }
                else if (key == RewardType.Unit)
                {
                    rewardIds.Add("R-29");
                }
                else
                {
                    foreach (var rewardId in rewardByTypes[key])
                    {
                        if (rewardId == null) continue;
                        rewardIds.Add(rewardId);
                    }
                }
            }

            var showableRewards = new Dictionary<string, int>();
            foreach (var rewardId in rewardIds)
            {
                showableRewards.Add(rewardId, 0);
            }

            _rewardList.SetRewards(showableRewards);
        }

        private IEnumerator RenderResourceIconInRewardTile(string rewardId, Image imgObj)
        {
            yield return StartCoroutine(Common.RenderResourceIcon(rewardId, imgObj));
            if (imgObj.sprite != null)
            {
                imgObj.gameObject.SetActive(true);
            }
        }

        private CampaignRank GetRank()
        {
            if (game01 is null) return CampaignRank.S;

            var aliveCounter = 0;
            var percentHp = 0.0f;

            foreach (var item in game01.units.Where(item => !item.IsDead && !item.IsSubUnit && !item.isEnemy))
            {
                aliveCounter++;
                percentHp += item.LiveData().PercentHP;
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
         
            if (!_hasPostData)
            {
                await PostGame(IsVictory, _rank);
            }

            // if (rewardByType != null)
            // {
            //     Logger.Info("Showing reward in subscene");
            //     ModalController.Instance.ShowRewards(rewardByType, onComplete: () => {
            //         Common.LoadPreviousScene();
            //     }, shouldDestroyLastScene: false);
            //     return;
            // }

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
            victoryBox.SetActive(newState);
            _victoryActionBox.SetActive(newState);
            deafeatBox.SetActive(newState);
            _defeatActionBox.SetActive(newState);
            _rankImg.gameObject.SetActive(newState);
        }

        public void rightAction()
        {
            SoundManager.Instance.PlaySfx(SfxClips.Click);
        }

        private IEnumerator SubmitSimulationGame(string winUserId)
        {
            print($"SubmitSimulationGame {winUserId}");
            var api = new APICaller();
            yield return api.SendPostRequest($"{GameConfig.GeneratorDomain}/core/v1/betting/save-betting-queue",
                JsonConvert.SerializeObject(new Dictionary<string, string>()
                {
                    {
                        "payload", JsonConvert.SerializeObject(new SaveBettingMatchRequest()
                        {
                            betting_match_id = Common.gameConfig.Simulator.CurrentMatchId,
                            win_user_id = winUserId,
                            metadata = "{}",
                            replay_data = JsonConvert.SerializeObject(game01.GameData)
                        })
                    }
                }),
                (rs, req) => { },
                (error, req) => { }
            );

            Common.LoadScene(GameScenes.GameGenerator, shouldCleanUpAddressable:true, forceClearPersistentAddressable:true,showLoading:false);
        }

        private async Task PostGame(bool isVictory, CampaignRank rank, PostGameData postGameData = null)
        {
            game01.EndGame(isVictory);
            var shouldSavePlay = new List<GameMode>() { GameMode.Watcher , GameMode.Playback, GameMode.Demo, GameMode.Simulation }.Contains(game01.Mode) == false;
            var startedAt = game01.LogData.startedAt;
            var endedAt = game01.LogData.endedAt;
            var gameTime = endedAt - startedAt;
            var gameMode = game01.Mode;
            var mapIndex = (int)(Common.LoadSceneData?.initGameData?.map ?? InGameMap.Earth1);
            var mapId = game01.LogData.chapterId;
            var stageId = game01.LogData.stageId;
            var userId = game01.Player1?.id;
            var opponentUserId = game01.Player2?.id;
            var matchId = game01.LogData.matchId;
            foreach (var u in game01.LogData.units)
            {
                var unit = game01.units.FirstOrDefault(u2 => u2.UniqueId == u.ingameUniqueId);
                if (unit == null) continue;
                u.hpLeft = unit.IsDead ? 0 : unit.LiveData().PercentHP;
            }

            ;
            foreach (var u in game01.LogData.enemyUnits)
            {
                var unit = game01.units.FirstOrDefault(u2 => u2.UniqueId == u.ingameUniqueId);
                if (unit == null) continue;
                u.hpLeft = unit.IsDead ? 0 : unit.LiveData().PercentHP;
            }

            if (game01.LogData.wavePassedCount == -1) game01.LogData.wavePassedCount = 0;
            if (game01.LogData.turnPassedCount == -1) game01.LogData.turnPassedCount = 0;
            var metadata = JsonConvert.SerializeObject(game01.LogData);

            switch (game01.Mode)
            {
                case GameMode.Simulation:
                {
                    if (Common.LoadSceneData?.initGameData?.simulationData.pipeline == "debug")
                        Common.LoadScene(GameScenes.GameGenerator, shouldCleanUpAddressable:true, forceClearPersistentAddressable:true);
                    else
                        StartCoroutine(SubmitSimulationGame(isVictory ? userId : opponentUserId));
                    return;
                }
                case GameMode.RogueLike:
                {
                    var unitHpPercentages = new Dictionary<string, float>();
                    var units = game01.GetAllyUnits(true, true, false);
                    units.ForEach(unit =>
                    {
                        unitHpPercentages.Add(unit.UnitConfig.unitInfo.id, unit.LiveHP * 1f / unit.MaxHp);
                    });
                    var enemyIds = Common.LoadSceneData.initGameData.rougelikeData.enemyUnits
                        .Select(u => u.config.unitInfo.id).ToList();
                    var bossId = Common.LoadSceneData.initGameData.rougelikeData.boss is null ? null : Common.LoadSceneData.initGameData.rougelikeData.boss.id;
                    
                    Common.gameConfig.Rougelike.PlayerData.turnPassed = game01.RougelikeTotalTurn;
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
                    await Common.gameConfig.WaveDefense.SummarizeMatch(
                        isVictory,
                        postGameData.totalWaveCount,
                        postGameData.totalTurnCount);
                    if (!isVictory) break;
                    rewardByType = await Common.gameConfig.WaveDefense.GetRewards(postGameData.totalWaveCount);
                    break;
                }
                case GameMode.Campaign:
                    if (isVictory)
                    {
                        rewardByType = await Common.gameConfig.Campaign.GetRewards(rank);
                        await Common.UpdateXp(UpdateXPKeys.WinPve, new Dictionary<string, object>()
                        {
                            { "game_mode", game01.Mode },
                            { "game_id", game01.gameId },
                            { "units", game01.units.Select(x => x.UniqueId) },
                            { "map_index", mapIndex },
                            { "match_id", matchId },
                            { "opponent_id", opponentUserId },
                            { "is_victory", isVictory },
                        });
                    }

                    await Common.gameConfig.Campaign.SummarizeMatch(isVictory, rank);
                    Tracker.Instance.TrackBattleEndEvent(
                        game01.Mode,
                        game01.gameId,
                        new MatchResultInfoTrack(isVictory, this._rank, gameTime),
                        campaignController: Common.gameConfig.Campaign
                    );
                    Common.gameConfig.Campaign.CleanUp();
                    break;
                case GameMode.Client:
                case GameMode.Host:
                    await Common.UpdateXp(UpdateXPKeys.FinishPvp, new Dictionary<string, object>()
                    {
                        { "game_mode", game01.Mode },
                        { "game_id", game01.gameId },
                        { "units", game01.units.Select(x => x.UniqueId) },
                        { "map_index", mapIndex },
                        { "match_id", matchId },
                        { "opponent_id", opponentUserId },
                        { "is_victory", isVictory },
                    });
                    await Common.gameConfig.Arena.SummarizeMatch(isVictory, game01.isFullyPresent);
                    Tracker.Instance.TrackBattleEndEvent(
                        game01.Mode,
                        game01.gameId,
                        new MatchResultInfoTrack(isVictory, this._rank, gameTime),
                        arenaController: Common.gameConfig.Arena
                    );
                    Common.gameConfig.Arena.CleanUpAfterChallenge(IsLeaveReal: false);
                    break;
                case GameMode.Tower:
                    var opponent = Common.LoadSceneData.initGameData.towerData.enemyTowerData;
                    opponentUserId = opponent.id;
                    await Common.gameConfig.Tower.SummarizeMatch(isVictory, opponent);

                    Tracker.Instance.TrackBattleEndEvent(
                        game01.Mode,
                        game01.gameId,
                        new MatchResultInfoTrack(isVictory, this._rank, gameTime),
                        myTowerModeData: Common.gameConfig.Tower.PlayerData,
                        opponentTowerModeData: opponent
                    );
                    break;
            }

            if (shouldSavePlay)
            {
                // Tutorial
                if (IsVictory)
                {
                    switch (gameMode)
                    {
                        case GameMode.Tower:
                            Common.gameConfig.Tutorial.Do("NV8_1");
                            break;
                        case GameMode.Campaign:
                            switch (mapId)
                            {
                                case "1":
                                    switch (stageId)
                                    {
                                        case "MS-01" :
                                            Common.gameConfig.Tutorial.Do("NV1_2");

                                            break;
                                        case "MS-03" :
                                            Common.gameConfig.Tutorial.Do("NV4_1");

                                            break;
                                        case "MS-06" :
                                            Common.gameConfig.Tutorial.Do("NV7_1");

                                            break;
                                        case "MS-10" :
                                            Common.gameConfig.Tutorial.Do("NV9_1");

                                            break;
                                    }
                                    break;
                            }
                            break;
                    }
                }
                
                try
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
                    
                    // Get match rewards
                    var matchRewards = await ServerController.Instance.Rpc.MatchReward(Common.gameConfig.Session, matchId);
                    if (rewardByType == null)
                    {
                        rewardByType = new Dictionary<RewardType, List<string>>();
                    }
                    if (!rewardByType.ContainsKey(RewardType.Resource))
                    {
                        rewardByType.Add(RewardType.Resource, new List<string>());
                    }
                    rewardByType[RewardType.Resource].AddRange(matchRewards.Select(i => i.Id));
                }
                catch (Exception e)
                {
                    //Logger.Exception(e);
                    Debug.LogError(e.Message);
                }
            }
      

            if (rewardByType != null)
            {
                RenderRewards(rewardByType);
            }

            Common.gameConfig.IsInBattle = false;
            Common.gameConfig.PlayingMode = null;
            _hasPostData = true;
            
        
        }

        
        
    }
}
