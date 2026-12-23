using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using NaughtyAttributes;
using Spine;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;

public class GameFeature : MonoBehaviour
{
    public string Id;
    public Button button;

    [Header("Locker")]
    public GameObject Locker;
    private SkeletonAnimation _lockerSkeletonAnimation;
    
    [Header("Notifier")]
    public GameObject Notifier;
    [HideInInspector]
    public Canvas NotifierCanvas;

    public enum GameFeatureState
    {
        Locked,
        Unlocked
    }

    public Action<GameFeatureState> OnStateChange;
    
    private GameFeatureState _State;
    public GameFeatureState State
    {
        get
        {
            return _State;
        }

        set
        {
            _State = value;
            OnStateChange?.Invoke(value);
        }
    }
    
    [Button()]
    public void Unlock()
    {
        SetLocker(true, true);
    }
    
    [Button()]
    public void Lock()
    {
        SetLocker(false, true);
        if (Logger.EnableVerboseLogs) print("tutorial current mission " + Common.gameConfig.Tutorial.Data.CurrentMissionId);
    }

    
    public bool IsUnlocked()
    {
        return State.Equals(GameFeatureState.Unlocked);
    }
    
    private void Awake()
    {
        if (Locker != null)
        {
            Locker.TryGetComponent(out _lockerSkeletonAnimation);
        }
        
        if (Notifier!=null)
        {
            Notifier.gameObject.SetActive(false);
            Notifier.TryGetComponent(out NotifierCanvas);
        }
    }

    public void SetState(bool isUnlocked)
    {
        State = isUnlocked ? GameFeatureState.Unlocked : GameFeatureState.Locked;
    }
    
    public void SetLocker(bool isUnlocked, bool enableAnimation = false)
    {
        if (Logger.EnableVerboseLogs) print("set locker " +  Id + "enable animation " + enableAnimation);
        
        State = isUnlocked ? GameFeatureState.Unlocked : GameFeatureState.Locked;
        
        if (!enableAnimation)
        {
            button.interactable = isUnlocked;
            Locker.SetActive(!isUnlocked);
            return;
        }

        // Locker.SetActive(true);
        
        if (_lockerSkeletonAnimation != null)
        {
            button.interactable = false;
            _lockerSkeletonAnimation.AnimationState.SetAnimation(0, "idle", true);
        }

        if (!isUnlocked) return;
        
        
        if (_lockerSkeletonAnimation != null)
        {
            StartCoroutine(IE_SetLockerAnimation());
        }
        
    }

    private IEnumerator IE_SetLockerAnimation()
    {
        yield return new WaitForSeconds(0.15f);
        
        SoundManager.Instance.PlaySfx(SfxClips.UnLockChain);
        var track = _lockerSkeletonAnimation.AnimationState.SetAnimation(0, "break", false);
        button.targetGraphic.DOFade(1f, 0.25f)
            .OnComplete(() => { button.interactable = true; });
        
        // track.Complete += OnLockerAnimationCompleted;
    }

    private void OnLockerAnimationCompleted(TrackEntry trackEntry)
    {
        button.targetGraphic.DOFade(1f, 0.25f)
            .OnComplete(() => { button.interactable = true; });
    }

    public void SetNotifier(bool isActive)
    {
        if(Notifier != null)
        Notifier.SetActive(isActive);
    }
}
