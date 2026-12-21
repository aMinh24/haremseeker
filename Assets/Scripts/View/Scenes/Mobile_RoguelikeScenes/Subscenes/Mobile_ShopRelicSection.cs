using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Game.Rougelike;
using Game.Rougelike.Entities;
using Game.Rougelike.Subscenes;
using NaughtyAttributes;
using UnityEngine;
using View.Scenes.Mobile_RoguelikeScenes.Subscenes;

namespace Mobile.UI.Roguelike
{
    public class Mobile_ShopRelicSection : MonoBehaviour
    {
        [SerializeField] private PurchasableRelic _itemTemplate;
        [SerializeField] private Transform _listTF;
        [SerializeField] private GameObject _loader;
        [SerializeField, ReadOnly] private string _firstPurchasedItemId = null;

        private List<PurchasableRelic> _items = new List<PurchasableRelic>();
        private Throttle _throttle = new(1);

        [SerializeField] private Mobile_ShopRelicDetailModal _detailModalTemplate;
        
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
                item.OnViewDetail = HandleOnViewDetail;
                _items.Add(item);
            }
        }

        private void Reload()
        {
            foreach (var purchasableRelic in _items)
            {
                purchasableRelic.IsDisabled = !string.IsNullOrEmpty(_firstPurchasedItemId);
            }
        }

        private void HandleOnViewDetail(RelicData data)
        {
            ModalController.Instance?.OpenModal(_detailModalTemplate.gameObject, modal =>
            {
                modal.GetComponent<Mobile_ShopRelicDetailModal>().Data = data;
            });
        }

        private void HandleOnPurchase(string id)
        {
            if (!string.IsNullOrEmpty(_firstPurchasedItemId)) return;
            _throttle.Run(() =>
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
                            _firstPurchasedItemId = id;
                            Reload();
                        }

                        _loader.gameObject.SetActive(false);
                    }, shouldCloseAfterOk: true);
            });
        }
    }
}