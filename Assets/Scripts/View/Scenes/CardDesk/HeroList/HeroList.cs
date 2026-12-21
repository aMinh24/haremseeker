using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HeroList : MonoBehaviour

{

    public GameObject bgLeft;
    public GameObject bgRight;

    public Transform panelTransform;

    // Start is called before the first frame update
    private void Start()
    {
        var bgLeftObj = Instantiate(bgLeft);
        var bgRightObj = Instantiate(bgRight);

        bgLeftObj.transform.SetParent(panelTransform);
        bgRightObj.transform.SetParent(panelTransform);

        bgLeftObj.transform.localScale = new Vector3(1f,1f,1f);
        bgRightObj.transform.localScale = new Vector3(1f,1f,1f);

        var bgLeftRect = bgLeftObj.GetComponent<RectTransform>();
        var bgRightRect = bgRightObj.GetComponent<RectTransform>();

        bgLeftRect.anchoredPosition  = new Vector3(-433.5f,0,0);
        bgRightRect.anchoredPosition  = new Vector3(517.3f,0,0);
    }

    // Update is called once per frame
    private void Update()
    {
        
    }
}
