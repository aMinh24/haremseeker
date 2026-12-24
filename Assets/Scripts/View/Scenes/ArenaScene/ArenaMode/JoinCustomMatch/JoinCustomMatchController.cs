using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class JoinCustomMatchController : MonoBehaviour
{
    private List<RpcMatch> _matches;

    public Transform MatchListTrans;
    public GameObject MatchTilePrefab;

    [Header("Navigation")]
    public ArenaTabsController arenaTabsController;

    private bool _hasTableRendered = false;

    public GameObject PasswordEnterModal;
    public Color tileBackgroundColor;
    public GameObject Loader;

    // Start is called before the first frame update
    private void Start()
    {
        GetMatches();
    }

    private void OnEnable() {
        GetMatches();    
    }

    public async void GetMatches()
    {
        Loader.SetActive(true);
        var matchFilterQuery = "";
        var matches = await ServerController.Instance.RpcClient.ListMatch(Common.gameConfig.Session, matchFilterQuery);
        var matchList = matches != null ? matches.ToList() : null;

        if (matchList != null)
        {
            RenderMatches(matchList);
        }
        Loader.SetActive(false);
    }

    public void RenderMatches(List<RpcMatch> matchList)
    {
        // Clear out the match list
        for(var i=0; i<MatchListTrans.childCount; i++) {
            var obj = MatchListTrans.GetChild(i).gameObject;
            if(obj.activeSelf) Destroy(obj);
        }

        for (var i = 0; i < matchList.Count; i++)
        {
            var matchItem = Instantiate(MatchTilePrefab, MatchListTrans);   
            matchItem.SetActive(true);

            var matchItemController = matchItem.GetComponent<ArenaCustomMatchTile>();
            matchItemController.SetData(matchList[i]);
            matchItemController.OnChallengePlayer = JoinMatch;
            matchItemController.PasswordEnterModal = PasswordEnterModal;
 
            
            var image = gameObject.GetComponent<Image>();
            if(image is not null) image.enabled = i % 2 == 0;
        }
    }

    public async Task<bool> JoinMatch(string matchId, Challenger hostPlayer, string password = null)
    {
        // Get player info
        var hostData = await Common.gameConfig.Arena.GetPlayerArenaData(hostPlayer.id);
        var rs = await Common.gameConfig.Arena.JoinArenaMatch(matchId, hostData, password);
        if (!rs) {
            return rs;
        }
        Common.LoadScene(GameScenes.Mobile_ArenaModeScene);
        return true;
    }
}
