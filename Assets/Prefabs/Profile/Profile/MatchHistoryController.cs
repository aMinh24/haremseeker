using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Game;
using HaremSeeker.Offline;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using HaremSeeker.Contracts;

public class MatchHistoryController : MonoBehaviour
{
    public GameObject MatchHistoryPrefabs;
    public GameObject TransformMatchHistory;
    public string gameMode;
    public GameObject Loader;

    public TextMeshProUGUI notifyTextMeshProUGUI;
    public Throttle _throttle = new Throttle(1);
    
    public async void GetMatches()
    {
        if (Loader != null) Loader.SetActive(true);

        print("game mode : "+ gameMode);
        var matches = await ServerController.Instance.RpcClient.ListMatchHistory(Common.gameConfig.Session,gameMode);
        var listMatch = matches?.ToList() ?? new List<RsMatch>();
        if (notifyTextMeshProUGUI != null) notifyTextMeshProUGUI.gameObject.SetActive(listMatch.Count == 0 );
             
        foreach (var match in listMatch)
        {
            if (match == null || string.IsNullOrWhiteSpace(match.Metadata)) continue;
            MatchHistoryEntity rs = null;
            try { rs = JsonConvert.DeserializeObject<MatchHistoryEntity>(match.Metadata); } catch { }
            if (rs == null || rs.units == null || rs.enemy_units == null) continue;
            print("Match " + JsonConvert.SerializeObject(match));
            var hasSavedJsonData = Common.HasJson($"Records/GameData_{match.MatchId}.json");
            Logger.ConditionalInfo(match.MatchId, isTrue: hasSavedJsonData);
            var matchHistory = Instantiate(MatchHistoryPrefabs, TransformMatchHistory.transform).GetComponent<MatchHistory>();
           
            if (string.Equals(match.StatusMsg, "WIN", StringComparison.OrdinalIgnoreCase))
            {
                matchHistory.win = true;
            }
            else
            {
                matchHistory.win = false;
            }
            matchHistory.CreateTime = match.CreateTime;
            matchHistory.playerId1 = match.UserId;
            matchHistory.playerId2 = match.OpponentId;
            
            Logger.Info("Metadata : " + match.Metadata);
           
            if (rs.units != null) matchHistory.profileUsers[0].listUnit = rs.units.ToList();
            if (rs.enemy_units != null) matchHistory.profileUsers[1].listEnemyUnit = rs.enemy_units.ToList();
            
            matchHistory.SetData(match);
            matchHistory.SetPlayBtnActive(hasSavedJsonData);
            matchHistory.OnStartMatchReplay = StartReplay;
            matchHistory.gameObject.SetActive(true);
        }
        Loader.SetActive(false);
    }

    private void StartReplay(RsMatch match, RpcUserInfo me, RpcUserInfo opponent)
    {
        _throttle.Run(() =>
        {
            if (match == null || string.IsNullOrEmpty(match.MatchId))
            {
                ModalController.Instance?.ShowAlert("Error", "No match id found!");
                return;
            }

            Loader.SetActive(true);

            var path = $"Records/GameData_{match.MatchId}.json";
            var hasSavedJsonData = Common.HasJson(path);
            if (!hasSavedJsonData)
            {
                ModalController.Instance?.ShowAlert("Error", "No valid record found!");
                Loader.SetActive(false);
                return;
            }

            GameReplayData data = null;
            try
            {
                data= Common.LoadAdvJson<GameReplayData>(path, true, true, false);
                if (match.StatusMsg.Equals("WIN"))
                {
                    data.statusMgs = "lose";
                }
                else
                {
                    data.statusMgs = "win";
                }
            }
            catch (Exception e)
            {
                Logger.Exception(e);
                ModalController.Instance?.ShowAlert("Error", "Invalid data!");
                return;
            }
            Loader.SetActive(false);
            Common.LoadScene(GameScenes.Game01, new RSLoadSceneData()
            {
                initGameData = new RSInitGameData()
                {
                    gameMode = GameMode.Playback,
                    playbackData = new RSInitPlaybackData()
                    {
                        gameData = data,
                        player1 = (me != null) ? Challenger.FromRpcUserInfo(me) : new Challenger() {name = OfflineAuthProvider.DefaultDisplayName, id = match.UserId},
                        player2 = (opponent != null) ? Challenger.FromRpcUserInfo(opponent) : new Challenger() {name = "Player2", id = match.OpponentId},
                        // player1 = new Challenger() {name = me.UserName, id = match.UserId},
                        // player2 = new Challenger() {name = opponent.UserName, id = match.OpponentId},
                    }
                }
            }, forceClearPersistentAddressable: true);
        });
        
    }

}
