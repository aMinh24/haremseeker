using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using Spine.Unity;
using UnityEngine;
using UnityEngine.Serialization;

namespace Game
{
    public class BattleCell3 : MonoBehaviour
    {
        [HideInInspector] public Game01 game01;
        
        public SkeletonAnimation baseSkeletonAnimation;

        private SpineAnimator _cellSA;
        private SpineAnimator _baseSA;
        private SpineAnimator _lightSA;
        private bool _isCached = false;
        private List<RSPoint> _locations = new List<RSPoint>();

        public List<RSPoint> Locations
        {
            get => _locations;
            set
            {
                _locations = value;

                var locationData = game01.Helper.GetCell3LocationData(value);
                CenterLocation = (RSPoint)locationData["center"];
                BottomLocation = (RSPoint)locationData["bottomPoint"];
                HasUpperCell = (bool)locationData["isCellUp"];
                this.transform.localPosition = (Vector3)locationData["position"];
            }
        }

        public bool HasUpperCell { get; private set; } = true;
        public RSPoint CenterLocation { get; private set; } = new RSPoint(0, 0);
        public RSPoint BottomLocation { get; private set; } = new RSPoint(0, 0);
        private CellInfo _cellInfo;

        public CellInfo cellInfo
        {
            get => _cellInfo;
            private set
            {
                _cellInfo = value;
                Element = (ElementType)value.element;

                var cellInfoData = GetCellInfoData(value);
                var baseSkin = cellInfoData["baseSkin"];
                var cellSkin = cellInfoData["cellSkin"];
                var skeletonIndex = int.Parse(cellInfoData["skeletonIndex"]);
                LayerName = cellInfoData["LayerName"];

                baseSkeletonAnimation.gameObject.SetActive(true);
                _baseSA = new SpineAnimator(baseSkeletonAnimation);
                _baseSA.setSkin(baseSkin);
                _baseSA.SetLayerSortingOrder(_isCached ? "Hidden" : LayerName, 0);
                _baseSA.StopAnimation();
                _baseSA.Reload();
                
                var elementType = (ElementType)(skeletonIndex + 1);
                _cellSA = new SpineAnimator(GameResources.Instance.GetCellSkeleton(elementType, true), this.transform);
                _cellSA.setSkin(cellSkin);
                if (_isCached)
                {
                    _cellSA.StopAnimation();
                }
                else
                {
                    if (baseSkin.Contains("hoa")) _cellSA.SetAnimation(0);
                    else
                    {
                        _cellSA.SetAnimation(1, false);
                        _cellSA.addAnimation(0);
                    }
                }

                _cellSA.SetLayerSortingOrder(_isCached ? "Hidden" : LayerName, 1);
                _cellSA.Reload();

                var myCollider = GetComponent<CapsuleCollider2D>();
                myCollider.isTrigger = true;
                myCollider.isTrigger = false;
            }
        }

        [HideInInspector] public string LayerName;


        public ElementType Element { get; private set; } = ElementType.None;
        public bool IsLocked { get; } = false;

        public void Transform(CellInfo info)
        {

            StartCoroutine(IE_Transform(info));
        }

        // FIX BUG: cannot load lightSkeletonDataAsset after restart match
        // private void OnDestroy()
        // {
        // 	cellSkeletonDataAsset.ForEach(Resources.UnloadAsset);
        // 	Resources.UnloadAsset(lightSkeletonDataAsset);
        // }

        public void CacheCell(CellInfo info)
        {
            _isCached = true;

            if (_lightSA == null)
            {
                _lightSA = new SpineAnimator(GameResources.Instance.lightSkeletonDataAsset3, this.transform);
                _lightSA.SetLayerSortingOrder("Hidden", 10);
                _lightSA.setSkin(HasUpperCell ? "len" : "xuong");
                _lightSA.Reload();
            }

            cellInfo = info;
        }

