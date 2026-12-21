using System.Linq;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Game.Rougelike.Modals
{
    public class RougelikeTrapModal : MonoBehaviour
    {
        [SerializeField] private SortingGroup _objectSortingGroup;
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private TextMeshProUGUI _desc;
        [SerializeField] private Button _btnClaim;

        private Canvas _modalCanvas = null;

        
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
            _modalCanvas ??= GetComponent<Canvas>();
            if (_modalCanvas != null)
            {
                _objectSortingGroup.sortingOrder = _modalCanvas.sortingOrder + 1;
            }
            
            var data  = Common.RougelikeItemsData.Traps.First(q => q.id == _itemId);
            StartCoroutine(Common.SpawnPrefab(GameConfig.Roguelike.PREFAB_ROOT_PATH + "/" + data.assetPath, _objectSortingGroup.transform, objectGO =>
            {
                objectGO.transform.localScale = new Vector3(1, 1, 1);
                objectGO.transform.localPosition = Vector3.zero;
                objectGO.SetLayerRecursively(LayerMask.NameToLayer("Modal"), LayerMask.NameToLayer("FX"));
            }));
            _title.text = data.LocaleDisplayData.name;
            _desc.text = data.LocaleDisplayData.desc;
        }

        public void Exit()
        {
            ModalController.Instance?.CloseModal();
        }
    }
}