using UnityEngine;
using System.Collections.Generic;
using System;
using System.Linq;
using TMPro;

public class GeneralSettingsModalController : MonoBehaviour
{
    [Header("UI")]
    public RangeSliderController MusicVolumeController;
    public RangeSliderController SoundFxVolumeController;


    public DropdownSetting LangDropdownController;
    public DropdownSetting ResolutionDropdownController;
    public DropdownSetting GraphicQualityDropdownController;
    public DropdownSetting FpsDropdownController;



    

    private List<string> langs = new() { "English", "Tiếng Việt" , "Français", "Español", "Русский", "中国人"};
    private List<string> langCodes = new() { "en", "vi", "fr", "es", "ru", "zh"};

  
    private void Start()
    {
        var gameSettings = GameSettingsController.Instance.gameSettings;
        MusicVolumeController.OnChange = ChangeMusicVolume;
        MusicVolumeController.SetValue(SoundManager.Instance.bgVolume);

        SoundFxVolumeController.OnChange = ChangeFxVolume;
        SoundFxVolumeController.SetValue(SoundManager.Instance.fxVolume);
        








        LangDropdownController.values = langs;
        LangDropdownController.RenderDropdownItems();
        LangDropdownController.SelectOptionByIndex(langCodes.IndexOf(gameSettings.langCode));
        LangDropdownController.onSelectionChange = ChangeLanguage;








        ResolutionDropdownController.values = GetResolutionInText();
        ResolutionDropdownController.RenderDropdownItems();
        ResolutionDropdownController.SelectOptionByIndex(gameSettings.resolution > -1
            ? gameSettings.resolution
            : Common.gameConfig.AvailableResolution.Count - 1);
        ResolutionDropdownController.onSelectionChange = GameSettingsController.Instance.SetResolution;





        FpsDropdownController.values = GetFpsInText();
        FpsDropdownController.RenderDropdownItems();
        FpsDropdownController.SelectOptionByIndex(gameSettings.fps > -1
            ? gameSettings.fps
            : Common.gameConfig.AvailableFps.Count - 1);
        FpsDropdownController.onSelectionChange = GameSettingsController.Instance.SetFps;


        GraphicQualityDropdownController.values = GetGraphicQualityInText();
        GraphicQualityDropdownController.RenderDropdownItems();
        GraphicQualityDropdownController.SelectOptionByIndex((int)gameSettings.graphicQuality);
        GraphicQualityDropdownController.onSelectionChange = GameSettingsController.Instance.SetGraphicQuality;


        // LangSelectorController.IsDisabled = true;
    }
    public List<string> GetGraphicQualityInText()
    {
        return new List<string>(){LanguageKeys.QualityNormal.Text(), LanguageKeys.QualityBest.Text()};
    }

    public List<string> GetFpsInText()
    {
        List<string> rs = new List<string>();
        foreach (var item in Common.gameConfig.AvailableFps)
        {
            rs.Add(item.ToString());
        }
        return rs;
    }
    public List<string> GetResolutionInText()
    {
        List<string> rs = new List<string>();
        foreach (var item in Common.gameConfig.AvailableResolution)
        {
            rs.Add($"{item[0]}x{item[1]}");
        }
        return rs;
    }

    private void ChangeMusicVolume(float value)
    {
        SoundManager.Instance.SetBGVolume(value);
    }

    private void ChangeFxVolume(float value)
    {
        SoundManager.Instance.SetFxVolume(value);
    }

    private void ChangeLanguage(int index)
    {
        Logger.Info("ChangeLanguage", $"Changing current language to {langs[index]} ({index})");
        var langCode = langCodes[index];
        GameSettingsController.Instance.SetLanguage(langCode,saveToServer:true);
        Common.LoadScene(GameScenes.BaseScene);
    }
    public void Quit()
    {
        // Tracker.TrackActionEvent("Application Closed");
        QuitController.Instance.QuitGame(true);
    }
  
}