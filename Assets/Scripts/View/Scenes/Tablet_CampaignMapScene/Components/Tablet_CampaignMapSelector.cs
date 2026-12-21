using System;
using System.Collections.Generic;
using NaughtyAttributes;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Tablet.Scenes.CampaignMapScene
{
    public class Tablet_CampaignMapSelector : MonoBehaviour
    {
        [SerializeField] private Tablet_CampaignMapOption _optionTpl;
        [SerializeField] private Transform _optionsContainerTf;
        [SerializeField, ReadOnly] private List<Tablet_CampaignMapOption> _options;
        [SerializeField, ReadOnly] private int _selectedOptionIndex = -1;

        [Header("Navigators")] [SerializeField]
        private Button _btnNext;
        [SerializeField] private Button _btnPrev;

        public int SelectedOptionIndex
        {
            get => _selectedOptionIndex;
            set
            {
                _selectedOptionIndex = value;
                UpdateNavigators();
            }
        }
        
        public Action<string> OnMapSelected = null;

        private void Awake()
        {
            // Add event to navigators
            _btnNext.onClick.AddListener(NextMap);
            _btnPrev.onClick.AddListener(PreviousMap);
        }


        private void UpdateNavigators()
        {
            _btnNext.interactable = _selectedOptionIndex < _options.Count - 1;
            _btnPrev.interactable = _selectedOptionIndex > 0;
        }
        
        // Render options
        public void RenderOptions(List<CampaignMapV2> maps)
        {
            _options = new List<Tablet_CampaignMapOption>();
            for (var i = 0; i < maps.Count; i++)
            {
                var option = Instantiate(_optionTpl, _optionsContainerTf);
                option.gameObject.SetActive(true);
                var tmp = i;
                option.Render(maps[i], () => SelectMap(maps[tmp].id));
                _options.Add(option);
            }
        }

        // Select map by id
        public void SelectMap(string mapId)
        {
            Logger.Info("*tung -> mapId = " + mapId);
            
           // SoundManager.Instance.PlaySfx(SfxClips.CardMove);
            
            var index = Common.campaignData.mapsV2.FindIndex(i => i.id == mapId);
            if (index < 0)
            {
                Logger.Error($"Map {mapId} not found");
                return;
            }
            
            // Check if SelectedOptionIndex is valid
            // Deselect previous option
            if (_selectedOptionIndex >= 0 && _selectedOptionIndex < _options.Count)
            {
                // Deselect previous option
                _options[_selectedOptionIndex].State = Tablet_CampaignMapOptionState.Default;
            }
            
            SelectedOptionIndex = index;
            // Select new option
            _options[SelectedOptionIndex].State = Tablet_CampaignMapOptionState.Active;
            
            // Trigger event
            OnMapSelected?.Invoke(mapId);
        }
        
        // Navigate to next map
        public void NextMap()
        {
            if (_selectedOptionIndex < _options.Count - 1)
            {
                SelectMap(Common.campaignData.mapsV2[_selectedOptionIndex + 1].id);
            }
        }
        
        // Navigate to previous map
        public void PreviousMap()
        {
            if (_selectedOptionIndex > 0)
            {
                SelectMap(Common.campaignData.mapsV2[_selectedOptionIndex - 1].id);
            }
        }
    }
}