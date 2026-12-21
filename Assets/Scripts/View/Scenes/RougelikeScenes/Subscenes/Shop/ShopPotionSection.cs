using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Game.Rougelike.Entities;
using UnityEngine;

namespace Game.Rougelike.Subscenes
{
    public class ShopPotionSection : MonoBehaviour
    {
        [SerializeField] private PurchasablePotion _itemTemplate;
        [SerializeField] private Transform _listTF;
        [SerializeField] private GameObject _loader;
        [SerializeField] private PotionTooltip _tooltip;


        private List<PurchasablePotion> _items = new List<PurchasablePotion>();

        private async void Start()
        {
            // get relics
            _loader.gameObject.SetActive(true);
            await Render(await Common.gameConfig.Rougelike.GetShopPotions());
            _loader.gameObject.SetActive(false);
        }
        
        private void HandleOnToggleHover(PurchasablePotion hoveringItem, bool isHovering)
        {
            if (!isHovering)
            {
                _tooltip.ShowDetail(false);
                return;
            }

            var index = _items.FindIndex(item => item.ItemId == hoveringItem.ItemId);
            var direction = index < GameConfig.Roguelike.MAX_SHOP_RELIC / 2
                ? PotionTooltip.TailDirection.Left
                : PotionTooltip.TailDirection.Right;
            _tooltip.ShowDetail(hoveringItem.Data, direction, (RectTransform) hoveringItem.transform);
        }

        private async Task Render(List<ShopItemData<PotionData>> shopItems)
        {
            foreach (var shopItem in shopItems)
            {
                var item = Instantiate(_itemTemplate, _listTF);
                item.gameObject.SetActive(true);
                item.Data = shopItem.itemData;
                item.ItemId = shopItem.itemData.id;
                item.SetPrice(await Common.gameConfig.Rougelike.GetShopDiscountPrice(shopItem.price), shopItem.price);
                item.OnSelected += HandleOnPurchase;
                item.OnToggleHover += HandleOnToggleHover;

                _items.Add(item);
            }
        }

        private void HandleOnPurchase(string id)
        {
            var purchasedItem = _items.FirstOrDefault(i => i.ItemId == id);
            if (purchasedItem == null) return;

            if (!RougelikeController.CanClaimMorePotions)
            {
                ModalController.Instance?.ShowAlert(LanguageKeys.CardDeskDialogErrorEqlLimitTitle.Text(), "No potion slot left!");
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
                    if (await Common.gameConfig.Rougelike.PurchasePotion(id))
                    {
                        Destroy(purchasedItem.gameObject);
                    }
                    _tooltip.ShowDetail();
                    _loader.gameObject.SetActive(false);
                }, shouldCloseAfterOk: true);
        }
    }
}