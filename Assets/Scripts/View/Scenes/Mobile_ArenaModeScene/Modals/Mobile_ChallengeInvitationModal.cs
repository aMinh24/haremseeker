using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Mobile.UI.Modals
{
    public class Mobile_ChallengeInvitationModal : MonoBehaviour
    {
        public string matchPassword;
        private Coroutine _countdown;
        private void Start()
        {
            GetComponent<ChallengerInfo>().RenderInfo(Common.gameConfig.Arena.IncomingCustomMatch.Host);
            _countdown = StartCoroutine(Common.delayCoroutineFrom(Time.time,GameConfig.ARENA_CHALLENGE_TIMEOUT_DURATION_IN_SEC, () => {
                _countdown = null;
                OnDecline();
            }));
        }

        private void SetImage(Image image, Sprite sprite)
        {
            image.sprite = sprite;
        }
        public async void OnAccept()
        {
            if(_countdown == null) {
                ModalController.Instance.CloseModal(gameObject);
                return;
            }
            StopCoroutine(_countdown);
            var rs = await Common.gameConfig.Arena.AnswerChallengeRequest(true, matchPassword);

            ModalController.Instance.CloseModal(this.gameObject, onModalClosed: () =>
            {
                if (rs)
                {
                    Common.LoadScene(GameScenes.Mobile_ArenaModeScene, forceRestartScene: false);
                }
            });
        }
        public async void OnDecline()
        {
            ModalController.Instance.CloseModal();
            await Common.gameConfig.Arena.AnswerChallengeRequest();
        }
    }
}