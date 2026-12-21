using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InfoModalProcessBar : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI textTM;
    [SerializeField] public Image icon;
    [SerializeField] public float percent;
    [SerializeField] private Transform processLine;

    [HideInInspector] public string imgName;

    [HideInInspector] public string text;


    // Start is called before the first frame update
    private void Start()
    {
        RectTransform rt = processLine.GetComponent<RectTransform>();
        Vector2 size = rt.sizeDelta;
        float sizeX = size.x * percent;
        size.x = sizeX;
        rt.sizeDelta = size;
        textTM.text = text;
        if (imgName != null)
            AvatarLoaded(imgName);
    }

    // Update is called once per frame
    private void Update()
    {
        
    }

    private void imageLoaded(String image, String data, Sprite sprite)
    {
        icon.sprite = sprite;
        icon.color = Color.white;
        icon.SetNativeSize();
    }

    private void AvatarLoaded(string img)
    {
        var image = "CityBlock/icon/" + img + ".png";
        StartCoroutine(Common.loadSprite(image, imageLoaded));
    }
}
