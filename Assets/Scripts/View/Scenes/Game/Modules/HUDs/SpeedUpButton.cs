using System;
using System.Collections.Generic;
using System.Linq;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Game
{
    public class SpeedUpButton : MonoBehaviour
    {
        [SerializeField] private TMP_Text textSpeed;

        [Header("[DEBUG]")] [SerializeField, ReadOnly]
        private int _maxSpeed = 2;

        [SerializeField, ReadOnly] private int _speed = 1;

        public int Speed
        {
            get => _speed;
            set
            {
                _speed = value;
                textSpeed.text = "X" + value;
            }
        }

        public UnityEvent<float> OnChange = null;
        

        [Button]
        public void Toggle()
        {
            if (Speed + 1 > _maxSpeed) Speed = 0;
            Speed = Math.Clamp(Speed + 1, 1, 2);
            OnChange?.Invoke(_speed * 1f);
        }
    }
}