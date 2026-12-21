using TMPro;
using UnityEngine;

namespace Game.Rougelike.Modals
{
    public class StatRow : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private TextMeshProUGUI _value;

        public void SetStat(string title = null, string value = null)
        {
            if (title != null) _title.text = title;
            if (value != null) _value.text = value;
        }
    }
}