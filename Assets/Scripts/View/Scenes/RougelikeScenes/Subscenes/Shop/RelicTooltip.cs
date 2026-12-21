using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using Game.Rougelike.Entities;
using Game.Rougelike.UI;
using NaughtyAttributes;
using TMPro;
using UnityEngine;

namespace Game.Rougelike.Subscenes
{
    public class RelicTooltip : MonoBehaviour
    {
        public enum TailDirection
        {
            Left, Right
        }

        [SerializeField] private ContentFitterRefresh _contentRefresher;
        [SerializeField] private RectTransform _tooltipRTF;
        [SerializeField, ReadOnly] private CanvasGroup _tooltipCanvasGroup;
        [SerializeField] private Vector2 _offset = Vector2.zero;


        [Header("Tags")] 
        [SerializeField] private Transform _tagListTF;
        [SerializeField] private RarityTag _tagTemplate;
        
        [Header("Arrows")] 
        [SerializeField] private GameObject _arrowLeft;
        [SerializeField] private GameObject _arrowRight;

        [Header("Content")] 
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private TextMeshProUGUI _desc;
        
        private List<Tween> _tweens = new List<Tween>();


        public void ShowDetail(bool status = false)
        {
            _tooltipRTF.gameObject.SetActive(status);
        }
        
        private void Awake()
        {
            _tooltipCanvasGroup = _tooltipRTF.GetComponent<CanvasGroup>();
        }
        
        public void ShowDetail(RelicData data, TailDirection direction, RectTransform rectTransform)
        {
            _title.text = data.LocaleDisplayData.name;
            _desc.text = data.LocaleDisplayData.desc;
            StartCoroutine(IE_ShowDetail(data, direction, rectTransform));
        }

        private void RenderTags(RelicData data)
        {
            // Clean up old tags
            foreach (Transform child in _tagListTF)
            {
                if (!child.gameObject.activeSelf) continue;
                Destroy(child.gameObject);
            }

            var rarityTag = Instantiate(_tagTemplate, _tagListTF);
            rarityTag.gameObject.SetActive(true);
            rarityTag.SetRarity(data.rarity);
        }

        private IEnumerator IE_ShowDetail(RelicData data, TailDirection direction, RectTransform rectTransform)
        {
            if (_tweens.Any())
            {
                foreach (var tween in _tweens)
                {
                    tween.Kill();
                }
                _tweens.Clear();
            }

            RenderTags(data);
            _arrowLeft.SetActive(direction == TailDirection.Left);
            _arrowRight.SetActive(direction == TailDirection.Right);
            _tooltipRTF.position = new Vector3(
                rectTransform.position.x + (_offset.x * (direction == TailDirection.Left ? 1 : -1)),
                rectTransform.position.y - _offset.y
            );
            _tooltipRTF.gameObject.SetActive(true);
            _contentRefresher.RefreshContentFitters();
            _tooltipCanvasGroup.alpha = 0f;
            _tooltipRTF.localPosition = new Vector3(
                _tooltipRTF.localPosition.x, _tooltipRTF.localPosition.y, 0);


            yield return new WaitForEndOfFrame();
            
                   
            // Animation
            // Set initial opacity to 0 (optional)
            var duration = 0.2f;
            var offsetX = direction == TailDirection.Left ? 32f : -32f;
            

            // Use DOTween to animate the CanvasGroup's alpha property
            _tweens.Add(_tooltipCanvasGroup.DOFade(1f, duration) // Fade to opacity 1 over 1.5 seconds
                .SetEase(Ease.OutQuad)   // Optional: Set the easing function
            ); // Optional: Callback when the animation completes);
            _tweens.Add( _tooltipRTF
                .DOLocalMoveX(_tooltipRTF.localPosition.x, duration)
                .From(_tooltipRTF.localPosition.x + offsetX)
                .SetEase(Ease.OutQuad));
        }
        
    }
}