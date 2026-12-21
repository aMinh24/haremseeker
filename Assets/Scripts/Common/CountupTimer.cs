using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

public class CountupTimer : MonoBehaviour
{
        public enum TimeFormatType
        {
                [InspectorName("Ex: 11:50")]
                format1,
                [InspectorName("Ex: 11m50s")]
                format2,
                [InspectorName("Ex: 11m:50s")]
                format3
        }

        [Header("Display configuration")]
        [SerializeField] private bool _shouldDisplayDays = false;
        [FormerlySerializedAs("_shouldDisplayHour")] [SerializeField] private bool _shouldDisplayHours = false;
        [SerializeField] private bool _shouldDisplayMinutes = true;
        
        public TextMeshProUGUI _timer;
        [SerializeField] private TimeFormatType _formatType = TimeFormatType.format1;
        [SerializeField, ReadOnly] public bool IsCouting = false;
        [FormerlySerializedAs("_timerVal")] [SerializeField, ReadOnly] private float _countedSeconds = 0f;


        private void Awake()
        {
                if (_timer == null) _timer = GetComponentInChildren<TextMeshProUGUI>();
        }

        private void Update()
        {
                if (!IsCouting) return;
                _countedSeconds += 1 * Time.deltaTime;
                DisplayTime();
        }

        public void Reset()
        {
                _countedSeconds = 0;
                DisplayTime();
        }

        public void Restart()
        {
                Reset();
                IsCouting = true;
        }
        
        private void DisplayTime() {
                var timeSpan = TimeSpan.FromSeconds(_countedSeconds);
                switch (_formatType)
                {
                        case TimeFormatType.format1:
                                _timer.text = timeSpan.ToString(
                                timeSpan.Days > 0 && _shouldDisplayDays
                                ? @"dd\:hh\:mm"
                                : timeSpan.Hours > 0 && _shouldDisplayHours
                                ? @"hh\:mm\:ss"
                                : @"mm\:ss");
                                break;
                        case TimeFormatType.format2:
                                _timer.text = timeSpan.ToString(@"hh\hmm\mss\s");
                                break;
                        case TimeFormatType.format3:
                                // Trim the hh\h part whenever hour count < 1
                                _timer.text = timeSpan.ToString(
                                        timeSpan.Days > 0 && _shouldDisplayDays
                                        ? @"dd\d\:hh\h\:mm\m"
                                        : timeSpan.Hours > 0 && _shouldDisplayHours
                                        ? @"hh\h\:mm\m\:ss\s" 
                                        : @"mm\m\:ss\s");
                                break;
                                
                }
        }
}