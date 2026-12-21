using System;
using System.Collections.Generic;
using NaughtyAttributes;
using UnityEngine;

namespace Game.Tablet.Modals.Components
{
    public class Tablet_EnemyList : MonoBehaviour
    {
        [SerializeField] private UnitAvatarWithElement _avatarTpl;
        [SerializeField] private RectTransform _listRTF;

        [SerializeField] private ElementalSpriteRenderer _elementalRenderer;
        
        [SerializeField, ReadOnly] private List<UnitAvatarWithElement> _avatars = new List<UnitAvatarWithElement>();

        private void Awake()
        {
            if (_listRTF == null) _listRTF = this.transform as RectTransform;
            if (_elementalRenderer == null) _elementalRenderer = GetComponentInChildren<ElementalSpriteRenderer>();
        }

        public void Render(List<UnitInfo> units)
        {
            if (units.Count > _avatars.Count)
            {
                AddSlots(units.Count - _avatars.Count);
            }
            else if (units.Count < _avatars.Count)
            {
                RemoveSlots(_avatars.Count - units.Count);
            }

            for (var i = 0; i < units.Count; i++)
            {
                _avatars[i].ElementalRenderer = _elementalRenderer;
                _avatars[i].UnitInfo = units[i];
            }
        }
        
        public void AddSlots(int count)
        {
            for (var i = 0; i < count; i++)
            {
                var avatar = Instantiate(_avatarTpl, _listRTF);
                avatar.gameObject.SetActive(true);
                _avatars.Add(avatar);
            }
        }
        
        public void RemoveSlots(int count)
        {
            for (var i = 0; i < count; i++)
            {
                Destroy(_avatars[_avatars.Count - 1].gameObject);
                _avatars.RemoveAt(_avatars.Count - 1);
            }
        }
        
    }
}