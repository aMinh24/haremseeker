using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using LeTai.TrueShadow;
using NaughtyAttributes;
using UnityEngine;
using UnityEngine.Serialization;
using Math = System.Math;

namespace Game
{
    public class UnitCircle : MonoBehaviour
    {
        [Button]
        private void TestAction()
        {
            Ready();
            print("hello");
        }
        
        public int positionIndex = 0;
        public SpriteRenderer spriteRenderer;
        public GameObject circleLight;
        public GameObject hpCircle;
        public SpriteRenderer bloodObj;
        public SpriteRenderer bloodObjBLK;
        public SpriteRenderer avatarBorder;
        public GameObject statusIcon;


        [Header("Position")] 
        [SerializeField] private float _offsetX;
        [SerializeField] private float _offsetY;
        [SerializeField] private float _startY;
        
        [SerializeField] private float _offsetXTablet;
        [SerializeField] private float _offsetYTablet;
        [SerializeField] private float _startYTablet;

        private BattleUnit _battleUnit;

        public BattleUnit battleUnit
        {
            get => _battleUnit;
            set
            {
                _battleUnit = value;
                if (_battleUnit?.UnitConfig?.unitInfo == null) return;
                StartCoroutine(Common.RenderUnitAvatar(
                    _battleUnit.UnitConfig.unitInfo.id,
                    null,
                    sprite =>
                    {
                        spriteRenderer.sprite = sprite;
                        SetGrayscale();
                        // this.gameObject.transform.localScale = new Vector3(1f, 1f, 1f);
                    }
                ));
            }
        }

        [HideInInspector] public bool isEnemy = false;
        [HideInInspector] public Game01 game01;
        [HideInInspector] public bool isReady = false;

        private bool _isDragged;

        public bool isDragged
        {
            get => _isDragged;
            set
            {
                _isDragged = value;
                spriteRenderer.color = value
                    ? new Color(0.5f, 0.5f, 0.5f, 1f)
                    : new Color(1f, 1f, 1f, 1f);

                circleLight.SetActive(!value);
            }
        }

        public delegate void DragEndDelegate(UnitCircle obj);

        public delegate void DragMoveDelegate(UnitCircle obj, Vector3 mousePosition);

        public DragEndDelegate OnDragEnded;
        public DragMoveDelegate OnDragStart;
        public DragMoveDelegate OnDragMove;
        private Vector3 _mouseDragStartPosition;
        private Vector3 _spriteDragStartPosition;
        [HideInInspector] public Vector3 OriginalPosition;
        private Vector3 _originalBloodPosition;
        private Dictionary<UnitStatusFXs, UnitStatusStats> statusData;
        private List<UnitStatusFXs> sortedStatus;
        private bool isLockDrag = false;

        //===============

        private void Start()
        {
            statusData = new Dictionary<UnitStatusFXs, UnitStatusStats>();
            sortedStatus = new List<UnitStatusFXs>();
            // if (isEnemy) positionIndex -= 3;
            // var worldX = Camera.main.ViewportToWorldPoint(new Vector3(0, 0, 0)).x;
            //
            // var currentOffsetX = _offsetX;
            // var currentOffsetY = _offsetY;
            // var currentStartY = _startY;
            //
            // if (Common.IsTablet)
            // {
            //     currentOffsetX = _offsetXTablet;
            //     currentOffsetY = _offsetYTablet;
            //     currentStartY = _startYTablet;
            // }
            //
            // var transform1 = transform;
            // transform1.position = new Vector3(
            //     (isEnemy ? -1 : 1) * (worldX + currentOffsetX),
            //     currentStartY - currentOffsetY * positionIndex);
            if (!isEnemy)  Flip();
            else circleLight.SetActive(false);
            //
            // transform.localScale = finalScale;
            _originalBloodPosition = bloodObj.transform.localPosition;
        }

        public void LockDrag(bool isLock = true)
        {
            circleLight.SetActive(!isLock);
            isLockDrag = isLock;
        }

        //=====

        public void Ready()
        {
            isReady = true;
            isDragged = false;
            circleLight.SetActive(false);
            hpCircle.SetActive(true);
            SetHp(battleUnit.LiveData());
        }

        private void OnMouseOver()
        {
            if (isEnemy || isReady || isLockDrag) return;
            if (game01 != null && game01.CurrentPhase != GamePhases.BeforeInitPhase) return;
            if (isDragged) return;
            if (game01 != null) MouseMgr.SetCursor(1);
        }

