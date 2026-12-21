using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WaveDefendInitModalController : MonoBehaviour
{
    public GameObject Loader;

    [Header("Selector")]
    public UnitCardList unitSelector;

    [Header("Leaderboard")]
    // Leaderboard here
    

    [Header("Button")]
    public Button StartButton;

    [Header("Ticket")]
    public TextMeshProUGUI ticketText;
    public GameObject timerWrapperGO;
    public TextMeshProUGUI timerText;
    
    [Header("Buffs/Debuffs")]
    public TextMeshProUGUI buffText;
    public TextMeshProUGUI debuffText;
    public GameObject buffWrapperGO;
    public GameObject debuffWrapperGO;

    [Header("Avatars")] 
    public List<Image> avatars;
    public Sprite defaultAvatar;
    
    private int _ticket = 0;
    private readonly Throttle _throttle = new Throttle(1);
    public bool CanStartBattle => _selectedUnitConfigs.Count == MAX_UNIT_CAN_SELECT && ticket > 0;

    public int ticket
    {
        get
        {
            return _ticket;
        }

        set
        {
            _ticket = value;
            RenderTicket();
        }
    }
       
    [Header("Data")]
    const int MAX_UNIT_CAN_SELECT= 3;

    private const string WaveDefenseTicketID = "R-33";
    
    private List<UnitConfig> _selectedUnitConfigs = new List<UnitConfig>();
    private List<string> _buffsNDefuffs = new List<string>();
    public bool IsCoutingDown = false;
    private float _secondLeft = 0;
    private float _totalSecondLeft = 0;
    private DateTime? finishedAt = null;
    private bool _shouldRefresh = false;
    
    
    // >>>>>>>>>
    
    private void OnEnable() {
        // Prevent stopping counter-clockwise
        if (!IsCoutingDown) return;
        RunCountdown();
    }
    private void Update()
    {
        if (!IsCoutingDown) return;
        
        if (_secondLeft > 0)
        {
            _secondLeft -= Time.deltaTime;
            DisplayTime();
        }
        else
        {
            _secondLeft = 0;
            IsCoutingDown = false;

            // Prevent refresh multiple times
            if (_shouldRefresh) return;
            _shouldRefresh = true;
            
            // Refresh
            Task.WhenAll(
                GetWaitTime(),
                GameStorage.ReloadResourceByCategories(new List<ResourceCategories>()
                {
                    ResourceCategories.Resource
                })
            ).ContinueWith(task => { _shouldRefresh = false;});
        }
    }
    private void RunCountdown() {
        _secondLeft = (int)((finishedAt.Value - DateTime.Now).TotalSeconds);
        IsCoutingDown = true;
    }
    private void DisplayTime() {
        TimeSpan timeSpan = TimeSpan.FromSeconds(_secondLeft);
        string formattedTime = timeSpan.ToString(@"hh\h\:mm\m\:ss\s");
        timerText.text = formattedTime;
        // timerText.text = TimeSpan.FromSeconds(_secondLeft).ToString(@"hh\:mm\:ss");
    }

    private void Awake()
    {
        GameStorage.AddRefreshEvent(RefreshDataEvent);
        timerWrapperGO.SetActive(false);
    }
    private async void Start()
    {
        Loader.SetActive(true);
        await SetConditions();
        await GetWaitTime();
        Loader.SetActive(false);

        ticketText.autoSizeTextContainer = true;
        GetTicket();
        
        unitSelector.RenderUnits(_selectedUnitConfigs);
        unitSelector.OnCardChanged = HandleCardSelect;
        StartButton.interactable = CanStartBattle;
        
        OpenTutorialModal();
    }
    
    private void OpenTutorialModal()
    {
        if (!Common.gameConfig.GameStorage.tutorialWaveDefenseCompleted)
        {
            ModalController.Instance.OpenGameModeTutorial(
                "Wave Defense Mode",
                "In this PvE mode, players participate in a single battle, facing consecutive waves of enemies. The objective is to endure and overcome as many waves as possible; the more waves you conquer, the greater the Gold and Crystal rewards received Players receive one free ticket every 12 hours to enter the Wave Defense mode, with a maximum of two free tickets. Upon entry, assemble a squad of three of your Units without the ability to equip Runes. Instead, the system provides randomly generated Runes each turn.\n Every day, the system assigns one favorable and one unfavorable condition at random. These conditions are displayed on the Wave Defense mode interface, allowing players to familiarize themselves before participating.",
                2,
                OnGameModeTutorialClick
            );
        }
    }
    
    private void OnGameModeTutorialClick()
    {
        Common.gameConfig.GameStorage.tutorialWaveDefenseCompleted = true;
        GameStorage.Save();
        
        ModalController.Instance.CloseModal();
    }

    private async Task GetWaitTime()
    {
        var rs = await ServerController.Instance.Rpc.WaveDefenseTicket(Common.gameConfig.Session);
        var firstTime = rs.LastOrDefault();
        if (firstTime != null)
        {
            finishedAt = DateTime.Parse(firstTime).AddSeconds(5);
            RunCountdown();
        }
        timerWrapperGO.SetActive(firstTime != null);

    }
    private async Task SetConditions()
    {
        var conditions = await ServerController.Instance.Rpc.GetWaveDefenseDaily(Common.gameConfig.Session);
        if (conditions != null)
        {
            buffText.text = conditions.Item1.Description;
            debuffText.text = conditions.Item2.Description;
            _buffsNDefuffs.Add(conditions.Item1.Id);
            _buffsNDefuffs.Add(conditions.Item2.Id);
            _buffsNDefuffs = conditions.Item1.Type == "GOOD"
                ? new List<string>() { conditions.Item1.Id, conditions.Item2.Id }
                : new List<string>() { conditions.Item2.Id, conditions.Item1.Id };
        }
    }
    
    private void HandleCardSelect(UnitConfig selectedUnit, bool isActive = false) {
        switch (isActive)
        {
            case true when _selectedUnitConfigs.Count >= MAX_UNIT_CAN_SELECT:
                return;
            case true:
                _selectedUnitConfigs.Add(selectedUnit);
                break;
            default:
                _selectedUnitConfigs.Remove(selectedUnit);
                break;
        }

        // ReValidate card amount
        unitSelector.CanSelect = !(_selectedUnitConfigs.Count >= MAX_UNIT_CAN_SELECT);

        RenderUnits();
        StartButton.interactable = CanStartBattle;
    }
    
    public void StartBattle()
    {
        if (!CanStartBattle) return;
        _throttle.Run(async () =>
        {
            if (ticket <= 0)
            {
                ModalController.Instance.ShowAlert(
                    title:LanguageKeys.WaveDefenseModeDialogInsufficientTicketTitle.Text(),
                    message: LanguageKeys.WaveDefenseModeDialogInsufficientTicketMsg.Text(), 
                    backdropType: ModalBackdropType.DarkOverlay
                );
                return;
            }
        
            try
            {
                await ServerController.Instance.Rpc.UseWaveDefense(Common.gameConfig.Session);
                await GameStorage.ReloadResourceByCategories(new List<ResourceCategories>()
                    { ResourceCategories.Resource});
            
                Common.LoadScene(GameScenes.Game01, new RSLoadSceneData()
                {
                    initGameData = new RSInitGameData()
                    {
                        gameMode = GameMode.WaveDefense,
                        waveDefenseData = new RSInitWaveDefenseData()   {
                            myUnits = _selectedUnitConfigs,
                            buffs = new List<string>() {_buffsNDefuffs[0]},
                            debuffs = new List<string>() {_buffsNDefuffs[1]},
                        }
                    }
                }, true, forceClearPersistentAddressable: true);
            }
            catch (Exception e)
            {
                Logger.Exception(e);
                ModalController.Instance.ShowError();
            }
        });
    }
    
    private void GetTicket()
    {
        var ticketCount = GameStorage.GetResourceQuantity(WaveDefenseTicketID);
        ticket = ticketCount;
    }

    private void RenderTicket()
    {
        ticketText.text = Common.RenderQuantityWithBoundary(ticket);
    }
    
    private void RenderUnits()
    {
        for (var index = 0; index < avatars.Count; index++)
        {
            if (index >= _selectedUnitConfigs.Count)
            {
                avatars[index].sprite = defaultAvatar;
                continue;
            }

            var config = _selectedUnitConfigs[index];
            StartCoroutine(Common.RenderUnitAvatar(config.unitInfo.id, avatars[index]));
        }
    }
    
    public void Close()
    {
        _throttle.Run(async () =>
        {
            ModalController.Instance.CloseModal();
        });
    }
    
    private void RefreshDataEvent(List<ResourceCategories> categories)
    {
        if ( !categories.Contains(ResourceCategories.Resource) ) return; 
        Logger.NotificationInfo("Re-render ticket");
        GetTicket();
        StartButton.interactable = CanStartBattle;
    }

    private void OnDestroy()
    {
        GameStorage.RemoveRefreshEvent(RefreshDataEvent);
    }
}