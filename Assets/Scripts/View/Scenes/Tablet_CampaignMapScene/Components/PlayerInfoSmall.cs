using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Tablet.Scenes.CampaignMapScene
{
    public class PlayerInfoSmall : MonoBehaviour
    {

        [SerializeField] private PlayerAvatar _avatar;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _level;
        [SerializeField] private TextMeshProUGUI _title;
        
        private void Start()
        {
            if (Common.gameConfig.Owner == null)
            {
                Logger.Error("Owner is not set");
                return;
            }
            
            RenderInfo(Common.gameConfig.Owner);
            
        }

        private void RenderInfo(UserInfoData user)
        {
            _avatar.RenderAvatar(user.avatarGame, user.avatarFrame);
            _name.text = user.name;
            _level.text = "1";
            _title.text = "Wild boar";
        }
    }
}