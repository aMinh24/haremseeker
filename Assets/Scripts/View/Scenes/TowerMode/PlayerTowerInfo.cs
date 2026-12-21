using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections.Generic;
using System;

public class PlayerTowerInfo : MonoBehaviour
{
    public new TextMeshProUGUI name;
    public TextMeshProUGUI rank;
    public TextMeshProUGUI power;
    public List<Image> unitAvatars;
    public Action<PlayerTowerModeData> OnSelectForBattle;
    public Image btnIcon;
    public Button challengeBtn;

    [Header("Colors/Sprites")]
    public Color defaultTextColor;
    public Color activeTextColor;
    public Sprite defaultBtnIcon;
    public Sprite activeBtnIcon;
    private PlayerTowerModeData _playerInfo;
    private bool _isActive = false;
    private readonly Throttle _throttle = new Throttle(1);

    public bool isActive {
        get => _isActive;
        set {
            _isActive = value;
            ActiveTile();
        }
    }

    public PlayerTowerModeData playerInfo
    {
        get => _playerInfo;
        set
        {
            _playerInfo = value;
            RenderInfo();
        }
    }

    private void ActiveTile() {
        name.color = _isActive ? activeTextColor : defaultTextColor;
        rank.color = _isActive ? activeTextColor : defaultTextColor;
        power.color = _isActive ? activeTextColor : defaultTextColor;
        btnIcon.sprite = _isActive ? activeBtnIcon : defaultBtnIcon;
        challengeBtn.interactable = !_isActive;;
    }

    private void RenderInfo()
    {
        this.name.text = _playerInfo.name;
        // this.rank.text = _playerInfo.rank > 0 ? _playerInfo.rank.ToString() : "???";
        this.rank.text = _playerInfo.rank.ToString();
        this.power.text = _playerInfo.power.ToString();

        var count = Game.TowerMode.TowerController.GetAvatarUnitCount(_playerInfo);
        if (count == 0 || unitAvatars == null) return;
        for (int index = 0; index < unitAvatars.Count; index++)
        {
            if (index > count - 1) return;
            var catalogId = Game.TowerMode.TowerController.ResolveCatalogUnitId(_playerInfo, index);
            if (!string.IsNullOrEmpty(catalogId) && unitAvatars[index] != null)
            {
                StartCoroutine(Common.RenderUnitAvatar(catalogId, unitAvatars[index]));
            }
        }
    }
    public void Select() {
        _throttle.Run(() =>
        {
            OnSelectForBattle?.Invoke(_playerInfo); 
        });
    }
}