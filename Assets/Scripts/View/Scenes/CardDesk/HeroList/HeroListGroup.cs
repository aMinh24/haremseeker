using System.Linq;
using UnityEngine;


public class HeroListGroup : MonoBehaviour
{
    public GameObject heroSlotPrefab;
    // Start is called before the first frame update
    private void Start()
    {
        RenderHeroSlot();
    }

    // Update is called once per frame
    private void Update()
    {

    }

    private void RenderHeroSlot()
    {
        foreach (var item in Common.gameConfig.AccountUnits)
        {
            var heroSlotItem = Instantiate(heroSlotPrefab);
            heroSlotItem.transform.SetParent(transform);
            
            var unitCard = heroSlotItem.GetComponent<UnitCard>();
            heroSlotItem.SetActive(true);
            unitCard.Render(item, false);
        }

    }
}
