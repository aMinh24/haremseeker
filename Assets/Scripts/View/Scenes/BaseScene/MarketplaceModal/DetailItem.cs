using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DetailItem : MonoBehaviour
{
    [SerializeField] public Image img;
    [SerializeField] public TextMeshProUGUI nameText;

    private string _imgUri;
    public string imgUri
    {
        get { return _imgUri; }
        set {
            _imgUri = value;

            StartCoroutine(Common.loadSprite(value, loadedImage));
        }
    }

    private float _size = 1f;
    public float size
    {
        get { return _size; }
        set
        {
            _size = value;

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

    private void loadedImage(string image, string data, Sprite sprite)
    {
        img.gameObject.SetActive(true);
        img.sprite = sprite;
        img.color = Color.white;
        img.SetNativeSize();
        img.transform.localScale = new Vector3(size, size, size);
    }
}
