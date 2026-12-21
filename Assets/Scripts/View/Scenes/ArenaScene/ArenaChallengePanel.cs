using System;
using System.Collections;
using TMPro;
using UnityEngine;

public class ArenaChallengePanel : MonoBehaviour
{
    [Header("Players")]
    public ChallengerInfo player1;
    public ChallengerInfo player2;

    [Header("UI")]
    public GameObject cancelBtn;
    public TextMeshProUGUI title; 
    public CountDownTimer timer;

    public Action AfterCancel = null;
    public Action AfterTimeout = null;
    public Action OnStartBattle = null;
    public GameObject Loader;

    private Coroutine _currentTimerCoroutine;

    private void Awake()
    {
        ResetPanel();
    }

    public  void ResetPanel() {
        player1.gameObject.SetActive(true);
        player2.gameObject.SetActive(false);
    }

    public void Ready()
    {
        cancelBtn.SetActive(false);
        timer.Complete();
        title.text = "Ready for battle!";

        if (OnStartBattle != null)
        {
            OnStartBattle();
        }
    }

    public void LoadPlayer1()
    {
        player1.RenderInfo(
            ArenaController.IsInCustomMatch 
                ? Common.gameConfig.Arena.CurrentCustomMatch.Host
                : Common.gameConfig.Arena.CurrentRandomMatch.Me);
    }

    public void LoadPlayer2(bool isActive = false)
    {
        if (!player2.gameObject.activeSelf)
        {
            player2.gameObject.SetActive(true);
        }
        player2.RenderInfo( ArenaController.IsInCustomMatch 
            ? Common.gameConfig.Arena.CurrentCustomMatch.Joiner
            : Common.gameConfig.Arena.CurrentRandomMatch.Opponent);
    }


    public void WaitForPlayer2(
        Action onTimeout, 
        Action onCancel, 
        Action onCancelled, 
        bool withTimeout = true)
    {
        AfterCancel = onCancel;
        title.text = "Waiting for opponent";
        StartCoroutine(WaitForAcceptance(() =>
        {
            // Clean up previous timer
            if (_currentTimerCoroutine!=null) {
                StopCoroutine(_currentTimerCoroutine);
            }

            if (Common.gameConfig.Arena.HasChallengeAccepted) {PrepareBattle(); return;}
            onCancelled?.Invoke();
        }));
        if (withTimeout) {
            _currentTimerCoroutine = StartCoroutine(timer.CountDown(10, () => {
                Debug.LogWarning("Request timeout");
                if (onTimeout != null) {
                    onTimeout.Invoke();
                }
            }));
        }else {
            timer.Complete();
        }
    }

    private IEnumerator WaitForAcceptance(Action cb)
    {
        yield return new WaitUntil(() => Common.gameConfig.Arena.HasChallengeResolved);
        Debug.Log("Challenge resolved");
        cb();
    }

    public void CancelRequest() {
        StopCoroutine(_currentTimerCoroutine);
        AfterCancel?.Invoke();
    }
    public async void PrepareBattle() {
        Loader.SetActive(true);
        await Common.gameConfig.Arena.InitBattle(false);
        Loader.SetActive(false);
        
        gameObject.SetActive(true);
        LoadPlayer1();
        LoadPlayer2();
        Ready();
    }
}