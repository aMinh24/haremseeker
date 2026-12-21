using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Modals.BrokkrForge
{
    public class EquipGearItem : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public HeroDesk.HeroDeskGetGearValidateDelegate GetGearValidateDelegate;

        [Header("Icon")]
        public GameObject circleLight;
        public Sprite itemDefaultBg;
        public Sprite itemMaxUpgradeBg;
        public Image iconBg;
        public SpriteRenderer gearImg;
        public GameObject upgradableIcon;
        public GameObject badgeLevelIcon;
        public SpriteRenderer BadgeLevelIconSpriteRenderer;

        public Action<EquipGearItem> OnMouseEnter = null;
        public Action<EquipGearItem> OnMouseExit = null;
        public Action<EquipGearItem> OnSelect = null;

        private string _gearId;
        private bool _isHovering;
        private Coroutine _hoverWatcher;
        private bool _showCircle = false;
        public bool showCircle
        {
            get { return _showCircle; }
            set
            {
                _showCircle = value;
                circleLight.SetActive(value);
            }
        }

        public bool isActiveCirCleLine;
        public string GearId
        {
            get => _gearId;
            set
            {
                _gearId = value;
                Render();
            }
        }

        private bool _isUpgradable;

        public bool IsUpgradable
        {
            set
            {
                _isUpgradable = value;
                upgradableIcon.gameObject.SetActive(_isUpgradable);

            }
        }

        private RectTransform _itemRTF;

        public List<Sprite> gearLevelSpriteList = new List<Sprite>();
        public List<Sprite> gearFrameList = new List<Sprite>();

        private void Awake()
        {
            _itemRTF = this.GetComponent<RectTransform>();
            
            SetCanvas(badgeLevelIcon.gameObject, 4);
            gearImg.sortingOrder = 3;
        }

        private void Render()
        {
            StartCoroutine(Common.RenderGear(_gearId, gearImg));
            Validate();
        }

        public void Validate()
        {
            var gearValidateItem = GetGearValidateDelegate?.Invoke(_gearId);
            if (gearValidateItem == null) return;
            
            if (BadgeLevelIconSpriteRenderer != null && gearLevelSpriteList != null && gearLevelSpriteList.Count > 0)
            {
                if (gearValidateItem.isMaxLevel)
                {
                    BadgeLevelIconSpriteRenderer.sprite = gearLevelSpriteList[gearLevelSpriteList.Count - 1];
                }
                else
                {
                    var lvlIdx = (gearValidateItem.level >= 0 && gearValidateItem.level < gearLevelSpriteList.Count) ? gearValidateItem.level : 0;
                    BadgeLevelIconSpriteRenderer.sprite = gearLevelSpriteList[lvlIdx];
                }
            }

            if (iconBg != null && gearFrameList != null && gearFrameList.Count > 0)
            {
                iconBg.sprite = (gearValidateItem.level >= 0 && gearValidateItem.level < gearFrameList.Count)
                    ? gearFrameList[gearValidateItem.level]
                    : gearFrameList[0];
            }
            IsUpgradable = gearValidateItem.canUpgrade;
        }

        private void SetCanvas(GameObject go, int layerOrder)
        {
            var canvas = go.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingLayerName = "Modals";
            canvas.sortingOrder = layerOrder;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_isHovering) return;
            if (_hoverWatcher != null) StopCoroutine(_hoverWatcher);
            _hoverWatcher = StartCoroutine(IE_HoverIn());
        }

        private IEnumerator IE_HoverIn()
        {

            _isHovering = true;
            yield return new WaitForSeconds(0.2f);
            if (!_isHovering) yield break;
            OnMouseEnter?.Invoke(this);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovering = false;
            OnMouseExit?.Invoke(this);
            
        }
        
        public void Select()
        {
            OnSelect?.Invoke(this);
        }
    }
}

