using System;
using NaughtyAttributes;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.Rougelike.UI
{
    public class DraggableMap : MonoBehaviour,
        IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Serializable]
        public enum SnapDirection
        {
            TopLeft,
            TopRight,
            BotLeft,
            BotRight
        }
        
        [SerializeField] private RectTransform _containerRTF;
        [SerializeField] private RectTransform _boundaryRTF;
        private Vector2? _stickingPos = null;
        [SerializeField] private float _speed = 0.5f;
        [SerializeField, ReadOnly] private Vector2 _originPos;

        [Button()]
        public void Reset()
        {
            _containerRTF.localPosition = _originPos;
        }



        [SerializeField] private SnapDirection _snapDirection;
        public float MaxX => _originPos.x - (_containerRTF.sizeDelta.x - _boundaryRTF.sizeDelta.x);
        public float MinX => _originPos.x;
        public float MaxY => _originPos.y + (_containerRTF.sizeDelta.y - _boundaryRTF.sizeDelta.y);
        public float MinY => _originPos.y;

        [Button]
        private void StartSnap()
        {
            Snap(_snapDirection);
        }

        public void Snap(SnapDirection snapDirection)
        {
            switch (snapDirection)
            {
                case SnapDirection.TopLeft:
                    _containerRTF.localPosition = new Vector3(
                        MinX,
                        MinY,
                        0);
                    break;
                case SnapDirection.TopRight:
                    _containerRTF.localPosition = new Vector3(
                        MaxX,
                        MinY,
                        0);
                    break;
                case SnapDirection.BotLeft:
                    _containerRTF.localPosition = new Vector3(
                        MinX,
                        MaxY,
                        0);
                    break;
                case SnapDirection.BotRight:
                    _containerRTF.localPosition = new Vector3(
                        MaxX,
                        MaxY,
                        0);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(snapDirection), snapDirection, null);
            }
        }

        public void UpdateOriginPos()
        {
            _originPos = _containerRTF.localPosition;

        }
        
        private void Awake()
        {
            UpdateOriginPos();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            _stickingPos = eventData.position;
        }

        public void OnDrag(PointerEventData eventData)
        {
            var distance = eventData.position - _stickingPos;
            _containerRTF.localPosition = new Vector3(
                Mathf.Clamp(
                    _containerRTF.localPosition.x + distance.Value.x * _speed, 
                    _originPos.x - (_containerRTF.sizeDelta.x - _boundaryRTF.sizeDelta.x), 
                    _originPos.x),
                Mathf.Clamp(
                    _containerRTF.localPosition.y + distance.Value.y * _speed,  
                    _originPos.y,
                    _originPos.y + (_containerRTF.sizeDelta.y - _boundaryRTF.sizeDelta.y)),
                0);
            _stickingPos = eventData.position;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            _stickingPos = null;
        }
    }

  
}