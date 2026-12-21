using TMPro;
using UnityEngine;

public class InfoModalTextInfo : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI nameTM;
    [SerializeField] private TextMeshProUGUI valueTM;

    [HideInInspector] public string textName;
    [HideInInspector] public string textValue;


    // Start is called before the first frame update
    private void Start()
    {
        nameTM.text = textName;
        valueTM.text = textValue;
    }

  
}
