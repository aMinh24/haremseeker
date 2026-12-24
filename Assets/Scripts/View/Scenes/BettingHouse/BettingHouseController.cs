using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Game;
using Game.Generator;
using NaughtyAttributes;
using Newtonsoft.Json;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class BettingHouseController : MonoBehaviour
{
    public CountdownTimer countdownTimer;
    public Button watchReplayBtn;
    
    public List<BettingPlayer> bettingPlayers = new List<BettingPlayer>();

    public BettingMatch BettingMatch;
    public BettingPlace BettingPlace;

    public GameObject Loader;

    public GameObject PlayerDetailInfoModal;
    
    private readonly Throttle _throttle = new Throttle(1);
    private readonly Throttle _throttleReload = new Throttle(0.1f);

    private int refreshCount;
    private readonly int MAX_REFRESH_ATTEMPTS = 8; 
    
    private void Awake()
    {
        watchReplayBtn.onClick.AddListener(WatchReplay);
    }
    
    [Button]
    private async void WatchDemoReplay()
    {
        var jsonFile = Resources.Load("Jsons/Replay") as TextAsset;
        var content = jsonFile.text;
        
        Common.LoadScene(GameScenes.Game01, new RSLoadSceneData()
        {
            initGameData = new RSInitGameData()
            {
                gameMode = GameMode.Playback,
                playbackData = new RSInitPlaybackData()
                {
                    gameData = JsonConvert.DeserializeObject<GameReplayData>(content),
                    player1 = new Challenger() {id = "26dd2d29-abce-4d51-ba7a-ba00af206d9b", name = "Play1"},
                    player2 = new Challenger() {id ="0c3b9299-c36e-4aa3-897c-bc680a9fd77b", name = "Play2"},
                    
                }
            }
        }, true, forceClearPersistentAddressable: true);
        
    }

    private async void WatchReplay()
    {
        _throttle.Run(async () =>
        {
            try
            {
                Loader.SetActive(true);
                var content =  await DownloadReplay();
            
                // var jsonFile = Resources.Load("Jsons/Replay") as TextAsset;
                // var content = jsonFile.text;
        
                Common.LoadScene(GameScenes.Game01, new RSLoadSceneData()
                {

                    initGameData = new RSInitGameData()
                    {
                        gameMode = GameMode.Playback,
                        playbackData = new RSInitPlaybackData()
                        {
                            gameData = JsonConvert.DeserializeObject<GameReplayData>(content),
                            player1 = new Challenger() {name = bettingPlayers[0].PlayerInfo.Username, id = bettingPlayers[0].PlayerInfo.Id},
                            player2 = new Challenger() {name = bettingPlayers[1].PlayerInfo.Username, id = bettingPlayers[1].PlayerInfo.Id},
                        }
                    }
                }, forceClearPersistentAddressable: true);
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                Loader.SetActive(false);

            }
        });
    }

    private async Task<string> DownloadReplay()
    {
        var api = new APICaller();
        var downloaded = false;
        string rs = null;
        StartCoroutine(api.SendGetRequest(BettingMatch.ReplayUrl, onSuccess: (rsString) =>
        {
            rs = rsString;
            downloaded = true;
        }));
        await UniTask.WaitUntil(() => downloaded);
        return rs;
    }
    
    private void Start()
    {
        RefreshUI();
    }

    public void RefreshUI(bool getMatchResult = false)
    {
        ResetCountDownDelegate();
        GetMatchInfo(getMatchResult);
    }

    private void RefreshUIOnTimeOut()
    {
        refreshCount++;
        if (refreshCount > MAX_REFRESH_ATTEMPTS)
        {
            ResetCountDownDelegate();
            ModalController.Instance.ShowAlert("Error", "Server Error! Going back to main base", onOk: () =>
            {
                Common.LoadScene(GameScenes.BaseScene);
            });
        }

        StartCoroutine(IE_RefreshUI());
    }

    private IEnumerator IE_RefreshUI()
    {
        yield return new WaitForSeconds(2);
        var hasVoted = BettingPlace != null;
        RefreshUI(hasVoted);
    }

    public async Task GetMatchInfo(bool getMatchResult)
    {
        if(!getMatchResult) Loader.SetActive(true);
        await GetBettingMatch();
        
        var endTime = DateTime.Parse(BettingMatch.EndTime);
        countdownTimer.Countdown(endTime);

        Logger.Info("BettingPlace", JsonConvert.SerializeObject(BettingPlace));
        print("getMatchResult " + getMatchResult);

        // Only refresh if no bet is placed
        // and is waiting for betting result
        if (
            BettingPlace != null &&
            !string.IsNullOrEmpty(BettingPlace.Result)
        )
        {
            countdownTimer.gameObject.SetActive(false);
            watchReplayBtn.gameObject.SetActive(true);
            
            refreshCount = 0;
        }
        else
        {
            watchReplayBtn.gameObject.SetActive(false);
            countdownTimer.gameObject.SetActive(true);
            countdownTimer.T_OnTimeOut += RefreshUIOnTimeOut;
        }
        
        var betOpponents = await GetBetOpponentData(BettingMatch.Id);

        if (betOpponents != null)
        {
            bettingPlayers[0].opponentData = betOpponents.Data1;
            bettingPlayers[1].opponentData = betOpponents.Data2;
        }
        
        var bettingPlayerInfoList = new List<BettingPlayerInfo>()
            {
                new BettingPlayerInfo(BettingMatch.UserId1, BettingMatch.Cp1, BettingMatch.TotalBet1),
                new BettingPlayerInfo(BettingMatch.UserId2, BettingMatch.Cp2, BettingMatch.TotalBet2)
            };
        
        var totalBetSum = GetTotalBet(BettingMatch.TotalBet1, BettingMatch.TotalBet2);

        try
        {
            for (int i = 0; i < bettingPlayers.Count; i++)
            {
                if (getMatchResult)
                {
                    bettingPlayers[i].BettingPlace = BettingPlace;
                }
                else
                {
                    bettingPlayers[i].ToggleUIVisibility(false);

                    var playerId = bettingPlayerInfoList[i].id;

                    bettingPlayers[i].OnPlayerSelected = async () => { await PlaceBet(playerId); };

                    bettingPlayers[i].OnClaimBtnClick = async () => { await ClaimBet(); };

                    bettingPlayers[i].OnViewDetailBtnClick = async (opponentData) => { ViewPlayerDetail(opponentData); };

                    await bettingPlayers[i].SetPlayer(bettingPlayerInfoList[i], totalBetSum, BettingPlace);
                }
            }
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }
        
        if(!getMatchResult) Loader.SetActive(false);
    }

    public async Task OnBetPlaced()
    {
        await GetBettingMatch();
        var totalBetSum = GetTotalBet(BettingMatch.TotalBet1, BettingMatch.TotalBet2);

        bettingPlayers[0].SetBetCount(BettingMatch.TotalBet1,totalBetSum);
        bettingPlayers[1].SetBetCount(BettingMatch.TotalBet2,totalBetSum);
        PendingInviteChat.Instance.CoutdownPrediction((int)(DateTime.Parse(BettingMatch.EndTime) - DateTime.Now).TotalSeconds);
        for (int i = 0; i < bettingPlayers.Count; i++)
        {
            try
            {
                bettingPlayers[i].BettingPlace = BettingPlace;
            }
            catch (Exception e)
            {
                Logger.Exception(e);
            }
        }
    }
    
    public async Task GetBettingMatch()
    {
        try
        {
            var rs = await ServerController.Instance.RpcClient.GetBettingMatch(Common.gameConfig.Session);
            if (rs != null)
            {
                BettingMatch = rs.Item1;
                BettingPlace = rs.Item2;
            }
   
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            ModalController.Instance.ShowAlert("Error", "Something is wrong! Return to base scene", onOk: () =>
            {
                Common.LoadScene(GameScenes.BaseScene);
            });
            
        }
    }

    public void BackToBaseScene()
    {
        //Common.LoadScene(GameScenes.BaseScene);
        ModalController.Instance.CloseModal();
    }
    public async Task PlaceBet(string betUserId)
    {
        try
        {
            var rs = await ServerController.Instance.RpcClient.PlaceBettingMatch(
                Common.gameConfig.Session,
                BettingMatch.Id,
                betUserId
            );

            if (rs)
            {
                await OnBetPlaced();
            }
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }
    }

    public async Task ClaimBet()
    {
        try
        {
            var rs = await ServerController.Instance.RpcClient.ClaimBettingMatch(
                Common.gameConfig.Session
            );
            if (rs != null)
            {
                var rewardList = rs.ToList();
                PendingInviteChat.Instance.TurnNotifyPrediction(false);
                List<ObtainableItem> obtainableItemList = new List<ObtainableItem>();

                foreach (var reward in rewardList)
                {
                    var rewardType = GameStorage.GetRewardTypeByResourceId(reward.ResourceId);
                    switch (rewardType)
                    {
                        case RewardType.Resource:
                        case RewardType.Rune:
                        case RewardType.Unit:
                            var obtainableItem = new ObtainableItem()
                            {
                                id = reward.ResourceId,
                                quantity = reward.Count
                            };

                            obtainableItemList.Add(obtainableItem);
                            break;
                        case RewardType.TaskPoint:
                            // await GameStorage.ReloadResourceByCategory(ResourceCategories.Xp);

                            var pointItem = new ObtainableItem()
                            {
                                id = reward.ResourceId,
                                quantity = reward.Count
                            };

                            obtainableItemList.Add(pointItem);
                            break;
                        case RewardType.XP:
                            // to do: API add custom XP
                            await GameStorage.ReloadResourceByCategory(ResourceCategories.Xp);

                            var xpItem = new ObtainableItem()
                            {
                                id = reward.ResourceId,
                                quantity = reward.Count
                            };

                            obtainableItemList.Add(xpItem);
                            break;
                    }
                }

                if (obtainableItemList.Any())
                {
                  //  var title = "Obtain new " + (obtainableItemList.Count() > 1 ? "items" : "item");
                  var title = LanguageKeys.CommonObtainReward.Text();
                    ModalController.Instance.ShowObtainableItems(
                        obtainableItemList,
                        ObtainableItemType.Resource,
                        title
                    );
                }
            }
            
            await GameStorage.ReloadResourceByCategory(ResourceCategories.Resource);
            RefreshUI();
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }
    }
    
    private void ResetCountDownDelegate()
    {
        countdownTimer.T_OnTimeOut -= RefreshUIOnTimeOut;
    }

    public void ViewPlayerDetail(RpcResponseOpponentData opponentData)
    {
        ModalController.Instance.OpenModal(
            PlayerDetailInfoModal,
            onModalSpawned: modal =>
            {
                var controller = modal.GetComponent<PlayerDetailInfoPopup>();
                controller.SetPlayerDetailInfo(opponentData);
            },
            showPopupAnimation: false,
            backdropType:ModalBackdropType.Blur
            
        );
    }
    
    public int GetTotalBet(int totalBet1,int totalBet2)
    {
        return totalBet1 + totalBet2;
    }
    
    public async Task<RpcResponseBetOpponentData> GetBetOpponentData(string matchId)
    {
        try
        {
            var rs = await ServerController.Instance.RpcClient.GetBetOpponentData(
                Common.gameConfig.Session, 
                matchId
            );
            return rs;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }
    
        return null;
    }
}

public class BettingPlayerInfo
{
    public string id;
    public int cp;
    public int totalBet;

    public BettingPlayerInfo(string inputId, int inputCp, int inputTotalBet)
    {
        id = inputId;
        cp = inputCp;
        totalBet = inputTotalBet;
    }
}
