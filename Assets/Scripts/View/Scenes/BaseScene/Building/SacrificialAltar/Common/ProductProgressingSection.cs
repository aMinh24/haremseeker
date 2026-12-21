using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System;

public class ProductProgressingSection : MonoBehaviour {
    public GameObject timer;
    public TextMeshProUGUI progressingText;
    public TextMeshProUGUI timeLeftText;
    public ProgressBar progressBar;
    public TextMeshProUGUI speedUpButton1Text;
    public TextMeshProUGUI speedUpButton2Text;
    public Button speedUpButton1;
    public Button speedUpButton2;
    public Action OnSpeedUp1;
    public Action OnSpeedUp2;
    public Action OnFinished = null;
    public DateTime? finishedAt = null;
    public DateTime? startedAt = null;
    private float secondLeft = 0;
    private float totalSecondLeft = 0;
    public bool IsCoutingDown = false;
    private void OnEnable() {
        // Prevent stopping counter-clockwise
        if (!IsCoutingDown) return;
        RunCountdown();
    }
    private void Update() {
        if (IsCoutingDown) {
             if (secondLeft > 0)
            {
                secondLeft -= Time.deltaTime;
                DisplayTime();
            }
            else
            {
                secondLeft = 0;
                IsCoutingDown = false;
                OnFinished?.Invoke();
            }
        }
    }
    public void SetTimer(DateTime startedAt, DateTime finishedAt) {
        // REset current timer
        if (IsCoutingDown) {
            IsCoutingDown = false;
        }
        this.startedAt = startedAt;
        this.finishedAt = finishedAt;
        
        if (finishedAt == null || startedAt == null) {
            timer.SetActive(false);
            progressBar.SetProgress(0);
            return;
        }
        progressBar.gameObject.SetActive(true);
        RunCountdown();
    }

    private void RunCountdown() {
        totalSecondLeft = (int)((finishedAt.Value - startedAt.Value).TotalSeconds);
        secondLeft = (int)((finishedAt.Value - Common.gameConfig.ServerTime).TotalSeconds);
        IsCoutingDown = true;
    }

    private void DisplayTime() {

        timeLeftText.text = TimeSpan.FromSeconds(secondLeft).ToString(@"hh\:mm\:ss");
        progressBar.SetProgress(Mathf.Clamp((totalSecondLeft - secondLeft) / totalSecondLeft, 0, 1));

    }
    public void SpeedUp1() {
        OnSpeedUp1?.Invoke();
    }
    public void SpeedUp2() {
        OnSpeedUp2?.Invoke();
    }

}