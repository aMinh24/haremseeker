using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class ArrowDrawer : MonoBehaviour
{
    public Transform startPoint;
    public Transform controlPoint;
    public Transform endPoint;
    public GameObject dotPrefab;
    public GameObject arrowheadPrefab;
    public int segmentCount = 100; // Higher count for smoother curve

    [Header("Mobile")]
    public float mobileDotSpacing = 0.5f;
    public float mobileArrowHeadSize = 1.0f;
    public float mobileArrowDotSize = 1.0f;

    [Header("Tablet")]
    public float tabletDotSpacing = 0.5f;
    public float tabletArrowHeadSize = 1.0f;
    public float tabletArrowDotSize = 1.0f;

    private float dotSpeed = 0.8f;
    private List<Vector3> bezierPoints = new List<Vector3>();
    private List<float> bezierDistances = new List<float>();

    private GameObject arrowheadInstance;
    private List<GameObject> dots = new List<GameObject>();
    private string _lineSortingLayer;
    private string _headSortingLayer;
    private LineRenderer lineRenderer;

    private float headSize => Common.IsTablet ? tabletArrowHeadSize : mobileArrowHeadSize;
    private float dotSize => Common.IsTablet ? tabletArrowDotSize : mobileArrowDotSize;
    private float dotSpace => Common.IsTablet ? tabletDotSpacing : mobileDotSpacing;

    private void Start()
    {
        if (arrowheadPrefab != null)
        {
            arrowheadInstance = Instantiate(arrowheadPrefab, transform);
            arrowheadInstance.SetActive(true);
        }

        lineRenderer = GetComponent<LineRenderer>();

        GenerateBezierCurve();
        InstantiateDots();

        if (_lineSortingLayer != null) SetSortingLayer(_lineSortingLayer, _headSortingLayer);
    }

    private void Update()
    {
        MoveDots();
    }

    private void GenerateBezierCurve()
    {
        bezierPoints.Clear();
        bezierDistances.Clear();

        bezierPoints.Add(startPoint.position);
        float totalLength = 0;

        for (int i = 1; i <= segmentCount; i++)
        {
            float t = i / (float)segmentCount;
            Vector3 point = CalculateBezierPoint(t, startPoint.position, controlPoint.position, endPoint.position);
            bezierPoints.Add(point);

            float distance = Vector3.Distance(bezierPoints[i - 1], point);
            bezierDistances.Add(totalLength + distance);
            totalLength += distance;
        }
    }

    private void InstantiateDots()
    {
        ClearDots();

        float accumulatedLength = 0;

        while (accumulatedLength < bezierDistances[bezierDistances.Count - 1])
        {
            Vector3 position = GetPositionAtDistance(accumulatedLength);
            var dot = Instantiate(dotPrefab, position, Quaternion.identity, transform);
            dot.transform.localScale = new Vector3(dotSize, dotSize, dotSize);
            dot.SetActive(true);
            dots.Add(dot);

            accumulatedLength += dotSpace;
        }

        PositionArrowhead();
    }

    private void ClearDots()
    {
        foreach (var dot in dots)
        {
            Destroy(dot);
        }
        dots.Clear();
    }

    private void MoveDots()
    {
        for (int i = 0; i < dots.Count; i++)
        {
            GameObject dot = dots[i];
            Vector3 currentPos = dot.transform.position;
            float currentDistance = GetDistanceAlongCurve(currentPos);
            float newDistance = currentDistance + dotSpeed * Time.deltaTime;

            if (newDistance > bezierDistances[bezierDistances.Count - 1])
            {
                newDistance -= bezierDistances[bezierDistances.Count - 1];
            }

            dot.transform.position = GetPositionAtDistance(newDistance);
        }
    }

    private Vector3 CalculateBezierPoint(float t, Vector3 p0, Vector3 p1, Vector3 p2)
    {
        float u = 1 - t;
        float tt = t * t;
        float uu = u * u;
        Vector3 p = uu * p0;
        p += 2 * u * t * p1;
        p += tt * p2;
        return p;
    }

    private Vector3 GetPositionAtDistance(float distance)
    {
        for (int i = 0; i < bezierDistances.Count - 1; i++)
        {
            if (distance >= bezierDistances[i] && distance <= bezierDistances[i + 1])
            {
                float segmentT = (distance - bezierDistances[i]) / (bezierDistances[i + 1] - bezierDistances[i]);
                return Vector3.Lerp(bezierPoints[i], bezierPoints[i + 1], segmentT);
            }
        }

        return bezierPoints[0];
    }

    private float GetDistanceAlongCurve(Vector3 position)
    {
        for (int i = 0; i < bezierPoints.Count - 1; i++)
        {
            if (Vector3.Distance(position, bezierPoints[i]) <= Vector3.Distance(bezierPoints[i], bezierPoints[i + 1]))
            {
                return bezierDistances[i] + Vector3.Distance(bezierPoints[i], position);
            }
        }

        return 0;
    }

    private void PositionArrowhead()
    {
        if (arrowheadInstance == null) return;
        Vector3 direction = (endPoint.position - controlPoint.position).normalized;
        arrowheadInstance.transform.position = endPoint.position;
        arrowheadInstance.transform.rotation = Quaternion.LookRotation(Vector3.forward, direction);
        arrowheadInstance.transform.localScale = new Vector3(headSize, headSize, headSize);
    }

    public void SetSortingLayer(string sortingLayer)
    {
        SetSortingLayer(sortingLayer, sortingLayer);
    }

    public void SetSortingLayer(string arrowLineSortingLayer, string arrowHeadSortingLayer)
    {
        if (lineRenderer == null)
        {
            _lineSortingLayer = arrowLineSortingLayer;
            _headSortingLayer = arrowHeadSortingLayer;
            return;
        }

        lineRenderer.sortingLayerName = arrowLineSortingLayer;

        var arrowHead = arrowheadInstance.GetComponent<SpriteRenderer>();
        arrowHead.sortingLayerName = arrowHeadSortingLayer;
        arrowHead.sortingOrder = 1;

        foreach (var dot in dots)
        {
            var dotSpriteRenderer = dot.GetComponent<SpriteRenderer>();
            dotSpriteRenderer.sortingLayerName = arrowLineSortingLayer;
        }

        _lineSortingLayer = null;
        _headSortingLayer = null;
    }
}
