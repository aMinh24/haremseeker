using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;
using System.Collections;
using System;
using NaughtyAttributes;

public enum ChildAlignment
{
    Left,
    Center,
    Right
}

[RequireComponent(typeof(ScrollRect))]
public class RecycleScrollGrid : MonoBehaviour
{
    [SerializeField] private int columnsCount;
    [SerializeField] private Vector2 _spacing;
    [SerializeField] private GameObject itemPrefab;
    [SerializeField] private ChildAlignment childAlignment = ChildAlignment.Left;
    [SerializeField] private RectOffset _padding;
    public delegate void OnCellButtonClickedHandler(RuneInformation2 cellData);
    public event OnCellButtonClickedHandler OnCellButtonClicked;
    public List<DataCard> Cells;
    private List<DataCard> _filteredCells;
    private Vector2 _itemSize;
    private ScrollRect _scrollRect;
    private RectTransform _contentPanel;
    private int _totalItems;
    private float _rowHeight;
    private List<RectTransform[]> _visibleItems = new List<RectTransform[]>();
    private int _rowsPerScreen;
    private int _firstVisibleRowIndex;
    private float _contentWidth;
    private float _totalItemsWidth;

    private string _currentNameFilter;
    private int _currentStarFilter = 0;
    private TypeRune _currentTypeFilter = TypeRune.UnitShard;
    private (RuneInformation2, DataCard) _currentView;
    public int TotalFound;


    public void StartInit()
    {
        _scrollRect = GetComponent<ScrollRect>();
        _contentPanel = _scrollRect.content;
        _itemSize = itemPrefab.GetComponent<RectTransform>().sizeDelta;
        _filteredCells = new List<DataCard>(Cells);
        if (_filteredCells.Count > 0)
        {
            _totalItems = _filteredCells.Count;
            _rowHeight = _itemSize.y + _spacing.y;
            InitializeScrollRect();
            PopulateInitialItems();
            ApplyAllFilters();
        }
    }
    public void FilterByName(string filterText)
    {
        _currentNameFilter = filterText.ToLower();
         ApplyAllFilters();
    }

    public void FilterByStar(int star)
    {
        _currentStarFilter = star;
         ApplyAllFilters();
    }


    public void FilterByType(TypeRune type)
    {
        _currentTypeFilter = type;
         ApplyAllFilters();
    }
    [Button]
    public void ApplyAllFilters()
    {
        _currentView = (null, null);
        _contentPanel.anchoredPosition = Vector2.zero;
        _firstVisibleRowIndex = 0;
        _filteredCells = Cells.Where(cell =>
        {
            var runeInfo = cell as DataCard;
            if (runeInfo == null) return false;

            bool nameMatch = string.IsNullOrEmpty(_currentNameFilter) || runeInfo.NameRune.ToLower().Contains(_currentNameFilter);
            bool starMatch = _currentStarFilter == 0 || runeInfo.Star == _currentStarFilter;
            bool typeMatch = runeInfo.Type == _currentTypeFilter;
            return nameMatch && starMatch && typeMatch;
        }).ToList();

        _totalItems = _filteredCells.Count;
        UpdateScrollView();
        SelectFirstItem();
        TotalFound = _filteredCells.Count;
    }

    private void SelectFirstItem()
    {
        StartCoroutine(WaitForRender());
        IEnumerator WaitForRender()
        {
            yield return new WaitForSeconds(0.1f);
            if (_contentPanel.childCount > 0)
            {
                _contentPanel.GetChild(0).GetComponent<RuneInformation2>().OnCLick();
            }
        }
    }