        private IEnumerator IE_Transform(CellInfo nextCellInfo)
        {
            SoundManager.Instance.PlaySfx(SfxClips.TerrainTransform);

            var cellInfoData = GetCellInfoData(nextCellInfo);
            var sortinglayerName = cellInfoData["LayerName"];
            var baseSkin = cellInfoData["baseSkin"];
            LayerName = cellInfoData["LayerName"];

            if (_lightSA == null)
            {
                _lightSA = new SpineAnimator(GameResources.Instance.lightSkeletonDataAsset3, this.transform);
                _lightSA.SetLayerSortingOrder(sortinglayerName, 10);
                _lightSA.SetAnimation(0, false);
                _lightSA.setSkin(HasUpperCell ? "len" : "xuong");
                _lightSA.Reload();
            }
            else
            {
                _lightSA.SetAnimation(0, false);
                yield return new WaitForEndOfFrame();
                _lightSA.SetLayerSortingOrder(sortinglayerName, 10);
            }

            if (_cellSA != null && !_isCached) StartCoroutine(_cellSA.SetAnimateColor(duration: 0.3f));



            yield return game01.Helper.Delay(.3f);
            if (_cellSA != null && !_isCached) _cellSA.Destroy();

            if (_isCached)
            {
                _baseSA.SetLayerSortingOrder(LayerName, 0);

                if (baseSkin.Contains("hoa")) _cellSA.SetAnimation(0);
                else
                {
                    _cellSA.SetAnimation(1, false);
                    _cellSA.addAnimation(0);
                }

                yield return new WaitForEndOfFrame();
                _cellSA.SetLayerSortingOrder(LayerName, 1);
            }
            else
            {
                cellInfo = nextCellInfo;
            }

            yield return game01.Helper.Delay(1.5f);
            if (_lightSA != null)
            {
                _lightSA.alpha = 0.0f;
                _lightSA.Destroy();
                _lightSA = null;
            }

            _isCached = false;
        }

        private Dictionary<string, string> GetCellInfoData(CellInfo value)
        {
            var baseSkin = "tho";
            var cellSkin = "";
            var skeletonIndex = 0;

            switch (value.id)
            {
                case "H-06":
                case "H-07":
                    // case "H-08":
                    // case "H-09":
                    baseSkin = "thuy";
                    skeletonIndex = 1;
                    break;
                case "H-10":
                case "H-11":
                    baseSkin = "hoa";
                    skeletonIndex = 2;
                    break;
                case "H-12":
                case "H-13":
                    baseSkin = "phong";
                    skeletonIndex = 3;
                    break;
            }

            cellSkin = HasUpperCell ? "len" : "xuong";
            baseSkin = baseSkin + "3x3-" + cellSkin;

            var isOddColumn = BottomLocation.X % 2 == 0;
            var sortinglayerName = "Cell";
            if (isOddColumn && BottomLocation.Y == 1) sortinglayerName = "CellT2";
            if (isOddColumn && BottomLocation.Y == -1) sortinglayerName = "CellB2";
            if (!isOddColumn && BottomLocation.Y == 0) sortinglayerName = "CellT1";
            if (!isOddColumn && BottomLocation.Y == -1) sortinglayerName = "CellB1";

            return new Dictionary<string, string>()
            {
                { "baseSkin", baseSkin },
                { "cellSkin", cellSkin },
                { "skeletonIndex", skeletonIndex.ToString() },
                { "LayerName", sortinglayerName }
            };
        }

        public void TogglePause(bool isPause)
        {
            if (_baseSA != null)
            {
                if (isPause) _baseSA.StopAnimation();
                else _baseSA.SetAnimation(0);
            }

            if (_cellSA == null) return;
            if (isPause) _cellSA.StopAnimation();
            else _cellSA.SetAnimation(0);
        }

        public void DestroyInGame()
        {
            _baseSA?.Destroy();
            _cellSA?.Destroy();
            _lightSA?.Destroy();
            Destroy(this.gameObject);
        }

    }
}
