using UnityEngine;

// A magnetic contact latch. Geometry opens flat and folds around its four hinges.
public class MagneticClamp : MonoBehaviour
{
    public BoxCollider contactPlate;
    public Transform[] hinges;
    public Vector3[] hingeAxes;
    [Min(1f)] public float degreesPerSecond = 60f;
    public float contactTolerance = 0.04f;
    public bool playersOnly;
    public MagneticPole CapturedBall { get; private set; }
    public float FoldAngle { get; private set; }
    Rigidbody capturedBody;
    RigidbodyConstraints originalConstraints;

    void FixedUpdate()
    {
        if (capturedBody != null && (CapturedBall == null || !CapturedBall.isActiveAndEnabled ||
            CapturedBall.Pole == MagneticPoleState.None)) Release();
        if (capturedBody == null && contactPlate != null)
        {
            foreach (MagneticPole pole in Object.FindObjectsByType<MagneticPole>(FindObjectsSortMode.None))
            {
                if (pole.Pole == MagneticPoleState.None || (playersOnly && pole.fixedNorthPole)) continue;
                Rigidbody body = pole.GetComponent<Rigidbody>();
                SphereCollider sphere = pole.GetComponent<SphereCollider>();
                if (body == null || body.isKinematic || sphere == null) continue;
                Vector3 centre = sphere.transform.TransformPoint(sphere.center);
                Vector3 scale = sphere.transform.lossyScale;
                float radius = sphere.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
                Vector3 local = contactPlate.transform.InverseTransformPoint(centre);
                // Only the top surface counts, not the sides or underside.
                if (local.y < contactPlate.center.y + contactPlate.size.y * 0.5f) continue;
                if ((centre - contactPlate.ClosestPoint(centre)).sqrMagnitude >
                    (radius + contactTolerance) * (radius + contactTolerance)) continue;
                Capture(pole, body);
                break;
            }
        }
        FoldAngle = Mathf.MoveTowards(FoldAngle, capturedBody != null ? 90f : 0f,
            degreesPerSecond * Time.fixedDeltaTime);
        for (int i = 0; hinges != null && i < hinges.Length; i++)
            if (hinges[i] != null) hinges[i].localRotation = Quaternion.AngleAxis(FoldAngle, hingeAxes[i]);
    }

    void Capture(MagneticPole pole, Rigidbody body)
    {
        CapturedBall = pole;
        capturedBody = body;
        originalConstraints = body.constraints;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        // Lock on contact so magnetic forces cannot pull the ball out while folding.
        body.constraints = RigidbodyConstraints.FreezeAll;
        Vector3 restingCentre = contactPlate.bounds.center;
        restingCentre.y = contactPlate.bounds.max.y + pole.GetComponent<Collider>().bounds.extents.y + 0.01f;
        body.position += restingCentre - pole.GetComponent<Collider>().bounds.center;
    }

    void Release()
    {
        if (capturedBody != null) capturedBody.constraints = originalConstraints;
        capturedBody = null;
        CapturedBall = null;
    }

    void OnDisable() { Release(); }
}
