using NaughtyAttributes;
using UnityEngine;

public class DragBehavior : MonoBehaviour
{
    // Start is called before the first frame update
    private Vector3 Previous;
    private Vector3 Current;
    private Vector3 Origin;
    private float DRAG_SPEED = 0.5f;

    private bool isDragging = false;
    [HideInInspector] public bool isEnd = false;
    [HideInInspector] public bool isStart = true;

    private void Start()
    {
        Origin = gameObject.transform.position;
    }

    private void Update()
    {
        CheckMapDragBehavior();
    }
    public void GoToBound(int direction = 1)
    {
        float value;
        if (direction > 0)
        {
            value = -Origin.x;
        }
        else
        {
            value = +Origin.x;
        }
        gameObject.transform.position = new Vector3(
            value,
            gameObject.transform.position.y,
            gameObject.transform.position.z
        );
        isStart = value >= +Origin.x;
        isEnd = value <= -Origin.x;
    }
    private void CheckMapDragBehavior()
    {
        if (Input.GetMouseButton(0))
        {
            Current = (Camera.main.ScreenToWorldPoint(Input.mousePosition));
            if (!isDragging)
            {
                isDragging = true;
                Previous = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            }

        }
        else
        {
            isDragging = false;
        }
        

        if (isDragging)
        {
            var value = Mathf.Clamp(gameObject.transform.position.x - ((Previous.x - Current.x) * DRAG_SPEED), -Origin.x, +Origin.x);
            gameObject.transform.position = new Vector3(
                value,
                gameObject.transform.position.y,
                gameObject.transform.position.z
            );
            Previous = Current;
            isStart = value >= +Origin.x;
            isEnd = value <= -Origin.x;
        }
    }
}
