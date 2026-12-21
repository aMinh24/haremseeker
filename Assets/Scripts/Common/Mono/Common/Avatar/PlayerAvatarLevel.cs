using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class PlayerAvatarLevel : MonoBehaviour
{
    private int _level;
    public int level
    {
        get
        {
            return _level;
        }

        set
        {
            _level = value;
            LevelText.text = value.ToString();
        }
    }
    public TextMeshProUGUI LevelText;
    public PlayerAvatar playerAvatar;
}
