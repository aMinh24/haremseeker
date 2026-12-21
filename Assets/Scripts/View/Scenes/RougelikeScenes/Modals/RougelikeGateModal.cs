using System;
using System.Linq;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Rougelike.Modals
{
    public class RougelikeGateModal : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private TextMeshProUGUI _desc;
        [SerializeField] private SelectionButton _btnClaim;
        [SerializeField] private SelectionButton _btnBribe;
        [SerializeField] private ContentFitterRefresh _refresher;


        private void Awake()
        {
            _btnClaim.Interactable = false;
        }

        private string _itemId;

        public string ItemId
        {
            get => _itemId;
            set
            {
                _itemId = value;
                Render();
            }
        }

        private async void Render()
        {
            var quest  = Common.RougelikeItemsData.GateQuests.First(q => q.id == _itemId);
            var values = Common.gameConfig.Rougelike.GetGateProgressValue(quest);
            _title.text = quest.name;
            _desc.text = quest.desc.Replace("{{{var}}}", values[0].ToString());
            _btnClaim.SetText(null, $"{values[1]}/{values[0]}", false);
            _btnClaim.Interactable = Common.gameConfig.Rougelike.CanPassGate(values);
            _btnBribe.SetText(subtitle: Common.gameConfig.Rougelike.GetGatekeeperBribablePrice().ToString(), shouldHideNull: false);
            _refresher.RefreshContentFitters();
        }

        public async void Claim()
        {
            if (!await Common.gameConfig.Rougelike.ProcessPassingGate(_itemId))
            {
                ModalController.Instance?.ShowAlert("Error", "Failed action!");
                return;
            }
            ModalController.Instance?.CloseModal();
            ModalController.Instance?.ShowAlert(LanguageKeys.BattlepassDialogPremiumPassSuccessTitle.Text(), LanguageKeys.RougelikeJoinGate.Text());
        }

        public async void Bribe()
        {
            if (!Common.gameConfig.Rougelike.HasEnoughObol(Common.gameConfig.Rougelike.GetGatekeeperBribablePrice()))
            {
                ModalController.Instance?.ShowAlert(LanguageKeys.CardDeskDialogErrorEqlLimitTitle.Text(), LanguageKeys.CommonInvalidAmount.Text());
                return;
            }
            
            if (!await Common.gameConfig.Rougelike.BribeTheGatekeeper())
            {
                ModalController.Instance?.ShowAlert("Error", "Action failed!");
                return;
            }
            
            ModalController.Instance?.CloseModal();
            ModalController.Instance?.ShowAlert(LanguageKeys.BattlepassDialogPremiumPassSuccessTitle.Text(), LanguageKeys.RougelikeJoinGate.Text());
        }

        public void Back()
        {
            ModalController.Instance?.CloseModal(); 
        }
    }
}