using UnityEngine;

public class RuneContentView : MonoBehaviour
{
    private Marketplace marketplace;

    private bool _isSelect = false;
    public bool isSelect
    {
        get { return _isSelect; }
        set
        {
            _isSelect = value;
            if (marketplace == null) return;
            if (!value) return;
            //marketplace.RuneRenderer();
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
