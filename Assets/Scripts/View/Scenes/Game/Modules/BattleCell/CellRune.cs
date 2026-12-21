using System;
using System.Collections;
using DG.Tweening;
using Spine.Unity;
using UnityEngine;

namespace Game
{
    public class CellRune : MonoBehaviour
    {
        public SpriteAnimator spriteAnimator;
        public SpriteRenderer runeSprite;
        public SkeletonDataAsset lightSDA;
        public SkeletonDataAsset initLightSDA;

        public BattleCard Card { get; private set; }
        public BattleCell Cell { get; private set; }

        public bool IsUnitShard { get; private set; }


        private Vector3 _orgPosition;
        private Vector3 _upPosition;
        private Vector3 _nextPosition;
        private bool _isMoveUp = true;

        private SpineAnimator _lightSA, _initLightSA;
        private Color _color;

        private bool _floating = false;
        private Vector3 _startPos;
        private float _timePassed = 0f;
        private readonly float _duration = 2.0f;
        private bool _isProcess = false;
        private float _processDuration = 0.3f;
        private float _processDurationRemaining = 0.3f;
        private AnimateHelper _lightAnimHelper;
        [HideInInspector] public Game01 game01;

        public void ApplyCard(BattleCard card, BattleCell cell)
        {
            Card = card;
            Cell = cell;

            spriteAnimator.updateData(cell.HasValidUnit ? card.spriteIcon1.sprite : card.spriteIcon2.sprite,
                ReloadLayerName());

            cell.Rune = this;
            StartCoroutine(MoveObj());

            IsUnitShard = cell.HasValidUnit;
        }
        public void ApplySecondCard(BattleCard card, BattleCell cell)
        {
            Card = card;
            Cell = cell;

            spriteAnimator.updateData(cell.HasValidUnit ? card.spriteIcon1.sprite : card.spriteIcon2.sprite,
                ReloadLayerName());

            cell.RuneSecond = this;
            StartCoroutine(MoveObj());

            IsUnitShard = cell.HasValidUnit;
        }
        public void MoveToCell(BattleCell targetCell)
        {
            Cell.Rune = null;
            Cell = targetCell;
            Cell.Rune = this;
            transform.position = Cell.transform.position;

            runeSprite.color = Common.hexColor("ffffff", 0.0f);
            runeSprite.DOColor(Common.hexColor("ffffff", 1.0f), 0.5f);

            spriteAnimator.updateData(targetCell.HasValidUnit ? Card.spriteIcon1.sprite : Card.spriteIcon2.sprite,
            ReloadLayerName());
            runeSprite.sortingLayerName =  ReloadLayerName();
           _lightSA.SetLayerSortingOrder(ReloadLayerName(), 4);
           _initLightSA.SetLayerSortingOrder(ReloadLayerName(), 5);
        }
        public void SetLayerSecondCard(){
            _lightSA.SetLayerSortingOrder(ReloadLayerName(), 5);
            _initLightSA.SetLayerSortingOrder(ReloadLayerName(), 6);
        }

        public void FadeToUnknown()
        {
            runeSprite.DOColor(Common.hexColor("ffffff", 0.0f), 0.5f);
        }

        private void Start()
        {
            _orgPosition = spriteAnimator.gameObject.transform.localPosition;
            _upPosition = new Vector3(_orgPosition.x, _orgPosition.y + 0.25f);
            _nextPosition = _upPosition;
            _startPos = spriteAnimator.gameObject.transform.localPosition;
        }

        private void initLight()
        {
            _lightSA = new SpineAnimator(lightSDA, this.transform);
            _lightSA.setSkin(0);
            _lightSA.SetLayerSortingOrder(ReloadLayerName(), 4);
            _lightSA.SetAnimation(0, true);
            _lightSA.skeletonAnimation.gameObject.transform.localPosition = new Vector3(0, -0.071f);
            _lightSA.skeletonAnimation.gameObject.transform.localScale = new Vector3(0.1096348f, 0.1096348f);
            _lightSA.alpha = 0;
            _lightSA.Reload();

            _initLightSA = new SpineAnimator(initLightSDA, this.transform);
            _initLightSA.setSkin(0);
            _initLightSA.SetLayerSortingOrder(ReloadLayerName(), 5);
            _initLightSA.SetAnimation(0, false);
            _initLightSA.skeletonAnimation.gameObject.transform.localPosition = new Vector3(0, 0.75f);
            _initLightSA.skeletonAnimation.gameObject.transform.localScale = new Vector3(0.24f, 0.24f);
            _initLightSA.Reload();

        }

        private string ReloadLayerName()
        {
            return Cell == null
                ? "Rune"
                : Cell.LayerName.Replace("Cell", "Rune");
        }

        private IEnumerator MoveObj()
        {
            initLight();

            yield return game01.Helper.Delay(0.1f);

            spriteAnimator.show();

            yield return game01.Helper.Delay(0.15f);

            _floating = true;
            _lightSA.setFillColor(Color.yellow);
            spriteAnimator.gameObject.SetActive(false);

            var spriteRenderer = spriteAnimator.GetComponent<SpriteRenderer>();
            runeSprite.sprite = spriteRenderer.sprite;
            runeSprite.sortingLayerName = spriteRenderer.sortingLayerName;
            runeSprite.sortingOrder = Cell.Rune == this ? 1 : 2;
            runeSprite.transform.localScale = spriteRenderer.transform.localScale;
            runeSprite.gameObject.SetActive(true);
        }


        private void Update()
        {
            _lightAnimHelper?.update();

            if (!_floating) return;
            var factor = _timePassed / _duration;
            factor = Mathf.SmoothStep(0, 1, factor);

            runeSprite.gameObject.transform.localPosition = spriteAnimator.transform.localPosition =
                Vector3.Lerp(_startPos, _nextPosition, factor);

            _timePassed += Time.deltaTime;

            if (Vector3.Distance(spriteAnimator.transform.localPosition, _nextPosition) < 0.001f)
            {
                runeSprite.gameObject.transform.localPosition = spriteAnimator.transform.localPosition = _nextPosition;
                _isMoveUp = !_isMoveUp;
                _nextPosition = _isMoveUp ? _orgPosition : _upPosition;
                _startPos = spriteAnimator.transform.localPosition;
                _timePassed = 0;
            }

            if (_lightSA.alpha < 1.0f) _lightSA.alpha += 0.05f;
        }

        public IEnumerator Process(bool isSecondCard = false)
        {
            spriteAnimator.gameObject.SetActive(true);
            runeSprite.gameObject.SetActive(false);

            _floating = false;
            _initLightSA.SetAnimation(0, false);
            yield return game01.Helper.Delay(0.05f);

            SoundManager.Instance.PlaySfx(SfxClips.RuneEffect);

            _lightAnimHelper = new AnimateHelper(_lightSA, 0.35f, 1.0f, 0);
            spriteAnimator.hide();
            yield return game01.Helper.Delay(0.36f);
            _lightAnimHelper = null;

            if (Cell != null){
                if(isSecondCard){
                    Cell.RuneSecond = null;
                }else{
                    Cell.Rune = null;
                }
            } 
            Destroy(this.gameObject);
        }

        public IEnumerator ConsumeRune()
        {
            _floating = false;
            if (runeSprite != null) yield return Common.AnimateOpacityObject(runeSprite.gameObject, 1, 0, 0.5f);
            Destroy(this.gameObject);
        }
    }
}



