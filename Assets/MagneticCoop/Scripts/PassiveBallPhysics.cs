using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
public class PassiveBallPhysics : MonoBehaviour
{
    public float linearDamping;
    public float angularDamping = 0.01f;
    public float dynamicFriction = 0.1f;
    public float staticFriction = 0.15f;
    public float bounciness;
    public float rollingDeceleration = 1.5f;
    public float rollRadius = 0.5f;
    Rigidbody body;
    PhysicsMaterial contactMaterial;
    bool grounded;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.linearDamping = linearDamping;
        body.angularDamping = angularDamping;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        contactMaterial = new PhysicsMaterial("PassiveBallContact");
        contactMaterial.dynamicFriction = dynamicFriction;
        contactMaterial.staticFriction = staticFriction;
        contactMaterial.bounciness = bounciness;
        contactMaterial.frictionCombine = PhysicsMaterialCombine.Minimum;
        contactMaterial.bounceCombine = PhysicsMaterialCombine.Minimum;
        GetComponent<Collider>().sharedMaterial = contactMaterial;
    }

    void FixedUpdate()
    {
        if (grounded && !body.isKinematic)
        {
            Vector3 horizontal = Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up);
            Vector3 slowed = Vector3.MoveTowards(horizontal, Vector3.zero,
                rollingDeceleration * Time.fixedDeltaTime);
            body.AddForce(slowed - horizontal, ForceMode.VelocityChange);
            body.angularVelocity = Vector3.MoveTowards(body.angularVelocity, Vector3.zero,
                rollingDeceleration * Time.fixedDeltaTime / Mathf.Max(rollRadius, 0.001f));
        }
        grounded = false;
    }

    void OnCollisionEnter(Collision collision) { CheckGround(collision); }
    void OnCollisionStay(Collision collision) { CheckGround(collision); }

    void CheckGround(Collision collision)
    {
        for (int i = 0; i < collision.contactCount; i++)
            if (Vector3.Dot(collision.GetContact(i).normal, Vector3.up) > 0.5f)
            {
                grounded = true;
                return;
            }
    }

    void OnDestroy()
    {
        if (contactMaterial != null) Destroy(contactMaterial);
    }
}