        private void OnMouseExit()
        {
            if (isEnemy || isReady || isLockDrag) return;
            if (isDragged) return;
            if (game01 != null) MouseMgr.SetCursor(0);
        }



        private void OnMouseDown()
        {
            if (isEnemy || isReady || isLockDrag) return;

            if (game01 != null) MouseMgr.SetCursor(2);
            isDragged = true;
            _mouseDragStartPosition = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            _spriteDragStartPosition = transform.position;

            if (OnDragStart != null) OnDragStart(this, GetMousePosition());
        }

        private void OnMouseDrag()
        {
            if (isEnemy || isReady || isLockDrag) return;
            if (!isDragged) return;
            OnDragMove?.Invoke(this, GetMousePosition());
        }

        private void OnMouseUp()
        {
            if (isEnemy || isReady || isLockDrag) return;
            if (game01 != null) MouseMgr.SetCursor(0);
            isDragged = false;
            OnDragEnded?.Invoke(this);
        }

        private Vector3 GetMousePosition()
        {
            var mp = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            return new Vector3(mp.x, mp.y);
        }

        private void Flip()
        {
            var transform1 = transform;
            var scale = transform1.localScale;
            scale.x *= -1;
            transform1.localScale = scale;
        }

        public void SetHp(UnitLiveData data)
        {
            var red = 0.1450f;
            var green = 0.8196f;
            var blue = 0.1450f;
            var max = 0.8196f - 0.1450f;

            var deadMaxPos = -1.25f;
            var normalMaxPos = 0f;
            var midMaxPos = -0.6f;
            var lowMaxPos = -0.9f;
            var hpBarOffsetY = 0.1f;

            var percentHp = Math.Clamp(data.PercentHP, 0, 1f);

            if (percentHp > 0.5f)
            {
                red -= (((percentHp - 0.5f) * (max * 2)));
            }
            else
            {
                red = 0.8196f;
                green -= (max - ((percentHp * (max * 2))));
            }

            var color = new Color(red, green, blue);
            bloodObj.color = color;

            if (percentHp is < 0.1f and > 0) percentHp = 0.1f;

            SetGrayscale(percentHp == 0);

            // HP inner bar position
            var blockPercent = (float)data.LiveBLK / (float)data.MaxHP;

            if (percentHp + blockPercent > 1.0f)
            {
                percentHp = 1.0f - blockPercent;
                blockPercent = 1.0f;
            }
            else
            {
                blockPercent = percentHp + blockPercent;
            }

            
            // max = (-1.12f - 0.097f) * (1.0f - percentHp);
            max = System.Math.Abs(deadMaxPos - normalMaxPos) * (1.0f - percentHp);
            if (max > 0) max += hpBarOffsetY;
            // bloodObj.transform.position = new Vector3(_originalBloodPosition.x, _originalBloodPosition.y + max);
            // DEPRECATED (translate local position instead)
            // bloodObj.transform.DoMove(new Vector3(_originalBloodPosition.x, _originalBloodPosition.y + max), 0.5f);
            bloodObj.transform.DOLocalMove(new Vector3(_originalBloodPosition.x, _originalBloodPosition.y -  max), 0.5f);

            // max = (-1.12f - 0.097f) * (1.0f - blockPercent);
            max = System.Math.Abs(deadMaxPos - normalMaxPos) * (1.0f - blockPercent);
            if (max > 0) max += hpBarOffsetY;
            // bloodObjBLK.transform.position = new Vector3(_originalBloodPosition.x, _originalBloodPosition.y + max);
            // DEPRECATED (translate local position instead)
            // bloodObjBLK.transform.DoMove(new Vector3(_originalBloodPosition.x, _originalBloodPosition.y + max), 0.5f);
            bloodObjBLK.transform.DOLocalMove(new Vector3(_originalBloodPosition.x, _originalBloodPosition.y -  max), 0.5f);
        }

