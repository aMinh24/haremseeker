using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Mobile.UI.Modals;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;

namespace Mobile.UI
{
    public class Mobile_JoinCustomMatchSection : MonoBehaviour
    {
        [SerializeField] public Mobile_ArenaModeScene SceneController;
        [SerializeField] private Button _btnJoin;
        [SerializeField] private RectTransform _matchTileContainerRtf;
        [SerializeField] private Mobile_CustomMatchTile _matchTileTemplate;
        [SerializeField] private TMP_InputField _searchInput;
        [SerializeField] private PlayerAvatarLevel _avatar;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private List<UnitAvatar> _unitAvatars;
        [SerializeField] private List<TextMeshProUGUI> _unitStats;
        [SerializeField] private List<ContentFitterRefresh> _refresh;

        public GameObject Loader;

        [Header("Modals")]
        public GameObject PasswordEnterModal;

        private Match _selectedMatch = null;
        private List<Mobile_CustomMatchTile> _matchTiles = new();
        private Throttle _throttle = new(1);

        private void Start() {
            foreach(var e in _unitAvatars)
            {
                e.OnDeselect = (id) => { SceneController.HandleOnSelectedUnitChanged(id); };
            }
        }
        private void OnEnable()
        {
            _selectedMatch = null;
            GetMatches();
            Challenger me = Common.gameConfig.Arena.PlayerData;
            _name.text = me.name;
            _avatar.playerAvatar.RenderAvatar(me.avatarGame,me.avatarFrame);
            _avatar.level = Common.gameConfig?.Owner.wallet.level ?? 0;

         for(int i = 0 ; i < 3 ; i++){
            int currentIndex = i;
            _unitAvatars[i].unitId = Common.gameConfig.Arena.PlayerData.arenaUnitIds[i];
            _unitStats[i].text = Common.gameConfig.Arena.PlayerData.arenaUnitSkull[i];
            StartCoroutine(Common.Delay(() => _refresh[currentIndex].RefreshContentFitters()));
            }

            if(Common.gameConfig?.Owner.wallet?.level != Common.gameConfig.Arena.PlayerData.wallet?.level) // up level but not update on arena
            {
                Common.gameConfig.Arena.PlayerData.wallet.level = Common.gameConfig.Owner.wallet.level;
                Common.gameConfig.Arena.SavePlayerData(Common.gameConfig.Arena.PlayerData);
            }
        }
        public void RenderPlayerUnits(){

            var list = SceneController.SelectedUnitConfigs;
            for(int i = 0 ; i < list.Count ; i ++){
            int currentIndex = i;
            _unitAvatars[i].unitId = list[i].unitInfo.id;
            _unitStats[i].text = list[i].cardLoaded.ToString() + "/" + list[i].unitInfo.liveStat2(list[i].resource.Id)["eql"];
            StartCoroutine(Common.Delay(() => _refresh[currentIndex].RefreshContentFitters()));
            }
        }
        public void HandleOnSelectUnit()
        {

            SceneController._unitSelector.OpenMenu();
        }
        
        private void Update()
        {
            _btnJoin.interactable = _selectedMatch != null && Common.gameConfig.Arena.HasEnoughUnitSelected;
        }
        public void FliterMatch()
        {
            foreach (Transform child in _matchTileContainerRtf.transform)
            {
                if (!child.gameObject.activeSelf && child.GetSiblingIndex() > 0) child.gameObject.SetActive(true);
            }
            foreach (Transform child in _matchTileContainerRtf.transform)
            {
                if (child.GetSiblingIndex() == 0) continue;
                var data = child.GetComponent<Mobile_CustomMatchTile>().MatchData;
                if (data.matchName.IndexOf(_searchInput.text, StringComparison.OrdinalIgnoreCase) >= 0 ||
                data.host.name.IndexOf(_searchInput.text, StringComparison.OrdinalIgnoreCase) >= 0
                )
                {
                    child.gameObject.SetActive(true);
                }
                else
                {
                    child.gameObject.SetActive(false);
                }
            }

        }
        public async void GetMatches()
        {
            foreach (Transform child in _matchTileContainerRtf.transform)
            {
                if (child.gameObject.activeSelf || child.gameObject.name.Contains("Clone")) Destroy(child.gameObject);
            }
            _matchTiles.Clear();
            Loader.SetActive(true);
            var matchFilterQuery = "";
            var matches = await ServerController.Instance.RpcClient.ListMatch(Common.gameConfig.Session, matchFilterQuery);
            var matchList = matches != null ? matches.ToList() : null;

            if (matchList != null)
            {
                RenderMatches(matchList);

            }
            Loader.SetActive(false);
            FliterMatch();
        }

        public void RenderMatches(List<RpcMatch> matchList)
        {


            for (var i = 0; i < matchList.Count; i++)
            {
                JObject obj = JObject.Parse(matchList[i].Label.Value);
                if (matchList[i] == null || obj["max_watcher_count"].ToString().Equals("0")) continue;
                var matchItem = Instantiate(_matchTileTemplate, _matchTileContainerRtf);
                matchItem.gameObject.SetActive(true);
                matchItem.Data = matchList[i];
                matchItem.OnSelect = HandleOnSelectMatch;
                _matchTiles.Add(matchItem);
            }
        }

        private void HandleOnSelectMatch(Match match)
        {
            _selectedMatch = match;
            foreach (var tile in _matchTiles)
            {
                tile.IsActive = tile.Data.Id == match.matchId;
            }
        }


        public void TryJoinMatch()
        {
            if (_selectedMatch == null)
            {
                ModalController.Instance?.ShowAlert("Error", "No selected match found!");
                return;
            }

            _throttle.Run(() =>
            {
                if (_selectedMatch.hasPassword)
                {
                    ModalController.Instance.OpenModal(
                        PasswordEnterModal,
                        modal =>
                        {
                            var controller = modal.GetComponent<Mobile_EnterPasswordModal>();
                            controller.Loader = SceneController.Loader;
                            controller.onSubmit = (password) =>
                            {
                                return JoinMatch(_selectedMatch.matchId, _selectedMatch.host, password);
                            };
                        }
                    );
                }
                else
                {
                    JoinMatch(_selectedMatch.matchId, _selectedMatch.host, null);
                }
            });

        }

        public async Task<bool> JoinMatch(string matchId, Challenger hostPlayer, string password = null)
        {
            // Get player info
            SceneController.Loader.SetActive(true);
            var hostData = await Common.gameConfig.Arena.GetPlayerArenaData(hostPlayer.id);
            var rs = await Common.gameConfig.Arena.JoinArenaMatch(matchId, hostData, password);

            if (!rs)
            {
                SceneController.Loader.SetActive(false);
                GetMatches();
                return rs;
            }

            // Common.LoadScene(GameScenes.Mobile_ArenaModeScene);
            return true;
        }
    }
}