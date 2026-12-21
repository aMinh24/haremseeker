using TMPro;
using UnityEngine;

public class HistoryMPItem : MonoBehaviour
{
    public TextMeshProUGUI fromText;
    public TextMeshProUGUI txHashText;
    public TextMeshProUGUI priceText;
    public TextMeshProUGUI timeText;

    private HistoryInfo _history;
    [HideInInspector]
    public HistoryInfo history
    {
        get { return _history; }
        set
        {
            _history = value;
            fromText.text = value.from.Substring(0, 8) + "..." + value.from.Substring((value.from.Length - 8), 8);
            txHashText.text = value.txHash.Substring(0, 8) + "..." + value.txHash.Substring((value.txHash.Length - 8), 8);
            priceText.text = value.price.ToString();
            timeText.text = value.time;
        }
    }



    // Start is called before the first frame update
    private void Start()
    {
        
    }

    // Update is called once per frame
    private void Update()
    {
        
    }

}
