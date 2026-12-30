using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class MagneticFieldZone : MonoBehaviour
{
    [Tooltip("World direction of the force on an N pole. S receives the opposite force.")]
    public Vector3 northDirection = Vector3.forward;
    [UnityEngine.Serialization.FormerlySerializedAs("forceMagnitude")]
    [Min(0f)] public float acceleration = 20f;
    [Tooltip("Horizontal: brake north poles moving along the field axis. Vertical: lift south poles.")]
    public bool selectiveBrakeAndLift;
    [Min(0f)] public float northHoldAcceleration;
    [Header("Gentle Upward Lift")]
    [Min(0.01f)] public float maxRiseSpeed = 1f;
    [Min(0.01f)] public float riseAcceleration = 1f;
    public bool ForcePaused { get; set; }
    BoxCollider volume;
    static readonly System.Collections.Generic.List<MagneticFieldZone> activeFields = new();

    void OnEnable()
    {
        if (!activeFields.Contains(this)) activeFields.Add(this);
    }

    void OnDisable() => activeFields.Remove(this);

    void Awake()
    {
        volume = GetComponent<BoxCollider>();
        volume.isTrigger = true;
    }

    void FixedUpdate()
    {
        if (ForcePaused) return;
        Vector3 direction = northDirection.normalized;
        foreach (MagneticPole pole in Object.FindObjectsByType<MagneticPole>(FindObjectsSortMode.None))
        {
            if (pole.Pole == MagneticPoleState.None) continue;
            Rigidbody body = pole.GetComponent<Rigidbody>();
            if (body == null || body.isKinematic) continue;
            if (!Contains(body.worldCenterOfMass)) continue;
            Vector3 fieldAcceleration = GetFieldAcceleration(pole.Pole, body.linearVelocity, direction);
            if (fieldAcceleration.y > 0.001f)
            {
                // Compensate gravity, then approach a slow upward velocity.
                // At cruising speed the lift balances weight instead of accumulating speed.
                float netVerticalAcceleration = Mathf.Clamp(
                    (maxRiseSpeed - body.linearVelocity.y) / Time.fixedDeltaTime,
                    -riseAcceleration, riseAcceleration);
                fieldAcceleration.y = (body.useGravity ? -Physics.gravity.y : 0f) + netVerticalAcceleration;
            }
            body.AddForce(fieldAcceleration, ForceMode.Acceleration);
        }
    }

    Vector3 GetFieldAcceleration(MagneticPoleState pole, Vector3 velocity, Vector3 direction)
    {
        if (!selectiveBrakeAndLift)
            return direction * acceleration * (pole == MagneticPoleState.N ? 1f : -1f);

        if (direction.y < -0.999f)
            return pole == MagneticPoleState.S ? Vector3.up : Vector3.down * northHoldAcceleration;

        if (pole != MagneticPoleState.N || Mathf.Abs(direction.y) > 0.001f)
            return Vector3.zero;

        Vector3 axis = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
        float forwardSpeed = Mathf.Max(0f, Vector3.Dot(velocity, axis));
        return -axis * Mathf.Min(acceleration, forwardSpeed / Time.fixedDeltaTime);
    }

    public bool Contains(Vector3 point)
    {
        BoxCollider box = volume != null ? volume : GetComponent<BoxCollider>();
        if (!isActiveAndEnabled || box == null || !box.enabled) return false;
        Vector3 local = transform.InverseTransformPoint(point) - box.center;
        Vector3 half = box.size * 0.5f;
        return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
    }

    // Screen the pair from first contact until the sphere has fully cleared the box.
    // The field itself still acts on the centre, preserving its acceleration distance.
    public static bool SuppressesPairMagnetism(Vector3 point, float radius = 0f)
    {
        foreach (var field in activeFields)
        {
            if (!field || !field.isActiveAndEnabled) continue;
            BoxCollider box = field.volume;
            if (!box || !box.enabled) continue;
            if ((box.ClosestPoint(point) - point).sqrMagnitude <= radius * radius) return true;
        }
        return false;
    }

    void OnDrawGizmosSelected()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        if (box == null) return;
        Gizmos.color = new Color(0.1f, 1f, 0.4f, 0.25f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawCube(box.center, box.size);
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(box.center, box.size);
    }
}
