using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Game.Rougelike.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Rougelike.Subscenes
{
    public class RougelikeShopSubscene : MonoBehaviour
    {

        [Header("Panels")] 
        [SerializeField] private GameObject _categoryPanel;
        [SerializeField] private ShopRuneSection _runePanel;
        [SerializeField] private ShopRelicSection _relicPanel;
        [SerializeField] private ShopPotionSection _potionPanel;

        [Header("Modals")] 
        [SerializeField] private GameObject _runeRemovalModalTemplate;

        [Header("Buttons")] 
        [SerializeField] private Button _btnExit;
        [SerializeField] private Button _btnReturn;

        [Header("Tooltips")] [SerializeField] private MiniTooltip _miniTooltip;
        [SerializeField] private PotionTooltip _potionTooltip;
        [SerializeField] private RelicTooltip _relicTooltip;

        [Header("Debug view")] [SerializeField]
        private TextMeshProUGUI _discountAmount;

        private List<GameObject> _panels;

        private async void Awake()
        {
            _panels = new List<GameObject>()
            {
                _categoryPanel,
                _runePanel.gameObject,
                _relicPanel.gameObject,
                _potionPanel.gameObject
            };
            _discountAmount.text = $"Total discount: {await Common.gameConfig.Rougelike.GetShopDiscountPercentage() * 100}% | Random value (FIXED): 0.75";
            _discountAmount.gameObject.SetActive(RougelikeController.IsInDebugMode);
        }

        public void ToggleCategoryPanel(bool shown)
        {
            _panels.ForEach(go => go.SetActive(false));
            _categoryPanel.SetActive(shown);

            _btnExit.gameObject.SetActive(shown);
            _btnReturn.gameObject.SetActive(!shown);
        }

        public void GoToCategoryPanel()
        {
            ToggleCategoryPanel(true);
            CleanUpTooltips();
        }

        public void GoToRunePanel()
        {
            ToggleCategoryPanel(false);
            _runePanel.gameObject.SetActive(true);
        }

        public void GoToRelicPanel()
        {
            ToggleCategoryPanel(false);
            _relicPanel.gameObject.SetActive(true);
        }

        public void GoToPotionPanel()
        {
            ToggleCategoryPanel(false);
            _potionPanel.gameObject.SetActive(true);
        }

        public void GoToRuneRemoval()
        {
            ModalController.Instance?.OpenModal(_runeRemovalModalTemplate);
        }

        private void CleanUpTooltips()
        {
            _miniTooltip.ShowDetail(false);
            _potionTooltip.ShowDetail(false);
            _relicTooltip.ShowDetail(false);
        }

        public void Exit()
        {
            ModalController.Instance?.ShowConfirm(LanguageKeys.RoguelikeDialogLeaveWarningTitle.Text(),"Shop will not accessible once you leave!\n Choose wisely.",
                okText: LanguageKeys.RoguelikeLeaveBtn.Text(),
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
    }
}