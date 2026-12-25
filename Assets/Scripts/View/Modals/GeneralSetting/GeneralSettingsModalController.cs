using UnityEngine;
using UnityEngine.Localization.Components;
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
    public DropdownSetting DisplayModeDropdownController;
    public DropdownSetting GraphicQualityDropdownController;
    public DropdownSetting FpsDropdownController;

    private bool _isSyncingDisplayDropdowns;

    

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
        ResolutionDropdownController.onSelectionChange = index =>
        {
            if (_isSyncingDisplayDropdowns) return;
            GameSettingsController.Instance.SetResolution(index);
        };

        EnsureDisplayModeDropdown(gameSettings);

        GameSettingsController.Instance.OnDisplaySettingsChanged += SyncDisplayDropdowns;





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

    private void OnDestroy()
    {
        if (GameSettingsController.Instance != null)
        {
            GameSettingsController.Instance.OnDisplaySettingsChanged -= SyncDisplayDropdowns;
        }
    }

    private void EnsureDisplayModeDropdown(GameSettings gameSettings)
    {
        if (!Common.IsRunningOnPC()) return;

        if (DisplayModeDropdownController == null && ResolutionDropdownController != null)
        {
            var resRow = ResolutionDropdownController.transform.parent;
            while (resRow != null && !resRow.name.StartsWith("SettingField", StringComparison.Ordinal))
            {
                resRow = resRow.parent;
            }

            if (resRow != null && resRow.parent != null)
            {
                var rowParent = resRow.parent;
                var existing = rowParent.Find("SettingField (displayMode)");
                GameObject displayRow;
                if (existing != null)
                {
                    displayRow = existing.gameObject;
                }
                else
                {
                    displayRow = Instantiate(resRow.gameObject, rowParent, false);
                    displayRow.name = "SettingField (displayMode)";
                    displayRow.transform.SetSiblingIndex(resRow.GetSiblingIndex() + 1);
                    RelayoutSettingFields(rowParent, resRow, displayRow.transform);
                }

                var localizedEvents = displayRow.GetComponentsInChildren<LocalizeStringEvent>(true);
                for (var i = 0; i < localizedEvents.Length; i++)
                {
                    Destroy(localizedEvents[i]);
                }

                DisplayModeDropdownController = displayRow.GetComponentInChildren<DropdownSetting>(true);
                if (DisplayModeDropdownController != null)
                {
                    DisplayModeDropdownController.onSelectionChange = null;
                    if (DisplayModeDropdownController.dropdownMenu != null)
                    {
                        DisplayModeDropdownController.dropdownMenu.SetActive(false);
                    }
                }

                var isVietnamese = string.Equals(gameSettings?.langCode, "vi", StringComparison.OrdinalIgnoreCase);
                var labelText = isVietnamese ? "Chế độ màn hình" : "Display Mode";
                var tmps = displayRow.GetComponentsInChildren<TMP_Text>(true);
                for (var i = 0; i < tmps.Length; i++)
                {
                    var tmp = tmps[i];
                    if (tmp == null) continue;
                    if (DisplayModeDropdownController != null &&
                        tmp.transform.IsChildOf(DisplayModeDropdownController.transform))
                    {
                        continue;
                    }
                    tmp.text = labelText;
                    break;
                }
            }
        }

        if (DisplayModeDropdownController == null) return;

        var vi = string.Equals(gameSettings?.langCode, "vi", StringComparison.OrdinalIgnoreCase);
        DisplayModeDropdownController.values = vi
            ? new List<string> { "Toàn màn hình", "Cửa sổ" }
            : new List<string> { "Fullscreen", "Windowed" };
        DisplayModeDropdownController.RenderDropdownItems();
        DisplayModeDropdownController.SelectOptionByIndex((gameSettings == null || gameSettings.isFullScreen) ? 0 : 1);
        DisplayModeDropdownController.onSelectionChange = index =>
        {
            if (_isSyncingDisplayDropdowns) return;
            GameSettingsController.Instance.SetDisplayMode(index);
        };
    }

    private static void RelayoutSettingFields(Transform rowParent, Transform resRow, Transform displayRow)
    {
        var rows = new List<RectTransform>();
        for (var i = 0; i < rowParent.childCount; i++)
        {
            var child = rowParent.GetChild(i);
            if (child == null || !child.gameObject.activeSelf || child == displayRow) continue;
            if (child.name.StartsWith("SettingField", StringComparison.Ordinal) && child is RectTransform rt)
            {
                rows.Add(rt);
            }
        }

        rows.Sort((a, b) => b.anchoredPosition.y.CompareTo(a.anchoredPosition.y));
        if (displayRow is RectTransform displayRt)
        {
            var insertIdx = rows.FindIndex(r => r == resRow);
            if (insertIdx >= 0)
            {
                rows.Insert(insertIdx + 1, displayRt);
            }
            else
            {
                rows.Add(displayRt);
            }
        }

        const float topEdge = -100f;
        const float spacing = 36f;
        var cursorY = topEdge;
        for (var i = 0; i < rows.Count; i++)
        {
            var rt = rows[i];
            var height = rt.sizeDelta.y > 0f ? rt.sizeDelta.y : 80f;
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, cursorY - height * 0.5f);
            cursorY -= height + spacing;
        }
    }

    private void SyncDisplayDropdowns()
    {
        if (_isSyncingDisplayDropdowns || GameSettingsController.Instance == null) return;
        var gameSettings = GameSettingsController.Instance.gameSettings;
        if (gameSettings == null) return;

        _isSyncingDisplayDropdowns = true;
        try
        {
            if (DisplayModeDropdownController != null)
            {
                DisplayModeDropdownController.SelectOptionByIndex(gameSettings.isFullScreen ? 0 : 1);
            }

            if (ResolutionDropdownController != null && Common.gameConfig?.AvailableResolution != null)
            {
                var resIndex = gameSettings.resolution > -1
                    ? gameSettings.resolution
                    : Common.gameConfig.AvailableResolution.Count - 1;
                ResolutionDropdownController.SelectOptionByIndex(resIndex);
            }
        }
        finally
        {
            _isSyncingDisplayDropdowns = false;
        }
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