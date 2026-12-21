using UnityEngine;
using System;
using System.Threading.Tasks;
using TMPro;
using UnityEngine.UI;

public class GameSettingsModalController : MonoBehaviour
{

    [Header("UI")]
    public RangeSliderController MusicVolumeController;
    public RangeSliderController SoundFxVolumeController;
    [HideInInspector] public Action onBeforeQuit = null;
    [HideInInspector] public Action onRestart = null;
    [HideInInspector] public Action onCloseDialog = null;
    public GameObject restartButton;
    public Button forfeitButton;
    
    private void Start()
    {
        MusicVolumeController.OnChange = ChangeMusicVolume;
        MusicVolumeController.SetValue(SoundManager.Instance.bgVolume);
        SoundFxVolumeController.OnChange = ChangeFxVolume;
        SoundFxVolumeController.SetValue(SoundManager.Instance.fxVolume);
    }

    public void ShowRestartButton()
    {
        restartButton.SetActive(true);
    }
    
    public void Resume()
    {
        onCloseDialog?.Invoke();
        ModalController.Instance.CloseModal();
    }

    public void Restart()
    {
        onRestart?.Invoke();
    }

    public async void Quit()
    {
        await Task.Run(() => onBeforeQuit?.Invoke());
    }

    private void ChangeMusicVolume(float value)
    {
        SoundManager.Instance.SetBGVolume(value);
    }

    private void ChangeFxVolume(float value)
    {
        SoundManager.Instance.SetFxVolume(value);
    }
}