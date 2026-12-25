using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DropdownSetting : MonoBehaviour
{
    [Header("UI")]
    public Button button;
    public GameObject dropdownMenu;
    public Transform dropdownListTrans;

    [Header("Dynamic Menu")]
    public GameObject dropdownMenuPrefab;
    [SerializeField] private Transform dropdownMenuParent;

    [HideInInspector]
    public ClickOutsideDetector clickOutsideDetector;

    [Header("Dropdown Item")]
    public Sprite defaultSprite;
    public Sprite activeSprite;

    private readonly List<GameObject> dropdownItemObjectList = new List<GameObject>();
    private bool _itemsRendered;
    private bool _hasSavedMenuPlacement;
    private Vector2 _originalMenuAnchorMin;
    private Vector2 _originalMenuAnchorMax;
    private Vector2 _originalMenuPivot;
    private Vector2 _originalMenuAnchoredPos;
    private static readonly Vector3[] _menuCorners = new Vector3[4];
    private static readonly Vector3[] _canvasCorners = new Vector3[4];

    public List<string> values;
    public Action<int> onSelectionChange;

    private int _selectedItem;

    public int selectedItem
    {
        get => _selectedItem;
        set
        {
            _selectedItem = value;
            onSelectionChange?.Invoke(value);
        }
    }

    [Header("Template")]
    public GameObject dropdownItemTemplate;

    public void Awake()
    {
        if (button != null)
        {
            button.onClick.AddListener(() =>
            {
                var isOpen = dropdownMenu != null && dropdownMenu.activeSelf;
                ToggleMenu(!isOpen);
            });
        }

        TryGetComponent(out clickOutsideDetector);
        if (clickOutsideDetector != null)
        {
            clickOutsideDetector.OnClickOutside = () =>
            {
                ToggleMenu(false);
            };
        }
    }

    private void ToggleMenu(bool isOpen)
    {
        if (isOpen)
        {
            EnsureMenuSpawnedAndRendered();
            if (dropdownMenu != null)
            {
                dropdownMenu.SetActive(true);
                AdjustMenuDirectionToFitCanvas();
            }
        }
        else if (dropdownMenu != null)
        {
            dropdownMenu.SetActive(false);
        }
    }

    public void RenderDropdownItems(Action cb = null)
    {
        // Defer option instantiation (and dynamic menu spawning) until first ToggleMenu(true).
        ClearRenderedItems();
        _itemsRendered = false;
        cb?.Invoke();
    }

    private void EnsureMenuSpawnedAndRendered()
    {
        if (dropdownMenu == null && dropdownMenuPrefab != null)
        {
            var parent = dropdownMenuParent != null ? dropdownMenuParent : transform;
            dropdownMenu = Instantiate(dropdownMenuPrefab, parent, false);
            ResolveMenuChildren();
            dropdownMenu.SetLayerRecursively(gameObject.layer, LayerMask.NameToLayer("FX"));
        }

        if (_itemsRendered || dropdownMenu == null)
        {
            return;
        }

        ResolveMenuChildren();
        if (values == null || dropdownItemTemplate == null || dropdownListTrans == null)
        {
            return;
        }

        _itemsRendered = true;
        ClearRenderedItems();
        dropdownItemTemplate.SetActive(false);

        for (var i = 0; i < values.Count; i++)
        {
            var idx = i;
            var itemLabel = values[i];
            var dropdownItem = Instantiate(dropdownItemTemplate, dropdownListTrans, false);
            dropdownItem.SetActive(true);
            dropdownItemObjectList.Add(dropdownItem);

            if (dropdownItem.TryGetComponent<ButtonBehavior>(out var ddButton) && ddButton.btnText != null)
            {
                ddButton.btnText.text = itemLabel;
            }
            else
            {
                var tmp = dropdownItem.GetComponentInChildren<TextMeshProUGUI>(true);
                if (tmp != null) tmp.text = itemLabel;
            }

            if (dropdownItem.TryGetComponent<Button>(out var itemBtn))
            {
                itemBtn.onClick.AddListener(() =>
                {
                    SetButtonLabel(itemLabel);
                    selectedItem = idx;
                    OnItemSelected(dropdownItem);
                    ToggleMenu(false);
                });
            }
        }

        if (_selectedItem >= 0 && _selectedItem < dropdownItemObjectList.Count)
        {
            OnItemSelected(dropdownItemObjectList[_selectedItem]);
        }

        if (dropdownListTrans is RectTransform listRt)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(listRt);
        }
        if (dropdownMenu.transform is RectTransform menuRt)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(menuRt);
        }
    }

    private void AdjustMenuDirectionToFitCanvas()
    {
        if (dropdownMenu == null || dropdownMenu.transform is not RectTransform menuRt) return;

        if (!_hasSavedMenuPlacement)
        {
            _hasSavedMenuPlacement = true;
            _originalMenuAnchorMin = menuRt.anchorMin;
            _originalMenuAnchorMax = menuRt.anchorMax;
            _originalMenuPivot = menuRt.pivot;
            _originalMenuAnchoredPos = menuRt.anchoredPosition;
        }

        // Restore authored downward placement first before measuring viewport overflow.
        menuRt.anchorMin = _originalMenuAnchorMin;
        menuRt.anchorMax = _originalMenuAnchorMax;
        menuRt.pivot = _originalMenuPivot;
        menuRt.anchoredPosition = _originalMenuAnchoredPos;
        LayoutRebuilder.ForceRebuildLayoutImmediate(menuRt);
        Canvas.ForceUpdateCanvases();

        var parentCanvas = menuRt.parent != null ? menuRt.parent.GetComponentInParent<Canvas>() : null;
        var rootCanvas = parentCanvas != null ? parentCanvas.rootCanvas : null;
        if (rootCanvas == null || rootCanvas.transform is not RectTransform canvasRt) return;

        menuRt.GetWorldCorners(_menuCorners);
        canvasRt.GetWorldCorners(_canvasCorners);

        if (_menuCorners[0].y < _canvasCorners[0].y)
        {
            menuRt.anchorMin = new Vector2(0.5f, 1f);
            menuRt.anchorMax = new Vector2(0.5f, 1f);
            menuRt.pivot = new Vector2(0.5f, 0f);
            menuRt.anchoredPosition = new Vector2(_originalMenuAnchoredPos.x, Mathf.Abs(_originalMenuAnchoredPos.y));
            LayoutRebuilder.ForceRebuildLayoutImmediate(menuRt);
        }
    }

    private void ResolveMenuChildren()
    {
        if (dropdownMenu == null) return;

        if (dropdownListTrans == null)
        {
            var optionsTransform = FindChildByName(dropdownMenu.transform, "DropdownOptions");
            var contentTransform = FindChildByName(dropdownMenu.transform, "Content");
            if (optionsTransform != null)
            {
                dropdownListTrans = optionsTransform;
            }
            else if (contentTransform != null)
            {
                dropdownListTrans = contentTransform;
            }
            else
            {
                var scroll = dropdownMenu.GetComponentInChildren<ScrollRect>(true);
                dropdownListTrans = (scroll != null && scroll.content != null)
                    ? scroll.content
                    : dropdownMenu.transform;
            }
        }

        if (dropdownItemTemplate == null && dropdownListTrans != null)
        {
            var candidate = FindTemplateCandidate(dropdownListTrans, "Template")
                ?? FindTemplateCandidate(dropdownListTrans, "frame_dropdown_item")
                ?? FindTemplateCandidate(dropdownListTrans, "Item")
                ?? FindFirstInteractiveInactiveChild(dropdownListTrans)
                ?? FindTemplateCandidate(dropdownMenu.transform, "Template")
                ?? FindTemplateCandidate(dropdownMenu.transform, "frame_dropdown_item")
                ?? FindTemplateCandidate(dropdownMenu.transform, "Item")
                ?? FindFirstInteractiveInactiveChild(dropdownMenu.transform);

            if (candidate != null)
            {
                dropdownItemTemplate = candidate.gameObject;
            }
        }
    }

    private static bool IsValidItemTemplate(Transform candidate)
    {
        if (candidate == null) return false;
        var hasInteractive = candidate.GetComponent<ButtonBehavior>() != null ||
                             candidate.GetComponent<Button>() != null;
        var hasLabel = candidate.GetComponentInChildren<TextMeshProUGUI>(true) != null;
        return hasInteractive && hasLabel;
    }

    private static Transform FindTemplateCandidate(Transform root, string targetName)
    {
        if (root == null) return null;
        for (var i = 0; i < root.childCount; i++)
        {
            var child = root.GetChild(i);
            if (string.Equals(child.name, targetName, StringComparison.Ordinal) && IsValidItemTemplate(child))
            {
                return child;
            }
            var nested = FindTemplateCandidate(child, targetName);
            if (nested != null) return nested;
        }
        return null;
    }

    private static Transform FindFirstInteractiveInactiveChild(Transform root)
    {
        if (root == null) return null;
        for (var i = 0; i < root.childCount; i++)
        {
            var child = root.GetChild(i);
            if (!child.gameObject.activeSelf && IsValidItemTemplate(child))
            {
                return child;
            }
            var nested = FindFirstInteractiveInactiveChild(child);
            if (nested != null) return nested;
        }
        return null;
    }

    private void ClearRenderedItems()
    {
        for (var i = dropdownItemObjectList.Count - 1; i >= 0; i--)
        {
            var item = dropdownItemObjectList[i];
            if (item != null)
            {
                Destroy(item);
            }
        }
        dropdownItemObjectList.Clear();
    }

    private static Transform FindChildByName(Transform root, string targetName)
    {
        if (root == null) return null;
        for (var i = 0; i < root.childCount; i++)
        {
            var child = root.GetChild(i);
            if (string.Equals(child.name, targetName, StringComparison.Ordinal))
            {
                return child;
            }
            var nested = FindChildByName(child, targetName);
            if (nested != null) return nested;
        }
        return null;
    }

    private void SetButtonLabel(string text)
    {
        if (button == null) return;
        var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null) label.text = text;
    }

    private void OnItemSelected(GameObject selectedGo)
    {
        if (selectedGo == null) return;
        var selectedId = selectedGo.GetInstanceID();
        for (var i = 0; i < dropdownItemObjectList.Count; i++)
        {
            var item = dropdownItemObjectList[i];
            if (item == null) continue;

            var isSelected = item.GetInstanceID() == selectedId;
            if (item.TryGetComponent<Button>(out var itemButton) && itemButton.image != null)
            {
                itemButton.image.sprite = isSelected ? activeSprite : defaultSprite;
            }
            if (item.TryGetComponent<ButtonBehavior>(out var behavior) && behavior.btnText != null)
            {
                behavior.btnText.color = Common.hexColor(isSelected ? "F6D287" : "DBDBDB");
            }
        }
    }

    public void SelectOptionByIndex(int index)
    {
        if (values == null || index < 0 || index >= values.Count) return;
        selectedItem = index;
        SetButtonLabel(values[index]);
        if (index < dropdownItemObjectList.Count && dropdownItemObjectList[index] != null)
        {
            OnItemSelected(dropdownItemObjectList[index]);
        }
    }
}
