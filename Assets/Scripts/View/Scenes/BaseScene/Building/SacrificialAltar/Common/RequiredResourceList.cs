using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class RequiredResourceList : MonoBehaviour {
    private Dictionary<string, int> _quantitiesByResource;
    
    public bool HasEnoughQuantity {
        get {
            foreach(KeyValuePair<string, int> quantity in _quantitiesByResource) {
                if (GameStorage.GetResourceQuantity(quantity.Key) < quantity.Value) return false;
            }
            return true;
        }
    }
    public GameObject tileTemplate;
   
    public void Render(Dictionary<string, int> quantitiesByResource)
    {
        Reset();
        
        _quantitiesByResource = quantitiesByResource ?? new Dictionary<string, int>();

        foreach (var quantity in quantitiesByResource)
        {
            // GameObject resourceTileGO = transform.Find(quantity.Key)?.gameObject;
            // if (resourceTileGO == null)
            // {
            //     resourceTileGO = Instantiate(tileTemplate, transform);
            //     resourceTileGO.name = quantity.Key;
            // }
            
            var resourceTileGO = Instantiate(tileTemplate, transform);
            resourceTileGO.name = quantity.Key;
            
            RequiredResourceTile resourceTile = resourceTileGO.GetComponent<RequiredResourceTile>();
            if (resourceTile != null)
            {
                resourceTile.Render(quantity.Key, quantity.Value, GameStorage.GetResourceQuantity(quantity.Key));
                resourceTileGO.SetActive(true);
            }
        }

        foreach (Transform child in transform)
        {
            if (!quantitiesByResource.ContainsKey(child.gameObject.name))
            {
                child.gameObject.SetActive(false);
            }
        }
    }

    private void Reset()
    {
        foreach (Transform child in transform)
        {
            Destroy(child.gameObject);
        }
    }
}