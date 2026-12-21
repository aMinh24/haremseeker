using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Rougelike.Subscenes
{
    public class RougelikeSummarySubscene : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _score;
        [SerializeField] private GameObject leftContainer;
        [SerializeField] private GameObject rightContainer;
        [SerializeField] private Button _btnReturn;
        [SerializeField] private EndGameRewards _rewardList;

        private void Start()
        {
            RenderData();
            RenderRewards();
        }

        private void RenderRewards()
        {
            if (_rewardList == null || Common.gameConfig?.Rougelike?.RunRewardedResources == null) return;
            _rewardList.SetRewards(Common.gameConfig.Rougelike.RunRewardedResources);
        }

        private void RenderData()
        {
            var leaderboardData = Common.gameConfig?.Rougelike?.PlayerData?.leaderboardData;
            if (leaderboardData == null || Common.RougelikeItemsData?.ScoringCriteria == null)
            {
                if (_score != null) _score.text = "0 Pts";
                return;
            }
            var leftData = new Dictionary<string, int>();
            var rightData = new Dictionary<string, int>();
            var totalScore = 0;
            
            foreach (var item in Common.RougelikeItemsData.ScoringCriteria)
            {
                var title = $" • {item.LocaleDisplayData.name}";
                var value = 0;
                switch (item.id)
                {
                    case "RSC-01":
                        leftData.Add(title, leaderboardData.totalFloorPassed);
                        value = leaderboardData.totalFloorPassed * item.score;
                        break;
                    case "RSC-02":
                        leftData.Add(LanguageKeys.RougelikeWin.Text(), leaderboardData.totalBattleWon);
                        value = leaderboardData.totalBattleWon * item.score;
                        break;
                    case "RSC-03":
                        if (leaderboardData.totalBossDefeated >= 1) value = item.score;
                        else continue;
                        break;
                    case "RSC-04":
                        if(leaderboardData.totalBossDefeated >= 2) value = item.score;
                        else continue;
                        break;
                    case "RSC-05":
                        var bossCount = Common.gameConfig.Rougelike.TotalMapBossCount;
                        if (leaderboardData.totalBossDefeated >= bossCount) value = item.score;
                        leftData.Add(LanguageKeys.RougelikeDefeat.Text(), leaderboardData.totalBossDefeated);
                        break;
                    case "RSC-06":
                        if (leaderboardData.totalTimesWinBossWithoutLosingAnyUnit > 0) value = item.score;
                        break;
                    case "RSC-07":
                        leftData.Add(LanguageKeys.RougelikeRuneOwner.Text(), leaderboardData.totalRuneOwned);
                        if (leaderboardData.totalRuneOwned is >= 20 and < 30) value = item.score;
                        break;
                    case "RSC-08":
                        if (leaderboardData.totalRuneOwned >= 30) value = item.score;
                        break;
                    case "RSC-09":
                        if (leaderboardData.totalTimesMake100hpDamage > 0) value = item.score;
                        break;
                    case "RSC-10":
                        leftData.Add(LanguageKeys.RougelikeRelicOwner.Text(), leaderboardData.totalRelicOwned);
                        if (leaderboardData.totalRelicOwned >= 10) value = item.score;
                        break;
                    case "RSC-11":
                        leftData.Add(LanguageKeys.RougelikeObolOwner.Text(), leaderboardData.totalObolEarned);
                        if (leaderboardData.totalObolEarned is >= 1000 and < 2000) value = item.score;
                        break;
                    case "RSC-12":
                        leftData.Add(LanguageKeys.RougelikeObolSpent.Text(), leaderboardData.totalObolSpent);
                        if (leaderboardData.totalObolEarned >= 2000) value = item.score;
                        break;
                }
                
                if(value > 0)
                {
                    rightData.Add(title, value);
                    totalScore += value;
                }
            }

            var leftPatternItem = leftContainer.transform.GetChild(0).gameObject;
            foreach (var item in leftData)
            {
                var itemGameObject = Common.duplicateObject(leftPatternItem, null, leftContainer.transform);
                itemGameObject.SetActive(true);
                itemGameObject.transform.localScale = new Vector3(1, 1, 1);
                var titleLabel = itemGameObject.GetComponent<TextMeshProUGUI>();
                var valueLabel = titleLabel.transform.GetChild(0).GetComponent<TextMeshProUGUI>();
                titleLabel.text = item.Key;
                valueLabel.text = item.Value.ToString();
            }
            
            var rightPatternItem = rightContainer.transform.GetChild(0).gameObject;
            foreach (var item in rightData)
            {
                var itemGameObject = Common.duplicateObject(rightPatternItem, null, rightContainer.transform);
                itemGameObject.SetActive(true);
                itemGameObject.transform.localScale = new Vector3(1, 1, 1);
                var titleLabel = itemGameObject.GetComponent<TextMeshProUGUI>();
                var valueLabel = titleLabel.transform.GetChild(0).GetComponent<TextMeshProUGUI>();
                titleLabel.text = item.Key;
                valueLabel.text = $"{item.Value}";
            }

            _score.text = $"{totalScore} Pts";
        }

        public async void Return()
        {
            if (RougelikeController.IsProcessing) return;
            await Common.gameConfig.Rougelike.CleanUp();
            Common.LoadScene(GameScenes.BaseScene);
        }
    }
}