using System;
using System.Collections;
using System.Collections.Generic;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;


namespace Game
{
    public class BattleCard : MonoBehaviour
    {
        public SpriteRenderer spriteBg1;
        public SpriteRenderer spriteBg2;
        public SpriteRenderer spriteIcon1;
        public SpriteRenderer spriteIcon2;
        public SpriteRenderer spriteNameBg1;
        public SpriteRenderer spriteNameBg2;
        public SpriteRenderer spriteSkull1a;
        public SpriteRenderer spriteSkull1b;
        public SpriteRenderer spriteSkull1c;

        public SpriteRenderer spriteSkull2a;
        public SpriteRenderer spriteSkull2b;
        public SpriteRenderer spriteSkull2c;

        public SpriteRenderer spriteClickEffect;
        public SpriteRenderer spriteMotionBlur;

        public Material motionBlurLargeMat;
        public Material motionBlurSmallMat;
        public Material defaultMat;
        [Header("Text")] public TextMeshProUGUI textName1;
        public TextMeshProUGUI textName2;
        [Header("Sprite")] public Sprite activeSkull;
        public Sprite inactiveSkull;
        public SpriteRenderer spriteCover;
        public string cardId => _cardConfig.cardInfo.id;
        public CombinedBattleCard combinedCard;
        public GameObject splittedCard;
        public Canvas canvas;

        [HideInInspector] public Game01 game01;
        
        



        public delegate void DragDelegate(BattleCard obj, Vector3 mousePosition);

        public DragDelegate dragEndedCallback;
        public DragDelegate dragStartCallback;
        public DragDelegate dragMoveCallback;

        private bool _isEnable;
        public bool isEnable
        {
            get => _isEnable;
            set
            {
                _isEnable = value;
                touchableObject.isEnable = value;
            }
        }
        [HideInInspector] public bool isUsed = false;
        [HideInInspector] public bool isEnemyCard = false;
        public int cardPosition = 0; // 4 card from right to left 3,2,1,0



        [HideInInspector] public Vector3 originalPosition;
        private Vector3 altCardPosition = Vector3.zero;
        private Vector3 hoverPosition;

        [HideInInspector] public bool isDragged = false;
        private float speed = 10.0f;
        private bool isGoingBack = false;
        private bool isFillBack = false;
        private bool isCardLoaded = false;
        private float opacity = 1.0f;

        [Header("Configs")] 
        [SerializeField] private float _topY = 1.43f;
        [SerializeField] private float _topYTablet = 1.5f;
        [SerializeField] private float _offsetX = 3.489f;
        [SerializeField] private float _offsetXTablet = 2.489f;
         [SerializeField] private float _deckEndX = 5.2f;
        [SerializeField] private float _deckEndXTablet = 4f;
        [SerializeField] private float _scaleHD = 0.9248f;
        [SerializeField] private float _scaleHDTablet = 0.7f;
        [SerializeField, ReadOnly] private float _currentScaleHD;
        [SerializeField, ReadOnly] private float _currentOffsetX;
        [SerializeField, ReadOnly] private float _currentDeckEndX;
        [SerializeField, ReadOnly] private float _currentTopY;

        private BattleCardState _state = BattleCardState.None;

