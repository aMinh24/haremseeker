using System.Linq;
using System.Threading.Tasks;
using Game.Rougelike;
using Game.Rougelike.Constants;
using Game.Rougelike.Entities;
using Game.Rougelike.Modals;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Mobile.UI.Roguelike.Modals
{
    public class Mobile_RoguelikeStoryModal : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private TextMeshProUGUI _desc;
        [SerializeField] private Image _bg;

        [Header("Option buttons")] [SerializeField]
        private SelectionButton _btnPrimaryTemplate;
        [SerializeField] private SelectionButton _btnSecondaryTemplate;
        [SerializeField] private Transform _btnListTF;

        [Header("Modals")] 
        [SerializeField] private GameObject _battleInitModalTemplate;
        [SerializeField] private GameObject _relicRewardModalTemplate;

        private MapEventStoryData _data = null;
        private bool _isProcessing = false;
        private StorySceneData _currentSceneData = null;

        private Throttle _throttle = new(1);

        private async void Start()
        {
            _data = await Common.gameConfig.Rougelike.GetStory(!RougelikeController.IsInStory);

            Logger.Info(JsonConvert.SerializeObject(_data));
            RenderScene(true);
        }

        private void RenderScene(bool init = false)
        {
            if (_data == null)
            {
                Logger.InvalidInfo("No data found!");
                ModalController.Instance?.ShowAlert("Error", "Something went wrong!",
                    onOk: () => { ModalController.Instance?.CloseModal(); });
                return;
            }

            _currentSceneData = _data.data.scenes.FirstOrDefault(s => s.id == _data.currentSceneId);
            _title.text = _currentSceneData.LocaleDisplayData.name;
            _desc.text = _currentSceneData.LocaleDisplayData.desc;
            StartCoroutine(Common.RenderEventBackground(_currentSceneData.bg, _bg, shouldHideBeforeLoad: init));

            ClearButtons();
            RenderButtons();
        }

        private void RenderButtons()
        {
            Logger.Info($"Rendering {_currentSceneData.options.Count} buttons");
            foreach (var option in _currentSceneData.options)
            {
                Logger.Info(JsonConvert.SerializeObject(option));
                var btn = Instantiate(_btnSecondaryTemplate, _btnListTF);
                btn.gameObject.SetActive(true);
                btn.SetText(option.LocaleDisplayData.name);
                btn.OnClick += () =>
                {
                    _throttle.Run(() => StartAction(option));
                };
            }
        }

        private void StartAction(StoryOptionData option)
        {
            if (_isProcessing) return;
            _isProcessing = true;

            if (!string.IsNullOrEmpty(option.LocaleDisplayData.confirmMsg))
            {
                ModalController.Instance?.ShowConfirm(LanguageKeys.RoguelikeDialogLeaveWarningTitle.Text(), option.LocaleDisplayData.confirmMsg,
                    okText: LanguageKeys.CommonContinueBtn.Text(),
                    cancelText: LanguageKeys.CommonCancelBtn.Text(),
                    onOk: () => { ProcessAction(option); },
                    onCancel: () => { _isProcessing = false; },
                    shouldCloseAfterOk: true);
                return;
            }

            ProcessAction(option);
        }

        private async void ProcessAction(StoryOptionData option)
        {
            var shouldReRender = false;
            for (var i = 0; i < option.actions.Count; i++)
            {
                var action = option.actions.ElementAtOrDefault(i);
                if (action == null) continue;

                var shouldSkipNextAction = i >= option.actions.Count;
                Logger.Info(JsonConvert.SerializeObject(action.value));


                switch (action.type)
                {
                    case StoryOptionType.Exit:
                    {
                        shouldSkipNextAction = true;
                        await LeaveNode();
                        return;
                    }
                    case StoryOptionType.GetTorch:
                    {
                        await Common.gameConfig.Rougelike.AdjustTorchByAmount(action.value.ToInt(), false);
                        break;
                    }
                    case StoryOptionType.LoseObol:
                    {
                        await Common.gameConfig.Rougelike.AdjustObolByAmount(-1 * action.value.ToInt(), false, false);
                        break;
                    }
                    case StoryOptionType.GetRune:
                    {
                        var claimableRune = Common.gameConfig.Rougelike.GetRunes(1).First();
                        if (claimableRune == null) break;
                        await Common.gameConfig.Rougelike.ClaimRune(claimableRune.id, false);
                        break;
                    }
                    case StoryOptionType.GetPotion:
                    {
                        var data = JsonConvert.DeserializeObject<StoryPotionReward>(action.value.ToString());
                        var claimablePotionId = data.id ??
                                                Common.gameConfig.Rougelike.GetPotions(1, data.rarityRate).First().id ??
                                                null;
                        if (string.IsNullOrEmpty(claimablePotionId)) break;
                        await Common.gameConfig.Rougelike.ClaimPotion(claimablePotionId, false);
                        break;
                    }
                    case StoryOptionType.GetRelic:
                    {
                        var data = JsonConvert.DeserializeObject<StoryRelicReward>(action.value.ToString());
                        var claimableRelicId = data.id ??
                                               Common.gameConfig.Rougelike.GetRelics(1, data.rarityRate).First()?.id;
                        if (string.IsNullOrEmpty(claimableRelicId)) break;
                        // await Common.gameConfig.Rougelike.ClaimRelic(claimableRelicId, false);
                        ModalController.Instance?.OpenModal(_relicRewardModalTemplate,
                            onBeforeModalSpawn: modal =>
                            {
                                var controller = modal.GetComponent<RougelikeTreasureModal>();
                                controller.ItemId = claimableRelicId;
                            }, showPopupAnimation: false);
                        break;
                    }
                    case StoryOptionType.GetStatusFx:
                    {
                        // Common.gameConfig.Rougelike.AddIngameStatusFxToQueue(new IngameStatusFxInitData()
                        // {
                        //     statusFx = 
                        // });
                        break;
                    }
                    case StoryOptionType.JumpToScene:
                    {
                        shouldSkipNextAction = true;
                        shouldReRender = true;
                        break;
                    }
                    case StoryOptionType.LoseHp:
                    {
                        var percentage = action.value.ToFloat() / 100f;
                        Common.gameConfig.Rougelike.DamageAll(percentage, ActionItemType.Story);
                        break;
                    }
                    case StoryOptionType.ReceiveHp:
                    {
                        var percentage = action.value.ToFloat() / 100f;
                        Common.gameConfig.Rougelike.HealAll(percentage, ActionItemType.Story);
                        break;
                    }
                    case StoryOptionType.Battle:
                    {
                        if (!(await Common.gameConfig.Rougelike.ProcessRelic(RougelikeRelics.AthanasiaMirror, UsageType.OnTrigger)).result)
                        {
                            shouldSkipNextAction = true;
                            float scaleScreen = 1f;
                            if (Common.IsTablet)
                            {
                                scaleScreen = 1f;
                            }
                            else
                            {
                                scaleScreen = 0.88f;
                            }
                            ModalController.Instance?.OpenModal(_battleInitModalTemplate,
                                onBeforeModalSpawn: modal =>
                                {
                                    if (Common.IsTablet)
                                    {
                                        var controller = modal.GetComponent<Tablet_RoguelikeBattleModal>();
                                        var enemiesInitInfo = Common.gameConfig.Rougelike.GetStoryEnemiesInitData(
                                            action.value.ToObject<StoryEnemyData>().type);
                                        controller.EnemiesInitInfo = enemiesInitInfo;
                                        controller.ShowReward = false;
                                        controller.InitBattle();
                                        
                                    }
                                    else
                                    {
                                        var controller = modal.GetComponent<Tablet_RoguelikeBattleModal>();
                                        var enemiesInitInfo = Common.gameConfig.Rougelike.GetStoryEnemiesInitData(
                                            action.value.ToObject<StoryEnemyData>().type);
                                        controller.EnemiesInitInfo = enemiesInitInfo;
                                        controller.ShowReward = false;
                                        controller.InitBattle();
                               
                                    }
                                }, showPopupAnimation: false,scale:scaleScreen);
                            
                        }
                        else
                        {
                            shouldSkipNextAction = false;
                            shouldReRender = true;
                        }
                        break;
                    }
                }

                await Common.gameConfig.Rougelike.ProceedStoryAction(option, i, shouldSkipNextAction);
                if (shouldReRender)
                {
                    _data = await Common.gameConfig.Rougelike.GetStory(false);
                    RenderScene();
                }

                _isProcessing = false;
                if (shouldSkipNextAction) return;
            }
        }

        private void ClearButtons()
        {
            foreach (Transform child in _btnListTF)
            {
                if (!child.gameObject.activeSelf) continue;
                Destroy(child.gameObject);
            }
        }

        private async Task LeaveNode()
        {
            await Common.gameConfig.Rougelike.LeaveNode();
            // reset variable only, no need to save
            await Common.gameConfig.Rougelike.ProceedStoryAction(shouldSave: false);
            _isProcessing = false;
            ModalController.Instance?.CloseModal(this.gameObject);
        }
    }
}