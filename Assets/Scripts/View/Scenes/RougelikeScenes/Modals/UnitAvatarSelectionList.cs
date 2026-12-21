using System;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

namespace Game.Rougelike.Modals
{
    public class UnitAvatarSelectionList : MonoBehaviour
    {
        [SerializeField] private UnitAvatar _avatarTemplate;
        [SerializeField] private Transform _listTF;

        [SerializeField] private int _itemCount;

        private List<UnitAvatar> _avatars = new List<UnitAvatar>();
        private bool _rendered = false;

        private void Awake()
        {
            _listTF ??= this.transform;
        }

        public void Render(List<string> unitIds = null, List<UnitAvatar> avatars = null)
        {
            if (avatars != null)
            {
                _avatars = avatars;
                _rendered = true;
            }
            if (!_rendered)
            {
                for (var i = 0; i < _itemCount; i++)
                {
                    var avatar = Instantiate(_avatarTemplate, _listTF);
                    avatar.gameObject.SetActive(true);
                    _avatars.Add(avatar);
                }
                _rendered = true;
            }

            if (unitIds == null) return; 
            for (var i = 0; i < unitIds.Count; i++)
            {
                var avatar = _avatars.ElementAtOrDefault(i);
                if (avatar == null) break;

                var unitId = unitIds[i];
                avatar.unitId = unitId;
            }

            for (var i = unitIds.Count; i < _itemCount; i++)
            {
                var avatar = _avatars.ElementAtOrDefault(i);
                if (avatar == null) break;
                
                avatar.Reset();
            }
        }
    }
}