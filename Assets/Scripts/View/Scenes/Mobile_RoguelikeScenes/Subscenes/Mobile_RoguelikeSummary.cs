using System.Collections.Generic;
using Game.Rougelike;
using Game.Rougelike.Constants;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Mobile.UI.Roguelike.Subscenes
{
    public class Mobile_RoguelikeSummary : MonoBehaviour
    {

        [Button]
        private void TestAction()
        {
            RenderStats();
        }

        [Header("Summary section")] [SerializeField]
        private GameObject _section1;
        [SerializeField] private GameObject rightContainer;
        [SerializeField] private Button _btnNext;
        [SerializeField] private TextMeshProUGUI _score;
        [SerializeField] private GameObject leftContainer;
        [SerializeField] private TextMeshProUGUI _textline;
        [SerializeField] private ContentFitterRefresh _refresher1;
        [SerializeField] private ContentFitterRefresh _refresher2;
        [SerializeField] private GameObject Loader;

        private Throttle _throttle = new(1);

        private void Awake()
        {
            if (_section1 != null) _section1.gameObject.SetActive(false);
        }

        private void Start()
        {
            var canvas = this.GetComponentInChildren<Canvas>();
            if (canvas != null)
            {
                canvas.worldCamera = Camera.main;
            }
            ShowSummarySection();
        }
        private void RenderStats()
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
                var title = $"{item.LocaleDisplayData.name}";
                var value = 0;
                switch (item.id)
                {
                    case RoguelikeScoreCriteria.FloorClimbed:
                        leftData.Add(title, leaderboardData.totalFloorPassed);
                        value = leaderboardData.totalFloorPassed * item.score;
                        break;
                    case RoguelikeScoreCriteria.BattleWons:
                        leftData.Add(LanguageKeys.RougelikeWin.Text(), leaderboardData.totalBattleWon);
                        value = leaderboardData.totalBattleWon * item.score;
                        break;
                    case RoguelikeScoreCriteria.BossKiller:
                        if (leaderboardData.totalBossDefeated >= 1) value = item.score;
                        else continue;
                        break;
                    case RoguelikeScoreCriteria.BossSlayer:
                        if (leaderboardData.totalBossDefeated >= 2) value = item.score;
                        else continue;
                        break;
                    case RoguelikeScoreCriteria.BossChampion:
                        var bossCount = Common.gameConfig.Rougelike.TotalMapBossCount;
                        if (leaderboardData.totalBossDefeated >= bossCount) value = item.score;
                        leftData.Add(LanguageKeys.RougelikeDefeat.Text(), leaderboardData.totalBossDefeated);
                        
                        print($"leaderboardData.totalBossDefeated {leaderboardData.totalBossDefeated}");
                        
                        break;
                    case RoguelikeScoreCriteria.Warrior:
                        if (leaderboardData.totalTimesWinBossWithoutLosingAnyUnit > 0) value = item.score;
                        break;
                    case RoguelikeScoreCriteria.Librarian:
                        leftData.Add(LanguageKeys.RougelikeRuneOwner.Text(), leaderboardData.totalRuneOwned);
                        if (leaderboardData.totalRuneOwned is >= 20 and < 30) value = item.score;
                        break;
                    case RoguelikeScoreCriteria.Encyclopedia:
                        if (leaderboardData.totalRuneOwned >= 30) value = item.score;
                        break;
                    case RoguelikeScoreCriteria.Overkill:
                        if (leaderboardData.totalTimesMake100hpDamage > 0) value = item.score;
                        break;
                    case RoguelikeScoreCriteria.Collector:
                        leftData.Add(LanguageKeys.RougelikeRelicOwner.Text(), leaderboardData.totalRelicOwned);
                        if (leaderboardData.totalRelicOwned >= 10) value = item.score;
                        break;
                    case RoguelikeScoreCriteria.Bourgeois:
                        leftData.Add(LanguageKeys.RougelikeObolOwner.Text(), leaderboardData.totalObolEarned);
                        if (leaderboardData.totalObolEarned is >= 1000 and < 2000) value = item.score;
                        break;
                    case RoguelikeScoreCriteria.MoneyElite:
                        leftData.Add(LanguageKeys.RougelikeObolSpent.Text(), leaderboardData.totalObolSpent);
                        if (leaderboardData.totalObolEarned >= 2000) value = item.score;
                        break;
                }

                if (value > 0)
                {
                    rightData.Add(title, value);
                    totalScore += value;
                }
            }

            for (var i = 0; i < leftContainer.transform.childCount; i++)
            {
                var child = leftContainer.transform.GetChild(i).gameObject;
                if(!child.activeSelf) continue;
                Destroy(child);
            }
            
            for (var i = 0; i < rightContainer.transform.childCount; i++)
            {
                var child = rightContainer.transform.GetChild(i).gameObject;
                if(!child.activeSelf) continue;
                Destroy(child);
            }
            

            foreach (var item in leftData)
            {
                var title = Instantiate(_textline, leftContainer.transform);
                title.gameObject.SetActive(true);
                var value = title.transform.GetChild(0).GetComponent<TextMeshProUGUI>();
                title.text = item.Key;
                value.text = item.Value.ToString();
            }
            if (_refresher1 != null) _refresher1.RefreshContentFitters();

            foreach (var item in rightData)
            {
                var title = Instantiate(_textline, rightContainer.transform);
                title.gameObject.SetActive(true);
                var value = title.transform.GetChild(0).GetComponent<TextMeshProUGUI>();
                title.text = item.Key;
                value.text = $"{item.Value} Pts";
            }
            if (_refresher2 != null) _refresher2.RefreshContentFitters();
            if (_score != null) _score.text = $"{totalScore} Pts";
        }

        public void ShowRewardSection()
        {
            _throttle.Run(() =>
            {
                var rewards = Common.gameConfig?.Rougelike?.RunRewardedResources;
                if (rewards == null || rewards.Count <= 0)
                {
                    Return();
                    return;
                }
                var obtainableItems = new List<ObtainableItem>();
                foreach (var (id, quantity) in rewards)
                {
                    obtainableItems.Add(new ObtainableItem() {id = id, quantity = quantity});
                }
                if (ModalController.Instance == null)
                {
                    Return();
                    return;
                }
                ModalController.Instance.ShowObtainableItems(obtainableItems, ObtainableItemType.Resource, LanguageKeys.CommonObtainReward.Text(),
                    OnClaim1: Return, maxColumns: 5);
            });
        }

        public void ShowSummarySection()
        {
            _section1.SetActive(true);
            RenderStats();
        }

        public void Return()
        {
            _throttle.ResetTimer();
            _throttle.Run(async () =>
            {
                if (RougelikeController.IsProcessing) return;
                await Common.gameConfig.Rougelike.CleanUp();
                Common.LoadScene(GameScenes.BaseScene);
            });
            
        }
    }
}