        [Obsolete]
        public BattleCardState State
        {
            get { return _state; }
            set
            {
                _state = value;
                // Logger.Info("CardBehavior", value.ToString());
                switch (value)
                {
                    case BattleCardState.None:
                        opacity = 0f;
                        // Common.setObjOpacity(gameObject, 0);
                        Common.SetSortingLayer(this.gameObject, "Card");
                        break;
                    case BattleCardState.Init:
                        Common.setObjColor(this.gameObject, new Color(0.8f, 0.8f, 0.8f, 0.2f));
                        Common.setObjOpacity(spriteCover.gameObject, 0);
                        Common.SetSortingLayer(this.gameObject, "Card");
                        showGroup(0);
                        break;

                    case BattleCardState.Normal:
                        this.transform.localScale = new Vector3(_currentScaleHD, _currentScaleHD);
                        Common.setObjColor(this.gameObject, new Color(0.8f, 0.8f, 0.8f));
                        Common.setObjOpacity(spriteCover.gameObject, 0);
                        Common.SetSortingLayer(this.gameObject, "Card");
                        showGroup(0);

                        splittedCard.SetActive(true);
                        combinedCard.gameObject.SetActive(false);

                        break;
                    case BattleCardState.Hover:
                        this.transform.localScale = new Vector3(_currentScaleHD, _currentScaleHD);
                        Common.setObjColor(this.gameObject, Color.white);
                        Common.setObjOpacity(spriteCover.gameObject, 0);
                        Common.SetSortingLayer(this.gameObject, "Card");
                        showGroup(0);
                        break;
                    case BattleCardState.Dragging:
                        this.transform.localScale = new Vector3(0.83f, 0.83f);
                        Common.setObjColor(this.gameObject, Color.white);
                        Common.setObjOpacity(spriteCover.gameObject, 0);
                        Common.SetSortingLayer(this.gameObject, "CardPopup");
                        showGroup(0);

                        combinedCard.SetCardActive(CardShard.Unit, true);
                        combinedCard.SetCardActive(CardShard.Terrain, true);
                        splittedCard.SetActive(false);
                        combinedCard.gameObject.SetActive(true);

                        break;
                    case BattleCardState.DraggingLeft:
                        this.transform.localScale = new Vector3(0.83f, 0.83f);
                        Common.setObjColor(this.gameObject, Color.white);
                        Common.setObjOpacity(spriteCover.gameObject, 0);
                        Common.SetSortingLayer(this.gameObject, "CardPopup");
                        showGroup(1);

                        combinedCard.ToggleShard(CardShard.Unit);

                        break;
                    case BattleCardState.DraggingRight:
                        this.transform.localScale = new Vector3(0.83f, 0.83f);
                        Common.setObjColor(this.gameObject, Color.white);
                        Common.setObjOpacity(spriteCover.gameObject, 0);
                        Common.SetSortingLayer(this.gameObject, "CardPopup");
                        showGroup(2);

                        combinedCard.ToggleShard(CardShard.Terrain);

                        break;
                    case BattleCardState.DraggingNone:
                        this.transform.localScale = new Vector3(0.83f, 0.83f);
                        Common.setObjColor(this.gameObject, Color.white);
                        Common.setObjOpacity(spriteCover.gameObject, 0);
                        Common.SetSortingLayer(this.gameObject, "CardPopup");
                        showGroup(-1);

                        combinedCard.SetCardActive(CardShard.Unit, false);
                        combinedCard.SetCardActive(CardShard.Terrain, false);

                        break;
                }
            }
        }

        private List<SpriteRenderer> leftGroup, rightGroup;

        private CardConfig _cardConfig;

        [HideInInspector]
        public CardConfig cardConfig
        {
            get { return _cardConfig; }
            set
            {
                _cardConfig = value;

                textName1.text = value.cardInfo.unitShard.LocaleDisplayData?.name ?? "";
                textName2.text = value.cardInfo.terrainShard.LocaleDisplayData?.name ?? "";

                SetStars(true, value.cardInfo.unitShard.star);
                SetStars(false, value.cardInfo.terrainShard.star);
            }
        }

        private bool isPlayHoverSound = false;

        public TouchableObject touchableObject;
        
        [Header("Debug")] [SerializeField] private bool _debugMode = false;
        [SerializeField] private SpriteRenderer _virtualMouse;

        //-------------------

        [Obsolete]
        private void Start()
        {
            _virtualMouse.gameObject.SetActive(_debugMode);
            canvas.worldCamera = Camera.main;
            Common.setObjOpacity(gameObject, 0);
            FinalizeValues();
            // combinedCard.transform.position = Vector3.zero;

        }

        [Button]
        private void FinalizeValues()
        {
            _currentScaleHD = Common.IsTablet ? _scaleHDTablet : _scaleHD;
            _currentOffsetX = Common.IsTablet ? _offsetXTablet : _offsetX;
            _currentDeckEndX = Common.IsTablet ? _deckEndXTablet : _deckEndX;
            _currentTopY = Common.IsTablet ? _topYTablet : _topY;
        }

