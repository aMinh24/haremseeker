using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class SelectLanguage : MonoBehaviour
{
    [SerializeField] private Sprite _imgEn;
    [SerializeField] private Sprite _imgEs;
    [SerializeField] private Sprite _imgFr;
    [SerializeField] private Sprite _imgRu;
    [SerializeField] private Sprite _imgVi;
    [SerializeField] private Sprite _imgZh;

    [SerializeField] private Image _frameSelect;
    private Dictionary<string, Sprite> _languageSpriteDict = new();
    private void Start()
    {
        _languageSpriteDict = new Dictionary<string, Sprite>
        {
            { "en", _imgEn },
            { "es", _imgEs },
            { "fr", _imgFr },
            { "ru", _imgRu },
            { "vi", _imgVi },
            { "zh", _imgZh }
        };
        
        ChangeLanguage(GameSettingsController.Instance.gameSettings.langCode);
    }

    private void ChangeLanguage(string langCode)
    {
        GameSettingsController.Instance.SetLanguage(langCode);
        Logger.ValidInfo("HoaiNam", $"Set Language to {langCode}");
        if (_languageSpriteDict.TryGetValue(langCode, out var sprite))
        {
            _frameSelect.sprite = sprite;
        }
    }

    public void ChangeToNextLanguage()
    {
        var curLangCode = GameSettingsController.Instance.gameSettings.langCode;
        var langCodes = _languageSpriteDict.Keys.ToList();
        var curLangIndex = langCodes.IndexOf(curLangCode);

        if (curLangIndex < 0) return;
        
        var nextLang = curLangIndex == langCodes.Count - 1 ? langCodes[0] : langCodes[curLangIndex + 1];
        ChangeLanguage(nextLang);
    }
    
}
