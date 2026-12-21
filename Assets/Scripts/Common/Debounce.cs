using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Prevents a block of code from being called countless times, only the last invocation will be allowed
/// https://github.com/homy-game-studio/hgs-unity-call-limiter
/// </summary>
public class Debounce
{
    private Action _callback = null;

    private Coroutine _coroutine = null;

   
    public void Run(Action callback, float interval, MonoBehaviour mono)
    {
        _callback = callback;

        ResetTime(mono);

        _coroutine = mono.StartCoroutine(DebounceCorountine(interval));
    }

    private void ResetTime(MonoBehaviour mono)
    {
        if (_coroutine != null)
        {
            mono.StopCoroutine(_coroutine);
        }
    }

    private IEnumerator DebounceCorountine(float time)
    {
        yield return new WaitForSeconds(time);
        _callback?.Invoke();
    }
}



/// <summary>
/// Ensures that a block of code is only called every x seconds, otherwise the invocation will be ignored
/// </summary>
public class Throttle
{
    private float _targetTime = 0;
    private readonly float _delayInterval;

    public Throttle(float delayInterval)
    {
        _delayInterval = delayInterval;
    }
    
    public void Run(Action callback)
    {
        if (!(_targetTime <= Time.time)) return;
        _targetTime = Time.time + _delayInterval;
        callback?.Invoke();
    }
    
    public void Run(Action callback, float interval)
    {
        if (!(_targetTime <= Time.time)) return;
        _targetTime = Time.time + interval;
        callback?.Invoke();
    }

    public void ResetTimer()
    {
        _targetTime = 0;
    }
}