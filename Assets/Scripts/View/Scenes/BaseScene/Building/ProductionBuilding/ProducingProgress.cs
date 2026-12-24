using System;
using System.Collections;
using System.Threading.Tasks;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class ProducingProgress : MonoBehaviour
{
    public TextMeshProUGUI timer;
    public ProgressBarController progressBarController;

    private TimeSpan _totalTime;
    private DateTime _endTime;
    public DateTime EndTime => _endTime;
    private TimeSpan TotalTime => _totalTime;

    private bool _startTimer;

    private RpcResourceOnTask _productTaskData;

    private bool _isCompleted;


    public RpcResourceOnTask productTaskData
    {
        get { return _productTaskData; }
        set
        {
            _productTaskData = value;

            if (value != null)
            {
                var startTime = DateTime.Parse(_productTaskData.StartTime);
                _endTime = DateTime.Parse(_productTaskData.EndTime);

                _totalTime = _endTime.Subtract(startTime);
                StartTimer();
            }
            else
            {
                TimeRemaining = TimeSpan.Zero;
            }
        }
    }

    public TimeSpan _timeRemaining;
    public TimeSpan TimeRemaining
    {
        get => _timeRemaining;
        set
        {
            _timeRemaining = value;
            var timeRemainingInSec = 0;
            if (value != TimeSpan.Zero)
            {
                timeRemainingInSec = Mathf.FloorToInt((float)value.TotalSeconds);
            }

            if (timeRemainingInSec < 0)
            {
                FinishProducing();
                return;
            }

            var remainingTimeText = BuildingController.Instance.GetTotalRemainingTime(timeRemainingInSec);
            timer.text = remainingTimeText;

            var progressRatio = 1 - timeRemainingInSec / (float)_totalTime.TotalSeconds;

            // prevent progressbar set to full at the begining of the process
            if (
                timeRemainingInSec > 1 &&
                _totalTime.TotalSeconds > 1 &&
                timeRemainingInSec == _totalTime.TotalSeconds
            )
            {
                progressRatio = 0f;
            }

            SetProgressBar(progressRatio);
        }
    }

    private void SetProgressBar(float progressRatio)
    {
        progressBarController.Reset();
        progressBarController.SetProgress(progressRatio);
    }

    public Action onComplete = null;
    private void Awake()
    {
        StartTimer();
    }

    private void StartTimer()
    {
        _startTimer = true;
        _isCompleted = false;
        StartCoroutine(IE_CheckTimer());
    }

    public void StopTimer()
    {
        _startTimer = false;
        _isCompleted = false;
    }

    public void ResetTimer()
    {
        _startTimer = false;
        _isCompleted = false;
        productTaskData = null;

        progressBarController.Reset();
    }

    private void FinishProducing()
    {
        if (!_startTimer) return;
        _startTimer = false;
        _isCompleted = true;

        if (onComplete != null)
        {
            StartCoroutine(OnProducingFinished());
        }
    }
    

    private IEnumerator OnProducingFinished()
    {
        yield return new WaitForSeconds(1f);
        yield return null;
    
        if (productTaskData.QuantityUsed - productTaskData.Quantity == 0)
        {
            yield return new WaitForSeconds(3f);
            progressBarController.Reset();
        }
    
        onComplete.Invoke();
    }

    private IEnumerator IE_CheckTimer()
    {
        while (true)
        {
            if (_isCompleted || !_startTimer) yield break;
            UpdateTimer();
            yield return new WaitForSeconds(1);
        }
    }

    private void UpdateTimer()
    {
        if (!_startTimer) return;
        TimeRemaining = _endTime.Subtract(Common.gameConfig.ServerTime);
    }
}
