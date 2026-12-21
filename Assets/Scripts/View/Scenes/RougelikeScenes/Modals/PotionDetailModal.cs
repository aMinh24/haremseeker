using Game.Rougelike.Entities;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Rougelike.Modals
{
    public class PotionDetailModal : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _desc;
        [SerializeField] private Image _img;
        [SerializeField, ReadOnly] private PotionData _data;
        [SerializeField] private Button _btnUse;

        public PotionData Data
        {
            get => _data;
            set
            {
                _data = value;
                if (_data == null)
                {
                    ModalController.Instance?.ShowAlert("Error", "Something went wrong!", 
                        onOk: () =>
                        {
                            ModalController.Instance?.CloseModal();
                        });
                    return;
                }
                Render();
            }
        }

        public async void Use()
        {
            if (!(await Common.gameConfig.Rougelike.ProcessPotion(_data.id)).result)
            {
                ModalController.Instance?.ShowAlert("Error", $"Action failed!");
                return;
            }
            
            ModalController.Instance?.ShowAlert(LanguageKeys.BattlepassDialogPremiumPassPlusSuccessTitle.Text(), LanguageKeys.RougelikeUsePotion.Text(),
                onOk: () =>
                {
                    ModalController.Instance?.CloseModal();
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