    private void UpdateScrollView()
    {
        int rowsCount = Mathf.CeilToInt((float)_totalItems / columnsCount);
        float contentHeight = rowsCount * _rowHeight - _spacing.y + _padding.top + _padding.bottom;
        _contentPanel.sizeDelta = new Vector2(_contentPanel.sizeDelta.x, contentHeight);

        // Reset scroll position
        _contentPanel.anchoredPosition = Vector2.zero;
        _firstVisibleRowIndex = 0;

        // Clear existing visible items
        foreach (var row in _visibleItems)
        {
            foreach (var item in row)
            {
                if (item != null)
                {
                    Destroy(item.gameObject);
                }
            }
        }
        _visibleItems.Clear();

        // Recreate initial rows
        PopulateInitialItems();

        // Update visible items
        UpdateVisibleItems(0);
    }
    private void InitializeScrollRect()
    {
        _scrollRect.onValueChanged.AddListener(OnScrollValueChanged);
        _contentWidth = _scrollRect.GetComponent<RectTransform>().rect.width - _padding.left - _padding.right;
        _totalItemsWidth = columnsCount * _itemSize.x + (columnsCount - 1) * _spacing.x;

        int rowsCount = Mathf.CeilToInt((float)_totalItems / columnsCount);
        float contentHeight = rowsCount * _rowHeight - _spacing.y + _padding.top + _padding.bottom;
        _contentPanel.sizeDelta = new Vector2(_contentPanel.sizeDelta.x, contentHeight);

        _rowsPerScreen = Mathf.CeilToInt((_scrollRect.GetComponent<RectTransform>().rect.height - _padding.top - _padding.bottom) / _rowHeight) + 1;
    }

    private void PopulateInitialItems()
    {
        for (int i = 0; i < _rowsPerScreen && i * columnsCount < _totalItems; i++)
        {
            CreateRow(i);
        }
    }

    private void CreateRow(int rowIndex)
    {
        RectTransform[] row = new RectTransform[columnsCount];
        for (int col = 0; col < columnsCount; col++)
        {
            int itemIndex = rowIndex * columnsCount + col;
            if (itemIndex < _totalItems)
            {
                GameObject item = Instantiate(itemPrefab, _contentPanel);
                item.SetActive(true);
                RectTransform itemTransform = item.GetComponent<RectTransform>();
                SetupItemTransform(itemTransform, rowIndex, col);
                UpdateItemContent(itemTransform, _filteredCells[itemIndex]);
                row[col] = itemTransform;
            }
            else
            {
                // Nếu không còn item, đặt phần tử mảng là null
                row[col] = null;
            }
        }
        _visibleItems.Add(row);
    }

    private void SetupItemTransform(RectTransform rectTransform, int row, int column)
    {
        rectTransform.anchorMin = new Vector2(0, 1);
        rectTransform.anchorMax = new Vector2(0, 1);
        rectTransform.sizeDelta = _itemSize;

        float alignmentOffset = GetAlignmentOffset();
        float xPos = _padding.left + alignmentOffset + column * (_itemSize.x + _spacing.x) + _itemSize.x / 2;
        float yPos = -_padding.top - row * _rowHeight - _itemSize.y / 2;

        rectTransform.anchoredPosition = new Vector2(xPos, yPos);
    }

    private float GetAlignmentOffset()
    {
        float availableSpace = _contentWidth - _totalItemsWidth;
        switch (childAlignment)
        {
            case ChildAlignment.Left:
                return 0;
            case ChildAlignment.Center:
                return availableSpace / 2;
            case ChildAlignment.Right:
                return availableSpace;
            default:
                return 0;
        }
    }

    private void UpdateItemContent(RectTransform item, DataCard info)
    {
        RuneInformation2 rune = item.GetComponent<RuneInformation2>();
        if (info == _currentView.Item2)
        {
            rune.ScaleUp(false);
        }
        else
        {
            rune.ScaleDown(false);
        }
        rune.SetUp(info);
        rune.OnSelect = null;
        rune.OnSelect += () =>
        {
            if (_currentView.Item1 != null && _currentView.Item1 != rune)
            {
                _currentView.Item1.ScaleDown(true);
            }
            _currentView.Item2 = info;
            _currentView.Item1 = rune;
            _currentView.Item1.ScaleUp(true);
            OnCellButtonClicked?.Invoke(rune);
        };
    }
    private void OnScrollValueChanged(Vector2 value)
    {
        float newScrollPosition = _contentPanel.anchoredPosition.y - _padding.top;
        int newFirstVisibleRowIndex = Mathf.Clamp(Mathf.FloorToInt(newScrollPosition / _rowHeight), 0, Mathf.CeilToInt((float)_totalItems / columnsCount) - _rowsPerScreen);

        if (newFirstVisibleRowIndex != _firstVisibleRowIndex)
        {
            UpdateVisibleItems(newFirstVisibleRowIndex);
        }
    }

