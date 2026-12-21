using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NaughtyAttributes;
using TMPro;
using UnityEngine;

public class CountdownTimer : MonoBehaviour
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
        
        public TextMeshProUGUI _timer;
        [SerializeField] private TimeFormatType _formatType = TimeFormatType.format2;
        [SerializeField, ReadOnly] public bool IsCoutingDown = false;
        
        public event Action T_OnTimeOut = null; 
        private float _secondLeft = 0;
        private float _totalSecondLeft = 0;
        private DateTime? _finishedAt = null;
        private bool _shouldRefresh = false;

        [Button]
        private void TimeOut()
        {
                _secondLeft = 0;
                IsCoutingDown = false;
                _shouldRefresh = true;
            
                // Refresh, callback...
                T_OnTimeOut?.Invoke();
                _shouldRefresh = false;
        }

        private void Awake()
        {
                if (_timer == null) _timer = GetComponentInChildren<TextMeshProUGUI>();
        }

        private void Update()
        {
                if (!IsCoutingDown) return;
                // Logger.Info("CountdownTimer -> _secondLeft", _secondLeft.ToString());
                // Logger.Info("CountdownTimer -> _shouldRefresh", _shouldRefresh.ToString());
        
                if (_secondLeft > 0)
                {
                        _secondLeft -= Time.deltaTime;
                        DisplayTime();
                }
                else if (!_shouldRefresh)
                {
                      TimeOut();
                }
        }
        
        public void Countdown(DateTime finishedAt)
        {
                _finishedAt = finishedAt;
                _secondLeft = (int)((_finishedAt.Value - DateTime.Now).TotalSeconds);
                IsCoutingDown = true;
        }

        public void Reset(bool shouldResetEvent = false)
        {
                IsCoutingDown = false;
                if (shouldResetEvent) T_OnTimeOut = null;
                _secondLeft = 0;
        }
        
        private void DisplayTime() {
                var timeSpan = TimeSpan.FromSeconds(_secondLeft);
                switch (_formatType)
                {
                        case TimeFormatType.format1:
                                _timer.text = timeSpan.ToString(
                                timeSpan.Days > 0 
                                ? @"dd\:hh\:mm"
                                : timeSpan.Hours > 0
                                ? @"hh\:mm\:ss"
                                : @"mm\:ss");
                                break;
                        case TimeFormatType.format2:
                                _timer.text = timeSpan.ToString(@"hh\hmm\mss\s");
                                break;
                        case TimeFormatType.format3:
                                // Trim the hh\h part whenever hour count < 1
                                _timer.text = timeSpan.ToString(
                                        timeSpan.Days > 0 
                                        ? @"dd\d\:hh\h\:mm\m"
                                        : timeSpan.Hours > 0 
                                        ? @"hh\h\:mm\m\:ss\s" 
                                        : @"mm\m\:ss\s");
                                break;
                                
                }
        }
}