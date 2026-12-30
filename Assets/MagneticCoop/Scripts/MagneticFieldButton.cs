using UnityEngine;

[DefaultExecutionOrder(-200)]
public class MagneticFieldButton : MonoBehaviour
{
    public MagneticFieldZone targetField;
    public BoxCollider buttonCollider;
    public float pressDepth = 0.15f;
    public float transitionSeconds = 1f;
    [Tooltip("Optional relay. Start with the key and a player together, then hold with the key alone.")]
    public MagneticPole holdNorth;
    public bool NorthOnPad { get; private set; }
    public bool PlayerOnPad { get; private set; }
    public bool IsPressed { get; private set; }
    public float Progress { get; private set; }
    Vector3 restPosition;
    Quaternion fieldRestRotation;
    Vector3 fieldRestDirection;

    void Awake()
    {
        restPosition = transform.position;
        if (targetField != null)
        {
            fieldRestRotation = targetField.transform.rotation;
            fieldRestDirection = targetField.northDirection.normalized;
        }
    }

    void FixedUpdate()
    {
        IsPressed = false;
        if (buttonCollider == null || targetField == null) return;
        if (holdNorth)
        {
            // The load cell is flush with a continuous floor. Only the visual face travels.
            var area = buttonCollider.bounds;
            NorthOnPad = PlayerOnPad = false;
            bool northReady = false, playerReady = false;
            foreach (var pole in Object.FindObjectsByType<MagneticPole>(FindObjectsSortMode.None))
            {
                if (!pole.TryGetComponent<SphereCollider>(out var shell) || !shell.enabled) continue;
                var b = shell.bounds;
                if (Mathf.Abs(b.min.y - area.max.y) > .065f ||
                    Mathf.Abs(b.center.x - area.center.x) > area.extents.x ||
                    Mathf.Abs(b.center.z - area.center.z) > area.extents.z) continue;
                // Keep braking during touchdown. Rotating on first contact removes
                // the horizontal force while the rider is still sliding.
                bool settled = shell.attachedRigidbody && shell.attachedRigidbody.linearVelocity.sqrMagnitude < .25f;
                if (pole == holdNorth) { NorthOnPad = true; northReady = settled; }
                else if (!pole.fixedNorthPole) { PlayerOnPad = true; playerReady |= settled; }
            }
            IsPressed = NorthOnPad && (Progress >= 1f ||
                (PlayerOnPad && (Progress > 0 || (northReady && playerReady))));
        }
        else CheckOrdinaryPlate();
        Progress = Mathf.MoveTowards(Progress, IsPressed ? 1f : 0f,
            Time.fixedDeltaTime / Mathf.Max(0.05f, transitionSeconds));
        targetField.ForcePaused = Progress > 0f && Progress < 1f;
        transform.position = restPosition - Vector3.up * (pressDepth * Progress);
        Vector3 axis = Vector3.Cross(fieldRestDirection, Vector3.down);
        if (axis.sqrMagnitude < 0.001f) axis = Vector3.right;
        Quaternion turn = Quaternion.AngleAxis(90f * Progress, axis.normalized);
        targetField.transform.rotation = turn * fieldRestRotation;
        targetField.northDirection = Vector3.Slerp(fieldRestDirection, Vector3.down, Progress).normalized;
    }

    void CheckOrdinaryPlate()
    {
        foreach (var pole in Object.FindObjectsByType<MagneticPole>(FindObjectsSortMode.None))
        {
            var sphere = pole.GetComponent<SphereCollider>();
            if (sphere == null || !sphere.enabled) continue;
            var bounds = sphere.bounds;
            foreach (Collider surface in GetComponentsInChildren<Collider>())
            {
                if (!surface.enabled || surface.isTrigger) continue;
                var plate = surface.bounds;
                float bottom = bounds.min.y;
                if (bounds.center.x >= plate.min.x && bounds.center.x <= plate.max.x &&
                    bounds.center.z >= plate.min.z && bounds.center.z <= plate.max.z &&
                    bottom >= plate.max.y - 0.12f && bottom <= plate.max.y + 0.08f)
                { IsPressed = true; break; }
            }
            if (IsPressed) break;
        }
    }

    void OnDisable()
    {
        transform.position = restPosition;
        if (targetField == null) return;
        targetField.ForcePaused = false;
        targetField.transform.rotation = fieldRestRotation;
        targetField.northDirection = fieldRestDirection;
    }
}
