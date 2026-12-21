using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using DG.Tweening;
using NaughtyAttributes;
using UnityEngine;
using UnityEngine.UI;

namespace Mobile.UI
{
    public class Mobile_DifficultySelector : MonoBehaviour
    {
        [SerializeField] private List<Button> _btns;
        [SerializeField] private List<DetailRanking> _detailRanks=new List<DetailRanking>();
        public Action<CampaignStageMode> OnModeChange = null;
        [SerializeField, ReadOnly] private List<CampaignStageMode> _modes;

        private void Awake()
        {
            _modes.AddRange(new List<CampaignStageMode>() {CampaignStageMode.Easy, CampaignStageMode.Normal, CampaignStageMode.Hard});
            foreach (var button in _btns)
            {
                button.interactable = false;
            }
        }
        
        /// <param name="stateModeComplete"> mode game complete</param>
        /// <param name="ranking"> ranking : A B C D S </param>
        private void initDataTypeDiffulty(CampaignStageMode stateModeComplete, string ranking )
        {
            Button currenBn = _btns[_modes.IndexOf(stateModeComplete)];
            foreach (var infor in _detailRanks)
            {
                if (infor.name == ranking)
                {
                    Image[] images = currenBn.GetComponentsInChildren<Image>();
                    if (images.Length > 1)
                    {
                        // Set the sprite of the second Image component
                        images[1].sprite = infor.sprite;
                    }
                    break;
                }
            }
        }
        public void SelectMode(CampaignStageMode mode)
        {
            for (var i = 0; i < _btns.Count; i++)
            {
                _btns[i].interactable = true;
                //_btns[i].interactable = i != _modes.IndexOf(mode);
                if (i == _modes.IndexOf(mode))
                    _btns[i].GetComponent<CanvasGroup>().DOFade(1, 0.1f).SetEase(Ease.InExpo);
                else
                    _btns[i].GetComponent<CanvasGroup>().DOFade(0.6f, 0.3f).SetEase(Ease.OutExpo);
                
            }
            OnModeChange?.Invoke(mode);
        }

        public void SetEasy()
        {
            SelectMode(CampaignStageMode.Easy);
        }

        public void SetNormal()
        {
            SelectMode(CampaignStageMode.Normal);
        }

        public void SetHard()
        {
            SelectMode(CampaignStageMode.Hard);
        }

        #region DEBUG
[Button]
        public void debugRenderRanking()
        {
            initDataTypeDiffulty(CampaignStageMode.Easy, "S");
        }

        #endregion
    }
}
[System.Serializable]
public class DetailRanking
{
    public string name;
    public Sprite sprite;
}