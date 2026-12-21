using TMPro;
using UnityEngine;

public class MainUITooltip : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI nameTMP;

    [HideInInspector] public string buttonName = null;

    private bool _isShow = false;
    public bool isShow
    {
        get { return _isShow; }
        set
        {
            _isShow = value;
            if (_isShow)
                nameTMP.text = buttonName;
        }
    }
    
}
