using TMPro;
using UnityEngine;

namespace Game
{
    public class WaveCounter : MonoBehaviour
    {
        public TextMeshProUGUI waveText;

        public int WaveCount
        {
            set { waveText.text = value.ToString(); }
        }
    }
}