using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Game.Rougelike.Entities;
using Game.Rougelike.Modals;
using Game.Rougelike.Subscenes;
using Mobile.UI.Roguelike.Modals;
using Mobile.UI.Roguelike.Subscenes;
using NaughtyAttributes;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Game.Rougelike.UI
{
    public class RougelikeMapSceneController : MonoBehaviour
    {
        [SerializeField] public bool IsMobile;
        [SerializeField] private RougelikeMapRenderer _mapRenderer;
        [SerializeField] private GameObject Loader;
        [SerializeField] private Button _btnReset;
        
        [Header("MiniMap")] 
        [SerializeField] private Button _btnMinimap;
        [SerializeField] private MiniMap _miniMap;
        [SerializeField, ReadOnly] private bool _isShowingMinimap = false; 

        [Header("Modals")] 
        [SerializeField] private GameObject _relicsModalTemplate;
        [SerializeField] private GameObject _runesModalTemplate;
        [FormerlySerializedAs("_runeDuplicateModalTemplate")] [SerializeField] private GameObject _runeDuplicationModalTemplate;
        [SerializeField] private GameObject _ingameFirstRuneSelectionModalTemplate;
        [SerializeField] private GameObject _statViewerModalTemplate;
        [SerializeField] private GameObject _potionRewardModalTemplate;
        
        [Header("Other")] 
        [SerializeField] private Image _mapOverlay;
        [SerializeField] private float _fadeInDuration;
        [SerializeField] private RougelikeSummarySubscene _summarySubscene;
        [SerializeField] private Mobile_RoguelikeSummary _mobileSummarySubscene;
        [SerializeField] private DebugMenu _debugMenu;
        [SerializeField] private InputField _magicDebugInput;

        [Button]
        private void ShowRewards()
        {
            ModalController.Instance.ShowObtainableItems(new List<ObtainableItem>()
            {
                new ObtainableItem() {id = "R-01", quantity = 2},
                new ObtainableItem() {id = "R-02", quantity = 2},
                new ObtainableItem() {id = "R-03", quantity = 2},
                new ObtainableItem() {id = "R-04", quantity = 2},
                new ObtainableItem() {id = "R-05", quantity = 2},
           }, ObtainableItemType.Resource, maxColumns: 5);
        }
        
        
        [Button]
        private async void CleanUp()
        {
            ModalController.Instance?.ShowConfirm(LanguageKeys.RoguelikeDialogLeaveWarningTitle.Text(), LanguageKeys.RougelikeHardReset_2.Text(),
                onOk: () =>
                {
                    Common.gameConfig.Rougelike.CleanUp();
                    Common.LoadScene(GameScenes.BaseScene);
                });
        }

        [Header("Debug item menu")] 
        [SerializeField] private string _relicId;
        [SerializeField] private string _potionId;
        [SerializeField] private string _trapId;
        [SerializeField] private float _hpPercentage;
        [SerializeField] private List<PotionRarity> _potionRarities = null;
        [SerializeField] private List<RelicRarity> _relicRarities = null;

        private void Awake()
        {
            if (_mapRenderer != null) _mapRenderer.SceneController = this;
            if (_debugMenu != null) _debugMenu.gameObject.SetActive(false);
            var form = _magicDebugInput != null ? _magicDebugInput.GetComponentInChildren<FormController>() : null;
            if (form != null) form.OnSubmit = ProcessMagicInput;
        }

        [Button]
        public void HardReset()
        {
            ModalController.Instance?.ShowConfirm(LanguageKeys.RoguelikeDialogLeaveWarningTitle.Text(),LanguageKeys.RougelikeHardReset_1.Text(),
                onOk: async () =>
                {
                    Loader.SetActive(true);
                    await Common.gameConfig.Rougelike.CleanUp();
                    Common.LoadScene(GameScenes.BaseScene);
                });
        }

   
        [Button]
        private void ToggleTestingMode()
        {
            Common.gameConfig.Rougelike.IsTesting = !Common.gameConfig.Rougelike.IsTesting;
        }

        [Button]
        public void SetHp()
        {
            foreach (var key in Common.gameConfig.Rougelike.PlayerData.unitHps.Keys.ToList())
            {
                Common.gameConfig.Rougelike.PlayerData.unitHps[key] = _hpPercentage;
            }
        }

        [Button]
        private async void GetRelic()
        {
            if (string.IsNullOrEmpty(_relicId))
            {
                ModalController.Instance?.ShowAlert("No relic id found!");
                return;
            }
            await Common.gameConfig.Rougelike.ClaimRelic(_relicId);
        }
        
        [Button]
        private async void GetPotion()
        {
            if (string.IsNullOrEmpty(_potionId))
            {
                ModalController.Instance?.ShowAlert("No potion id found!");
                return;
            }
            await Common.gameConfig.Rougelike.ClaimPotion(_potionId);
        }
        
        [Button]
        private void GetTrap()
        {
            _mapRenderer.GetTrap(_trapId);
        }
        
        [Button]
        public async void GetARune()
        {
            await Common.gameConfig.Rougelike.ClaimRune(Common.gameConfig.Rougelike.GetRunes(1).First().id);
        }
        
        [Button]
        public async void GetObol()
        {
            await Common.gameConfig.Rougelike.AdjustObolByAmount(500, false);
        }
        
        [Button]
        public async void GetAPotion()
        {
            await Common.gameConfig.Rougelike.ClaimPotion(Common.gameConfig.Rougelike.GetPotions(1, new Dictionary<float, List<PotionRarity>>()
            {
                {100, _potionRarities}
            }).First().id);
        }
        
        [Button]
        private async void GetAPotionWithPopup()
        {
            var potion = Common.gameConfig.Rougelike.GetPotions(1, new Dictionary<float, List<PotionRarity>>()
            {
                { 100, _potionRarities }
            }).First();
            ModalController.Instance?.OpenModal(_potionRewardModalTemplate, modal =>
            {
                modal.GetComponent<PotionRewardModal>().Data = potion;
            });
        }
        
        
        [Button]
        public async void GetARelic()
        {
            await Common.gameConfig.Rougelike.ClaimRelic(Common.gameConfig.Rougelike.GetRelics(1, new Dictionary<float, List<RelicRarity>>()
            {
                {100, _relicRarities}
            }).First().id);
        }
        
        [Button("[TEST] Get relics")]
        public async void TestRelicsWithException()
        {
            await Common.gameConfig.Rougelike.ClaimRelic(Common.gameConfig.Rougelike.GetRelics(1, excludedIds: new List<string>() {"RR-17", "RR-40"}).First().id);
        }

        [Button]
        public async void GetTorch()
        {
            await Common.gameConfig.Rougelike.AdjustTorchByAmount(10);
        }

        [Button]
        public async void SpendAllTorch()
        {
            await Common.gameConfig.Rougelike.AdjustTorchByAmount(-1 * Common.gameConfig.Rougelike.PlayerData.lightFuel);
        }
        
        [Button]
        public async void RemoveAllRelic()
        {
            await Common.gameConfig.Rougelike.RemoveRelics();
        }
        
        [Button]
        public async void RemoveAllPotion()
        {
            await Common.gameConfig.Rougelike.RemovePotions();
        }

        public void OpenStatViewer()
        {
            ModalController.Instance?.OpenModal(_statViewerModalTemplate);
        }

        private async void Start()
        {
            if (Loader != null) Loader.SetActive(true);

            await UniTask.WaitUntil(() => Common.SceneLoader == null || !Common.SceneLoader.IsLoadingScene);
            Logger.NotificationInfo("Rougelike map scene started!");
            

            await RougelikeController.InitDebugMode();
            if (_debugMenu != null) _debugMenu.gameObject.SetActive(false);
            
            if (Common.gameConfig?.Rougelike != null && Common.gameConfig.Rougelike.PlayerData == null)
            {
                await Common.gameConfig.Rougelike.Init(false);
            }
            if (Common.gameConfig?.Rougelike != null && Common.gameConfig.Rougelike.PlayerData == null)
            {
                await Common.gameConfig.Rougelike.Init(true);
                await Common.gameConfig.Rougelike.ImportMaps(Common.gameConfig.Rougelike.GetDemoMap(), true);
                Common.gameConfig.Rougelike.ValidateMapBosses();
                await Common.gameConfig.Rougelike.MoveToMap(shouldLog: false);
            }

            MoveToCurrent();
            if (_mapRenderer != null) _mapRenderer.OnNewMapRequested += HandleOnNewMapRequested;
            if (_btnMinimap != null) _btnMinimap.interactable = true;
            if (_btnReset != null) _btnReset.interactable = true;
            if (Loader != null) Loader.SetActive(false);

            ConfirmItems();
            if (_mapRenderer != null) _mapRenderer.ContinueStory();
            if (Common.gameConfig?.Rougelike?.QueuePotionReward != null && Common.gameConfig.Rougelike.QueuePotionReward.Any())
            {
                Logger.NotificationInfo("Getting queue reward");
                var potion = Common.gameConfig.Rougelike.QueuePotionReward.First();
                Common.gameConfig.Rougelike.QueuePotionReward.RemoveAt(0);
                
                ModalController.Instance?.OpenModal(_potionRewardModalTemplate, modal =>
                {
                    var rewardModal = modal != null ? modal.GetComponent<PotionRewardModal>() : null;
                    if (rewardModal != null) rewardModal.Data = potion;

                });
            }
            
            if (Common.gameConfig?.Rougelike != null)
            {
                Common.gameConfig.Rougelike.OnRunEnded += HandleOnRunEnded;
                Common.gameConfig.Rougelike.OnItemConfirm += ConfirmItems;
            }

        }
        
        

        private void ConfirmItems()
        {
            StartCoroutine(IE_ConfirmItems());
        }

        private IEnumerator IE_ConfirmItems()
        {
            if (Common.gameConfig?.Rougelike?.PlayerData?.applyingRelics == null) yield break;
            foreach (var itemId in Common.gameConfig.Rougelike.PlayerData.applyingRelics.Keys.ToList())
            {
                var item = Common.gameConfig.Rougelike.PlayerData.applyingRelics[itemId];
                if (item.confirmed) continue;
                var claimed = false;
                switch (item.confirmType)
                {
                    case ConfirmType.DuplicateRune:
                    {
                        ModalController.Instance?.OpenModal(_runeDuplicationModalTemplate, modal =>
                            {
                                if (IsMobile)
                                {
                                    var controller = modal.GetComponent<Mobile_RoguelikeDuplicateRuneModal>();
                                    controller.ConfirmingId = itemId;
                                    controller.OnClaimed += () =>
                                    {
                                        claimed = true;
                                    };
                                }
                                else
                                {
                                    var controller =modal.GetComponent<RougelikeRuneDuplicationModal>();
                                    controller.ConfirmingId = itemId;
                                    controller.OnClaimed += () =>
                                    {
                                        claimed = true;
                                    };
                                }
                               
                            }
                        );
                        break;
                    }
                    case ConfirmType.FirstInGameRune:
                    {
                        ModalController.Instance?.OpenModal(_ingameFirstRuneSelectionModalTemplate, modal =>
                        {
                            if (IsMobile)
                            {
                                var controller = modal.GetComponent<Mobile_RoguelikePrioritizeRuneModal>();
                                controller.ConfirmingId = itemId;
                                controller.OnClaimed += () =>
                                {
                                    claimed = true;
                                };
                            }
                            else
                            {
                                var controller = modal.GetComponent<RougelikeRunePrioritizeModal>();
                                controller.ConfirmingId = itemId;
                                controller.OnClaimed += () =>
                                {
                                    claimed = true;
                                };
                            }
                           
                        });
                        break;
                    }
                    default:
                    {
                        Logger.Exception(new Exception("No valid confirm type found!"));
                        claimed = true;
                        break;
                    }
                }

                yield return new WaitUntil(() => claimed);
            }
            yield return null;
        }

        private void OnDestroy()
        {
            if (Common.gameConfig?.Rougelike != null)
            {
                Common.gameConfig.Rougelike.OnRunEnded -= HandleOnRunEnded;
                Common.gameConfig.Rougelike.OnItemConfirm -= ConfirmItems;
            }
        }

        public async void HandleOnNewMapRequested(MapPos newMapCellPos, MapPos newMapInitEntrancePos)
        {
            Logger.Info($"New map teleportable {newMapCellPos} | {newMapInitEntrancePos}");
            Loader.SetActive(true);
            if (!await Common.gameConfig.Rougelike.MoveToMap(newMapCellPos, newMapInitEntrancePos))
            {
                ModalController.Instance?.ShowAlert("Error", "Action failed!");
                Loader.SetActive(false);
                return;
            }

            MoveToCurrent(newMapInitEntrancePos, fadeOutDelay: 0.5f);
        }

        public void MoveToCurrent(MapPos entrancePos = null, float fadeOutDelay = 0f)
        {
            StartCoroutine(IE_AnimateOverlay(() =>
            {
                _mapRenderer.SnapToPos(entrancePos);
            }, () =>
                {
                    Loader.SetActive(false);
                    _miniMap.RenderMap();
                },
            fadeOutDelay));
        }

        private IEnumerator IE_AnimateOverlay(Action onBeforeFadeOut = null, Action onCompleted = null, float fadeOutDelay = 0f)
        {
            if (_mapOverlay != null)
            {
                _mapOverlay.raycastTarget = true;
                // Fade in
                yield return _mapOverlay.DOFade(1, _fadeInDuration).WaitForCompletion();
            }
            if (_mapRenderer != null)
            {
                yield return new WaitUntil(() => _mapRenderer.IsPreloaded);
                _mapRenderer.MiniMapCellMapData = Common.gameConfig?.Rougelike?.CurrentMap;
            }
            yield return null;

            Logger.Info("Render complete!");

            onBeforeFadeOut?.Invoke();
            yield return new WaitForSeconds(fadeOutDelay);
            
            // Fade out
            if (_mapOverlay != null)
            {
                _mapOverlay.DOFade(0, _fadeInDuration);
                _mapOverlay.raycastTarget = false;
            }
            
            onCompleted?.Invoke();
            Logger.Info("Map playable!");

        }

        public void OpenRelicsModal()
        {
            ModalController.Instance?.OpenModal(_relicsModalTemplate);
        }

        public void OpenRunesModal()
        {
            ModalController.Instance?.OpenModal(_runesModalTemplate);
        }

        public void ToggleMinimap()
        {
            _isShowingMinimap = !_isShowingMinimap;
            _miniMap.gameObject.SetActive(_isShowingMinimap);
        }

        public async void ResetRun()
        {
            // ModalController.Instance?.ShowAlert("Error", "Coming soon!");
            ModalController.Instance?.ShowConfirm(
                LanguageKeys.RoguelikeMapDialogConfirmResetTitle.Text(), 
                LanguageKeys.RoguelikeMapDialogConfirmResetMsg.Text(),
                onOk: async () =>
                {
                    Loader.SetActive(true);
                    await Common.gameConfig.Rougelike.ForceEnd();
                    Loader.SetActive(false);
                }, shouldCloseAfterOk: true);
        }

        private void HandleOnRunEnded()
        {
            if (IsMobile && _mobileSummarySubscene != null)
            {
                Instantiate(_mobileSummarySubscene, new Vector3(0, 0), Quaternion.identity);
            }
            else if (!IsMobile && _summarySubscene != null)
            {
                Instantiate(_summarySubscene, new Vector3(0, 0), Quaternion.identity);
            }
        }

        public void Exit()
        {
            Common.LoadScene(GameScenes.BaseScene, onAfterLoad: () =>
            {
                RougelikeController.IsProcessing = false;
            });
        }

        public async void ProcessMagicInput()
        {
            var id = _magicDebugInput.text;
            // Try get relic
            if (Common.RougelikeItemsData.Relics.Any(r => r.id == id) && await Common.gameConfig.Rougelike.ClaimRelic(id))
            {
                var data = Common.RougelikeItemsData.Relics.Where(r => r.id == id).FirstOrDefault();
                ModalController.Instance?.ShowAlert(LanguageKeys.Wow.Text(), LanguageKeys.GotRelic.Text(new object[]{data.LocaleDisplayData.name}));
                return;
            }
            if (Common.RougelikeItemsData.Potions.Any(p => p.id == id) &&await Common.gameConfig.Rougelike.ClaimPotion(id))
            {
               var data = Common.RougelikeItemsData.Potions.Where(r => r.id == id).FirstOrDefault();
                ModalController.Instance?.ShowAlert(LanguageKeys.Wow.Text(),LanguageKeys.GotPotion.Text(new object[]{data.LocaleDisplayData.name}));
                return;
            }
            if (Common.RougelikeItemsData.Traps.Any(t => t.id == id) &&await Common.gameConfig.Rougelike.ClaimTrap(id))
            {
                var data = Common.RougelikeItemsData.Traps.Where(r => r.id == id).FirstOrDefault();
                ModalController.Instance?.ShowAlert(LanguageKeys.Wow.Text(), LanguageKeys.GotTrap.Text(new object[]{data.LocaleDisplayData.name}));
                return;
            }
            
            ModalController.Instance.ShowAlert("Oops!!", "Nothing found!");
        }
    }
}