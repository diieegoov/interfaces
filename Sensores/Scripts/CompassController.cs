using UnityEngine;

public class CompassController : MonoBehaviour
{
    public float rotationSpeed = 5f;
    public float compassOffset = 0f;

    void Start()
    {
        Screen.orientation = ScreenOrientation.LandscapeLeft;

        Input.location.Start();
        Input.compass.enabled = true;
    }

    void Update()
    {
        if (Input.location.status != LocationServiceStatus.Running)
            return;

        float heading = Input.compass.trueHeading;

        Quaternion targetRotation = Quaternion.Euler(
            0f, -heading + compassOffset, 0f
        );

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            Time.deltaTime * rotationSpeed
        );
    }

    void OnDestroy()
    {
        Input.compass.enabled = false;
        Input.location.Stop();
    }
}