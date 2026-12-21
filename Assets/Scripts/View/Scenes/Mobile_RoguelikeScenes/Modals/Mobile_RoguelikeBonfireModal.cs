using System;
using System.Threading.Tasks;
using Game.Constants;
using Game.Rougelike.Constants;
using Game.Rougelike.Entities;
using Game.Rougelike.Modals;
using UnityEngine;
using UnityEngine.Serialization;

namespace Mobile.UI.Roguelike.Modals
{
    public class Mobile_RoguelikeBonfireModal : MonoBehaviour
    {
        private bool _isProcessing = false;
        [SerializeField] private SelectionButton _btnRest; 
        [SerializeField] private SelectionButton _btnDig;
        [SerializeField] private SelectionButton _btnRevive;
        [SerializeField] private SelectionButton _btnRemove;
        [SerializeField] private ContentFitterRefresh _btnRevivePriceRefresher;


        [Header("Modal")] [SerializeField] private Mobile_RoguelikeBonfireRemoveRuneModal _runeRemovalModalTemplate;

        private Throttle _throttle = new(1);

        private void Awake()
        {
            _btnDig.gameObject.SetActive(false);
            _btnRemove.gameObject.SetActive(false);
        }

        private async void Start()
        {
            if ((await Common.gameConfig.Rougelike.ProcessRelic(RougelikeRelics.GoldenShovel, UsageType.OnTrigger)).result)
            {
                _btnDig.gameObject.SetActive(true);
            }
            if ((await Common.gameConfig.Rougelike.ProcessRelic(RougelikeRelics.RecycleBin, UsageType.OnTrigger)).result)
            {
                _btnRemove.gameObject.SetActive(true);
            }
            _btnRevive.SetText(subtitle: Common.gameConfig.Rougelike.GetBonfireRevivePrice().ToString(), shouldHideNull: false);
            _btnRevivePriceRefresher.RefreshContentFitters();
        }
        
        public void Back()
        {
            // ModalController.Instance?.ShowConfirm(LanguageKeys.RoguelikeDialogLeaveWarningTitle.Text(), LanguageKeys.RoguelikeMapBonfireDialogWarningMsg.Text(),
            //     okText:  LanguageKeys.RoguelikeLeaveBtn.Text(),
            //     cancelText:LanguageKeys.RoguelikeStayBtn.Text(),
            //     onOk: async () =>
            //     {
            //         await LeaveNode();
            //     }, shouldCloseAfterOk: true);
            ModalController.Instance?.CloseModal();

        }
        
        private async Task LeaveNode()
        {
            await Common.gameConfig.Rougelike.LeaveNode();
            ModalController.Instance?.CloseModal();
        }
        
        public  void Rest()
        {
            _throttle.Run(async () =>
            {
                if (_isProcessing) return;
                _isProcessing = true;
            
                var healed = await Common.gameConfig.Rougelike.GetBonfireBuff();
                if (!healed)
                {
                    _isProcessing = false;
                    await LeaveNode();
                    return;
                }
                await LeaveNode();

                ModalController.Instance?.ShowAlert(LanguageKeys.RoguelikeMapDialogBonfireHealTitle.Text(), LanguageKeys.RoguelikeMapDialogBonfireHealMsg.Text(), 
                    onOk: () =>
                    {
                        _isProcessing = false;
                        ModalController.Instance?.CloseModal();
                    });
            });
        }

        public void RemoveRune()
        {
            _throttle.Run(() =>
            {
                ModalController.Instance?.OpenModal(_runeRemovalModalTemplate.gameObject);
            });
        }

        public void Revive()
        {
            _throttle.Run(async () =>
            {
                if (_isProcessing) return;
                _isProcessing = true;
            
                var rs = await Common.gameConfig.Rougelike.ReviveBonfire();
                if (!rs)
                {
                    _isProcessing = false;
                    ModalController.Instance?.ShowAlert(LanguageKeys.RoguelikeDialogLeaveWarningTitle.Text(), LanguageKeys.RougelikeNotEnoughObol.Text());
                    return;
                }
                await LeaveNode();
                ModalController.Instance?.ShowAlert(LanguageKeys.BattlepassDialogPremiumPassPlusSuccessTitle.Text(), LanguageKeys.RougelikeSuccessRevivedUnit.Text(), 
                    onOk: () =>
                    {
                        _isProcessing = false;
                        ModalController.Instance?.CloseModal();
                    });
            });
        }
        
        
        public  void Dig()
        {
            _throttle.Run(async () =>
            {
                if (_isProcessing) return;
                _isProcessing = true;

                var relicId = await Common.gameConfig.Rougelike.GetBonfireRelic();
                if (!string.IsNullOrEmpty(relicId))
                {
                    await Common.gameConfig.Rougelike.ClaimRelic(relicId);
                }
                await LeaveNode();

                // Show relic reward
                ModalController.Instance?.ShowAlert(LanguageKeys.RougelikeCollectRelic.Text(), $"{LanguageKeys.RougelikeClaim.Text()} ({relicId})",
                    onOk: () =>
                    {
                        _isProcessing = false;
                        ModalController.Instance?.CloseModal();
                    });
            });
        }
    }
}