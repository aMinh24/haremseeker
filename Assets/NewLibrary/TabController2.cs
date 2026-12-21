
using UnityEngine;
using UnityEngine.UI;
public class TabController2 : MonoBehaviour
{
    [SerializeField] private GameObject[] _pages;
    [SerializeField] private ScrollRect _listPages;
    [SerializeField] private float[] _posY;
    [SerializeField] private RectTransform _selectObj;
    private int _currentPage = -1;
    private void Start()
    {
        OpenPage(0);
    }
    public void OpenPage(int index)
    {
        if (_currentPage == index) return;
        if (_currentPage != -1)
        {
            _pages[_currentPage].SetActive(false);
        }
        for(int i = 0 ; i < _listPages.content.childCount; i++){
            if(i == index) continue;
            _listPages.content.GetChild(i).GetComponent<CanvasGroup>().alpha = 0.5f;
            Image img =  _listPages.content.GetChild(i).GetComponent<Image>();
            img.color = SetAlphaColorImg(img.color, i % 2 == 0 ? 0.35f : 0);
        }
          _listPages.content.GetChild(index).GetComponent<CanvasGroup>().alpha = 1;
        Image imgMain =  _listPages.content.GetChild(index).GetComponent<Image>();
        imgMain.color = SetAlphaColorImg(imgMain.color, 0);
        _selectObj.anchoredPosition = new Vector2(_selectObj.anchoredPosition.x, _posY[index]);
        _pages[index].SetActive(true);
        _currentPage = index;
    }
    private Color SetAlphaColorImg(Color color, float alpha){
        return new Color(color.r, color.g, color.b, alpha);
    }
}
