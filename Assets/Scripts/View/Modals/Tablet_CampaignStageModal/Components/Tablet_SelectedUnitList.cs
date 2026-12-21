using System;
using System.Collections.Generic;
using System.Linq;
using NaughtyAttributes;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Game.Tablet.Modals.Components
{
    public class Tablet_SelectedUnitList : MonoBehaviour
    {
        [SerializeField] private UnitAvatar _avatarTpl;
        [SerializeField] private RectTransform _listRTF;
        [SerializeField, ReadOnly] private  List<UnitAvatar> _avatars = new List<UnitAvatar>();
        private List<string> _unitIds;
        
        public Action<string> OnDeselect = null;

        private void Awake()
        {
            if (_listRTF == null) _listRTF = this.transform as RectTransform;
        }

        public void RenderSlot(int count, List<string> unitIds)
        {
            // Logger.Info(count.ToString(), Common.GetListOfStringInString(unitIds));
            
            if (count > _avatars.Count)
            {
                AddSlots(count - _avatars.Count);
            }
            else if (count < _avatars.Count)
            {
                RemoveSlots(_avatars.Count - count);
            }

            for (var i = 0; i < unitIds.Count; i++)
            {
                _avatars[i].unitId = unitIds[i];
            }
            // Reset the rest of the slots
            for (var i = unitIds.Count; i < count; i++)
            {
                _avatars[i].Reset();
            }

            _unitIds = unitIds;
        }
        
        public void AddSlots(int count)
        {
            for (var i = 0; i < count; i++)
            {
                var avatar = Instantiate(_avatarTpl, _listRTF);
                avatar.gameObject.SetActive(true);
                var btn = avatar.GetComponentInChildren<Button>();
                var tmp = i;
                btn.onClick.AddListener(() =>
                {
                    TryDeselect(tmp);
                });
                
                _avatars.Add(avatar);
            }
        }
        
        public void TryDeselect(int index)
        {
            if (OnDeselect != null && (_unitIds.ElementAtOrDefault(index) != null))
            {
                OnDeselect.Invoke(_unitIds[index]);
            }
        }
        
        public void RemoveSlots(int count)
        {
            for (var i = 0; i < count; i++)
            {
                var avatar = _avatars[_avatars.Count - 1];
                _avatars.Remove(avatar);
                Destroy(avatar.gameObject);
            }
        }
    }
}