        [Obsolete]
        private void Update()
        {
            if (game01 != null)
                touchableObject.isEnable = game01.GameState == GameState.CommandPhase && isEnable;

            processMove();

            // if (!isEnable) return;
            if (isDragged) return;

            if (State == BattleCardState.Hover && this.transform.localPosition != hoverPosition)
            {
                this.transform.localPosition =
                    Vector3.Lerp(this.transform.localPosition, hoverPosition, Time.deltaTime * speed);
                if (Vector3.Distance(this.transform.localPosition, hoverPosition) <= 0.2f) isGoingBack = false;
            }


            var checkPos = altCardPosition == Vector3.zero ? originalPosition : altCardPosition;
            var distance = Vector3.Distance(this.transform.localPosition, checkPos);
            if (State == BattleCardState.Normal && this.transform.localPosition != checkPos)
            {
                var isBlurCard = distance > 0.8f;
                if (isGoingBack) isBlurCard = false;
                this.enableMotionBlurCard(isBlurCard);

                this.transform.localPosition =
                    Vector3.Lerp(this.transform.localPosition, checkPos, Time.deltaTime * speed);
            }

            if ((isGoingBack || isFillBack) && checkPos == originalPosition && distance <= 0.2f)
            {
                isGoingBack = false;
                isFillBack = false;
            }
        }
        //=====

        public void Reload()
        {
            // OriginalPosition = transform.localPosition;
            // lockCard(false);

            if (isCardLoaded) return;
            StartCoroutine(Common.RenderRuneAvatar(_cardConfig.cardInfo.unitShard.icon, cb: (sprite) =>
            {
                spriteIcon1.sprite = sprite;
                spriteIcon1.color = Color.white;
                combinedCard.RenderShard(CardShard.Unit, sprite);
            }));
            StartCoroutine(Common.RenderRuneAvatar(_cardConfig.cardInfo.terrainShard.icon, cb: (sprite) =>
            {
                spriteIcon2.sprite = sprite;
                spriteIcon2.color = Color.white;
                combinedCard.RenderShard(CardShard.Terrain, sprite);
            }));

            isCardLoaded = true;
        }

        private void SetStars(bool isUnit, int stars)
        {
            // if (stars == 1) return;

            // if (isUnit) spriteSkull1b.sprite = spriteSkull1a.sprite;
            // else spriteSkull2b.sprite = spriteSkull2a.sprite;

            // if (stars == 2) return;

            // if (isUnit) spriteSkull1c.sprite = spriteSkull1a.sprite;
            // else spriteSkull2c.sprite = spriteSkull1a.sprite;
            if (!isUnit)
            {
                spriteSkull2a.sprite = stars >= 1 ? activeSkull : inactiveSkull;
                spriteSkull2b.sprite = stars >= 2 ? activeSkull : inactiveSkull;
                spriteSkull2c.sprite = stars >= 3 ? activeSkull : inactiveSkull;
                return;
            }

            spriteSkull1b.sprite = stars >= 1 ? activeSkull : inactiveSkull;
            spriteSkull1b.sprite = stars >= 2 ? activeSkull : inactiveSkull;
            spriteSkull1c.sprite = stars >= 3 ? activeSkull : inactiveSkull;

        }

        [Obsolete]
        public void ready()
        {
            isEnable = true;
            ResetPosition(true);
            spriteCover.gameObject.SetActive(true);
            State = BattleCardState.Normal;


            //setup touch or mouse event
            touchableObject.mouseExitAction = mouseExitAction;
            if (Application.platform == RuntimePlatform.IPhonePlayer || Application.platform == RuntimePlatform.Android)
            {
                touchableObject.tapAction = tapAction;
                touchableObject.dragBeginAction = dragBegin;
                touchableObject.dragMoveAction = dragMove;
                touchableObject.dragEndAction = dragEnd;
            }
            else
            {
                touchableObject.mouseOverAction = mouseOverAction;
                touchableObject.mouseDownAction = dragBegin;
                touchableObject.mouseDragAction = dragMove;
                touchableObject.mouseUpAction = dragEnd;
            }
        }

        [Obsolete]
        private void mouseExitAction()
        {
            ShowCardDetail(false);
        }

