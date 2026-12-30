using UnityEngine;

public enum MagneticPoleState
{
    N,
    S,
    None
}

[RequireComponent(typeof(Rigidbody))]
[DefaultExecutionOrder(-100)]
public class MagneticPole : MonoBehaviour
{
    [Header("Pole")]
    public MagneticPoleState pole = MagneticPoleState.N;
    public bool fixedNorthPole;

    [Header("Magnetic Force")]
    public float maxRange = 8f;
    [HideInInspector] public float magneticCoefficient = 1000f;
    public float maxMagneticForce = 800f;
    public float safeDistanceMargin = 0.05f;

    [Header("Double Acceleration")]
    [Tooltip("Extra kinetic energy released after a successful attraction pass.")]
    [Min(0f)] public float attractionEnergyBonus = 1f;
    [Min(0f)] public float minimumChargeEnergy = 0.5f;
    [Min(0.01f)] public float switchWindow = 0.35f;
    [Min(0f)] public float maximumChargeEnergy = 200f;

    float chargeEnergy;
    float separationTime;
    bool wasAttracting;
    sealed class PairCharge
    {
        public float energy;
        public float separationTime;
        public bool wasAttracting;
    }
    readonly System.Collections.Generic.Dictionary<MagneticPole, PairCharge> fixedPairCharges =
        new System.Collections.Generic.Dictionary<MagneticPole, PairCharge>();

    [Header("Visual")]
    public Color nColor = new Color(1f, 0.45f, 0.05f, 1f);
    public Color sColor = new Color(0.05f, 0.55f, 0.75f, 1f);
    public Color noneColor = new Color(0.72f, 0.72f, 0.72f, 1f);

    public MagneticPoleState Pole => pole;
    public bool IsMagneticActive { get; private set; }
    public float MagneticDistance { get; private set; }
    public Vector3 MagneticRadial { get; private set; }
    public float MagneticForceMagnitude { get; private set; }

