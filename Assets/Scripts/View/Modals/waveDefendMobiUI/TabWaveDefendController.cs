using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TabWaveDefendController : MonoBehaviour
{
    public List<GameObject> LTab = new List<GameObject>();
    public Sprite imgActive;
    public Sprite imgDisable;
    private void Awake()
    {
        LTab[0].GetComponent<Image>().sprite = imgActive;
    }
    private void Start()
    {
        setActionToButton();
    }
    public void setActionToButton()
    {
        foreach (GameObject item in LTab)
        {
             item.GetComponent<Button>().onClick.AddListener(() => Action(item));
        }
    }
    protected void Action(GameObject so)
    {
        DisableAll();
        so.GetComponent<Image>().sprite = imgActive;

    }

    protected void DisableAll()
    {
        foreach (GameObject item in LTab)
        {
            item.GetComponent<Image>().sprite = imgDisable;
        }
    }

}
