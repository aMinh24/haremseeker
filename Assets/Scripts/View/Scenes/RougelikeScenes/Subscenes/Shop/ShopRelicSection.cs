using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Game.Rougelike.Entities;
using UnityEngine;

namespace Game.Rougelike.Subscenes
{
    public class ShopRelicSection : MonoBehaviour
    {
        [SerializeField] private PurchasableRelic _itemTemplate;
        [SerializeField] private Transform _listTF;
        [SerializeField] private GameObject _loader;
        [SerializeField] private RelicTooltip _tooltip;

        private List<PurchasableRelic> _items = new List<PurchasableRelic>();

        private void Awake()
        {
            _tooltip.ShowDetail(false);
        }

        private async void Start()
        {
            _loader.gameObject.SetActive(true);
            await Render(await Common.gameConfig.Rougelike.GetShopRelics());
            _loader.gameObject.SetActive(false);
        }

        private async Task Render(List<ShopItemData<RelicData>> shopItems)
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

        private void HandleOnToggleHover(PurchasableRelic hoveringItem, bool isHovering)
        {
            if (!isHovering)
            {
                _tooltip.ShowDetail(false);
                return;
            }

            var index = _items.FindIndex(item => item.ItemId == hoveringItem.ItemId);
            var direction = index < GameConfig.Roguelike.MAX_SHOP_RELIC / 2
                ? RelicTooltip.TailDirection.Left
                : RelicTooltip.TailDirection.Right;
            _tooltip.ShowDetail(hoveringItem.Data, direction, (RectTransform) hoveringItem.transform);
        }

        private void HandleOnPurchase(string id)
        {
            var purchasedItem = _items.FirstOrDefault(i => i.ItemId == id);
            if (purchasedItem == null) return;
            
            if (!RougelikeController.CanClaimMoreRelics)
            {
                ModalController.Instance?.ShowAlert("Error", "No relic slot left!");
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
                    if (await Common.gameConfig.Rougelike.PurchaseRelic(id))
                    {
                        Destroy(purchasedItem.gameObject);
                    }

                    _tooltip.ShowDetail();
                    _loader.gameObject.SetActive(false);
                }, shouldCloseAfterOk: true);
        }
    }
}