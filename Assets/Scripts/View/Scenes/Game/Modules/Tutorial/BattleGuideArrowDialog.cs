using System;
using System.Collections;
using DG.Tweening;
using NaughtyAttributes;
using TMPro;
using UnityEngine;

namespace Game
{
    public class BattleGuideArrowDialog : MonoBehaviour
    {
        [Button]
        private void TestAction()
        {
            SetText("thoi gian troi qua mau chi con lai nhung ky niem", ArrowDirection.Left, 500, 300);
        }

        [SerializeField] private TextMeshProUGUI text;
        [SerializeField] private GameObject bg;
        [SerializeField] private GameObject arrow;

        private int _animationFlag = 0;
        private int _arrowMoveDistance = 40;
        private float _arrowMoveDuration = 0.4f;

        // 584x212; 584x331; 584x418

        public void SetText(string content, ArrowDirection direction, int width, int height)
        {
            _animationFlag++;

            text.text = content;
            var bgRect = bg.GetComponent<RectTransform>();
            bgRect.sizeDelta = new Vector2(width, height);

            var arrowRect = arrow.GetComponent<RectTransform>();
            arrow.transform.rotation = new Quaternion();
            var arrowPos = Vector3.zero;
            var bgPos = Vector3.zero;
            switch (direction)
            {
                case ArrowDirection.Top:
                    arrow.transform.Rotate(0, 0, -90);
                    arrowPos.y = height / 2 + 40;
                    bgPos.y = -height / 2 - 80;
                    break;
                case ArrowDirection.Right:
                    arrow.transform.Rotate(0, 0, 180);
                    arrowPos.x = width / 2 + 43;
                    bgPos.x = -width / 2 - 80;
                    break;
                case ArrowDirection.Bottom:
                    arrow.transform.Rotate(0, 0, 90);
                    arrowPos.y = -height / 2 - 40;
                    bgPos.y = height / 2 + 80;
                    break;
                case ArrowDirection.Left:
                default:
                    arrowPos.x = -width / 2 - 48;
                    bgPos.x = width / 2 + 80;
                    break;
            }

            arrowRect.localPosition = arrowPos;

            bgRect.localPosition = bgPos;

            StartCoroutine(moveArrow(direction));
        }

        private IEnumerator moveArrow(ArrowDirection direction)
        {
            _animationFlag++;
            var flag = _animationFlag;
            var orgPos = arrow.transform.localPosition;
            var nextPos = new Vector3(orgPos.x, orgPos.y, orgPos.z);


            switch (direction)
            {
                case ArrowDirection.Top:
                    nextPos.y += _arrowMoveDistance;
                    break;
                case ArrowDirection.Right:
                    nextPos.x += _arrowMoveDistance;
                    break;
                case ArrowDirection.Bottom:
                    nextPos.y -= _arrowMoveDistance;
                    break;
                case ArrowDirection.Left:
                default:
                    nextPos.x -= _arrowMoveDistance;
                    break;
            }

            while (flag == _animationFlag)
            {
                var tween = arrow.transform.DOLocalMove(nextPos, _arrowMoveDuration);
                yield return tween.WaitForCompletion();

                if (flag != _animationFlag) break;
                ;

                var tween2 = arrow.transform.DOLocalMove(orgPos, _arrowMoveDuration);
                yield return tween2.WaitForCompletion();
            }
        }
    }
}