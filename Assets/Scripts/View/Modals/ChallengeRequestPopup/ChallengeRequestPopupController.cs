using UnityEngine;
using System.Collections.Generic;
using System;
using Game;
using TMPro;
using System.Collections;

public class ChallengeRequestPopupController : MonoBehaviour {
    public PlayerAvatar playerAvatar;
    public List<UnitAvatar> units;
    public TextMeshProUGUI playerName;
    public GameObject Loader;
    public string matchPassword;
    private Coroutine _countdown;

    public Action CallbackCloseModal;
    private void Awake() {
        _countdown = StartCoroutine(Common.delayCoroutineFrom(Time.time,GameConfig.ARENA_CHALLENGE_TIMEOUT_DURATION_IN_SEC, ()=> {
            _countdown = null;
            Decline();
            }));
        Loader.SetActive(false);
    }
    


    private void Start()
    {
        RenderInfo(Common.gameConfig.Arena.IncomingCustomMatch.Host);
    }

    private void RenderInfo(Challenger player) {
        playerName.text = player.name;
        // avatar.avatarIndex = player.avatarGame;
        
        playerAvatar.RenderAvatar(
            player.avatarGame,
            player.avatarFrame
        );
        
        for(var i = 0; i<units.Count; i++) {
            units[i].unitId = player.arenaUnitIds[i];
        }
    }
    public void Accept()
    {
        var modal = this.gameObject;
        CallbackCloseModal?.Invoke();
        ModalController.Instance.ShowConfirm(LanguageKeys.RoguelikeDialogConfirmEnterModeTitle.Text(), LanguageKeys.LeavingSure.Text(), onOk: async () =>
        {
            if(_countdown == null) {
                ModalController.Instance.CloseModal(modal);
                return;
            }
            StopCoroutine(_countdown);
            Loader.SetActive(true);
            var rs = await Common.gameConfig.Arena.AnswerChallengeRequest(true, matchPassword);
        
            ModalController.Instance.CloseModal(modal, onModalClosed: () =>
            {
                if (rs)
                {
                    Common.LoadScene(GameScenes.Mobile_ArenaModeScene, forceRestartScene: false);
                }
            });
        });
    }
    
    public async void Decline() {
        if(_countdown != null) StopCoroutine(_countdown);
        var prevMode = Common.gameConfig.PlayingMode;
        await Common.gameConfig.Arena.AnswerChallengeRequest();
        ModalController.Instance.CloseModal(this.gameObject, onModalClosed: () =>
        {
            CallbackCloseModal?.Invoke();
            Common.gameConfig.PlayingMode = prevMode;
        });
    }
}