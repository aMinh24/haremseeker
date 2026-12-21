using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Rougelike.UI
{
    public class UnitCounterIndicator: MonoBehaviour
    {
        [SerializeField] private List<Image> _indicators;
        
        [Header("Icon sprites")]
        [SerializeField] private Sprite _iconUnSelected;
        [SerializeField] private Sprite _iconSelected;
        [SerializeField] private Sprite _iconPrevSelected;

        public void Render(int selectedIndex = -1) 
        {
            if (selectedIndex > -1)
            {
                for (var i = 0; i < selectedIndex; i++)
                {
                    _indicators[i].sprite = _iconPrevSelected;
                }
                _indicators[selectedIndex].sprite = _iconSelected;
            }

            for (var i = selectedIndex + 1; i < _indicators.Count; i++)
            {
                _indicators[i].sprite = _iconUnSelected;
            }
        }
    }
}