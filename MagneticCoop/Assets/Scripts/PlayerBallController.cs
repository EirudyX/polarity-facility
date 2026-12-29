using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class PlayerBallController : MonoBehaviour, ILookController
{
    [Header("Movement")]
    public float controlAcceleration = 10f;
    [Min(0f)] public float maxControlSpeed = 10f;

    [Header("Magnetic Authority")]
    public float nearRadialAuthority = 0.2f;
    public float authorityNearDistance = 2f;
    public float authorityFarDistance = 6f;

    [Header("Roll")]
    public float rollRadius = 0.5f;

    [Header("Physics")]
    public float linearDamping = 0f;
    public float angularDamping = 0.01f;
    public float dynamicFriction = 0.1f;
    public float staticFriction = 0.15f;
    public float bounciness = 0f;

    [Header("Rolling Resistance")]
    [Tooltip("Ground-only deceleration in metres per second squared.")]
    [Min(0f)] public float rollingDeceleration = 1.5f;
    bool grounded;
    Vector3 distanceStartPosition;
    float lastLandingDistance;
    bool hasLandingDistance;
    bool wasGroundedForDistance;
    bool hasLeftGround;
    float airborneTime;


    [Header("Look")]
    public float lookSensitivity = 0.08f;
    public float minPitch = -60f;
    public float maxPitch = 60f;

    [Header("Camera")]
    public Camera viewCamera;

    public float Yaw { get; private set; }
    public float Pitch { get; private set; }

    Rigidbody rb;
    Vector2 moveInput;
    MagneticPole magnetic;

    void Awake()
    {
        distanceStartPosition = transform.position;
        rb = GetComponent<Rigidbody>();
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        magnetic = GetComponent<MagneticPole>();
        ApplyPhysicsSettings();
    }

    void ApplyPhysicsSettings()
    {
        if (rb == null) return;

        rb.linearDamping = linearDamping;
        rb.angularDamping = angularDamping;

        Collider ballCollider = GetComponent<Collider>();
        if (ballCollider == null) return;

        // Only the main ground remains solid for the keyboard-controlled ball.
        int groundLayer = LayerMask.NameToLayer("Ground");
        if (groundLayer >= 0)
        {
            ballCollider.layerOverridePriority = 100;
            int ballLayer = LayerMask.NameToLayer("MagneticBall");
            int allowed = (1 << groundLayer) | (ballLayer >= 0 ? 1 << ballLayer : 0);
            ballCollider.includeLayers = allowed;
            ballCollider.excludeLayers = ~allowed;
        }
        else
        {
            Debug.LogError("Ground layer is missing; cannot apply ground-only collisions.", this);
        }


        PhysicsMaterial material = new PhysicsMaterial("BallContact");
        material.dynamicFriction = dynamicFriction;
        material.staticFriction = staticFriction;
        material.bounciness = bounciness;
        material.frictionCombine = PhysicsMaterialCombine.Minimum;
        material.bounceCombine = PhysicsMaterialCombine.Minimum;
        ballCollider.sharedMaterial = material;
    }

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        Vector2 look = Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
        Yaw += look.x * lookSensitivity;
        Pitch -= look.y * lookSensitivity;
        Pitch = Mathf.Clamp(Pitch, minPitch, maxPitch);

        float horizontal = ReadAxis(Key.D, Key.A);
        float vertical = ReadAxis(Key.W, Key.S);
        moveInput = Vector2.ClampMagnitude(new Vector2(horizontal, vertical), 1f);

        if (magnetic == null || Keyboard.current == null)
            return;

        if (Keyboard.current.qKey.wasPressedThisFrame)
        {
            magnetic.SetNonMagnetic();
        }

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            magnetic.Toggle();
        }
    }

    void FixedUpdate()
    {
        Camera cam = viewCamera != null ? viewCamera : Camera.main;
        Vector3 forward = cam != null ? cam.transform.forward : transform.forward;
        Vector3 right = cam != null ? cam.transform.right : transform.right;
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        Vector3 worldInput = forward * moveInput.y + right * moveInput.x;
        float inputMagnitude = worldInput.magnitude;
        Vector3 inputDirection = inputMagnitude > 0.0001f ? worldInput / inputMagnitude : Vector3.zero;
        Vector3 inputAcceleration = inputDirection * controlAcceleration * inputMagnitude;

        float radialAuthority = 1f;
        Vector3 radial = Vector3.right;
        if (magnetic != null && magnetic.IsMagneticActive)
        {
            radial = magnetic.MagneticRadial;
            float t = Mathf.InverseLerp(authorityNearDistance, authorityFarDistance, magnetic.MagneticDistance);
            float smoothT = t * t * (3f - 2f * t);
            radialAuthority = Mathf.Lerp(nearRadialAuthority, 1f, smoothT);
        }

        Vector3 parallel = radial * Vector3.Dot(inputAcceleration, radial);
        Vector3 tangentPlane = inputAcceleration - parallel;
        Vector3 controlEffective = tangentPlane + parallel * radialAuthority;
        controlEffective.y = 0f;
        controlEffective.x *= courseDrive.x;
        controlEffective.z *= courseDrive.y;

        controlEffective = LimitControlAcceleration(controlEffective);
        rb.AddForce(controlEffective * rb.mass, ForceMode.Force);
        ApplyRollingResistance();
    }

    Vector3 LimitControlAcceleration(Vector3 acceleration)
    {
        Vector3 velocity = rb.linearVelocity;
        velocity.y = 0f;
        Vector3 delta = acceleration * Time.fixedDeltaTime;
        float deltaSquared = delta.sqrMagnitude;
        if (deltaSquared < 0.000001f) return Vector3.zero;

        // Bound only the velocity added by input. Preserve external boosts,
        // and allow braking or steering while above the control speed limit.
        float limit = Mathf.Max(maxControlSpeed, velocity.magnitude);
        if ((velocity + delta).sqrMagnitude <= limit * limit) return acceleration;
        float dot = Vector3.Dot(velocity, delta);
        float remaining = Mathf.Max(0f, limit * limit - velocity.sqrMagnitude);
        float fraction = (-dot + Mathf.Sqrt(dot * dot + deltaSquared * remaining)) / deltaSquared;
        return acceleration * Mathf.Clamp01(fraction);
    }

    void ApplyRollingResistance()
    {
        UpdateLandingDistance();
        if (grounded)
        {
            Vector3 velocity = rb.linearVelocity;
            Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z);
            Vector3 slowed = Vector3.MoveTowards(horizontal, Vector3.zero,
                rollingDeceleration * Time.fixedDeltaTime);
            rb.AddForce(slowed - horizontal, ForceMode.VelocityChange);

            // Remove spin energy gradually as well, without prescribing rotation.
            rb.angularVelocity = Vector3.MoveTowards(rb.angularVelocity, Vector3.zero,
                rollingDeceleration * Time.fixedDeltaTime / Mathf.Max(rollRadius, 0.001f));
        }
        // Collision callbacks refresh this after each physics simulation.
        grounded = false;
    }

    void OnCollisionEnter(Collision collision)
    {
        CheckGroundContact(collision);
    }

    void OnCollisionStay(Collision collision)
    {
        CheckGroundContact(collision);
    }

    void CheckGroundContact(Collision collision)
    {
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (Vector3.Dot(collision.GetContact(i).normal, Vector3.up) > 0.5f)
            {
                grounded = true;
                return;
            }
        }
    }

    void UpdateLandingDistance()
    {
        if (!grounded)
        {
            airborneTime += Time.fixedDeltaTime;
            // Ignore the initial contact setup and tiny contact interruptions.
            if (airborneTime >= 0.1f) hasLeftGround = true;
        }
        else
        {
            if (!wasGroundedForDistance && hasLeftGround)
            {
                Vector3 displacement = rb.position - distanceStartPosition;
                displacement.y = 0f;
                lastLandingDistance = displacement.magnitude;
                hasLandingDistance = true;
            }
            airborneTime = 0f;
            hasLeftGround = false;
        }
        wasGroundedForDistance = grounded;
    }

    public float HorizontalDistanceFromStart
    {
        get
        {
            Vector3 displacement = (rb != null ? rb.position : transform.position) - distanceStartPosition;
            displacement.y = 0f;
            return displacement.magnitude;
        }
    }

    [System.NonSerialized] public bool courseHud;
    [System.NonSerialized] public Vector2 courseDrive = Vector2.one;
    public float LastLandingDistance => hasLandingDistance ? lastLandingDistance : 0f;

    void OnGUI()
    {
        if (courseHud) return;
        GUIStyle style = new GUIStyle(GUI.skin.box);
        style.fontSize = 18;
        style.alignment = TextAnchor.MiddleLeft;
        style.normal.textColor = Color.white;
        GUI.Box(new Rect(12, 12, 370, 34), "Ò»ºÅÇò¾àÆðµã£º" + HorizontalDistanceFromStart.ToString("F2") + " m", style);
    }

    void OnValidate()
    {
        if (Application.isPlaying)
            ApplyPhysicsSettings();
    }

    float ReadAxis(Key positive, Key negative)
    {
        if (Keyboard.current == null) return 0f;
        float value = 0f;
        if (Keyboard.current[positive].isPressed) value += 1f;
        if (Keyboard.current[negative].isPressed) value -= 1f;
        return value;
    }
}
