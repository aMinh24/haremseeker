using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System;

public class Pagination : MonoBehaviour {
    public Sprite activeDot;
    public Sprite inactiveDot;
    public Button buttonTemplate;
    public List<Button> buttonList;
    public Action<int> OnItemClick = null;
    private int _currentPage = 0;
    private int _totalPages = 0;
    public int CurrentPage => _currentPage;
    public int TotalPages => _totalPages;
    public void Render(int count) {
        // Reset layout
        buttonList.Clear();
        foreach (Transform child in transform)
        {
            if (!child.gameObject.activeSelf) continue;
            Destroy(child.gameObject);
        }

        _totalPages = count;
        for (int i = 0; i < count; i++) {
            var buttonGO = Instantiate(buttonTemplate.gameObject, transform);
            buttonGO.SetActive(true);
            var button = buttonGO.GetComponent<Button>();
            button.onClick.AddListener(() => HandleOnClick(i));
            buttonList.Add(button);
        }
    }
    public void HandleOnClick(int index) {
        OnItemClick?.Invoke(index);
        SetPage(index);
    }
    public void SetPage(int page) {
        _currentPage = page;
        for (int i = 0; i < buttonList.Count; i++) {
            buttonList[i].image.sprite = i == _currentPage? activeDot : inactiveDot;
        }
    }
    public void GoBy(int direction) {
        _currentPage += direction;
        SetPage(_currentPage);
    }
}