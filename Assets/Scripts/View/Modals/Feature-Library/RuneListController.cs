using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum TypeRune
{
    UnitShard,
    TerrainShard
}
public class RuneListController : MonoBehaviour
{
    #region UI
    [SerializeField] private TMP_Text textCountRune;
    [SerializeField] private DropdownCustom _dropdownCustom;
    [SerializeField] RuneInformation _prefabRune;
    [SerializeField] private Transform _parentRune;
    [SerializeField] private DetailInforRune _detailRuneInfor;
    [SerializeField] private TMP_Text textFilter;
    [SerializeField] private Slider sliderFilter;
    [SerializeField] private TMP_InputField inputSearch;
    [SerializeField] private GameObject SearchEmpty;
    #endregion

    #region List
    [SerializeField] private List<Sprite> _spriteBackGrounds = new List<Sprite>();//o unit, 1 terrain
    private List<RuneInformation> _runeInformations = new List<RuneInformation>(); //all card in game
    private List<string> _idRuneFound = new List<string>(); //list id account have
    private List<RuneInformation> _runeCurrent = new List<RuneInformation>();
  
    #endregion

    #region Data
    private RuneShardData _runesData;

    #endregion
  
   
 

    private IEnumerator Start()
    {
        _runesData=Common.RuneInfoData;
        _prefabRune.gameObject.SetActive(false);
        _idRuneFound=GetIdsRuneFound();
        foreach (var units in _runesData.unitShards)
        {
            RenderRune(units.id);
        }
        foreach (var terrain in _runesData.terrainShards)
        {
            RenderRune(terrain.id);
        }
    
        _runeInformations.First().OnSelect?.Invoke();
        _runeCurrent = _runeInformations;
      
        textCountRune.text = $"{_idRuneFound.Count}/{_runeInformations.Count}";

        yield return new WaitForSeconds(0.3f);
        _dropdownCustom.onValueChange += FilterCard;
        sliderFilter.onValueChanged.AddListener(FilterBySlider);
        inputSearch.onValueChanged.AddListener(FilterRuneByName);
    }
    public void FilterRuneByName(string searchTerm)
    {
        // Hide all rune information cards initially
        foreach (var card in _runeCurrent)
        {
            card.gameObject.SetActive(false);
        }

        // Find matching runes
        var matchingRunes = _runeCurrent.Where(rune => rune.dataCard.nameRune.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)).ToList();
        SearchEmpty.SetActive(matchingRunes.Count == 0);
        // Show matching runes
        foreach (var rune in matchingRunes)
        {
            rune.gameObject.SetActive(true);
        }
    }
    private void FilterBySlider(float value)
    {
        if (value == 0)
        {
            _runeCurrent = _runeInformations;
            foreach (var card in _runeCurrent)
            {
                card.gameObject.SetActive(true);
            }

            return;
        }
        foreach (var card in _runeCurrent)
        {
          
            card.gameObject.SetActive(card.dataCard.start == value);
        }

        inputSearch.text = "";
    }
    private void FilterCard(DropdownCustomItem valueSelect)
    {
        // Hide all rune information cards initially
        sliderFilter.value = 0;
        _runeCurrent = _runeInformations.ToList();
        foreach (var card in _runeCurrent)
        {
            card.gameObject.SetActive(false);
        }
        // Determine which shards to render based on the selected value
        List<RuneInformation> idsToRender = new List<RuneInformation>();

         if (valueSelect.value==RuneSortOption.UnitRune)
        {
            textFilter.text = LanguageKeys.AbsortionRune.Text();
            foreach (var card in _runeCurrent)
            {
                if (card.dataCard.typeRune==TypeRune.UnitShard)
                {
                    idsToRender.Add(card);
                }
            }
        }
        else if (valueSelect.value==RuneSortOption.TerrainRune)
        {
            textFilter.text = LanguageKeys.CreationRune.Text();
            foreach (var card in _runeCurrent)
            {
              
                if (card.dataCard.typeRune==TypeRune.TerrainShard)
                {
                    idsToRender.Add(card);
                }
            }
        }

     
        _runeCurrent.Clear();
        _runeCurrent.AddRange(idsToRender); 
        // Render the selected runes
        foreach (var card in _runeCurrent)
        {
            card.gameObject.SetActive(true);
        }
        inputSearch.text = "";
    }
    #region Render UI

    private void RenderRune(string idRune)
    {
        //render a rune by id
        TypeRune typeRune =Common.GetTypeRune(idRune);
        if (typeRune == TypeRune.UnitShard)
        {
            //input : name, Pathicon,background, start
            UnitShard unitShard = _runesData.unitShards.Where(x => x.id ==idRune).First();
          //  Debug.Log("anh Tung 20cm:"+unitShard.LocaleDisplayData.name+"/"+unitShard.LocaleDisplayData.desc);
            SetDataRune(unitShard.id,unitShard.LocaleDisplayData.name, unitShard.icon, _spriteBackGrounds[0], unitShard.star,unitShard.LocaleDisplayData.desc,unitShard.statusDetails);
         
        }
        else if (typeRune == TypeRune.TerrainShard)
        {
            TerrainShard terrainShard = _runesData.terrainShards.Where(x => x.id ==idRune).First();
            SetDataRune(terrainShard.id,terrainShard.LocaleDisplayData.name, terrainShard.icon, _spriteBackGrounds[1], terrainShard.star,terrainShard.LocaleDisplayData.desc,terrainShard.statusDetails);
        }
    }
    private void RenderRunesFillByFound(){
        //compare between rune of user and all runes in json
    }
    

    #endregion

    #region Event

    

    #endregion

    #region Support

    private List<string> GetIdsRuneFound()
    {
        List<CardConfig> _listCardConfig= Common.gameConfig.AccountCards;

        var id_unit = _listCardConfig
            .Select(card => card.cardInfo.unitShard.id)
            .Distinct()
            .ToList();
        var id_terrain = _listCardConfig
            .Select(card => card.cardInfo.terrainShard.id)
            .Distinct()
            .ToList();
       
   
        List<string> listRuneFound=new List<string>();
        
        listRuneFound.AddRange(id_unit);
        listRuneFound.AddRange(id_terrain);
        return listRuneFound;
    }
    

    private RuneInformation SetDataRune(string idRune,string nameRune, string pathIcon, Sprite backGround, int start,string decsFormat,List<UnitStatus> statusDetails)
    {
        // Instantiate RuneInformation from prefab and set it active
        RuneInformation dataRune = Instantiate(_prefabRune, _parentRune);
        dataRune.gameObject.SetActive(true);

        // Check if the rune id is found and set data accordingly
        bool isFound = _idRuneFound.Contains(idRune);
        dataRune.SetData(nameRune, pathIcon, backGround, start, isFound);

        // Subscribe to the OnSelect event to show rune details
        dataRune.OnSelect += () => ShowDetailRune(idRune,nameRune, pathIcon, start, decsFormat,statusDetails);

        // Add the created RuneInformation to the list
        dataRune.dataCard = new Data(idRune,start,nameRune);
        _runeInformations.Add(dataRune);

        return dataRune;
    }

    private void ShowDetailRune(string idRune,string nameRune, string pathIcon, int start,string decsFormat,List<UnitStatus> statusDetails)
    {
        Debug.Log("Show detail rune");
        foreach (var rune in _runeCurrent)
        {
            rune.ResetButton();
        }
        _detailRuneInfor.SetData(idRune,nameRune,pathIcon,start,decsFormat,statusDetails);
    }

    public void CloseModal()
    {ModalController.Instance.CloseModal();}
    #endregion
}
