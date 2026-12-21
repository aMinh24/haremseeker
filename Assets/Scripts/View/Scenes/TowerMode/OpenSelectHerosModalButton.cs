using UnityEngine;
using UnityEngine.EventSystems;

public class OpenSelectHerosModalButton : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private SelectTowerModeUnitsModal modal;

    // Start is called before the first frame update
    private void Start()
    {
        
    }

    // Update is called once per frame
    private void Update()
    {
        
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        modal.gameObject.SetActive(true);
    }
}
