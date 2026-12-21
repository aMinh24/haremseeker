using System;
using System.Threading.Tasks;
using Game.Constants;
using Game.Rougelike.Constants;
using Game.Rougelike.Entities;
using UnityEngine;

namespace Game.Rougelike.Modals
{
    public class RougelikeBonfireModal : MonoBehaviour
    {
        private bool _isProcessing = false;
        [SerializeField] private SelectionButton _btnRest; 
        [SerializeField] private SelectionButton _btnDig;
        [SerializeField] private SelectionButton _btnRemove;

        [Header("Modal")] [SerializeField] private RougelikeBonfireRuneRemovalModal _runeRemovalModalTemplate;

        private async void Awake()
        {
            if ((await Common.gameConfig.Rougelike.ProcessRelic(RougelikeRelics.GoldenShovel, UsageType.OnTrigger)).result)
            {
                _btnDig.gameObject.SetActive(true);
            }
            if ((await Common.gameConfig.Rougelike.ProcessRelic(RougelikeRelics.RecycleBin, UsageType.OnTrigger)).result)
            {
                _btnRemove.gameObject.SetActive(true);
            }
        }

        public void Back()
        {
            ModalController.Instance?.ShowConfirm(LanguageKeys.RoguelikeDialogLeaveWarningTitle.Text(), LanguageKeys.RoguelikeMapBonfireDialogWarningMsg.Text(),
                okText:  LanguageKeys.RoguelikeLeaveBtn.Text(),
                cancelText:LanguageKeys.RoguelikeStayBtn.Text(),
                onOk: async () =>
                {
                    await LeaveNode();
                }, shouldCloseAfterOk: true);
        }
        
        private async Task LeaveNode()
        {
            await Common.gameConfig.Rougelike.LeaveNode();
            ModalController.Instance?.CloseModal();
        }
        
        public async void Rest()
        {
            if (_isProcessing) return;
            _isProcessing = true;
            
            var healed = await Common.gameConfig.Rougelike.GetBonfireBuff();
            await LeaveNode();
            if (!healed)
            {
                _isProcessing = false;
                return;
            }

            ModalController.Instance?.ShowAlert(LanguageKeys.RoguelikeMapDialogBonfireHealTitle.Text(), LanguageKeys.RoguelikeMapDialogBonfireHealMsg.Text(), 
                onOk: () =>
                {
                    _isProcessing = false;
                    ModalController.Instance?.CloseModal();
                });
        }

        public void RemoveRune()
        {
            ModalController.Instance?.OpenModal(_runeRemovalModalTemplate.gameObject, modal =>
            {
                
            });
        }
        
        public async void Dig()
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
            ModalController.Instance?.ShowAlert(LanguageKeys.RougelikeCollectRelic.Text(), $"{LanguageKeys.RougelikeClaim.Text()} ({relicId}) ",
                onOk: () =>
                {
                    _isProcessing = false;
                    ModalController.Instance?.CloseModal();
                });
        }
        
        
    }
}