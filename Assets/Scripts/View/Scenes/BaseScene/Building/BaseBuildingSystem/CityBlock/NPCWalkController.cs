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

    private static float TOLERANCE = 0.0001f;

    private void Start()
    {
        defaultPos = wayPoints[0].transform.position;
        transform.position = wayPoints[0].transform.position;
        
        anim = transform.GetComponent<SkeletonAnimation>();
        anim.Skeleton.A = 0f;
    }

    private void Update()
    {

        StartCoroutine(IE_DelayMove(delayTime));
    }

    private IEnumerator IE_FirstTransition()
    {
        Tween tw = DOTween.To(() => 0f, x => anim.Skeleton.A = x, 1f, 2f).SetEase(Ease.OutQuad);
        yield return tw.WaitForCompletion();
    }


    private IEnumerator IE_EndTransition()
    {
        Tween tw = DOTween.To(() => 1f, x => anim.Skeleton.A = x, 0f, 2f).SetEase(Ease.OutQuad);
        yield return tw.WaitForCompletion();
    }

    private IEnumerator IE_DelayMove(float delay)
    {
        yield return new WaitForSeconds(delay);
        Move();
        yield return null;
    }

    private void Move()
    {
        if (wayPointIndex < 1)
        {
            StartCoroutine(IE_FirstTransition());
        }

        if (wayPointIndex == wayPoints.Count - 2)
        {
            StartCoroutine(IE_EndTransition());
        }

        if (wayPointIndex < wayPoints.Count)
        {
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
            anim.Skeleton.A = 0f;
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
