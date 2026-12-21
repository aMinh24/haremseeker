using System.Linq;
using Game.Rougelike.Modals;
using TMPro;
using UnityEngine;

namespace Mobile.UI.Roguelike.Modals
{
    public class Mobile_RoguelikeGateModal : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private TextMeshProUGUI _desc;
        [SerializeField] private SelectionButton _btnClaim;
        [SerializeField] private SelectionButton _btnBribe;
        [SerializeField] private ContentFitterRefresh _refresher;

        private Throttle _throttle = new(1);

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

        private void Render()
        {
            var quest = Common.RougelikeItemsData.GateQuests.First(q => q.id == _itemId);
            var values = Common.gameConfig.Rougelike.GetGateProgressValue(quest);
            _title.text = quest.LocaleDisplayData.name;
            _desc.text = quest.LocaleDisplayData.desc.Replace("{{{var}}}", values[0].ToString());
            _btnClaim.Interactable = Common.gameConfig.Rougelike.CanPassGate(values);
            _btnBribe.SetText(subtitle: Common.gameConfig.Rougelike.GetGatekeeperBribablePrice().ToString(),
                shouldHideNull: false);
            _refresher.RefreshContentFitters();
        }

        public void Claim()
        {
            _throttle.Run(async () =>
            {
                if (!await Common.gameConfig.Rougelike.ProcessPassingGate(_itemId))
                {
                    ModalController.Instance?.ShowAlert("Error", "Failed action!");
                    return;
                }

                ModalController.Instance?.CloseModal(gameObject);
                ModalController.Instance?.ShowAlert(LanguageKeys.BattlepassDialogPremiumPassSuccessTitle.Text(), LanguageKeys.RougelikeJoinGate.Text());
            });
        }

        public  void Bribe()
        {
            _throttle.Run( async() =>
            {
                if (!Common.gameConfig.Rougelike.HasEnoughObol(Common.gameConfig.Rougelike.GetGatekeeperBribablePrice()))
                {
                    ModalController.Instance?.ShowAlert(LanguageKeys.CardDeskDialogErrorEqlLimitTitle.Text(), LanguageKeys.CommonInvalidAmount.Text());
                    return;
                }

                if (!await Common.gameConfig.Rougelike.BribeTheGatekeeper())
                {
                    ModalController.Instance?.ShowAlert(LanguageKeys.CardDeskDialogErrorEqlLimitTitle.Text(), "Action failed!");
                    return;
                }

                ModalController.Instance?.CloseModal(gameObject);
                ModalController.Instance?.ShowAlert(LanguageKeys.BattlepassDialogPremiumPassSuccessTitle.Text(), LanguageKeys.RougelikeJoinGate.Text());
            });
        }

        public void Exit()
        {
            ModalController.Instance?.CloseModal(gameObject);
        }
    }
}