        [Obsolete]
        private void mouseOverAction()
        {
            if(game01.Mode is not GameMode.Playback && game01.Mode is not GameMode.Watcher){
            ShowCardDetail(true);
            }
        }

        [Obsolete]
        private void tapAction()
        {
            print("tap Action");
            if (game01 == null) return;
            if (game01.GameState == GameState.UnInteractable) return;
            isGoingBack = false;
            isFillBack = false;
            ShowCardDetail(game01.hoverCard != this);
        }

        [Obsolete]
        private void ShowCardDetail(bool isShow)
        {
            if (game01 != null && game01.IsGamePaused) return;
            if (game01 != null
                // && game01.gameHID.isShowingOption
                && game01.GameHud.IsShowingPopup
               ) return;

            if (isShow)
            {
                if (game01 != null && game01.GameState != GameState.CommandPhase) return;
                if (game01 != null && game01.draggingCard != null && game01.draggingCard != this) return;
                if (!isEnable) return;


                if (altCardPosition != Vector3.zero) return;
                if (!isDragged && !isGoingBack && !isFillBack)
                {
                    if (!isPlayHoverSound) SoundManager.Instance.PlaySfx(SfxClips.Hover);
                    isPlayHoverSound = true;
                    if (game01 != null) MouseMgr.SetCursor(1);
                    State = BattleCardState.Hover;
                    if (game01 != null)
                        // game01.ShowCardDetail(this, true);
                        game01.GameHud.ShowCardDetail(this);
                    reloadBoxCollider();
                }

                return;
            }

            if (!isDragged && !isGoingBack)
            {
                if (game01 != null && game01.GameState != GameState.CommandPhase) return;
                if (game01 != null && game01.draggingCard != null && game01.draggingCard != this) return;
                if (!isEnable) return;

                isPlayHoverSound = false;
                if (game01 != null) MouseMgr.SetCursor(0);
                State = BattleCardState.Normal;
                if (game01 != null)
                {
                    // game01.ShowCardDetail(this, false);
                    if(Common.IsRunningOnPC()) game01.GameHud.HideCardDetail();
                }
                reloadBoxCollider();
            }

            // Disable Active Effect
            this.ActiveCard(false);
        }

        [Obsolete]
        private void dragBegin(Vector3 mousePosition)
        {
            if (game01 != null && game01.GameState != GameState.CommandPhase) return;
            if (game01.GameState == GameState.UnInteractable) return;
            if (game01 != null) MouseMgr.SetCursor(2);
            if (game01.isPlacing) return;
            if (game01.draggingCard != null && game01.draggingCard != this) return;
            if (!isEnable) return;

            // Enable Active Effect
            this.ActiveCard(true);
            
            isDragged = true;


            if (game01 != null)
                // game01.ShowCardDetail(this, false);
                game01.GameHud.HideCardDetail();
            if (dragStartCallback != null) dragStartCallback(this,mousePosition);
            State = BattleCardState.Dragging;

            // Update position right on current cursor pos after changing mode
            transform.position = mousePosition;
        }

        private void dragEnd(Vector3 mousePosition)
        {
            if (game01 != null && game01.GameState != GameState.CommandPhase) return;
            if (game01 != null) MouseMgr.SetCursor(1);
            // if (game01 != null && game01.draggingCard != null && game01.draggingCard != this) return;
            if (!isEnable) return;

            if (dragEndedCallback != null) dragEndedCallback(this,mousePosition);
            // Disable Active Effect
            this.ActiveCard(false);

            ShowCardDetail(game01.hoverCard != this);
        }

        private void dragMove(Vector3 mousePosition)
        {
            if (game01 != null && game01.GameState != GameState.CommandPhase) return;
            if (game01 != null && game01.draggingCard != null && game01.draggingCard != this) return;
            if (game01.isPlacing) return;
            if (!isEnable) return;
            if (Input.touchCount > 1) isDragged = true;
            if (!isDragged) return;
            // Disable Active Effect
            this.ActiveCard(false);
            this.enableMotionBlurCard(false);

            _virtualMouse.transform.position =mousePosition;
            if (dragMoveCallback != null) dragMoveCallback(this,mousePosition);
        }





