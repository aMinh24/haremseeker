using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Game.Rougelike.UI;
using Mobile.UI.Roguelike;
using Mobile.UI.Roguelike.Subscenes;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Rougelike.Subscenes
{
    public class Mobile_RoguelikeShop : MonoBehaviour
    {
        [SerializeField, ReadOnly] private bool _isProcessing = false;

        [Header("Panels")] 
        [SerializeField] private GameObject _categoryPanel;
        [SerializeField] private Mobile_ShopRuneSection _runePanel;
        [SerializeField] private Mobile_ShopRelicSection _relicPanel;
        [SerializeField] private Mobile_ShopPotionSection _potionPanel;
        
        [Header("Footer")] 
        [SerializeField] private GameObject _footer;
        [SerializeField] private GameObject _subFooter;
        [SerializeField] private TextMeshProUGUI _subFooterTitle;

        [Header("Modals")] 
        [SerializeField] private GameObject _runeRemovalModalTemplate;

        [Header("Tooltips")] [SerializeField] private MiniTooltip _miniTooltip;

        [Header("Debug view")] [SerializeField]
        private TextMeshProUGUI _discountAmount;

        private List<GameObject> _panels;
        private Throttle _throttle = new(1);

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
            ToggleCategoryPanel(true);
        }

        public void ToggleCategoryPanel(bool shown)
        {
            _panels.ForEach(go => go.SetActive(false));
            _categoryPanel.SetActive(shown);
            
            _footer.SetActive(shown);
            _subFooter.SetActive(!shown);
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
            _subFooterTitle.text = LanguageKeys.RoguelikeShopRunes.Text();
        }

        public void GoToRelicPanel()
        {
            ToggleCategoryPanel(false);
            _relicPanel.gameObject.SetActive(true);
            _subFooterTitle.text = LanguageKeys.RoguelikeShopRelics.Text();
        }

        public void GoToPotionPanel()
        {
            ToggleCategoryPanel(false);
            _potionPanel.gameObject.SetActive(true);
            _subFooterTitle.text = LanguageKeys.RoguelikeShopPotions.Text();

        }

        public void GoToRuneRemoval()
        {
            _throttle.Run(() =>
            {
                ModalController.Instance?.OpenModal(_runeRemovalModalTemplate);
            });
        }

        private void CleanUpTooltips()
        {
            _miniTooltip.ShowDetail(false);
        }

        public void Exit()
        {
            if (_isProcessing) return;
            _throttle.Run(() =>
            {
                ModalController.Instance?.ShowConfirm(LanguageKeys.RoguelikeDialogLeaveWarningTitle.Text(),LanguageKeys.RougelikeShopSubseneLeave.Text(),
                    okText: LanguageKeys.RoguelikeLeaveBtn.Text(),
                    cancelText: LanguageKeys.RoguelikeStayBtn.Text(),
                    onOk: async () =>
                    {
                        await LeaveNode();
                    }, shouldCloseAfterOk: true);
            });
        }
        
        private async Task LeaveNode()
        {
            _isProcessing = true;
            await Common.gameConfig.Rougelike.LeaveNode();
            ModalController.Instance?.CloseModal();
        }
    }
}