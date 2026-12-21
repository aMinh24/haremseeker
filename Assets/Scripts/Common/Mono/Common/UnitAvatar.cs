using System;
using Mobile.UI;
using UnityEngine;
using UnityEngine.UI;

public class UnitAvatar : MonoBehaviour {
    public Image avatar;
    [SerializeField] private Sprite _defaultAvatar;
    private string _unitID;
    public Action<string> OnDeselect;
    public string unitId {
        set {
            if(!gameObject.activeInHierarchy) return;
            RenderAvatar(value);
            _unitID = value;
        }
        get {return _unitID;}
    }

    internal void RenderAvatar(string unitId) {
        _unitID = unitId;
        StartCoroutine(Common.RenderUnitAvatar(unitId, avatar));
    }

    public void Reset()
    {
        avatar.sprite = _defaultAvatar;
    }

    public void DeSelect()
    {
        Reset();
        OnDeselect?.Invoke(_unitID);
    }
}