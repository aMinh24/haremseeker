using System.Collections;
using UnityEngine;

public class ArenaModeLayoutGroups : MonoBehaviour
{
    public GameObject itemPrefab;
    private GameObject itemObject;
    private ArenaModeCardItem selectedItem;

    private void Awake()
    {
        //ArenaModeItemsRenderer();
    }

    //private void Start()
    //{
    //    Debug.Log(selectListItem.Count);
    //    if (selectListItem.Count < 1) return;
        
    //    ArenaModeItemsRenderer();
    //}

    //public void ArenaModeItemsRenderer()
    //{
    //    if (cardGroups.selectListItem.Count < 1) return;
    //    for (int i = 0; i < cardGroups.selectListItem.Count; i++)
    //    {
    //        GameObject item = Instantiate(itemPrefab);
    //        item.transform.SetParent(transform);
    //        item.transform.localScale = new Vector3(1f, 1f, 1f);

    //    }
    //}

    public void AddItem(ArenaModeCardItem owner)
    {

    }

    public IEnumerator SpawnUnit()
    {
        GameObject newItemObj = Instantiate(itemPrefab);
        yield return null;
    }
}
