using System.Linq;
using System.Threading.Tasks;
using Game.Rougelike.Entities;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Rougelike.Modals
{
    public class RougelikeLootModal : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _itemName;
        [SerializeField] private TextMeshProUGUI _itemDesc;
        [SerializeField] private Image _itemImg;
        
        private bool _isProcessing = false;
        private MapEngageLootData _data;

        public MapEngageLootData Data
        {
            get => _data;
            set
            {
                _data = value;
                Render();
            }
        }

        private void Render()
        {
            switch (_data.type)
            {
                case RougelikeRewardType.Relics:
                {
                    StartCoroutine(Common.RenderRelic(_data.id, _itemImg));
                    var item = Common.RougelikeItemsData.Relics.First(r => r.id == _data.id);
                    _itemName.text = item.LocaleDisplayData.name;
                    _itemDesc.text = item.LocaleDisplayData.desc;
                    
                    break;
                }
                case RougelikeRewardType.Potions:
                {
                    StartCoroutine(Common.RenderPotion(_data.id, _itemImg));
                    var item = Common.RougelikeItemsData.Potions.First(r => r.id == _data.id);
                    _itemName.text = item.LocaleDisplayData.name;
                    _itemDesc.text = item.LocaleDisplayData.desc;
                    break;
                }
                case RougelikeRewardType.Resources:
                {
                    StartCoroutine(Common.RenderResourceIcon(_data.id, _itemImg));
                    var item = Common.gameConfig.Resources.First(r => r.id == _data.id);
                    _itemName.text = item.name;
                    _itemDesc.text = item.desc;
                    
                    break;
                }
            }
        }
        
        public async void Claim()
        {
            if (_isProcessing) return;
            _isProcessing = true;
            
            bool rs = false;
            var itemName = "";
            switch (_data.type)
            {
                case RougelikeRewardType.Potions:
                {
                    if (!RougelikeController.CanClaimMorePotions)
                    {
                        ModalController.Instance?.ShowAlert(LanguageKeys.DialogUnknownErrorTitle.Text(), LanguageKeys.SacrAltaEggDialogErrorOutOfSlotEggTitle.Text());
                        break;
                    }
                    rs = await Common.gameConfig.Rougelike.ClaimPotion(_data.id);
                    itemName = Common.RougelikeItemsData.Potions.First(i => i.id == _data.id).LocaleDisplayData.name;
                    break;
                }
                case RougelikeRewardType.Resources:
                {
                    rs = await Common.gameConfig.Rougelike.ClaimResource(_data.id);
                    itemName = Common.gameConfig.Resources.First(i => i.id == _data.id).name;
                    break;
                }
                case RougelikeRewardType.Relics:
                {
                    rs = await Common.gameConfig.Rougelike.ClaimRelic(_data.id);
                    itemName = Common.RougelikeItemsData.Relics.First(i => i.id == _data.id).LocaleDisplayData.name;
                    break;
                }
            }

            if (!rs)
            {
                _isProcessing = false;
                return;
            }
            
            // Show claimed item
            ModalController.Instance?.ShowAlert(LanguageKeys.RougelikeLootClaim.Text(), $"<color={GameConfig.HIGHLIGHT_COLOR}>{itemName}</color> "+LanguageKeys.RougelikeClaim.Text(),
                onOk: async () =>
                {
                    _isProcessing = false;
                    await LeaveNode();

                });
        }

        private async Task LeaveNode()
        {
            await Common.gameConfig.Rougelike.LeaveNode();
            ModalController.Instance?.CloseModal();
        }
        
        public void Back()
        {
            ModalController.Instance?.CloseModal();
        }
    }
}