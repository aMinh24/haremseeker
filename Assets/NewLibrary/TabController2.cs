using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HaremSeeker.Core.UI;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.UI;

public class TabController2 : MonoBehaviour
{
    [SerializeField] private GameObject[] _pages;
    [SerializeField] private AssetReferenceGameObject[] _pageRefs;
    [SerializeField] private Transform _pageContainer;
    [SerializeField] private ScrollRect _listPages;
    [SerializeField] private float[] _posY;
    [SerializeField] private RectTransform _selectObj;

    private int _currentPage = -1;
    private CancellationTokenSource _loadCts;
    private readonly HashSet<int> _loadingPages = new HashSet<int>();

    private void Awake()
    {
        _loadCts = new CancellationTokenSource();
        EnsurePagesCapacity();
    }

    private void Start()
    {
        OpenPage(0);
    }

    private void OnDestroy()
    {
        if (_loadCts != null)
        {
            _loadCts.Cancel();
            _loadCts.Dispose();
            _loadCts = null;
        }
        _loadingPages.Clear();

        if (_pageRefs != null)
        {
            for (var i = 0; i < _pageRefs.Length; i++)
            {
                var pageRef = _pageRefs[i];
                if (pageRef != null && pageRef.RuntimeKeyIsValid())
                {
                    UIManager.Instance.ReleaseSubViewPrefab(pageRef);
                }
            }
        }
    }

    private void EnsurePagesCapacity()
    {
        var refCount = _pageRefs != null ? _pageRefs.Length : 0;
        if (_pages == null)
        {
            _pages = new GameObject[refCount];
        }
        else if (_pages.Length < refCount)
        {
            Array.Resize(ref _pages, refCount);
        }
    }

    public void OpenPage(int index)
    {
        EnsurePagesCapacity();
        var maxCount = _pages != null ? _pages.Length : 0;
        if (index < 0 || index >= maxCount) return;
        if (_currentPage == index) return;

        if (_currentPage >= 0 && _currentPage < maxCount && _pages[_currentPage] != null)
        {
            _pages[_currentPage].SetActive(false);
        }

        _currentPage = index;
        UpdateSidebarHighlight(index);

        if (_pages[index] != null)
        {
            _pages[index].SetActive(true);
            return;
        }

        if (_pageRefs != null && index < _pageRefs.Length)
        {
            var pageRef = _pageRefs[index];
            if (pageRef != null && pageRef.RuntimeKeyIsValid() && _loadingPages.Add(index))
            {
                LoadPageAsync(index, pageRef).Forget();
            }
        }
    }

    private void UpdateSidebarHighlight(int index)
    {
        if (_listPages != null && _listPages.content != null)
        {
            var content = _listPages.content;
            for (var i = 0; i < content.childCount; i++)
            {
                var child = content.GetChild(i);
                if (child == null) continue;

                var isSelected = i == index;
                if (child.TryGetComponent<CanvasGroup>(out var cg))
                {
                    cg.alpha = isSelected ? 1f : 0.5f;
                }
                if (child.TryGetComponent<Image>(out var img))
                {
                    img.color = SetAlphaColorImg(img.color, isSelected ? 0f : (i % 2 == 0 ? 0.35f : 0f));
                }
            }
        }

        if (_selectObj != null && _posY != null && index >= 0 && index < _posY.Length)
        {
            _selectObj.anchoredPosition = new Vector2(_selectObj.anchoredPosition.x, _posY[index]);
        }
    }

    private async UniTaskVoid LoadPageAsync(int index, AssetReferenceGameObject pageRef)
    {
        if (_loadCts == null) _loadCts = new CancellationTokenSource();
        var ct = _loadCts.Token;
        GameObject instance = null;

        try
        {
            var parent = _pageContainer != null ? _pageContainer : transform;
            instance = await UIManager.Instance.InstantiateSubViewAsync(pageRef, parent, ct);
        }
        catch (OperationCanceledException)
        {
            if (instance != null) Destroy(instance);
            return;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[TabController2] Failed to load lazy page {index}: {ex.Message}");
            return;
        }
        finally
        {
            _loadingPages.Remove(index);
        }

        if (this == null || ct.IsCancellationRequested)
        {
            if (instance != null) Destroy(instance);
            return;
        }

        if (instance == null) return;

        instance.SetLayerRecursively(LayerMask.NameToLayer("Modal"), LayerMask.NameToLayer("FX"));
        EnsurePagesCapacity();
        _pages[index] = instance;
        instance.SetActive(_currentPage == index);
    }

    public void CloseModal() => ModalController.Instance?.CloseModal();

    private Color SetAlphaColorImg(Color color, float alpha)
    {
        return new Color(color.r, color.g, color.b, alpha);
    }
}
