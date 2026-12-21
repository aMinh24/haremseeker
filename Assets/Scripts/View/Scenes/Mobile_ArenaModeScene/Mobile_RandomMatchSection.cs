using System.Collections.Generic;
using System.Linq;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Mobile.UI
{
    public class Mobile_RandomMatchSection : MonoBehaviour
    {
        [SerializeField] public Mobile_ArenaModeScene SceneController;
        [SerializeField] private Button _btnFind;
        [SerializeField] private Button _btnStop;
        [SerializeField] public CountupTimer _timer;
        public bool IsMatching { get; private set; } = false;
        [SerializeField] private ArenaSpineList _spineList;
        [SerializeField] private List<Button> _frameBtnList;
        [SerializeField, ReadOnly] private bool _isLoaded = false;
        [SerializeField] private GameObject ModalRewardInformation;
        private void Awake()
        {
            _timer.gameObject.SetActive(false);
            _spineList.OnUnitRemoved = SceneController.HandleOnDeselectUnitSpine;
            _btnFind.onClick.AddListener(SceneController.StartJoiningRandomMatch);
            _btnStop.onClick.AddListener(SceneController.StopJoiningRandomMatch);
        }
        
        private void OnEnable() {
            Logger.NotificationInfo("Init Mobile_RandomMatchSection");
            RenderUnitSpines(false);
            _btnFind.gameObject.SetActive(true);
            _btnStop.gameObject.SetActive(false);
            _isLoaded = true;
        }
     private void OnDisable() {
        SceneController.StopJoiningRandomMatch();
        SceneController._unitSelector.ReverseSelectUnit();
     }
        private void Update()
        {
            if (_btnFind.isActiveAndEnabled) 
                _btnFind.interactable = SceneController.HasEnoughUnitSelected;
        }
        
        public void RenderUnitSpines(bool shouldWaitTillLoaded = true) 
        {
            if (shouldWaitTillLoaded && !_isLoaded) return;
            // update unit spines
            _spineList.Render(SceneController.SelectedUnitConfigs);
            // toggle unused unit frame btn
            for (var i = 0; i < SceneController.SelectedUnitConfigs.Count; i++)
            {
                var frameBtn = _frameBtnList.ElementAtOrDefault(i);
                if (frameBtn == null) continue;
                frameBtn.targetGraphic.gameObject.SetActive(false);
            }
            for (var i = SceneController.SelectedUnitConfigs.Count; i < GameConfig.MAX_UNIT_SELECTION; i++)
            {
                var frameBtn = _frameBtnList.ElementAtOrDefault(i);
                if (frameBtn == null) continue;
                frameBtn.targetGraphic.gameObject.SetActive(true);
            }
        }
        
        public void StartMatchMaking()
        {
            if (IsMatching) return;
            IsMatching = true;
            _btnFind.gameObject.SetActive(false);
            _btnStop.gameObject.SetActive(true);
            _timer.gameObject.SetActive(true);
            _timer.Restart();
        }
        
        public void CancelMatchMaking()
        {
            if (!IsMatching) return;
            IsMatching = false;
            _btnFind.gameObject.SetActive(true);
            _btnStop.gameObject.SetActive(false);
            _timer.IsCouting = false;
            _timer.Reset();
            _timer.gameObject.SetActive(false);
        }

        public void OpenModalDetailReward()
        {
            SoundManager.Instance.PlaySfx(SfxClips.Click);
            ModalController.Instance.OpenModal(ModalRewardInformation,showPopupAnimation:false);
        }
        
        
        
    }
}