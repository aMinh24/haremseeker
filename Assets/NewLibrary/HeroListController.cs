using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;



public class HeroListController : MonoBehaviour
{
    [SerializeField] private Transform[] _lists;
    [SerializeField] private Sprite[] _backgrounds;
    [SerializeField] private GameObject _cardPrefab;
    [SerializeField] private ScrollRect _scroll;
    [SerializeField] private DetailInfoUnit _detail;
    [SerializeField] private Sprite[] _elementSprites;

    private List<string> _idRuneFound = new List<string>(); //list id account have

    private UnitInfoData _unitData;
    public Transform _lastSelected;
    private Vector3 _selectedScale = new Vector3(1.06f, 1.06f, 1.06f);
    private Vector3 _noneSelectedScale = Vector3.one;
    private void OnEnable()
    {
        if (_idRuneFound.Count == 0)
        {
            _idRuneFound = GetIdsRuneFound();
        }
        _unitData = Common.unitInfoData;
        for (int i = 0; i < _unitData.unit.Length; i++)
        {
            int currentindex = i;
            int type = (int)_unitData.unit[i].element;
            GameObject hero = Instantiate(_cardPrefab, _lists[type]);
            hero.SetActive(true);
            HeroInformation info = hero.GetComponent<HeroInformation>();
            info.SetUp(_unitData.unit[i].id, _unitData.unit[i].LocaleDisplayData.name, _backgrounds[type], _idRuneFound.Contains(_unitData.unit[i].id));
            info.OnSelect += () =>
            {
                if(_lastSelected == hero.transform) return;
                if (_lastSelected != null)
                {
                    ScaleDown(_lastSelected);
                }
                _lastSelected = info.gameObject.transform;
                ScaleUp(_lastSelected);
                _detail.SetUp(_unitData.unit[currentindex], _elementSprites[type]);
            };
        }
        Transform firstItem = _lists[(int)ElementType.Fire].GetChild(0);
        firstItem.GetComponent<HeroInformation>().OnClick();
    }
    public void ScaleUp(Transform target)
    {
        if (target.localScale == _selectedScale) return;

        target.DOScale(_selectedScale, 0.2f).SetEase(Ease.Flash);
    }
    public void ScaleDown(Transform target)
    {
        if (target.localScale == _noneSelectedScale) return;

        target.DOScale(_noneSelectedScale, 0.2f).SetEase(Ease.Flash);
    }
    private List<string> GetIdsRuneFound()
    {
        List<UnitConfig> _listCardConfig = Common.gameConfig.AccountUnits;
        return _listCardConfig
            .Select(card => card.unitInfo.id)
            .Distinct()
            .ToList();
    }

    private void OnDisable()
    {
        _lastSelected.localScale = _noneSelectedScale;
        for (int i = 1; i < _lists.Length; i++)
        {
            for (int j = 0; j < _lists[i].childCount; j++)
            {
                Destroy(_lists[i].GetChild(j).gameObject);
            }
        }
        _scroll.verticalNormalizedPosition = 1;
    }

}