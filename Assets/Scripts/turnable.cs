using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class turnable : MonoBehaviour
{
    public float speed = 1;
    private float yAngle;

    // Start is called before the first frame update
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {
        yAngle = Time.deltaTime * speed;
        transform.Rotate(0, yAngle, 0, Space.World);
    }
}
