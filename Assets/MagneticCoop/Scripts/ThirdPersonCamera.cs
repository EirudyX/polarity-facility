using UnityEngine;

public class ThirdPersonCamera : MonoBehaviour
{
    [Header("Target")]
    public Transform target;
    public MonoBehaviour controller;

    [Header("Follow")]
    public float distance = 7f;
    public float height = 2.5f;
    public float lookAtHeight = 0.5f;

    Vector3 smoothVelocity;

    void LateUpdate()
    {
        if (target == null || controller == null) return;
        ILookController look = controller as ILookController;
        if (look == null) return;

        Quaternion rotation = Quaternion.Euler(look.Pitch, look.Yaw, 0f);
        Vector3 desiredPosition = target.position - (rotation * Vector3.forward * distance) + Vector3.up * height;
        transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref smoothVelocity, 0.12f);
        Vector3 lookTarget = target.position + Vector3.up * lookAtHeight;
        transform.LookAt(lookTarget);
    }
}
