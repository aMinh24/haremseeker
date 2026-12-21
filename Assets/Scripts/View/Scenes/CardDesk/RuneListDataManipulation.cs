using System;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UI;
using Button = UnityEngine.UI.Button;
using Slider = UnityEngine.UI.Slider;

public enum RuneSortOption
{
    NewestFirst,
    HighestFirst,
    LowestFirst,
    UnitRune,
    TerrainRune
}

public class DataManipulation
{
    public string Search;
    public int Sort;
    public RuneFilter Filter;

    public DataManipulation(string search, int sort, RuneFilter filter)
    {
        Search = search;
        Sort = sort;
        Filter = filter;
    }
}

public class RuneFilter
{
    public int UnitShard;
    public int TerrainShard;

    public RuneFilter(int unitShard, int terrainShard)
    {
        UnitShard = unitShard;
        TerrainShard = terrainShard;
    }
}

public class RuneListDataManipulation : MonoBehaviour
{
    [Header("Input")]
    
    public DropdownCustom dropdownCustom;

    public Slider uShardSlider;
    public Slider tShardSlider;

    public TMP_InputField inputField;

    [Header("UI")] 
    
    public TextMeshProUGUI buttonText;
    public Button clearInputBtn;
    
    [Header("Event")]
    // public Action<RuneSortOption> onValueChange;
    public Action onValueChange;

    [Header("Data")]
    private readonly Debounce _debounce = new Debounce();
    
    public DataManipulation DataManipulation;

    [Header("CardDesk")] 
    public CardDesk cardDesk;
    
    public void Awake()
    {
        // TryGetComponent(out dropdownCustom);
        DataManipulation = new DataManipulation("",-1,new RuneFilter(0,0));
        
        clearInputBtn.onClick.AddListener(() =>
        {
            inputField.text = "";
        });
        
        // input event
        dropdownCustom.onValueChange = (item) =>
        {
            DataManipulation.Sort = (int)item.value;

            onValueChange?.Invoke();

            string langTitle;
            switch ((RuneSortOption)item.value)
            {
                case RuneSortOption.NewestFirst:
                    langTitle = LanguageKeys.SortNewesFirst.Text();
                    break;
                case RuneSortOption.HighestFirst:
                    langTitle = LanguageKeys.SortHightestFirst.Text();
                    break;
                case RuneSortOption.LowestFirst:
                    langTitle = LanguageKeys.SortLowerFirst.Text();
                    break;
                default:
                    langTitle = "Unknown Option";
                    break;
            }
            RenderUI(langTitle);
        };
        
        uShardSlider.onValueChanged.AddListener((value) =>
        {
            DataManipulation.Filter.UnitShard = (int)Math.Round(value);
            var uShardText = DataManipulation.Filter.UnitShard == 0 ? "?" : DataManipulation.Filter.UnitShard.ToString();
            var tShardText = DataManipulation.Filter.TerrainShard == 0 ? "?" : DataManipulation.Filter.TerrainShard.ToString();
            
            onValueChange?.Invoke();
              if(uShardText == tShardText && tShardText == "?")
            {
                string langTitle;
                  switch ((RuneSortOption)dropdownCustom.selectedItem.value)
            {
                case RuneSortOption.NewestFirst:
                    langTitle = LanguageKeys.SortNewesFirst.Text();
                    break;
                case RuneSortOption.HighestFirst:
                    langTitle = LanguageKeys.SortHightestFirst.Text();
                    break;
                case RuneSortOption.LowestFirst:
                    langTitle = LanguageKeys.SortLowerFirst.Text();
                    break;
                default:
                    langTitle = "Unknown Option";
                    break;
            }
            RenderUI(langTitle);
            } else{
            RenderUI(LanguageKeys.Skull.Text() + $": {uShardText} - {tShardText}");
            }
        });
        
        tShardSlider.onValueChanged.AddListener((value) =>
        {
            DataManipulation.Filter.TerrainShard  = (int)Math.Round(value);
            var uShardText = DataManipulation.Filter.UnitShard == 0 ? "?" : DataManipulation.Filter.UnitShard.ToString();
            var tShardText = DataManipulation.Filter.TerrainShard == 0 ? "?" : DataManipulation.Filter.TerrainShard.ToString();
            
            onValueChange?.Invoke();
            if(uShardText == tShardText && tShardText == "?")
            {
                string langTitle;
                  switch ((RuneSortOption)dropdownCustom.selectedItem.value)
            {
                case RuneSortOption.NewestFirst:
                    langTitle = LanguageKeys.SortNewesFirst.Text();
                    break;
                case RuneSortOption.HighestFirst:
                    langTitle = LanguageKeys.SortHightestFirst.Text();
                    break;
                case RuneSortOption.LowestFirst:
                    langTitle = LanguageKeys.SortLowerFirst.Text();
                    break;
                default:
                    langTitle = "Unknown Option";
                    break;
            }
            RenderUI(langTitle);
            } else{
            RenderUI(LanguageKeys.Skull.Text() + $": {uShardText} - {tShardText}");
            }
        });
        
        inputField.onValueChanged.AddListener((value) =>
        {
            DataManipulation.Search = value;

            _debounce.Run(
                () =>
                {
                    onValueChange?.Invoke();
                },
                0.25f,
                this
            );
            
            clearInputBtn.gameObject.SetActive(!string.IsNullOrEmpty(value));
        });
        
        // init
        // Reset();
    }

    private void RenderUI(string text)
    {
        buttonText.text = text;
    }

