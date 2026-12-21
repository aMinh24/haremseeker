using System;
using UnityEngine;

namespace Mobile.UI
{
    public class SelectedUnitTile : MonoBehaviour
    {
        public Action OnSelect = null;
        
        public void Select()
        {
            OnSelect?.Invoke();
        }
    }
}