using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using Spine.Unity;
using UnityEngine;

public class NPCWalkController : MonoBehaviour
{

    public List<Transform> wayPoints;

    public float moveSpeed = 0.2f;
    public float delayTime = 0.0f;

    private int wayPointIndex = 0;

    private Vector3 defaultPos;
    private SkeletonAnimation anim;
    private Tween _fadeTween;
    private bool _isFadingIn;
    private bool _isFadingOut;

    private static float TOLERANCE = 0.0001f;

    private void Start()
    {
        if (wayPoints == null || wayPoints.Count == 0 || wayPoints[0] == null)
        {
            enabled = false;
            return;
        }
        defaultPos = wayPoints[0].transform.position;
        transform.position = defaultPos;
        
        anim = transform.GetComponent<SkeletonAnimation>();
        if (anim != null && anim.Skeleton != null)
        {
            anim.Skeleton.A = 0f;
        }
    }

    private void OnDisable()
    {
        KillFadeTween();
    }

    private void OnDestroy()
    {
        KillFadeTween();
        DOTween.Kill(this);
    }

    private void KillFadeTween()
    {
        if (_fadeTween != null && _fadeTween.IsActive())
        {
            _fadeTween.Kill(false);
        }
        _fadeTween = null;
        _isFadingIn = false;
        _isFadingOut = false;
    }

    private void Update()
    {
        if (wayPoints == null || wayPoints.Count == 0) return;
        StartCoroutine(IE_DelayMove(delayTime));
    }

    private IEnumerator IE_FirstTransition()
    {
        if (_isFadingIn || anim == null || anim.Skeleton == null) yield break;
        KillFadeTween();
        _isFadingIn = true;
        _fadeTween = DOTween.To(
                () => (anim != null && anim.Skeleton != null) ? anim.Skeleton.A : 0f,
                x => { if (anim != null && anim.Skeleton != null) anim.Skeleton.A = x; },
                1f,
                2f)
            .SetEase(Ease.OutQuad)
            .SetTarget(this)
            .OnComplete(() => _isFadingIn = false)
            .OnKill(() => _isFadingIn = false);
        yield return _fadeTween.WaitForCompletion();
    }


    private IEnumerator IE_EndTransition()
    {
        if (_isFadingOut || anim == null || anim.Skeleton == null) yield break;
        KillFadeTween();
        _isFadingOut = true;
        _fadeTween = DOTween.To(
                () => (anim != null && anim.Skeleton != null) ? anim.Skeleton.A : 1f,
                x => { if (anim != null && anim.Skeleton != null) anim.Skeleton.A = x; },
                0f,
                2f)
            .SetEase(Ease.OutQuad)
            .SetTarget(this)
            .OnComplete(() => _isFadingOut = false)
            .OnKill(() => _isFadingOut = false);
        yield return _fadeTween.WaitForCompletion();
    }

    private IEnumerator IE_DelayMove(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (this == null || !isActiveAndEnabled) yield break;
        Move();
        yield return null;
    }

    private void Move()
    {
        if (wayPoints == null || wayPoints.Count == 0) return;
        if (wayPointIndex < 1 && anim != null && anim.Skeleton != null && anim.Skeleton.A < 0.99f && !_isFadingIn)
        {
            StartCoroutine(IE_FirstTransition());
        }

        if (wayPoints.Count >= 2 && wayPointIndex == wayPoints.Count - 2 && anim != null && anim.Skeleton != null && anim.Skeleton.A > 0.01f && !_isFadingOut)
        {
            StartCoroutine(IE_EndTransition());
        }

        if (wayPointIndex < wayPoints.Count)
        {
            if (wayPoints[wayPointIndex] == null)
            {
                wayPointIndex += 1;
                return;
            }
            transform.position = Vector2.MoveTowards(
                transform.position,
                wayPoints[wayPointIndex].transform.position,
                moveSpeed * Time.deltaTime);

            var waypointPosition = new Vector3(wayPoints[wayPointIndex].transform.position.x,
                wayPoints[wayPointIndex].transform.position.y, 0f);
            
            if (
                // transform.position == waypointPosition
                CompareVector3(transform.position,waypointPosition)
                )
            {
                wayPointIndex += 1;
            }

        }
        else
        {
            wayPointIndex = 0;
            transform.position = defaultPos;
            KillFadeTween();
            if (anim != null && anim.Skeleton != null)
            {
                anim.Skeleton.A = 0f;
            }
        }


    }

    private static bool CompareVector3(Vector3 v1, Vector3 v2)
    {
        bool isEqual(double a, double b)
        {
            return Math.Abs(a - b) < TOLERANCE;
        }

        return isEqual(v1.x, v2.x) && isEqual(v1.y, v2.y) && isEqual(v1.z, v2.z);
    }
    
}
