using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using NaughtyAttributes;
using TMPro;
using UnityEngine;

namespace Game
{
    public class WarningAlert : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _content;
        [SerializeField] private CanvasGroup _canvasGroup;

        [SerializeField] private float _duration = 0.3f;
        [SerializeField] private float _offsetY = 0.1f;

        [Header("[DEBUG]")] [SerializeField, ReadOnly]
        private bool _isShown;

        private List<Tween> _tweens = new List<Tween>();


        public void Render(int turnLeft = 0)
        {
            _content.text = $"<color={GameConfig.HIGHLIGHT_COLOR}>{turnLeft} Turn</color> until end of match!";
        }

        public IEnumerator Toggle(bool shown)
        {
            if (_tweens.Any())
            {
                foreach (var tween in _tweens)
                {
                    tween.Kill();
                }

                _tweens.Clear();
            }

            if (shown)
            {
                yield return new WaitForEndOfFrame();
                _canvasGroup.gameObject.SetActive(true);
                _tweens.Add(_canvasGroup.DOFade(1f, _duration)
                    .SetEase(Ease.OutQuad)
                );
                yield return new WaitForEndOfFrame();
                yield return new WaitForSeconds(0.1f);
                _tweens.Add(_canvasGroup.transform
                    .DOLocalMoveY(_canvasGroup.transform.localPosition.y, _duration)
                    .From(_canvasGroup.transform.localPosition.y + _offsetY)
                    .SetEase(Ease.OutQuad));
                yield return new WaitForSeconds(_duration);
            }
            else
            {
                _tweens.Add(_canvasGroup.DOFade(0f, _duration)
                    .SetEase(Ease.OutQuad)
                );
                _tweens.Add(_canvasGroup.transform
                    .DOLocalMoveY(_canvasGroup.transform.localPosition.y + _offsetY, _duration)
                    .From(_canvasGroup.transform.localPosition.y)
                    .SetEase(Ease.OutQuad));
                yield return new WaitForSeconds(_duration);
                _canvasGroup.gameObject.SetActive(false);

            }

            yield return null;
        }
    }
}