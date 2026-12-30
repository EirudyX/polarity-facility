using UnityEngine;


[RequireComponent(typeof(Rigidbody))]
public class GamepadBallController : MonoBehaviour, ILookController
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
    public float lookSpeed = 180f;
    public float minPitch = -60f;
    public float maxPitch = 60f;

    [Header("Camera")]
    public Camera viewCamera;

    public float Yaw { get; private set; }
    public float Pitch { get; private set; }

    Rigidbody rb;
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

        PhysicsMaterial material = new PhysicsMaterial("BallContact");
        material.dynamicFriction = dynamicFriction;
        material.staticFriction = staticFriction;
        material.bounciness = bounciness;
        material.frictionCombine = PhysicsMaterialCombine.Minimum;
        material.bounceCombine = PhysicsMaterialCombine.Minimum;
        ballCollider.sharedMaterial = material;
    }

    void FixedUpdate()
    {
        Vector2 input = ReadMoveInput();

        Camera cam = viewCamera != null ? viewCamera : Camera.main;
        Vector3 forward = cam != null ? cam.transform.forward : Vector3.forward;
        Vector3 right = cam != null ? cam.transform.right : Vector3.right;
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        Vector3 worldInput = forward * input.y + right * input.x;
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
        string value = hasLandingDistance ? lastLandingDistance.ToString("F2") + " m" : "等待落地";
        GUI.Box(new Rect(12, 50, 370, 34), "手柄球 落地点距起点：" + value, style);
    }

    void OnValidate()
    {
        if (Application.isPlaying)
            ApplyPhysicsSettings();
    }

    void Update()
    {
        // South button releases magnetic clamps by disabling polarity.
        if (magnetic != null && (Input.GetKeyDown(KeyCode.JoystickButton0) || Input.GetKeyDown(KeyCode.RightControl)))
            magnetic.SetNonMagnetic();

        Vector2 look = Stick("LookX","LookY",KeyCode.L,KeyCode.J,KeyCode.I,KeyCode.K);
        Yaw += look.x * lookSpeed * Time.deltaTime;
        Pitch -= look.y * lookSpeed * Time.deltaTime;
        Pitch = Mathf.Clamp(Pitch, minPitch, maxPitch);

        if (magnetic != null && (Input.GetKeyDown(KeyCode.JoystickButton2) || Input.GetKeyDown(KeyCode.RightShift)))
        {
            magnetic.Toggle();
        }
    }

    Vector2 ReadMoveInput()
    {


        Vector2 value = Stick("FluxX","FluxY",KeyCode.RightArrow,KeyCode.LeftArrow,KeyCode.UpArrow,KeyCode.DownArrow);

        Vector2 dpad = new Vector2(Input.GetAxisRaw("DpadX"),Input.GetAxisRaw("DpadY"));
        if (value.sqrMagnitude < 0.01f && dpad.sqrMagnitude > 0.01f)
        {
            value = dpad;
        }

        return Vector2.ClampMagnitude(value, 1f);
    }
    static Vector2 Stick(string x,string y,KeyCode right,KeyCode left,KeyCode up,KeyCode down)
    {
        Vector2 v = new Vector2(Input.GetAxisRaw(x),Input.GetAxisRaw(y));
        if(Input.GetKey(right)||Input.GetKey(left))v.x=Input.GetKey(right)?1:-1;
        if(Input.GetKey(up)||Input.GetKey(down))v.y=Input.GetKey(up)?1:-1;
        return Vector2.ClampMagnitude(v,1);
    }
}