    private void UpdateVisibleItems(int newFirstVisibleRowIndex)
    {
        int rowsToMove = Mathf.Abs(newFirstVisibleRowIndex - _firstVisibleRowIndex);
        bool scrollingDown = newFirstVisibleRowIndex > _firstVisibleRowIndex;

        for (int i = 0; i < rowsToMove; i++)
        {
            if (scrollingDown)
            {
                if (_firstVisibleRowIndex + _rowsPerScreen < Mathf.CeilToInt((float)_totalItems / columnsCount))
                {
                    MoveRowToBottom();
                }
            }
            else
            {
                if (_firstVisibleRowIndex > 0)
                {
                    MoveRowToTop();
                }
            }
        }
        _firstVisibleRowIndex = newFirstVisibleRowIndex;
    }

    private void MoveRowToBottom()
    {
        RectTransform[] row = _visibleItems[0];
        _visibleItems.RemoveAt(0);
        _visibleItems.Add(row);

        int newRowIndex = _firstVisibleRowIndex + _rowsPerScreen;
        UpdateRowPosition(row, newRowIndex);
        UpdateRowContent(row, newRowIndex);

        _firstVisibleRowIndex++;
    }

    private void MoveRowToTop()
    {
        RectTransform[] row = _visibleItems[_visibleItems.Count - 1];
        _visibleItems.RemoveAt(_visibleItems.Count - 1);
        _visibleItems.Insert(0, row);

        _firstVisibleRowIndex--;
        UpdateRowPosition(row, _firstVisibleRowIndex);
        UpdateRowContent(row, _firstVisibleRowIndex);
    }

    private void UpdateRowPosition(RectTransform[] row, int rowIndex)
    {
        for (int col = 0; col < columnsCount; col++)
        {
            if (row[col] != null)
            {
                SetupItemTransform(row[col], rowIndex, col);
            }
        }
    }

    private void UpdateRowContent(RectTransform[] row, int rowIndex)
    {
        for (int col = 0; col < columnsCount; col++)
        {
            int itemIndex = rowIndex * columnsCount + col;
            if (itemIndex < _totalItems && row[col] != null)
            {
                row[col].gameObject.SetActive(true);
                UpdateItemContent(row[col], _filteredCells[itemIndex]);
            }
            else if (row[col] != null)
            {
                // Ẩn các item thừa
                row[col].gameObject.SetActive(false);
            }
        }
    }
    public void Reset()
    {
        // Hủy đăng ký sự kiện
        if (_scrollRect != null)
        {
            _scrollRect.onValueChanged.RemoveListener(OnScrollValueChanged);
        }

        // Hủy tất cả các GameObject đã tạo
        foreach (var row in _visibleItems)
        {
            foreach (var item in row)
            {
                if (item != null)
                {
                    Destroy(item.gameObject);
                }
            }
        }

        // Xóa danh sách các item đang hiển thị
        _visibleItems.Clear();

        // Reset các biến
        _filteredCells = null;
        _totalItems = 0;
        _firstVisibleRowIndex = 0;
        _currentView = (null, null);

        // Reset các bộ lọc
        _currentNameFilter = null;
        _currentStarFilter = 0;
        _currentTypeFilter = TypeRune.UnitShard;

        if (_contentPanel != null)
        {
            _contentPanel.anchoredPosition = Vector2.zero;
            _contentPanel.sizeDelta = new Vector2(_contentPanel.sizeDelta.x, 0);
        }


        Cells = null;
    }
}