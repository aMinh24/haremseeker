
using UnityEngine;
using UnityEngine.UI;

public class StatusFXController : MonoBehaviour
{
    [SerializeField] private Transform _listBuff;
    [SerializeField] private Transform _listDeBuff;
    [SerializeField] private GameObject _itemPrefab;
    [SerializeField] private ScrollRect _scroll;
    [SerializeField] private ContentFitterRefresh _refresh;


    private void OnEnable()
    {

        for (int i = 0; i < Common.unitInfoData.status.Length; i++)
        {
            GameObject itemObj;
            if (Common.unitInfoData.status[i].buff)
            {
                itemObj = Instantiate(_itemPrefab, _listBuff.transform);
            }
            else
            {
                itemObj = Instantiate(_itemPrefab, _listDeBuff.transform);
            }
            if (i == Common.unitInfoData.status.Length - 1)
            {
                Destroy(itemObj.transform.Find("Line").gameObject);
            }
            itemObj.SetActive(true);
            itemObj.GetComponent<DetailStatusFX>().SetUp(Common.unitInfoData.status[i]);
        }
        Destroy(_listBuff.GetChild(_listBuff.childCount - 1).Find("Line").gameObject);
        Destroy(_listDeBuff.GetChild(_listDeBuff.childCount - 1).Find("Line").gameObject);
        _refresh.RefreshContentFitters();
    }
    private void OnDisable()
    {
        for (int i = 0; i < _listBuff.childCount; i++)
        {
            Destroy(_listBuff.GetChild(i).gameObject);
        }
        for (int i = 0; i < _listDeBuff.childCount; i++)
        {
            Destroy(_listDeBuff.GetChild(i).gameObject);
        }
        _scroll.verticalNormalizedPosition = 1;
    }

}
