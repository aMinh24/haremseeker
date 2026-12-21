using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ArenaJoinRandomMatchController : MonoBehaviour
{
    public ArenaSceneController arenaSceneController;
    public GameObject MatchMakingBtn;
    private Button _btn;
    private ButtonBehavior _btnBehavior;
    public GameObject Timer;
    public ArenaCancelMatchMakingButton cancelButton;
    private TextMeshProUGUI _timerText;
    private bool _isMatching = false;
    private bool _startTimer = false;
    private float _timerVal = 0f;
    public bool IsMatching => _isMatching;

    private void Awake()
    {
        Timer.SetActive(false);
        
        _btn = MatchMakingBtn.GetComponent<Button>();
        _btnBehavior = MatchMakingBtn.GetComponent<ButtonBehavior>();
        _timerText = Timer.GetComponent<TextMeshProUGUI>();
        arenaSceneController.OnUnitSelectionChange += HandleOnUnitSelectionChange;
    }

    // Update is called once per frame
    private void Update()
    {
        UpdateMatchMakingButton();
        UpdateMatchMakingTimer();
    }
    private void OnEnable() {
        arenaSceneController.RenderUnitSpines(); 
    }
    private void HandleOnUnitSelectionChange(List<string> unitIds)
    {
        if (!this.gameObject.activeSelf) return;
        arenaSceneController.RenderUnitSpines();
    }
    private void UpdateMatchMakingButton()
    {
        _btnBehavior.btnText.text = _isMatching ? LanguageKeys.ArenaFindChallengerBtn.Text() + "..." : LanguageKeys.ArenaFindChallengerBtn.Text();
    }
    public void StartMatchMaking()
    {
        
        if (_isMatching) return;
        
        _isMatching = true;
        _btn.interactable = false;
    
        StartMatchMakingTimer();
        cancelButton.RenderButtonStyle(_isMatching);
    }
    public void CancelMatchMaking()
    {

        _isMatching = false;
        _btn.interactable = true;
        StopMatchMakingTimer();
        cancelButton.RenderButtonStyle(_isMatching);
    }
    
    public void StartMatchMakingTimer()
    {
        Logger.Info("Start timer");
        Timer.SetActive(true);
        _startTimer = true;
    }
    
    public void StopMatchMakingTimer()
    {
        Logger.Info("Stop timer");
        Timer.SetActive(false);
        _startTimer = false;
        _timerVal = 0f;
    }

    public void UpdateMatchMakingTimer()
    {
        if (!_startTimer) return;
        
        _timerVal += 1 * Time.deltaTime;
        var minute = Mathf.FloorToInt(_timerVal / 60);
        var second = Mathf.FloorToInt(_timerVal % 60);

        _timerText.text = (minute < 10 ? "0" + minute : minute) + ":" + (second < 10 ? "0" + second : second);
    }
    
}
