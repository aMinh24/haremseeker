using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DetailInforRune2 : MonoBehaviour
{
    [SerializeField] private Image _iconRune;
    [SerializeField] private TMP_Text _textName;
    [SerializeField] private List<GameObject> _imgSkulls = new List<GameObject>();
    [SerializeField] private TMP_Text _textDecs;
    [SerializeField] private ContentFitterRefresh[] _contentRefresh;
    [SerializeField] private GameObject _prefabDescWithImg;
    [SerializeField] private GameObject _prefabDesc;
    [SerializeField] private Transform _listDesc;

    #region Render

    public void SetData(DataCard card)
    {
        if (_listDesc.childCount > 0)
        {
            for (int i = 0; i < _listDesc.childCount; i++)
            {
                Destroy(_listDesc.GetChild(i).gameObject);
            }
        }
        StartCoroutine(Common.loadSprite(card.PathIcon, loadedImage));
        _textName.text = card.NameRune;
        SetSkull(card.Star);
        _textDecs.text = card.Desc;
        if (card.Type == TypeRune.UnitShard)
        {
            List<UnitStatus> unitStatusList = new List<UnitStatus>(card._status);

            unitStatusList = unitStatusList.GroupBy(u => u.id)
                                           .Select(g => g.First())
                                           .ToList();

            foreach (var e in unitStatusList)
            {
                GameObject detail = Instantiate(_prefabDescWithImg, _listDesc);
                detail.SetActive(true);
                StartCoroutine(Common.RenderStatusFxIcon(e.id, detail.GetComponentInChildren<Image>()));
                detail.GetComponent<TextMeshProUGUI>().text = "<color=#E88931>" + e.LocaleDisplayData.name + "</color>: " + e.LocaleDisplayData.desc;
            }
            string Desc = card.DescRune;
            if(!string.IsNullOrEmpty(Desc)){
             GameObject detail = Instantiate(_prefabDesc, _listDesc);
             detail.GetComponent<TextMeshProUGUI>().text = Desc;
             detail.SetActive(true);
            }
        }
        else
        {
            GameObject detail = Instantiate(_prefabDesc, _listDesc);
            detail.SetActive(true);
            detail.GetComponent<TextMeshProUGUI>().text = card.DescRune;
        }
        foreach (var e in _contentRefresh)
        {
            e.RefreshContentFitters();
        }
    }



    private void SetSkull(int star)
    {
        ResetSkulls();
        for (int i = 0; i < star; i++)
        {
            _imgSkulls[i].SetActive(true);
        }
    }
    private void ResetSkulls()
    {
        foreach (var iconSkull in _imgSkulls)
        {
            iconSkull.SetActive(false);
        }
    }

    #endregion

    #region Support

    private void loadedImage(string image, string data, Sprite sprite)
    {
        _iconRune.sprite = sprite;
    }

    #endregion
}