        public void ApplyCard(BattleCell cell, Action onComplete = null)
        {
            isUsed = true;
            if (game01 != null) MouseMgr.SetCursor(0);
            StartCoroutine(doApplyCard(cell, onComplete));

        }

        private IEnumerator doApplyCard(BattleCell cell, Action onComplete = null)
        {
            this.ActiveCard(true, 0.8f);
            var temp = new AnimateHelper(gameObject, 0.1f, 1.0f, 0, AnimateHelperType.Scale);
            var temp2 = new AnimateHelper(gameObject, 0.1f, transform.position, cell.transform.position,
                AnimateHelperType.Position);

            while (true)
            {
                temp2.update();
                if (!temp.update()) break;
                yield return new WaitForEndOfFrame();
            }

            onComplete?.Invoke();
            this.gameObject.SetActive(false);
            //Destroy(this.gameObject);
        }

        [Obsolete]
        public void ReturnToDeck()
        {
            isGoingBack = true;
            State = BattleCardState.Normal;
            isDragged = false;
            if (game01 != null) MouseMgr.SetCursor(0);
        }

        [Button("Reset")]
        private void RefreshCardPos()
        {
            FinalizeValues();
            ResetPosition(true);
            MoveCard(cardPosition);
        }


        public void ResetPosition(bool shouldUpdatePosition = false, int newCardPosition = -1)
        {
            if (shouldUpdatePosition)
            {

                if (newCardPosition <= -1)
                {
                    originalPosition = transform.localPosition;
                }
                else
                {
                    cardPosition = newCardPosition;
                    originalPosition = GetPosition(cardPosition);
                }

                hoverPosition = new Vector3(originalPosition.x, originalPosition.y + 0.423f);
                altCardPosition = Vector3.zero;
            }
            else transform.localPosition = originalPosition;
        }

        //0: show all, 1: show left, 2: show right, -1: show none
        [Obsolete]
        private void showGroup(int showType = 0)
        {
            if (leftGroup == null)
            {
                leftGroup = new List<SpriteRenderer>()
                    { spriteBg1, spriteIcon1, spriteNameBg1, spriteSkull1a, spriteSkull1b, spriteSkull1c };
                rightGroup = new List<SpriteRenderer>()
                    { spriteBg2, spriteIcon2, spriteNameBg2, spriteSkull2a, spriteSkull2b, spriteSkull2c };
            }

            var showGroup = new List<SpriteRenderer>();
            var allGroup = new List<SpriteRenderer>();

            allGroup.AddRange(leftGroup);
            allGroup.AddRange(rightGroup);

            if (showType == 0 || showType == 1) showGroup.AddRange(leftGroup);
            if (showType == 0 || showType == 2) showGroup.AddRange(rightGroup);

            foreach (var item in allGroup)
            {
                var isShow = showGroup.Contains(item);
                Common.setObjOpacity(item.gameObject, isShow ? (isDragged ? 0.95f : 1.0f) : 0.2f);
            }
        }

        public void moveTowardOtherCard(BattleCard card)
        {
            if (card == null)
            {
                isFillBack = true;
                altCardPosition = Vector3.zero;
            }
            else
            {
                isFillBack = true;
                altCardPosition = GetPosition(card.cardPosition);
            }
        }

        // -0.21, 2.6
        [Obsolete]
        private void reloadBoxCollider()
        {
            var collider = this.GetComponent<BoxCollider2D>();
            var isHover = State == BattleCardState.Hover;
            collider.offset = new Vector2(0, isHover ? -0.21f : 0);
            collider.size = new Vector2(3.65f, isHover ? 2.6f : 2.14f);
        }

        //Get card position on the deck from right to left: 3,2,1,0
        private Vector3 GetPosition(int positionIndex)
        {
            var topY = Camera.main.ViewportToWorldPoint(new Vector3(0, 0, 0)).y + _currentTopY;
            if (isEnemyCard) topY -= 3.1f;
            if (game01 is not null
                && game01.Mode is GameMode.Watcher
                    or GameMode.Playback)
            {
                topY -= 3.1f;
            }

            return new Vector3(_currentDeckEndX - (_currentOffsetX * positionIndex), topY);
        }

