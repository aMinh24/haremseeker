using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using System;

public class InviteOpponentModalController : MonoBehaviour
{
    public ArenaOpponentListController arenaOpponentListController;
    
    public PlayerTile playerTileTemplate;
    // public RectTransform playerPendingRequestListRTF;
    // public GameObject playerPendingRequestSection;
    public RectTransform generalPlayersListRTF;
    public RectTransform searchedPlayersListRTF;
    public RectTransform listContainerRTF;
    [Header("Form")]
    public FormController addFriendForm;
    public InputField usernameInput;
    [Header("Other")]
    public GameObject Loader;
    // >>>>>>
    private ContentFitterRefresh _sizeRefresher = null;
    public Action<Challenger> OnSelect;
    private readonly Throttle _throttle = new Throttle(1);
        
    private void Awake()
    {
        _sizeRefresher = listContainerRTF.GetComponent<ContentFitterRefresh>();
    }

    private async void Start()
    {
        Loader.SetActive(false);
        InitChallengers();
    }

    public async void InitChallengers()
    {
        arenaOpponentListController.OnSelect = OnSelect;
        await arenaOpponentListController.GetChallengers();
        _sizeRefresher.RefreshContentFitters();
    }

    public async void SearchUser()
    {
        _throttle.Run(async () =>
        {
            await arenaOpponentListController.SearchChallenger(usernameInput.text);
            _sizeRefresher.RefreshContentFitters();    
        });
    }

    public void Close() {
        ModalController.Instance.CloseModal();
    }
        
}