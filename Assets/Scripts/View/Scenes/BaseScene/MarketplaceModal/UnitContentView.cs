using UnityEngine;

public class UnitContentView : MonoBehaviour
{
    private Marketplace marketplace;

    private int childCount;

    private bool _isSelect = false;
    public bool isSelect
    {
        get { return _isSelect; }
        set
        {
            _isSelect = value;
            if (marketplace == null) return;
            if (!value) return;

            childCount = 0;
        }
    }

    // Start is called before the first frame update
    private void Start()
    {
        marketplace = transform.parent.parent.parent.GetComponent<Marketplace>();
    }

    // Update is called once per frame
    private void Update()
    {
        
    }
}
