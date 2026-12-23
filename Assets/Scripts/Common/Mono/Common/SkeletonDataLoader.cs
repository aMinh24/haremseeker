using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using HaremSeeker.Core.Assets;
using Spine.Unity;
using UnityEngine;

public class SkeletonDataLoader : MonoBehaviour
{
    public string skeletonAddress;
    public string animationName;
    public bool animationLoop = true;

    private CancellationTokenSource _cts;
    private AssetLease<SkeletonDataAsset> _assetLease;
    private SpineAnimator _spineAnimator;

    private void Start()
    {
        if (string.IsNullOrEmpty(skeletonAddress)) return;
        _cts = new CancellationTokenSource();
        LoadAsync(_cts.Token).Forget();
    }

    private async UniTaskVoid LoadAsync(CancellationToken ct)
    {
        var address = skeletonAddress.StartsWith("@") ? skeletonAddress.Substring(1) : skeletonAddress;
        AssetLease<SkeletonDataAsset> lease = null;
        try
        {
            lease = await AssetService.Instance.AcquireAssetAsync<SkeletonDataAsset>(
                address,
                AssetLifetimeScope.Scene,
                ct);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (ct.IsCancellationRequested || this == null || gameObject == null)
        {
            lease?.Dispose();
            return;
        }

        if (lease == null || lease.Asset == null)
        {
            lease?.Dispose();
            return;
        }

        var skeletonAnimation = GetComponent<SkeletonAnimation>();
        if (skeletonAnimation == null)
        {
            lease.Dispose();
            return;
        }

        _assetLease = lease;
        skeletonAnimation.skeletonDataAsset = lease.Asset;
        skeletonAnimation.Initialize(true);

        _spineAnimator = new SpineAnimator(skeletonAnimation);
        _spineAnimator.AttachAssetLease(_assetLease);
        _spineAnimator.setupDefault(animationLoop, string.IsNullOrEmpty(animationName) ? null : animationName);
    }

    private void OnDestroy()
    {
        if (_cts != null)
        {
            _cts.Cancel();
            _cts.Dispose();
            _cts = null;
        }

        _spineAnimator?.Destroy();
        _spineAnimator = null;

        _assetLease?.Dispose();
        _assetLease = null;
    }
}