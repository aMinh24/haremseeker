using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using Spine.Unity;
using TMPro;
using UnityEngine;

namespace Game
{
    public class CardVersus : MonoBehaviour
    {
        public SpriteRenderer leftCard;
        public SpriteRenderer rightCard;
        public GameObject thunderEffect;
        public TextMeshProUGUI leftText;
        public TextMeshProUGUI rightText;
        public GameObject textCanvas;
        public SpriteRenderer blackBg;
        public GameObject container;
        public Game01 game01;
        public List<SkeletonDataAsset> skeletonBgs;
        private SpineAnimator bgSpine;


        public IEnumerator StartVersus(string side, Sprite leftSprite, Sprite rightSprite, string leftTime,
            string rightTime, bool isLeftWin, bool isRandomResult = false)
        {
            var animNames = new Dictionary<string, string>
            {
                { "left", "DauBaiTrai" },
                { "right", "DauBaiPhai" },
                { "up", "DauBaiTren" },
                { "down", "DauBaiDuoi" }
            };

            if (isLeftWin)
            {
                var localPosition = thunderEffect.transform.localPosition;
                localPosition = new Vector3(-localPosition.x, localPosition.y);
                thunderEffect.transform.localPosition = localPosition;
            }

            GrayscaleCard(leftCard, false);
            GrayscaleCard(rightCard, false);

            leftCard.color = Color.white;
            rightCard.color = Color.white;

            var dataAsset = !isRandomResult ? skeletonBgs[0] : skeletonBgs[1];
            bgSpine = new SpineAnimator(dataAsset, container.transform);



            Common.SetSortingLayer(blackBg.gameObject, "Popup", 0);
            Common.SetSortingLayer(bgSpine.skeletonAnimation.gameObject, "Popup", 1);
            Common.SetSortingLayer(leftCard.gameObject, "Popup", 2);
            Common.SetSortingLayer(rightCard.gameObject, "Popup", 2);
            Common.SetSortingLayer(textCanvas, "Popup", 2);
            Common.SetSortingLayer(thunderEffect, "Popup", 3);

            if (isRandomResult)
            {
                leftCard.transform.localPosition = new Vector3(leftCard.transform.localPosition.x, 1.46f);
                rightCard.transform.localPosition = new Vector3(rightCard.transform.localPosition.x, 1.46f);
            }

            blackBg.color = Common.hexColor("000000", 0);
            blackBg.DOColor(Common.hexColor("000000", 0.5f), 0.2f);


            // bgSpine

            var animName = animNames[side];
            if (isRandomResult)
            {
                animName += isLeftWin ? " - T" : " - P";
            }

            print(animName);

            bgSpine.SetAnimation(animName, false);
            bgSpine.setSkin(0);
            bgSpine.Reload();

            StartCoroutine(moveSprite(side, leftCard, leftSprite, 0.2f, textCanvas));
            StartCoroutine(moveSprite(side, rightCard, rightSprite, 0.2f));
            bgSpine.skeletonAnimation.gameObject.SetActive(true);

            SoundManager.Instance.PlaySfx(SfxClips.CardBattle);
            yield return new WaitForSeconds(0.4f);

            if (!isRandomResult)
            {
                StartCoroutine(showText(leftText, leftTime, isLeftWin));
                StartCoroutine(showText(rightText, rightTime, !isLeftWin));
                yield return new WaitForSeconds(0.6f);
            }
            else
            {
                yield return new WaitForSeconds(1.45f);
            }


            SoundManager.Instance.PlaySfx(SfxClips.LightningRuneFight);
            yield return new WaitForSeconds(0.1f);
            thunderEffect.SetActive(true);
            StartCoroutine(game01.Helper.DelayCoroutine(
                0.2f,
                () => { StartCoroutine(game01?.ShakeCamera(0.2f, withStoneRain: false)); }));

            yield return new WaitForSeconds(0.18f);
            var loseCard = !isLeftWin ? leftCard : rightCard;
            GrayscaleCard(loseCard, true);
            loseCard.color = Common.hexColor("808080");

            yield return new WaitForSeconds(1.0f);

            yield return FadeOut(new List<GameObject> { container });
            blackBg.DOColor(Common.hexColor("000000", 0), 0.3f);
            Destroy(gameObject);
        }


        private IEnumerator FadeOut(List<GameObject> objs)
        {
            var animate = new AnimateHelper(0.3f, 1, 0);
            while (animate.update())
            {
                foreach (var obj in objs) Common.setObjOpacity(obj, animate.value);

                yield return new WaitForEndOfFrame();
            }

            foreach (var obj in objs) Common.setObjOpacity(obj, 0);
            yield return new WaitForEndOfFrame();
        }

        private IEnumerator showText(TextMeshProUGUI obj, string text, bool isWin)
        {
            var counter = 0;
            var endCounter = isWin ? 15 : 30;
            while (counter < endCounter)
            {
                obj.text =
                    $"{Common.random.Next(10)}{Common.random.Next(10)}:{Common.random.Next(10)}{Common.random.Next(10)}";
                counter++;
                yield return new WaitForSeconds(0.01f);
            }

            obj.text = isWin ? $"<color=#D5AC6C>{text}</color>" : $"<color=red>{text}</color>";
        }

        private IEnumerator moveSprite(string side, SpriteRenderer card, Sprite sprite, float duration,
            GameObject text = null)
        {
            var sideOffsets = new Dictionary<string, Vector2>
            {
                { "left", new Vector2(-0.5f, 0) },
                { "right", new Vector2(0.5f, 0) },
                { "up", new Vector2(0, 0.5f) },
                { "down", new Vector2(0, -0.5f) }
            };

            card.sprite = sprite;

            yield return new WaitForEndOfFrame();

            card.DOColor(Color.white, duration);

            var offset = sideOffsets[side];
            var firstPos = card.transform.localPosition;
            card.transform.localPosition = new Vector3(firstPos.x + offset.x, firstPos.y + offset.y, firstPos.z);
            firstPos += container.transform.localPosition;

            yield return new WaitForEndOfFrame();

            card.transform.DOMove(firstPos, duration);

            if (text is null) yield break;
            firstPos = text.transform.localPosition + container.transform.localPosition;
            text.transform.localPosition = new Vector3(firstPos.x + offset.x, firstPos.y + offset.y, firstPos.z);
            text.transform.DOMove(firstPos, duration);
        }

        private void GrayscaleCard(SpriteRenderer card, bool isGrayscale)
        {
            card.material.SetFloat("_GrayscaleAmount", isGrayscale ? 1.0f : 0.0f);
        }

    }
}
