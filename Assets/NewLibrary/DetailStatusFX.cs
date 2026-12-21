using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DetailStatusFX : MonoBehaviour
{
    [SerializeField] private Image _icon;
    [SerializeField] private TextMeshProUGUI _name;
    [SerializeField] private TextMeshProUGUI _desc;


    public void SetUp(UnitStatus status)
    {
        StartCoroutine(Common.RenderStatusFxIcon(status.id, _icon));
        _name.text = status.LocaleDisplayData.name;
        _desc.text = status.LocaleDisplayData.desc;
        if(status.stackable){
        _desc.text += " <color=#BFA98A>(" +  LanguageKeys.Stackable.Text() + ")";
        }
    }
}
