using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRGrabInteractable))]
public class Lever : MonoBehaviour
{
    [Header("Angle Range (lever’s local Y rotation)")]
    public float minAngle = -40f;
    public float maxAngle = 40f;

    [Header("Temperature Range")]
    public float minTemp = 60f;
    public float maxTemp = 120f;

    // If we want to track "current temperature" as a separate variable
    public float currentTemp;

    private XRGrabInteractable grabInteractable;

    void Awake()
    {
        grabInteractable = GetComponent<XRGrabInteractable>();
        // We can hook into XRGrabInteractable’s events, e.g. selectEntered, selectExited, etc.
        grabInteractable.selectEntered.AddListener(OnGrab);
        grabInteractable.selectExited.AddListener(OnRelease);
    }

    void Update()
    {
        // If being grabbed and physically moved, sync currentTemp to the handle’s angle
        //if (grabInteractable.isSelected)
        //{
        //    float angleY = transform.localEulerAngles.y;
        //    float clampedAngle = Mathf.Clamp(angleY, minAngle, maxAngle);
        //    //transform.localEulerAngles = new Vector3(0f, clampedAngle, 0f);

        //    // Convert angle -> temperature
        //    float fraction = Mathf.InverseLerp(minAngle, maxAngle, clampedAngle);
        //    currentTemp = Mathf.Lerp(minTemp, maxTemp, fraction);
        //}
        // If not selected, we still can clamp in case anything changed externally
        //else
        //{
        //    ClampRotationToTemperature();
        //}
        //transform.localPosition = Vector3.zero;
    }

    public void SetTemperature(float newTemp)
    {
        // Called by your voice command logic
        currentTemp = Mathf.Clamp(newTemp, minTemp, maxTemp);
        ClampRotationToTemperature();
    }

    void ClampRotationToTemperature()
    {
        // Convert temperature -> angle
        float fraction = Mathf.InverseLerp(minTemp, maxTemp, currentTemp);
        float angleY = Mathf.Lerp(minAngle, maxAngle, fraction);

        // Set local rotation
        Vector3 euler = transform.localEulerAngles;
        euler.y = angleY;
        transform.localEulerAngles = euler;
    }

    private void OnGrab(SelectEnterEventArgs arg)
    {
        // e.g., you can handle haptics or highlight the lever
    }

    private void OnRelease(SelectExitEventArgs arg)
    {
        // e.g., finalize handle position
    }
}