    public List<DraggableItem> ConvertData(List<DraggableItem> orgList)
    {
        // filter 
        var terrainShardFilterValue = DataManipulation.Filter.TerrainShard;
        var unitShardFilterValue = DataManipulation.Filter.UnitShard;

        orgList = orgList.FindAll((item) =>
        {
            return (
                (unitShardFilterValue == 0
                    ? item.cardConfig.cardInfo.unitShard.star > 0
                    : item.cardConfig.cardInfo.unitShard.star == unitShardFilterValue)
                &&
                (terrainShardFilterValue == 0
                    ? item.cardConfig.cardInfo.terrainShard.star > 0
                    : item.cardConfig.cardInfo.terrainShard.star == terrainShardFilterValue)
            );
        });
        
        // foreach (var item in orgList)
        // {
        //     Logger.Info("item ", $"U: {item.cardConfig.cardInfo.unitShard.star} || T: {item.cardConfig.cardInfo.terrainShard.star}");
        // }
        
        // search
        var searchValue = DataManipulation.Search;
        orgList = orgList.FindAll((item) =>
        {
            return(
                IsExistInString(item.cardConfig.cardInfo.terrainShard.LocaleDisplayData.name, searchValue) ||
                IsExistInString(item.cardConfig.cardInfo.unitShard.LocaleDisplayData.name, searchValue)
            );
        });
        // sort
        var sortValue = DataManipulation.Sort;
        
        orgList.Sort(GetSortComparison(sortValue));
        
        return orgList;
    }

    private static bool IsExistInString(string baseString, string subString)
    {
        var words = baseString.Split(" ");
        foreach (var word in words)
        {
            if (word.StartsWith(subString, StringComparison.OrdinalIgnoreCase)) return true;
        }

        return false;
    }
    
    private Comparison<DraggableItem> GetSortComparison(int sortOption)
    {
        var comparisonRs = 0;
        
        switch (sortOption)
        {
            case (int)RuneSortOption.NewestFirst:
                return (a, b) =>
                {
                    comparisonRs = SortByDateTime(DateTime.Parse(a.cardConfig.resource.StartTime),DateTime.Parse(b.cardConfig.resource.StartTime),false);
                    
                    // aka is equal
                    if (comparisonRs == 0)
                        comparisonRs = SortByString(
                            (a.cardConfig.cardInfo.unitShard.name + a.cardConfig.cardInfo.terrainShard.name),    
                            (b.cardConfig.cardInfo.unitShard.name + b.cardConfig.cardInfo.terrainShard.name),
                            true
                        );

                    return comparisonRs;
                };
            case (int)RuneSortOption.HighestFirst:
                return (a, b) =>
                {
                    comparisonRs =
                        (b.cardConfig.cardInfo.unitShard.star + b.cardConfig.cardInfo.terrainShard.star).CompareTo(
                            (a.cardConfig.cardInfo.unitShard.star + a.cardConfig.cardInfo.terrainShard.star));

                    if (comparisonRs == 0)
                    {
                        comparisonRs = SortByDateTime(DateTime.Parse(a.cardConfig.resource.StartTime),
                            DateTime.Parse(b.cardConfig.resource.StartTime), false);

                        if (comparisonRs == 0)
                        {
                            comparisonRs = SortByString(
                                (a.cardConfig.cardInfo.unitShard.name + a.cardConfig.cardInfo.terrainShard.name),    
                                (b.cardConfig.cardInfo.unitShard.name + b.cardConfig.cardInfo.terrainShard.name),
                                true
                            ); 
                        }
                    }

                    return comparisonRs;

                };
            case (int)RuneSortOption.LowestFirst:
                return (a, b) =>
                {
                    comparisonRs =
                        (a.cardConfig.cardInfo.unitShard.star + a.cardConfig.cardInfo.terrainShard.star).CompareTo(
                            (b.cardConfig.cardInfo.unitShard.star + b.cardConfig.cardInfo.terrainShard.star));
                    
                    if (comparisonRs == 0)
                    {
                        comparisonRs = SortByDateTime(DateTime.Parse(a.cardConfig.resource.StartTime),
                            DateTime.Parse(b.cardConfig.resource.StartTime), false);

                        if (comparisonRs == 0)
                        {
                            comparisonRs = SortByString(
                                (a.cardConfig.cardInfo.unitShard.name + a.cardConfig.cardInfo.terrainShard.name),    
                                (b.cardConfig.cardInfo.unitShard.name + b.cardConfig.cardInfo.terrainShard.name),
                                true
                            ); 
                        }
                    }

                    return comparisonRs;
                };
            default: return null;
        }
    }

    // isAsc : 1: asc | 0: desc
    private static int SortByDateTime(DateTime first, DateTime second, bool isAsc)
    {
        var operation = 
            isAsc
            ? first.Subtract(second)
            : second.Subtract(first);
        // convert to integer to eliminate decimal part (not count millisecond difference)
        return (int)Math.Round(operation.TotalSeconds);
    }
    
    private static int SortByString(string first, string second, bool isAsc)
    {
        var operation =
            isAsc
                ? String.Compare(first, second, StringComparison.CurrentCultureIgnoreCase)
                : String.Compare(second, first, StringComparison.CurrentCultureIgnoreCase);

        return operation;
    }

    public void Reset()
    {
        dropdownCustom.SelectOptionByIndex(0);
        uShardSlider.value = 0;
        tShardSlider.value = 0;
        inputField.text = "";
    }
}