        /// <summary>
        /// Get init position before sliding to deck
        /// </summary>
        /// <returns></returns>
        private Vector3 GetInitPosition()
        {
            var topY = Camera.main.ViewportToWorldPoint(new Vector3(0, 0, 0)).y;
            return new Vector3(-7.9f, topY + _currentTopY);
        }

        /// <summary>
        /// Run cards sliding animation
        /// </summary>
        [Obsolete]
        private void processMove(bool force = false)
        {
            if (State != BattleCardState.Init && !force) return;

            if (isEnemyCard
                || game01.Mode is GameMode.Playback
                || GameConfig.ShouldSkipVisual)
            {
                if (opacity != 99.0f)
                {
                    opacity = 99.0f;
                    Common.setObjOpacity(gameObject, 0);
                }

                transform.localScale = new Vector3(_currentScaleHD, _currentScaleHD);
                transform.localPosition = originalPosition;
            }
            else
            {
                enableMotionBlurCard(true);

                if (opacity <= 1.0f)
                {
                    opacity += 0.02f;
                    Common.setObjOpacity(gameObject, opacity);
                }

                transform.localScale = Vector3.Lerp(transform.localScale, new Vector3(_currentScaleHD, _currentScaleHD),
                    Time.deltaTime * speed);
                transform.localPosition =
                    Vector3.Lerp(transform.localPosition, originalPosition, Time.deltaTime * speed);

                if (Vector3.Distance(transform.localPosition, originalPosition) <= 0.5f)
                {
                    enableMotionBlurCard(false);
                }
            }

            if (transform.localPosition == originalPosition)
            {
                Common.setObjOpacity(gameObject, 1.0f);
                transform.localScale = new Vector3(_currentScaleHD, _currentScaleHD);
                transform.localPosition = originalPosition;
                GetComponent<BattleCard>().ready();
            }
        }

        public void MoveCard(int position)
        {
            cardPosition = position;
            transform.localScale = isEnemyCard ? Vector3.zero : new Vector3(0.2f, 0.2f);
            transform.localPosition = GetInitPosition();
            originalPosition = GetPosition(cardPosition);

            opacity = 0.2f;
            Common.setObjOpacity(gameObject, opacity);
            State = BattleCardState.Init;
            SoundManager.Instance.PlaySfx(SfxClips.CardMove);
        }

        public void ActiveCard(bool isActive, float white = 0.5f)
        {
            spriteClickEffect.enabled = isActive;
            // Common.setObjTintColor(spriteClickEffect.gameObject, 1.0f, white);
        }



        public void enableMotionBlurCard(bool isEnable = false)
        {
            spriteMotionBlur.enabled = isEnable;
            this.changeCardMaterial(isEnable);
        }

        public void changeCardMaterial(bool isEnable = false)
        {
            if (isEnable)
            {
                spriteBg1.material = motionBlurLargeMat;
                spriteBg2.material = motionBlurLargeMat;
                spriteIcon1.material = motionBlurLargeMat;
                spriteIcon2.material = motionBlurLargeMat;

                spriteNameBg1.material = motionBlurSmallMat;
                spriteNameBg2.material = motionBlurSmallMat;

                spriteSkull1a.material = motionBlurSmallMat;
                spriteSkull1b.material = motionBlurSmallMat;
                spriteSkull1c.material = motionBlurSmallMat;

                spriteSkull2a.material = motionBlurSmallMat;
                spriteSkull2b.material = motionBlurSmallMat;
                spriteSkull2c.material = motionBlurSmallMat;

            }
            else
            {
                spriteBg1.material = defaultMat;
                spriteBg2.material = defaultMat;
                spriteIcon1.material = defaultMat;
                spriteIcon2.material = defaultMat;

                spriteNameBg1.material = defaultMat;
                spriteNameBg2.material = defaultMat;

                spriteSkull1a.material = defaultMat;
                spriteSkull1b.material = defaultMat;
                spriteSkull1c.material = defaultMat;

                spriteSkull2a.material = defaultMat;
                spriteSkull2b.material = defaultMat;
                spriteSkull2c.material = defaultMat;
            }

        }
    }
}
