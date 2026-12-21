using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FindAreaChallengersModal : MonoBehaviour {

    public ChallengerListController challengerListController;
    public GameObject Loader;

    [Header("Info")]
    public TextMeshProUGUI usernameText;
    public Image avatar;

    [Header("Stat")]
    public TextMeshProUGUI winCount;
    public TextMeshProUGUI lossCount;
    public TextMeshProUGUI streakCount;

    [Header("Unit set")]
    public List<Image> unitAvatars;
    public Action<Challenger> OnSelect;

    private void Start() {

        StartCoroutine(InitMyArenaData());
        InitChallengers();
    }

    private IEnumerator InitMyArenaData() {
        yield return new WaitForEndOfFrame();

        usernameText.text = Common.gameConfig.Owner.name;
        winCount.text = Common.gameConfig.Arena.PlayerData.winCount.ToString();
        lossCount.text = Common.gameConfig.Arena.PlayerData.lossCount.ToString();
        streakCount.text = Common.gameConfig.Arena.PlayerData.streakCount.ToString();

        var myUnits = GameStorage.GetGameUnits(Common.gameConfig.Arena.PlayerData.arenaUnitResourceIds);

        StartCoroutine(Common.RenderAvatarByIndex(Common.gameConfig.Owner.avatarGame, avatar)); 
        for (var i = 0; i < myUnits.Count; i++)
        {
            StartCoroutine(Common.RenderUnitAvatar(myUnits[i].unitInfo.id, unitAvatars[i]));
        }
    }

    private void InitChallengers() {
        challengerListController.OnSelect = OnSelect;
        challengerListController.GetChallengers();
        
        Tracker.Instance.TrackActionEvent(EventName.pvpFindOpponents.ToString());
    }

    public void RefreshChallengerList() {
        challengerListController.GetChallengers();
    }

    public void Back() {
        ModalController.Instance.CloseModal();
    }


}