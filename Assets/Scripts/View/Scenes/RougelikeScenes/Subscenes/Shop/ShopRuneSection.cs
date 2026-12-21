using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Game.Rougelike.Entities;
using UnityEngine;

namespace Game.Rougelike.Subscenes
{
    public class ShopRuneSection : MonoBehaviour
    {
        [SerializeField] private PurchasableRune _itemTemplate;
        [SerializeField] private Transform _listTF;
        [SerializeField] private GameObject _loader;

        private List<PurchasableRune> _items = new List<PurchasableRune>();

        private async void Start()
        {
            // get relics
            _loader.gameObject.SetActive(true);
            await Render(await Common.gameConfig.Rougelike.GetShopRunes());
            _loader.gameObject.SetActive(false);
            
        }

        private async Task Render(List<ShopItemData<CardInfo>> shopItems)
        {
            foreach (var shopItem in shopItems)
            {
                var item = Instantiate(_itemTemplate, _listTF);
                item.gameObject.SetActive(true);
                item.Data = shopItem.itemData;
                item.ItemId = shopItem.itemData.id;
                item.SetPrice(await Common.gameConfig.Rougelike.GetShopDiscountPrice(shopItem.price), shopItem.price);
                item.OnSelected += HandleOnPurchase;
                _items.Add(item);
            }
        }

        private void HandleOnPurchase(string id)
        {
            var purchasedItem = _items.FirstOrDefault(i => i.ItemId == id);
            if (purchasedItem == null) return;
            
            if (!RougelikeController.CanClaimMoreRunes)
            {
                ModalController.Instance?.ShowAlert("Error", "No rune slot left!");
                return;
            }

            if (!Common.gameConfig.Rougelike.HasEnoughObol(purchasedItem.Price))
            {
                ModalController.Instance?.ShowAlert(LanguageKeys.CardDeskDialogErrorEqlLimitTitle.Text(), LanguageKeys.CommonInvalidAmount.Text());
                return;
            }
            
            ModalController.Instance?.ShowConfirm(
                LanguageKeys.RoguelikeDialogLeaveWarningTitle.Text(), 
                LanguageKeys.CommonConfirmBtn.Text(),
                onOk: async () =>
                {
                    _loader.gameObject.SetActive(true);
                    if (await Common.gameConfig.Rougelike.PurchaseRune(id))
                    {
                        Destroy(purchasedItem.gameObject);
                    }
                    _loader.gameObject.SetActive(false);
                }, shouldCloseAfterOk: true);
        }
    }
}