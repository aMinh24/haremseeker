using System;
using NaughtyAttributes;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Tablet.Scenes.CampaignMapScene
{
    public enum Tablet_CampaignMapOptionState
    {
        Default,
        Hover,
        Active,
    }
    
    public class Tablet_CampaignMapOption : MonoBehaviour
    {
        [Header("UI")] [SerializeField] private Button _btn;
        [SerializeField] private Image _frame;
        [SerializeField] private Sprite _activeFrame;
        [SerializeField] private Sprite _defaultFrame;

        [SerializeField] private Transform _iconTf;
        private SpineAnimator _iconSa;

        [SerializeField, ReadOnly] private Tablet_CampaignMapOptionState _state = Tablet_CampaignMapOptionState.Default;
        public Tablet_CampaignMapOptionState State
        {
            get => _state;
            set
            {
                _state = value;
                _btn.interactable = State != Tablet_CampaignMapOptionState.Active;
                UpdateStyleByState();
            }
        }

        private void Awake()
        {
            _btn = GetComponentInChildren<Button>();
            if (_btn == null) Logger.Error("Button not found");

            _frame = GetComponentInChildren<Image>();
            if (_frame == null) Logger.Error("Frame not found");
        }

        public void Render(CampaignMapV2 map, Action cb = null)
        {
            _btn.onClick.AddListener(() => cb?.Invoke());
            StartCoroutine(Common.loadSkeleton(map.iconSpineUri, (asset, data, skeletonDataAsset) =>
            {
                _iconSa = new SpineAnimator(skeletonDataAsset, _iconTf)
                {
                    skeletonAnimation =
                    {
                        name = "MapIconSpine"
                    }
                };

                _iconSa.SetLayerSortingOrder("Default", 21);
                _iconSa.skeletonAnimation.transform.localScale = Vector3.one * 95;
                // normal - idle | click - active
                // _iconSa.SetAnimation("normal");
                _iconSa.SetAnimation("click");
                _iconSa.setSkin(0);
                _iconSa.Reload();

                if (map.iconSpineLocalScale != null)
                {
                    _iconSa.skeletonAnimation.transform.localScale = map.iconSpineLocalScale.Value;
                }

                if (map.iconSpineLocalPosTranslate != null)
                {
                    _iconSa.skeletonAnimation.transform.localPosition = map.iconSpineLocalPosTranslate.Value;
                }
                
                UpdateStyleByState();
            }));
        }
        
        private void UpdateStyleByState()
        {
            // Check if icon is ready
            if (_iconSa == null)
            {
                return;
            }
            switch (_state)
            {
                case Tablet_CampaignMapOptionState.Default:
                    _iconSa.skeletonAnimation.timeScale = 0;
                    _iconSa.setFillColor(Color.black, 0.4f);
                    _frame.sprite = _defaultFrame;
                    break;
                case Tablet_CampaignMapOptionState.Hover:
                    _iconSa.skeletonAnimation.timeScale = 1;
                    _iconSa.setFillColor(Color.black, 0);
                    break;
                case Tablet_CampaignMapOptionState.Active:
                    _iconSa.skeletonAnimation.timeScale = 1;
                    _iconSa.setFillColor(Color.black, 0);
                    _frame.sprite = _activeFrame;
                    break;
            }
        }
    }
}