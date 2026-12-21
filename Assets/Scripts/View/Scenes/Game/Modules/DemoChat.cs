using System;
using System.Collections;
using System.Collections.Generic;
using NaughtyAttributes;
using TMPro;
using UnityEngine;

namespace Game
{
    public class DemoChat : MonoBehaviour
    {
        public TextMeshProUGUI textName;
        public TextMeshProUGUI textChatLeft;
        public TextMeshProUGUI textChatRight;

        public SpriteRenderer nameBox;
        public SpriteRenderer chatBox;
        public SpriteRenderer arrowBox;

        [Header("Pos")] 
        public Vector3 unitStartPos = new Vector3(-7f, -4.97f);
        public Vector3 unitEndPos = new Vector3(-8.5f, -4.97f);
        public Vector3 unitTabletEndPos;
        public Vector3 unitTabletStartPos;
        [SerializeField, ReadOnly] public Vector3 unitFinalStartPos;
        [SerializeField, ReadOnly] public Vector3 unitFinalEndPos;

        private SpineAnimator spineAnimator;
        private AnimateHelper animHelper;
        private BattleUnit actor;
        private Vector3 toPosition;
        private bool shouldSkipText = false;
        private bool _skipAll = false;

        private bool isFirstStart = true;
        private Vector3 arrowOrgPosition;

        private bool isArrowShow = false;

        private void Start()
        {
            GetActorAnimationRange();
            
            arrowOrgPosition = arrowBox.transform.position;

            if (Common.gameConfig.AutoTest && Application.isEditor)
            {
                print("AUTO TEST DEMO CHAT");
                StartCoroutine(autoSkipText());
            }


        }

        private void GetActorAnimationRange()
        {
            unitFinalStartPos = Common.IsTablet ? unitTabletStartPos : unitStartPos;
            unitFinalEndPos = Common.IsTablet ? unitTabletEndPos : unitEndPos;
        }

        private void Update()
        {
            if (Input.anyKeyDown)
            {
                skipText();
            }


            if (animHelper != null)
            {
                if (actor == null)
                {
                    animHelper = null;
                    return;
                }
                if (animHelper.update())
                {
                    actor.transform.position = animHelper.valuePosition;
                    setOpacity(animHelper.percent);
                }
                else
                {
                    actor.transform.position = toPosition;
                    Common.setObjOpacity(gameObject, 1.0f);
                    animHelper = null;
                    isFirstStart = false;
                }
            }
        }

        private IEnumerator autoSkipText()
        {
            yield return new WaitForSeconds(0.25f);
            shouldSkipText = true;
            yield return autoSkipText();
        }

        public void SkipForTest()
        {
            _skipAll = true;
            shouldSkipText = true;
        }

        private void skipText()
        {
            SoundManager.Instance?.PlaySfx(SfxClips.Click);
            shouldSkipText = true;
        }

        private void setOpacity(float opacity)
        {
            if (isFirstStart)
            {
                Common.setObjOpacity(gameObject, opacity);
                return;
            }

            Common.setObjOpacity(actor.gameObject, opacity);
        }

        public IEnumerator PlayChatlines(List<BattleUnit> units, List<List<String>> listChatContents)
        {
            StartCoroutine(IE_AnimateArrow());
            for (var i = 0; i < units.Count; i++)
            {
                var unit = units[i];
                var chatContents = listChatContents[i];
                yield return PlayActorChatlines(unit, chatContents, i % 2 == 0);
            }

            Destroy(gameObject);
        }



        public IEnumerator PlayActorChatlines(BattleUnit srcUnit, List<string> chatContents,
            bool shouldAlignLeft = true)
        {

            textChatLeft.text = textChatRight.text = "";

            actor = SpawnUnit(srcUnit, !srcUnit.isEnemy);
            actor.gameObject.SetActive(true);
            setOpacity(0);

            actor.ResetSpineColor();

            yield return null;

            var isEnemy = srcUnit.isEnemy;

            toPosition = new Vector3(unitFinalStartPos.x * (isEnemy ? -1  : 1), unitFinalStartPos.y);
            var fromPosition = new Vector3(unitFinalEndPos.x * (isEnemy ? -1 : 1), unitFinalEndPos.y);
            actor.transform.position = new Vector3(100, 100);
            textName.text = srcUnit.UnitConfig.unitInfo.LocaleDisplayData.name;

            yield return null;
            animHelper = new AnimateHelper(.5f, fromPosition, toPosition, curveType: AnimateHelperCurveType.EasyOut);

            for (var i = 0; i < chatContents.Count; i++)
            {
                var message = chatContents[i];
                yield return PlayChatline(message, shouldAlignLeft);

            }

            actor.DestroyInGame();
            Destroy(actor.gameObject);
        }


        private IEnumerator PlayChatline(string content, bool shouldAlignLeft)
        {
            shouldSkipText = false;

            var chatText = shouldAlignLeft ? textChatLeft : textChatRight;
            var result = "";
            for (var i = 0; i < content.Length; i++)
            {
                result += content.Substring(i, 1);
                chatText.text = result;
                yield return new WaitForSeconds(0.015f);
                if (!shouldSkipText && !_skipAll) continue;
                chatText.text = content;
                yield return new WaitForSeconds(_skipAll ? 0.01f : 0.25f);
                shouldSkipText = _skipAll;
                break;
            }

            yield return null;
            while (!shouldSkipText && !_skipAll) yield return null;
        }

        private IEnumerator IE_AnimateArrow()
        {
            if (isArrowShow) yield break;
            isArrowShow = true;

            var isMoveDown = true;
            var topPosition = arrowOrgPosition;
            var bottomPosition = topPosition + new Vector3(0, 0.15f);


            while (true)
            {
                var startPos = !isMoveDown ? topPosition : bottomPosition;
                var endPos = isMoveDown ? topPosition : bottomPosition;
                var anim = new AnimateHelper(isMoveDown ? 0.08f : 0.75f, startPos, endPos);

                while (anim.update())
                {
                    arrowBox.transform.position = anim.valuePosition;
                    yield return null;
                }

                arrowBox.transform.position = anim.endPoint;
                isMoveDown = !isMoveDown;
                anim = null;
            }
        }

        private BattleUnit SpawnUnit(BattleUnit srcUnit, bool isLeftSide)
        {
            var unit = srcUnit.Duplicate(new Vector3(isLeftSide ? -8.5f : 8.5f, 10.68f));
            unit.game01 = null;
            unit.transform.SetParent(transform);
            unit.transform.localScale = new Vector3(3.23f, 3.23f);
            // updateUnitScaleAndPosition(unit);
            if (!srcUnit.isEnemy) unit.Flip();
            unit.SetLayerSortingOrder("HID", 2);
            unit.SetRenderLayer("NoFocusCamera");
            return unit;
        }
    }
}
