using System;
using System.Collections;
using System.Linq;
using DG.Tweening;
using UnityEngine;

public class ResourceToolTipAnimation : MonoBehaviour
{
    public ResourceTooltip rsTooltip;

    private GameObject _resourcePrefab;

    // private Dictionary<string,int> _resourceDict;

    void Start()
    {
        _resourcePrefab = rsTooltip.Resource2D.gameObject;
    }

    public void Run(
        string resourceId,
        int resourceQuantity,
        Transform targetTrans,
        int stepIndexFromLast,
        float delayDuration = 0.0015f,
        Action onCompleteCb = null
        )
    {
        StartCoroutine(IE_Animation(resourceId, resourceQuantity, targetTrans, stepIndexFromLast, delayDuration, onCompleteCb));
    }

    private IEnumerator IE_Animation(string resourceId, int quantity, Transform targetTrans, int stepIndexFromLast, float delayDuration, Action onCompleteCb = null)
    {
        var rs = CreateResourceIcon(resourceId);
        print($"created {resourceId} | {quantity} ");

        // "navigate" resources to dropzone
        var mainSeq = DOTween.Sequence();
        float MIN_SPREAD = 0.5f;
        float MAX_SPREAD = 0.5f;

        float xPos = UnityEngine.Random.Range(transform.position.x - MIN_SPREAD, transform.position.x + MAX_SPREAD);
        float yPos = UnityEngine.Random.Range(transform.position.y - MIN_SPREAD, transform.position.y + MAX_SPREAD);
        float zPos = UnityEngine.Random.Range(transform.position.z - MIN_SPREAD, transform.position.z + MAX_SPREAD);

        var spreadPos = new Vector3(xPos, yPos, zPos);

        float initSpreadDuration = 0.5f;
        var initSpread = rs.transform
            .DOMove(spreadPos, initSpreadDuration)
            .SetEase(Ease.OutCirc);

        mainSeq.Append(initSpread);

        float moveToTargetDuration = 0.75f;
        // print("move to target duration " + stepIndexFromLast * initSpreadDuration);

        float moveToTargetDelay = (stepIndexFromLast * delayDuration);
        // print("move to target delay " + moveToTargetDelay);
        // print("stepIndexFromLast " + stepIndexFromLast);

        var moveToTarget = rs.transform
            .DOMove(targetTrans.position, moveToTargetDuration)
            .SetEase(Ease.InOutQuart)
            .SetDelay(moveToTargetDelay);

        moveToTarget.onComplete = () =>
        {
            var seq = DOTween.Sequence();

            var animOut = targetTrans
                .DOScale(new Vector3(1.2f, 1.2f, 1.2f), 0.05f);
            var animIn = targetTrans
                .DOScale(new Vector3(1f, 1f, 1f), 0.05f);

            seq.Append(animOut).Append(animIn);
        };

        mainSeq.Append(moveToTarget);

        var fadeOutDuration = 0.05f;
        var fadeOut = rs.GetComponent<SpriteRenderer>()
            .DOFade(0, fadeOutDuration);

        mainSeq.Insert((initSpreadDuration + moveToTargetDuration + moveToTargetDelay - (fadeOutDuration)), fadeOut);

        mainSeq.onComplete = () =>
        {
            if (onCompleteCb != null)
            {
                // Logger.Info("Animation Compelte", resourceId);
                onCompleteCb.Invoke();
            }

            Destroy(rs);
        };

        yield return null;
    }

    private GameObject CreateResourceIcon(string resourceId)
    {
        var rs = Instantiate(_resourcePrefab, transform);

        var rsSpriteRenderer = rs.GetComponent<SpriteRenderer>();

        rsSpriteRenderer.sortingLayerName = "Rune";
        rsSpriteRenderer.sortingOrder = 31;

        StartCoroutine(Common.RenderResourceIcon(resourceId, rsSpriteRenderer));

        var rsIconTrans = rs.transform;
        var rsIconRectTrans = rsIconTrans.GetComponent<RectTransform>();
        rsIconRectTrans.anchorMin = new Vector2(0.5f, 0.5f);
        rsIconRectTrans.anchorMax = new Vector2(0.5f, 0.5f);
        rsIconRectTrans.pivot = new Vector2(0.5f, 0.5f);

        rsIconTrans.localScale = new Vector3(250f, 250f, 250f);

        rs.AddComponent<BoxCollider2D>();
        rs.tag = "ResourceIcon";

        return rs;
    }
}
