using System;
using System.Threading.Tasks;
using NaughtyAttributes;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;

namespace Mobile.UI.Modals
{
    public class Mobile_InvitePlayerModal : MonoBehaviour
    {
        [Button]
        private void TestAction()
        {
        }
    
        [SerializeField] private Mobile_InvitablePlayerTile _playerTileTemplate;
        [SerializeField] private RectTransform _playersListRTF;
        [SerializeField] private TextMeshProUGUI _listTitle;
        
        [Header("Form")]
        public FormController _searchForm;
        public TMP_InputField _searchInput;
        
        [Header("Other")]
        public GameObject Loader;
        // >>>>>>
        public ContentFitterRefresh _sizeRefresher = null;
        public Action<Challenger> OnSelect;
        private readonly Throttle _throttle = new Throttle(1);

        private void Awake()
        {
            _searchForm.OnSubmit = SearchUser;
        }

        private void Start()
        {
            GetChallengers(LanguageKeys.General.Text(), shouldShowStatus: true, customStatus: LanguageKeys.CommonOnline.Text(), isOnline: true);
        }
    
        public void SearchUser()
        {
            _throttle.Run(() =>
            {
                if (string.IsNullOrEmpty(_searchInput.text))
                {
                    GetChallengers(LanguageKeys.General.Text(), shouldShowStatus: true, customStatus: LanguageKeys.CommonOnline.Text(), isOnline: true);
                }else GetChallengers(LanguageKeys.SearchByName.Text(), _searchInput.text,shouldShowStatus: true,customStatus: LanguageKeys.CommonOnline.Text(),isOnline: true );
            });
        }
    
        public void Exit() {
            ModalController.Instance.CloseModal();
        }
        
        public async Task GetChallengers(
            string title = "",
            string challengerName = null, 
            bool shouldShowStatus = true,
            string customStatus = null,
            bool isOnline = false)
        {
            Loader.SetActive(true);
            var challengers = await Common.gameConfig.Arena.GetArenaChallengers();
            Logger.Info("GetChallengers -> challengers",JsonConvert.SerializeObject(challengers));
            // challengers
            if (challengers == null || challengers.Count < 1)
            {
                Loader.SetActive(false);
                return;
            }

            // Clear children
            foreach (Transform child in _playersListRTF)
            {
                if(child.gameObject.activeSelf) Destroy(child.gameObject);
            }

            if (string.IsNullOrEmpty(challengerName)) challengerName = null;
            else challengerName = challengerName.Trim().ToLower();

            _listTitle.text = title;
            foreach (var challenger in challengers)
            {
                if (challengerName is not null && !challenger.name.ToLower().Contains(challengerName)) continue;
                var tile = Instantiate(_playerTileTemplate, _playersListRTF);
                tile.gameObject.SetActive(true);
                tile.OnSelect = OnSelect;
                tile.Data = challenger;
                if (shouldShowStatus) tile.ShouldShownStatus = shouldShowStatus;
                if (!string.IsNullOrEmpty(customStatus)) tile.Status = customStatus;
                tile.IsOnline = isOnline;
            }
            
            Loader.SetActive(false);
            _sizeRefresher.RefreshContentFitters();
        }
    }
}