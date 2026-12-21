using System.Collections.Generic;
using UnityEngine;

public class RoutesGroup : MonoBehaviour
{
    public List<RoutesItem> listOfRoutesItem;
    private RoutesItem selectedItem;

    // Start is called before the first frame update
    private void Start()
    {
        foreach(Transform child in transform)
        {
            RoutesItem rI = child.GetComponent<RoutesItem>();
            if (rI)
            {
                listOfRoutesItem.Add(rI);
            }
            
        }
    }

    // Update is called once per frame
    private void Update()
    {
        
    }

    public void Select(bool status = false)
    {
        if(!status)
        {
            foreach (RoutesItem child in listOfRoutesItem)
            {
                child.isSelect = false;
            }
        }
    }

    public void OnMouseClick(RoutesItem item)
    {
        if (selectedItem != null && item == selectedItem) return;

        selectedItem = item;

        foreach (RoutesItem child in listOfRoutesItem)
        {
            if(child != item)
            {
                child.isSelect = false;
            }
           
        }
    }
}
