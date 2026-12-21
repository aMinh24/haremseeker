using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DataCard
{
    public string ID;
    public TypeRune Type;
    public string NameRune;
    public string PathIcon;
    public string Desc;
    public int Star;
    public bool IsActive = false;
    public string DescRune => Common.GetRuneEffectDesc(ID);
    public List<UnitStatus> _status;
}

public class RuneListController2 : MonoBehaviour
{
    #region UI
    [SerializeField] private TMP_Text textCountRune;
    [SerializeField] private DropdownCustom _dropdownCustom;
    [SerializeField] private DetailInforRune2 _detailRuneInfor;
    [SerializeField] private TMP_Text textFilter;
    [SerializeField] private Slider sliderFilter;
    [SerializeField] private TMP_InputField inputSearch;
    [SerializeField] private GameObject SearchEmpty;

    [SerializeField] private RecycleScrollGrid _recycle;


    #endregion

    #region List
    private List<string> _idRuneFound = new List<string>(); //list id account have

    #endregion

    #region Data
    private RuneShardData _runesData;

    #endregion


    private void OnEnable()
    {
        _runesData = Common.RuneInfoData;
        _idRuneFound = GetIdsRuneFound();
        _recycle.Cells = new List<DataCard>();
        foreach (var units in _runesData.unitShards)
        {
            _recycle.Cells.Add(GetRuneClassByID(units.id));
        }
        foreach (var units in _runesData.terrainShards)
        {
            _recycle.Cells.Add(GetRuneClassByID(units.id));
        }



        inputSearch.onValueChanged.AddListener(value =>
        {

            _recycle.FilterByName(value);
            textCountRune.text = LanguageKeys.LibraryFound.Text(new string[] { _recycle.TotalFound + "/" + _recycle.Cells.Count });
            SearchEmpty.SetActive(_recycle.TotalFound == 0);
        });
        sliderFilter.onValueChanged.AddListener(value =>
        {

            _recycle.FilterByStar((int)value);
            textCountRune.text = LanguageKeys.LibraryFound.Text(new string[] { _recycle.TotalFound + "/" + _recycle.Cells.Count });
            SearchEmpty.SetActive(_recycle.TotalFound == 0);
        });
        // _dropdownCustom.selectedItem = new DropdownCustomItem(){ value = RuneSortOption.UnitRune};
        _dropdownCustom.onValueChange += value =>
        {
            switch (value.value)
            {
                case RuneSortOption.UnitRune:
                    {
                        textFilter.text = LanguageKeys.AbsortionRune.Text();
                        _recycle.FilterByType(TypeRune.UnitShard);
                        textCountRune.text = LanguageKeys.LibraryFound.Text(new string[] { _recycle.TotalFound + "/" + _recycle.Cells.Count });
                        break;
                    }
                case RuneSortOption.TerrainRune:
                    {
                        textFilter.text = LanguageKeys.CreationRune.Text();
                        _recycle.FilterByType(TypeRune.TerrainShard);
                        textCountRune.text = LanguageKeys.LibraryFound.Text(new string[] { _recycle.TotalFound + "/" + _recycle.Cells.Count });
                        break;
                    }
            }
            SearchEmpty.SetActive(_recycle.TotalFound == 0);
        };
        _recycle.OnCellButtonClicked += HandleCellButtonClicked;
        _recycle.StartInit();
        textCountRune.text = LanguageKeys.LibraryFound.Text(new string[] { _recycle.TotalFound + "/" + _recycle.Cells.Count });
    }
    private void OnDisable()
    {
        inputSearch.onValueChanged.RemoveAllListeners();
        _dropdownCustom.onValueChange = null;
        sliderFilter.onValueChanged.RemoveAllListeners();


        _dropdownCustom.SelectOptionByIndex(0);
        sliderFilter.value = 0;
        inputSearch.text = null;

        if (SearchEmpty.activeSelf)
        {
            SearchEmpty.SetActive(false);
        }
        _recycle.OnCellButtonClicked -= HandleCellButtonClicked;
        _recycle.Reset();
    }
    private void HandleCellButtonClicked(RuneInformation2 cellData)
    {
        _detailRuneInfor.SetData(cellData.dataCard);
    }


    #region Support
    private DataCard GetRuneClassByID(string idRune)
    {
        TypeRune typeRune = Common.GetTypeRune(idRune);
        switch (typeRune)
        {
            case TypeRune.UnitShard:
            {
                UnitShard unitShard = _runesData.unitShards.First(x => x.id == idRune);
                DataCard card = new DataCard()
                {
                    ID = unitShard.id,
                    Type = typeRune,
                    NameRune = unitShard.LocaleDisplayData.name,
                    PathIcon = unitShard.icon,
                    Star = unitShard.star,
                    IsActive = _idRuneFound.Contains(idRune),
                    Desc = unitShard.LocaleDisplayData.desc,
                    _status = unitShard.statusDetails
                };
                return card;
            }
            case TypeRune.TerrainShard:
            {
                TerrainShard terrainShard = _runesData.terrainShards.First(x => x.id == idRune);
                DataCard card = new DataCard()
                {
                    ID = terrainShard.id,
                    Type = typeRune,
                    NameRune = terrainShard.LocaleDisplayData.name,
                    PathIcon = terrainShard.icon,
                    Star = terrainShard.star,
                    IsActive = _idRuneFound.Contains(idRune),
                    Desc = terrainShard.LocaleDisplayData.desc,            
                    _status = terrainShard.statusDetails
                };
                return card;
            }
            default:
                return null;
        }
    }

    private List<string> GetIdsRuneFound()
    {
        List<CardConfig> _listCardConfig = Common.gameConfig.AccountCards;

        var id_unit = _listCardConfig
            .Select(card => card.cardInfo.unitShard.id)
            .Distinct()
            .ToList();
        var id_terrain = _listCardConfig
            .Select(card => card.cardInfo.terrainShard.id)
            .Distinct()
            .ToList();


        List<string> listRuneFound = new List<string>();

        listRuneFound.AddRange(id_unit);
        listRuneFound.AddRange(id_terrain);
        return listRuneFound;
    }

    public void CloseModal()
    { ModalController.Instance.CloseModal(); }
    #endregion
}
