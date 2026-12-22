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
    private float _delayTimer;

    private const float TOLERANCE = 0.0001f;

    private void Start()
    {
        if (wayPoints == null || wayPoints.Count == 0 || wayPoints[0] == null)
        {
            enabled = false;
            return;
        }
        defaultPos = wayPoints[0].position;
        transform.position = defaultPos;
        _delayTimer = delayTime;
        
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
        if (_delayTimer > 0f)
        {
            _delayTimer -= Time.deltaTime;
            return;
        }
        Move();
    }

    private void StartFirstTransition()
    {
        if (_isFadingIn || anim == null || anim.Skeleton == null) return;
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
    }

    private void StartEndTransition()
    {
        if (_isFadingOut || anim == null || anim.Skeleton == null) return;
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
    }

    private void Move()
    {
        if (wayPoints == null || wayPoints.Count == 0) return;
        var hasSkeleton = anim != null && anim.Skeleton != null;
        if (wayPointIndex < 1 && hasSkeleton && anim.Skeleton.A < 0.99f && !_isFadingIn)
        {
            StartFirstTransition();
        }

        if (wayPoints.Count >= 2 && wayPointIndex == wayPoints.Count - 2 && hasSkeleton && anim.Skeleton.A > 0.01f && !_isFadingOut)
        {
            StartEndTransition();
        }

        if (wayPointIndex < wayPoints.Count)
        {
            var waypoint = wayPoints[wayPointIndex];
            if (waypoint == null)
            {
                wayPointIndex += 1;
                return;
            }
            var targetPos = waypoint.position;
            var nextPos = Vector2.MoveTowards(
                transform.position,
                targetPos,
                moveSpeed * Time.deltaTime);
            transform.position = new Vector3(nextPos.x, nextPos.y, 0f);

            if (Mathf.Abs(nextPos.x - targetPos.x) < TOLERANCE &&
                Mathf.Abs(nextPos.y - targetPos.y) < TOLERANCE)
            {
                wayPointIndex += 1;
            }
        }
        else
        {
            wayPointIndex = 0;
            transform.position = defaultPos;
            KillFadeTween();
            if (hasSkeleton)
            {
                anim.Skeleton.A = 0f;
            }
        }
    }
    
}