        public void ToggleStatus(UnitStatusFXs status, bool isAdd)
        {
            if (!isAdd)
            {
                if (!statusData.ContainsKey(status)) return;
                var obj1 = statusData[status];
                sortedStatus.Remove(status);
                statusData.Remove(status);
                obj1.gameObject.SetActive(false);
                Destroy(obj1);
                RefreshStatusPosition();
                return;
            }

            if (statusData.ContainsKey(status)) return;

            var statusRs = Common.unitInfoData.status.Where(x => x.type == status).ToList();
            if (statusRs.Count == 0) return;
            var statusObj = statusRs.First();
            var obj = Common.duplicateObject(statusIcon);
            obj.transform.SetParent(statusIcon.transform.parent);

            var stats = obj.GetComponent<UnitStatusStats>();
            stats.RefreshStats(_battleUnit.ApplyingStatusFxs[status].turn, _battleUnit.ApplyingStatusFxs[status].value);
            statusData.Add(status, stats);
            if (!statusObj.buff) sortedStatus.Insert(0, status);
            else sortedStatus.Add(status);

            var icon = "Startus FX/" + statusObj.id + ".png";

            StartCoroutine(Common.loadSprite(icon, ((int)status) + "", OnImageLoaded));
            RefreshStatusPosition();

            _battleUnit.OnStatusFxChanged = HandleOnStatusChanged;
        }

        public void HandleOnStatusChanged(UnitStatusFXs statusFx)
        {
            if (!statusData.ContainsKey(statusFx)) return;
            statusData[statusFx].RefreshStats(_battleUnit.ApplyingStatusFxs[statusFx].turn,
                _battleUnit.ApplyingStatusFxs[statusFx].value);
        }

        private void OnImageLoaded(string image, string data, Sprite sprite)
        {
            var statusInt = int.Parse(data);
            var status = (UnitStatusFXs)statusInt;
            var obj = statusData[status];
            obj.gameObject.SetActive(true);
            obj.GetComponent<SpriteRenderer>().sprite = sprite;
        }

        private void RefreshStatusPosition()
        {
            var counter = sortedStatus.Count;
            var isOdd = counter % 2 != 0;

            var spacing = 0.41f;
            var list = new List<float>();

            if (isOdd) list.Add(0);

            for (var x = 0; x < (isOdd ? (counter - 1) / 2 : counter / 2); x++)
            {
                if (isOdd)
                {
                    list.Add(spacing * (x + 1));
                    list.Add(-spacing * (x + 1));
                }
                else
                {
                    list.Add(0.205f + (spacing * x));
                    list.Add(-(0.205f + (spacing * x)));
                }
            }

            list.Sort();

            for (var i = 0; i < list.Count; i++)
            {
                statusData[sortedStatus[i]].transform.localPosition =
                    new Vector3(list[i], statusIcon.transform.localPosition.y);
            }
        }

        public void ClearStatus()
        {
            foreach (var obj in statusData.Values)
            {
                obj.gameObject.SetActive(false);
                Destroy(obj);
            }

            statusData.Clear();
            sortedStatus.Clear();
        }

        public void ReloadAllStatus()
        {
            if (battleUnit == null) return;


            var notFoundEffectStatus = new List<UnitStatusFXs>();
            notFoundEffectStatus.AddRange(
                statusData.Keys.Where(item => !battleUnit.ApplyingStatusFxs.ContainsKey(item)));

            foreach (var item in notFoundEffectStatus)
            {
                ToggleStatus(item, false);
            }

            foreach (var item in battleUnit.ApplyingStatusFxs.Keys)
            {
                ToggleStatus(item, true);
                RefreshStats(item, battleUnit.ApplyingStatusFxs[item]);
            }
        }

        public void RefreshStats(UnitStatusFXs statusFx, RSBattleUnitApplyingStatus data)
        {
            if (!statusData.ContainsKey(statusFx)) return;
            statusData[statusFx].RefreshStats(data.turn, data.value);
        }

        /// <summary>
        /// Set color for avatar for specific status (died, alive)
        /// </summary>
        private void SetGrayscale(bool isDead = false)
        {
            const float GRAYSCALE_DURING_DEAD = 0.75f;
            const float GRAYSCALE_DEFAULT = 0f;
            var currentGrayscaleValue = isDead ? GRAYSCALE_DURING_DEAD : GRAYSCALE_DEFAULT;

            bloodObj.material.SetFloat("_GrayscaleAmount", currentGrayscaleValue);
            spriteRenderer.material.SetFloat("_GrayscaleAmount", currentGrayscaleValue);
            avatarBorder.material.SetFloat("_GrayscaleAmount", currentGrayscaleValue);
        }

    }
}
