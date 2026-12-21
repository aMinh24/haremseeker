using System;
using UnityEngine;
using UnityEngine.Events;

namespace Game.Rougelike.Modals
{
    public class DataLoader : MonoBehaviour
    {
        [SerializeField] private UnityEvent _onLoad;
        
        private void Start()
        {
            _onLoad?.Invoke();
        }
    }
}