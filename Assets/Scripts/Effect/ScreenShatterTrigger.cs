using UnityEngine;

public class ScreenShatterTrigger : MonoBehaviour
{
    [SerializeField] private Transform shatterTransform;

    // Update is called once per frame
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.T))
        {
            shatterTransform.gameObject.SetActive(true);
        }
    }
}
