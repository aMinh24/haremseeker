using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Mobile.UI
{
    public class Mobile_SpectatorTile : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _username;
        [SerializeField] private PlayerAvatarLevel _avatar;
        [SerializeField] private GameObject _btnKick;

        private Throttle _throttle = new(1);
        
        private Challenger _data;

        public Challenger Data
        {
            get => _data;
            set
            {
                _data = value;
                Render();
            }
        }

        private void Render()
        {
            _btnKick.SetActive(Common.gameConfig.Arena.IsHostingCustomMatch);
            _username.text = (GameConfig.IsMe(_data.id) ? "<color=#BD945F>" : "<color=#D2D9DB>" ) +  _data.name;
            _avatar.level = _data.wallet.level;
            _avatar.playerAvatar.RenderAvatar(_data.avatarGame,_data.avatarFrame);
        }

        public void Kick()
        {
            if (!Common.gameConfig.Arena.IsHostingCustomMatch) return;
            _throttle.Run(() =>
            {
                Common.gameConfig.Arena.SendPreBattleAction(new ArenaPreBattleActionData
                {
                    type = ArenaPreActionType.KickWatcher,
                    data = JsonConvert.SerializeObject(new ArenaPreBattleKickActionData
                    {
                        userId = _data.id
                    })
                });    
            });
        }
    }
}