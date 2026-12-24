using System;
using System.Collections.Generic;
using System.Linq;
using AYellowpaper.SerializedCollections;
using NaughtyAttributes;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class RewardsArenaController : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _count;
    [SerializeField] private Image _fill;
    [SerializeField] private List<RewardArena> _checkpoints = new List<RewardArena>();
    [SerializeField] private SerializedDictionary<int, Reward[]> Rewards = new SerializedDictionary<int, Reward[]>();

    private void SetFill(int WinCount)
    {
        if (WinCount == 0)
        {
            ResetUI();
        }
        WinCount = Mathf.Clamp(WinCount, 0, Rewards.Count);
        _fill.fillAmount = 0.2f * WinCount;
        for (int i = 0; i < WinCount; i++)
        {
            if (Common.gameConfig.GameStorage.currentIndexRewardArena[(i + 1).ToString()])
            {
                _checkpoints[i].SetClaimedReward();
            }
            else
            {
                _checkpoints[i].SetCanClaimReward();
            }
        }
    }
    private void OnEnable()
    {
        RenderUI();
    }
    private async void RenderUI()
    {
        try
        {
            MatchStats matchStatus = await ServerController.Instance.RpcClient.GetMatchStats(Common.gameConfig.Session);
            _count.text = LanguageKeys.CommonWinStreak2.Text(new object[] { matchStatus.PvpCounter });
            SetFill(matchStatus.PvpCounter);
        }
        catch (Exception e)
        {
            Debug.LogError(e.Message);
        }
    }
    [Button]
    public void TestRewardPopup(){
          JArray reward = new JArray();

        foreach (var e in Rewards[1])
        {
            reward.Add(new JObject()
            {
                ["resource_id"] = e.Id,
                ["quantity"] = e.Quantity
            });
        }
      ModalController.Instance.ShowRewardArena(title: LanguageKeys.ClaimRewardTitle.Text(), shouldCloseAfterOk: true, Rewards: reward,
       backdropType: ModalBackdropType.DarkOverlay);
    }
    public async void GetReward(int index)
    {
        await ServerController.Instance.RpcClient.ClaimArenaReward(Common.gameConfig.Session, (index + 1).ToString());
        JArray reward = new JArray();

        foreach (var e in Rewards[index])
        {
            reward.Add(new JObject()
            {
                ["resource_id"] = e.Id,
                ["quantity"] = e.Quantity
            });
        }

        ModalController.Instance.ShowRewardArena(title: LanguageKeys.ClaimRewardTitle.Text(), shouldCloseAfterOk: true, Rewards: reward,
       
        onOk: async () =>
        {
            await GameStorage.ReloadResourceByCategory(ResourceCategories.Resource);
        }, backdropType: ModalBackdropType.DarkOverlay);

        bool IsClaimAllReward = Common.gameConfig.GameStorage.currentIndexRewardArena.Values.Where(e => e == true).Count() == Rewards.Count - 1;
        if (IsClaimAllReward)
        {
            ResetUI();
        }
        else
        {
            _checkpoints[index].SetClaimedReward();
            Common.gameConfig.GameStorage.currentIndexRewardArena[(index + 1).ToString()] = true;
        }
    }
    private void ResetUI()
    {
        foreach (var e in _checkpoints)
        {
            e.Reset();
        }
        _count.text = LanguageKeys.CommonWinStreak2.Text(new object[] { 0 });
        _fill.fillAmount = 0;
        Common.gameConfig.GameStorage.currentIndexRewardArena = new Dictionary<string, bool>()
            {
                { "1", false },
                { "2", false },
                { "3", false },
                { "4", false },
                { "5", false },
            };
    }
}
