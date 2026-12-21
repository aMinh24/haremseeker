using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Game.Rougelike.Subscenes
{
    public class RuneSkullCounter : MonoBehaviour
    {
        [SerializeField] private SkullHolder _slotHolderTemplate;
        [SerializeField] private Transform _slotListTF;

        private List<SkullHolder> _holderSlot = new List<SkullHolder>();

        public int Count
        {
            set
            {
                Render(value);
            }
        }

        private void Render(int count)
        {
            for (var i = 0; i < GameConfig.MAX_RUNE_SKULL; i++)
            {

                var slot = _holderSlot.ElementAtOrDefault(i);
                if (slot  == null)
                {
                    slot = InitSkull();
                }
                slot.IsActive =  i < count;
            }
         }

        private SkullHolder InitSkull()
        {
            var holder = Instantiate(_slotHolderTemplate, _slotListTF);
            holder.gameObject.SetActive(true);
            _holderSlot.Add(holder);
            return holder;
        }
    }
}