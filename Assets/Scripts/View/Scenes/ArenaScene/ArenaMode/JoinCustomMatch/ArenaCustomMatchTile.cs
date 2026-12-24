using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class ArenaCustomMatchTile : MonoBehaviour
{
    public Func<String, Challenger, String, Task<bool>> OnChallengePlayer;
    
    public TextMeshProUGUI HostName;
    public TextMeshProUGUI MatchName;
    public TextMeshProUGUI Size;

    public GameObject PasswordImg;
    public List<Image> unitAvatars;

    public Button startBattleBtn;
    
    public GameObject PasswordEnterModal;
    
    // Constant
    private const int _MATCHSIZELIMIT = 2;

    private Match _match;
    
    // Start is called before the first frame update
    private void Start()
    {
        
    }

    // Update is called once per frame
    private void Update()
    {
        
    }
    
    public void SetData(RpcMatch matchData)
    {
        Logger.Info("matcheData",JsonConvert.SerializeObject(matchData));
        if (matchData == null) return;
        
        var arenaMatch = new Match(matchData);
        _match = arenaMatch;
            
        PasswordImg.SetActive(arenaMatch.hasPassword);
        
        MatchName.text = arenaMatch.matchName;
        // TODO: disable old data tile
        if (arenaMatch.host == null)
        {
            gameObject.SetActive(false);
            return;
        };
        
        // ToDO: Ask Mr Thanh to delete old data
        HostName.text = arenaMatch.host != null ? arenaMatch.host.name : "old data";
        Size.text = $"{arenaMatch.size}/{_MATCHSIZELIMIT}";

        //update button text
        startBattleBtn.interactable = true;
        var textLabel = startBattleBtn.transform.GetChild(0).GetComponent<TextMeshProUGUI>();
        textLabel.text = _match.size >= _MATCHSIZELIMIT ? "WATCH" : "JOIN";

        if(arenaMatch.host != null && arenaMatch.host.id == Common.gameConfig.Owner.id){
            startBattleBtn.gameObject.SetActive(false);
        }
        
        startBattleBtn.onClick.AddListener(() =>
        {
            if (arenaMatch.hasPassword)
            {
                ModalController.Instance.OpenModal(
                    PasswordEnterModal,
                    modal =>
                    {
                        modal.GetComponent<JoinCustomMatchPasswordModalController>().onSubmit = (password) =>
                        {
                            return OnChallengePlayer?.Invoke(arenaMatch.matchId, arenaMatch.host, password);
                        };
                    }
                );
            }
            else
            {
                OnChallengePlayer(arenaMatch.matchId,arenaMatch.host, null);
            }
        });
        
        // ToDO: Ask Mr Thanh to delete old data
        if (arenaMatch.host != null && arenaMatch.host.arenaUnitIds != null && arenaMatch.host.arenaUnitIds.Count > 0)
        {
            for (var i = 0; i < arenaMatch.host.arenaUnitIds.Count; i++)
            {
                StartCoroutine(Common.RenderUnitAvatar(arenaMatch.host.arenaUnitIds[i], unitAvatars[i]));
            }
        }
    }
}
