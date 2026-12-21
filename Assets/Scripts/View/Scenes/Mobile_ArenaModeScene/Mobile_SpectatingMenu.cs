using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NaughtyAttributes;
using TMPro;
using UnityEngine;

namespace Mobile.UI
{
    public class Mobile_SpectatingMenu : MonoBehaviour
    {
        [Header("Button")]
        [SerializeField] private TextMeshProUGUI _watcherCount;

        [Header("Menu")] 
        [SerializeField] private Mobile_SpectatorTile _tileTemplate;
        [SerializeField] private GameObject _joiningTile;
        [SerializeField] private ContentFitterRefresh _listRefresher;
        [SerializeField] private RectTransform _listRtf;
        [SerializeField, ReadOnly] private bool _shouldReRender = false;

        private void Awake()
        {
        }

        private void OnEnable()
        {
            ShouldReRender = true;
              OpenMenu();
         //   StartCoroutine(WaitForData());
        }
        private void OnDisable() {
            StopAllCoroutines();
        }
        private IEnumerator WaitForData(){
            yield return new WaitUntil(() => Common.gameConfig.Arena.CurrentCustomMatch.Joiner != null);
            OpenMenu();
        }
        public bool ShouldReRender
        {
            get => _shouldReRender;
            set
            {
                _shouldReRender = value;
                if (_shouldReRender)
                {
                    _watcherCount.text = "(" + Common.gameConfig.Arena.CurrentCustomMatch.Watchers.Count + "/" + Common.gameConfig.Arena.CurrentCustomMatch.maxWatcherCount + ")";
                }
                Render();
                _joiningTile.SetActive(Common.gameConfig.Arena.IsJoiningCustomMatch);
            }
        }
        
        private List<Mobile_SpectatorTile> _tiles = new List<Mobile_SpectatorTile>();

        public void OpenMenu()
        {
            if (_shouldReRender)
            {
                Render();
                _shouldReRender = false;
            }
            _listRefresher?.RefreshContentFitters();
        }

        public void CloseMenu()
        {
        }

        public void Render()
        {
            if (!ArenaController.IsInCustomMatch) return;

            Clear();
            foreach (var challenger in Common.gameConfig.Arena.CurrentCustomMatch.Watchers)
            {
                var tile = Instantiate(_tileTemplate, _listRtf);
                tile.gameObject.SetActive(true);
                tile.Data = challenger;
                _tiles.Add(tile);
            }
        }

        public void Clear()
        {
            var hasJoiningTileValidated = false;
            foreach (Transform child in _listRtf)
            {
                if (!hasJoiningTileValidated && child.GetComponent<Mobile_SpectatorTile>() == null)
                {
                    hasJoiningTileValidated = true;
                    continue;
                }
                if (child.gameObject.activeSelf) Destroy(child.gameObject);
            }
            _tiles.Clear();
        }
    }
}