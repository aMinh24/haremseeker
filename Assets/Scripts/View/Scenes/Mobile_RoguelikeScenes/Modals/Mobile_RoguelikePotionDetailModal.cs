using Game.Rougelike.Entities;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Mobile.UI.Roguelike.Modals
{
    public class Mobile_RoguelikePotionDetailModal : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _desc;
        [SerializeField] private Image _img;
        [SerializeField, ReadOnly] private PotionData _data;
        [SerializeField] private Button _btnUse;


        [SerializeField, ReadOnly] private bool _isProcessing = false;
        private Throttle _throttle = new(1);

        public PotionData Data
        {
            get => _data;
            set
            {
                _data = value;
                if (_data == null)
                {
                    ModalController.Instance?.ShowAlert("Error", "Something went wrong!",
                        onOk: () => { ModalController.Instance?.CloseModal(); });
                    return;
                }

                Render();
            }
        }

        public void Use()
        {
            _throttle.Run( async () =>
            {
                if (_isProcessing) return;
                _isProcessing = true;
                if (!(await Common.gameConfig.Rougelike.ProcessPotion(_data.id)).result)
                {
                    ModalController.Instance?.ShowAlert("Error", $"Action failed!");
                    _isProcessing = false;
                    return;
                }

                ModalController.Instance?.ShowAlert(LanguageKeys.BattlepassDialogPremiumPassPlusSuccessTitle.Text(), LanguageKeys.RougelikeUsePotion.Text(),
                    onOk: () => { ModalController.Instance?.CloseModal(); });
            });
            
        }

        public void Remove()
        {
            _throttle.Run(() =>
            {
                if (_isProcessing) return;
                ModalController.Instance?.ShowConfirm(
                    LanguageKeys.RoguelikeDialogLeaveWarningTitle.Text(), 
                    LanguageKeys.RougelikeRemovePotion.Text(),
                    okText: LanguageKeys.CommonRemoveBtn.Text(),
                    cancelText: LanguageKeys.CommonCancelBtn.Text(),
                    onOk: async () =>
                    {
                        _isProcessing = true;
                        // remove potion
                        if (await Common.gameConfig.Rougelike.RemovePotion(_data.id))
                        {
                            ModalController.Instance.CloseModal();
                        }
                    }, shouldCloseAfterOk: true);
            });
        }

        private void Render()
        {
            StartCoroutine(Common.RenderPotion(_data.id, _img));
            _name.text = _data.LocaleDisplayData.name;
            _desc.text = _data.LocaleDisplayData.desc;
            _btnUse.interactable = _data.isUsable;
        }


        public void Exit()
        {
            ModalController.Instance?.CloseModal();
        }
    }
}