    Rigidbody rb;
    SphereCollider shell;
    public bool InMagneticField
    {
        get
        {
            Vector3 center = rb ? rb.worldCenterOfMass : transform.position;
            float radius = shell ? shell.radius * MaxScale(transform) : 0f;
            return MagneticFieldZone.SuppressesPairMagnetism(center, radius);
        }
    }
    Rigidbody otherRb;
    MagneticPole other;
    Renderer targetRenderer;
    MagneticPoleState lastPolarizedPole = MagneticPoleState.N;
    float magneticSafeDistance = 0.75f;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        shell = GetComponent<SphereCollider>();
        targetRenderer = GetComponent<Renderer>();
        if (fixedNorthPole) pole = MagneticPoleState.N;
        lastPolarizedPole = pole;
    }

    void Start()
    {
        MagneticPole[] poles = Object.FindObjectsByType<MagneticPole>(FindObjectsSortMode.None);
        foreach (MagneticPole candidate in poles)
        {
            if (candidate != this && !candidate.fixedNorthPole)
            {
                other = candidate;
                break;
            }
        }

        otherRb = other != null ? other.GetComponent<Rigidbody>() : null;
        magneticSafeDistance = ComputeSurfaceContactDistance();
        // All magnetic balls remain solid to each other.
        int ballLayer = LayerMask.NameToLayer("MagneticBall");
        if (ballLayer >= 0) gameObject.layer = ballLayer;
        Collider selfCollider = GetComponent<Collider>();
        foreach (MagneticPole candidate in poles)
        {
            if (candidate == this) continue;
            Collider collider = candidate.GetComponent<Collider>();
            if (selfCollider != null && collider != null)
                Physics.IgnoreCollision(selfCollider, collider, false);
        }
        ApplyPoleColor();
    }

    float ComputeSurfaceContactDistance()
    {
        SphereCollider selfCollider = GetComponent<SphereCollider>();
        SphereCollider otherCollider = other != null ? other.GetComponent<SphereCollider>() : null;

        if (selfCollider != null && otherCollider != null)
        {
            float selfRadius = selfCollider.radius * MaxScale(transform);
            float otherRadius = otherCollider.radius * MaxScale(other.transform);
            return selfRadius + otherRadius;
        }

        return 1f;
    }

    float MaxScale(Transform target)
    {
        Vector3 scale = target.lossyScale;
        return Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
    }

    float ComputeMagneticForce(float distance, float contactDistance)
    {
        float peakDistance = Mathf.Clamp(contactDistance + safeDistanceMargin, 0f, maxRange);
        if (distance >= maxRange) return 0f;
        float t = Mathf.InverseLerp(peakDistance, maxRange, distance);
        float falloff = 1f - Mathf.SmoothStep(0f, 1f, t);
        return maxMagneticForce * falloff * falloff;
    }

    bool ShouldApplyPairForce()
    {
        return other != null && GetEntityId() < other.GetEntityId();
    }

    public void Toggle()
    {
        if (fixedNorthPole) return;
        if (pole == MagneticPoleState.None)
        {
            pole = lastPolarizedPole == MagneticPoleState.N ? MagneticPoleState.S : MagneticPoleState.N;
        }
        else
        {
            pole = pole == MagneticPoleState.N ? MagneticPoleState.S : MagneticPoleState.N;
        }

        lastPolarizedPole = pole;
        ApplyPoleColor();
    }

    public void SetNonMagnetic()
    {
        if (fixedNorthPole) return;
        if (pole == MagneticPoleState.None)
        {
            ApplyPoleColor();
            return;
        }

        lastPolarizedPole = pole;
        pole = MagneticPoleState.None;
        ApplyPoleColor();
    }

    void ApplyPoleColor()
    {
        if (targetRenderer == null) return;

        Color color;
        switch (pole)
        {
            case MagneticPoleState.N:
                color = nColor;
                break;
            case MagneticPoleState.S:
                color = sColor;
                break;
            default:
                color = noneColor;
                break;
        }

        MaterialPropertyBlock block = new MaterialPropertyBlock();
        targetRenderer.GetPropertyBlock(block);
        block.SetColor("_BaseColor", color);
        targetRenderer.SetPropertyBlock(block);
    }

    void FixedUpdate()
    {
        if (InMagneticField || (!fixedNorthPole && other && other.InMagneticField))
        {
            IsMagneticActive = false;
            MagneticForceMagnitude = 0f;
            ResetCharge();
            return;
        }
        if (fixedNorthPole)
        {
            pole = MagneticPoleState.N;
            foreach (MagneticPole player in Object.FindObjectsByType<MagneticPole>(FindObjectsSortMode.None))
            {
                if (player == this) continue;
                if (player.Pole == MagneticPoleState.None)
                {
                    fixedPairCharges.Remove(player);
                    continue;
                }
                if (player.fixedNorthPole && GetEntityId() > player.GetEntityId()) continue;
                Rigidbody body = player.GetComponent<Rigidbody>();
                if (body == null || player.InMagneticField)
                {
                    fixedPairCharges.Remove(player);
                    continue;
                }
                Vector3 puzzleDelta = body.position - rb.position;
                float puzzleDistance = puzzleDelta.magnitude;
                SphereCollider sphere = player.GetComponent<SphereCollider>();
                float minimum = GetComponent<SphereCollider>().radius * MaxScale(transform) +
                    (sphere != null ? sphere.radius * MaxScale(player.transform) : 0.5f);
                if (puzzleDistance >= maxRange)
                {
                    fixedPairCharges.Remove(player);
                    continue;
                }
                if (puzzleDistance < minimum || puzzleDistance < 0.0001f) continue;
                float puzzleSign = player.Pole == MagneticPoleState.N ? -1f : 1f;
                float pairMagnitude = ComputeMagneticForce(puzzleDistance, minimum);
                if (!fixedPairCharges.TryGetValue(player, out PairCharge charge))
                {
                    charge = new PairCharge();
                    fixedPairCharges.Add(player, charge);
                }
                UpdateDoubleAcceleration(puzzleSign > 0f, pairMagnitude, rb, body,
                    puzzleDelta / puzzleDistance, ref charge.energy, ref charge.separationTime,
                    ref charge.wasAttracting);
                Vector3 force = puzzleDelta / puzzleDistance * puzzleSign *
                    pairMagnitude;
                if (!rb.isKinematic) rb.AddForce(force);
                if (!body.isKinematic) body.AddForce(-force);
            }
            return;
        }

        if (other == null || otherRb == null || rb == null)
        {
            IsMagneticActive = false;
            ResetCharge();
            return;
        }

        Vector3 delta = otherRb.position - rb.position;
        float distance = delta.magnitude;
        MagneticDistance = distance;
        MagneticRadial = distance > 0.0001f ? delta / distance : Vector3.right;

        bool polesActive = pole != MagneticPoleState.None && other.pole != MagneticPoleState.None;
        magneticSafeDistance = ComputeSurfaceContactDistance();
        if (distance < magneticSafeDistance)
        {
            // Coast through each other: no magnetic force or bonus impulse.
            // Preserve existing charge so a polarity switch during the pass
            // can be rewarded after the balls separate again.
            IsMagneticActive = false;
            MagneticForceMagnitude = 0f;
            if (!polesActive) ResetCharge();
            return;
        }

        IsMagneticActive = polesActive && distance > 0.0001f && distance < maxRange;

        if (!IsMagneticActive)
        {
            MagneticForceMagnitude = 0f;
            ResetCharge();
            return;
        }

        float magnitude = ComputeMagneticForce(distance, magneticSafeDistance);
        MagneticForceMagnitude = magnitude;
        float sign = pole != other.pole ? 1f : -1f;
        Vector3 forceA = MagneticRadial * sign * magnitude;

        if (ShouldApplyPairForce())
        {
            UpdateDoubleAcceleration(sign > 0f, magnitude);
            rb.AddForce(forceA, ForceMode.Force);
            otherRb.AddForce(-forceA, ForceMode.Force);
        }
    }

    void ResetCharge()
    {
        fixedPairCharges.Clear();
        chargeEnergy = 0f;
        separationTime = 0f;
        wasAttracting = false;
    }

    void UpdateDoubleAcceleration(bool attracting, float force)
    {
        UpdateDoubleAcceleration(attracting, force, rb, otherRb, MagneticRadial,
            ref chargeEnergy, ref separationTime, ref wasAttracting);
    }

    void UpdateDoubleAcceleration(bool attracting, float force, Rigidbody rb, Rigidbody otherRb,
        Vector3 magneticRadial, ref float chargeEnergy, ref float separationTime, ref bool wasAttracting)
    {
        // Relative motion makes this independent of which player toggles polarity.
        float approachSpeed = Vector3.Dot(rb.linearVelocity - otherRb.linearVelocity, magneticRadial);
        if (attracting)
        {
            if (approachSpeed > 0f)
            {
                separationTime = 0f;
                chargeEnergy = Mathf.Min(maximumChargeEnergy,
                    chargeEnergy + force * approachSpeed * Time.fixedDeltaTime);
            }
            else
            {
                separationTime += Time.fixedDeltaTime;
                if (separationTime > switchWindow) chargeEnergy = 0f;
            }
            wasAttracting = true;
            return;
        }

        // Only reward switching after passing: repulsion must aid separation.
        if (wasAttracting && approachSpeed < -0.01f &&
            separationTime <= switchWindow && chargeEnergy >= minimumChargeEnergy)
        {
            float inverseMass = (rb.isKinematic ? 0f : 1f / rb.mass) +
                                (otherRb.isKinematic ? 0f : 1f / otherRb.mass);
            if (inverseMass > 0f)
            {
                float speed = -approachSpeed;
                float targetSpeed = Mathf.Sqrt(speed * speed +
                    2f * chargeEnergy * attractionEnergyBonus * inverseMass);
                float impulse = (targetSpeed - speed) / inverseMass;
                if (!rb.isKinematic)
                    rb.AddForce(-magneticRadial * impulse, ForceMode.Impulse);
                if (!otherRb.isKinematic)
                    otherRb.AddForce(magneticRadial * impulse, ForceMode.Impulse);
            }
        }
        chargeEnergy = 0f;
        separationTime = 0f;
        wasAttracting = false;
    }

}
