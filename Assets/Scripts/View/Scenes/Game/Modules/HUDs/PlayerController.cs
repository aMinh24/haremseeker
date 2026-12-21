using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game
{
    public class PlayerController : MonoBehaviour
    {
        public TextMeshProUGUI username;
        // public Image avatar;

        public PlayerAvatar playerAvatar;

        public void Render(int avatarIndex, int avatarFrameIndex, string name)
        {
            username.text = name;
            // StartCoroutine(Common.RenderAvatarByIndex(avatarIndex, avatar));
            playerAvatar.RenderAvatar(avatarIndex, avatarFrameIndex);
        }

    }
}