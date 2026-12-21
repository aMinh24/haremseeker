using TMPro;
using UnityEngine;

namespace Game.Rougelike.UI
{
    public class Tooltip : MonoBehaviour
    {
        [SerializeField] private RectTransform _wrapperRTF;
        [SerializeField] private TextMeshProUGUI _label;
    }
}