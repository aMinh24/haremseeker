using TMPro;
using UnityEngine;

public class GearItemDesc : MonoBehaviour
{
	private DescListInfo _desc;
	[HideInInspector]
	public DescListInfo desc
	{
		get { return _desc; }
		set
		{
			_desc = value;
			TextMeshProUGUI content = GetComponent<TextMeshProUGUI>();
			content.text = value.content;
		}
	}

	// Start is called before the first frame update
	private void Start()
    {
        
    }

    // Update is called once per frame
    private void Update()
    {
        
    }
}
