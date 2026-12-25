using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class JobController : MonoBehaviour
{
    public static JobController Instance
    {
        get;
        private set;
    }
    
    private readonly Dictionary<string, Coroutine> _runningJobByIds = new Dictionary<string, Coroutine>();
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Logger.Info("Init JobController");
        DontDestroyOnLoad(gameObject);
    }

    public void CleanUp()
    {
        foreach (var job in _runningJobByIds.Values)
        {
            if (job != null) StopCoroutine(job);
        }
        _runningJobByIds.Clear();
    }

    public void Register(string id, IEnumerator job)
    {
        var coroutine = StartCoroutine(job);
        _runningJobByIds.TryAdd(id, coroutine);
    }

    public void Unregister(string id)
    {
        if (!_runningJobByIds.TryGetValue(id, out var job)) return;
        if (job != null) StopCoroutine(job);
        _runningJobByIds.Remove(id);
    }
}