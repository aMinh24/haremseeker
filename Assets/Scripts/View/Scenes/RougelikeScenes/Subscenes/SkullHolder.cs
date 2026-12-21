using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Rougelike.Subscenes
{
    public class SkullHolder : MonoBehaviour
    {
        [SerializeField] private Image _holder;
        [SerializeField] private Image _skull;

        public bool IsActive
        {
            set
            {
                _skull.gameObject.SetActive(value);
            }
        }

        private void Awake()
        {
            _holder ??= GetComponent<Image>();
            _skull.gameObject.SetActive(false);
        }
    }
}