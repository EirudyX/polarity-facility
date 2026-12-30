using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

[RequireComponent(typeof(MagneticPole))]
public sealed class FluxBall : MonoBehaviour
{
    public Renderer bands;
    public Material signal;
    public MeshRenderer discharge;
    public MeshRenderer sparks;
    [Range(0,2)] public int slot;
    Renderer rotor;
    MagneticPole pole;
    MagneticPoleState previous;
    MaterialPropertyBlock block;
    int positionID, colorID;
    float radius;
    int fieldFrame = -1;
    bool suppressed;
    float duration, elapsed;
    bool impact;
    Vector3 origin;
    Quaternion surface;
    float energy;
    const int Samples = 33;
    readonly Vector3[] curve = new Vector3[Samples];
    readonly Dictionary<MagneticPole,LineRenderer[]> links = new();
    static readonly List<FluxBall> active = new();
    static readonly int Hue = Shader.PropertyToID("_Tint");
    static readonly int Phase = Shader.PropertyToID("_Phase");
    static readonly int Direction = Shader.PropertyToID("_Sign");
    static readonly int Emission = Shader.PropertyToID("_EmissionColor");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRegistry() => active.Clear();

    void OnEnable()
    {
        pole = GetComponent<MagneticPole>();
        var ball = GetComponent<SphereCollider>();
        radius = ball ? ball.radius * Mathf.Max(transform.lossyScale.x,Mathf.Max(transform.lossyScale.y,transform.lossyScale.z)) : .5f;
        positionID = Shader.PropertyToID("_FluxBody"+slot);
        colorID = Shader.PropertyToID("_FluxRGB"+slot);
        rotor = transform.Find("Rotor")?.GetComponent<Renderer>();
        previous = pole.Pole;
        fieldFrame = -1;
        if (!active.Contains(this)) active.Add(this);
        block = new MaterialPropertyBlock();
        Paint();
        Place();
    }

    void OnDisable()
    {
        active.Remove(this);
        Shader.SetGlobalVector(positionID,Vector4.zero);
        if (discharge) discharge.enabled = false;
        if (sparks) sparks.enabled = false;
        duration = 0;
        foreach (var group in links.Values)
            foreach (var line in group)
                if (line) line.enabled = false;
    }

    bool Shielded()
    {
        if (fieldFrame != Time.frameCount || !Application.isPlaying)
        {
            fieldFrame = Time.frameCount;
            suppressed = pole.InMagneticField;
        }
        return suppressed;
    }

    LineRenderer Line(string title)
    {
        var go = new GameObject(title);
        go.transform.SetParent(transform,false);
        var line = go.AddComponent<LineRenderer>();
        line.enabled = false;
        line.sharedMaterial = signal;
        line.positionCount = Samples;
        line.useWorldSpace = true;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        return line;
    }

    Color Tint => pole.Pole == MagneticPoleState.N ? new Color(1,.342f,.071f) :
        pole.Pole == MagneticPoleState.S ? new Color(.045f,.734f,1) : new Color(.48f,.54f,.6f);

    void Place()
    {
        Vector3 p = transform.position;
        Shader.SetGlobalVector(positionID,new Vector4(p.x,p.y,p.z,1));
    }

    void Paint()
    {
        block.Clear();
        var color = Tint.linear * (pole.Pole == MagneticPoleState.None ? .18f : 1.35f);
        block.SetVector(Emission,color);
        Shader.SetGlobalVector(colorID,color*.106f);
        if (bands) bands.SetPropertyBlock(block);
        if (rotor) rotor.SetPropertyBlock(block);
    }

    void OnCollisionEnter(Collision hit)
    {
        if (!isActiveAndEnabled || hit.contactCount == 0) return;
        var contact = hit.GetContact(0);
        float speed = Mathf.Abs(Vector3.Dot(hit.relativeVelocity,contact.normal));
        if (speed < 5.5f) return;
        Flash(contact.point,contact.normal,Mathf.InverseLerp(5,22,speed),true);
    }

    void Flash(Vector3 center,Vector3 normal,float power,bool strike)
    {
        impact = strike;
        energy = power;
        surface = Quaternion.FromToRotation(Vector3.forward,normal);
        origin = center + normal*.022f;
        elapsed = 0;
        duration = strike ? .29f+.16f*power : .36f;
    }

    void AnimateFlash()
    {
        if (!discharge || duration <= 0) return;
        float t = Mathf.Clamp01(elapsed/duration);
        float expand = 1-(1-t)*(1-t);
        float scale = impact ? .28f + (1.65f+2*energy)*expand : 1.2f+expand*1.86f;
        Vector3 center = impact ? origin : transform.position;
        discharge.enabled = t<1;
        discharge.transform.SetPositionAndRotation(center,surface);
        discharge.transform.localScale = Vector3.one*scale;
        Color c = Tint.linear * (impact ? 1.07f : .96f);
        c.a = (1-t)*(impact ? .42f+energy*.28f : .67f);
        block.Clear();
        block.SetVector(Hue,c);
        block.SetFloat(Phase,t);
        discharge.SetPropertyBlock(block);
        if (sparks)
        {
            sparks.enabled = t<1 && impact;
            sparks.transform.SetPositionAndRotation(center,surface);
            sparks.transform.localScale = Vector3.one*(.61f+.78f*energy);
            sparks.SetPropertyBlock(block);
        }
        elapsed += Time.deltaTime;
        if (t>=1) duration = 0;
    }

    void LateUpdate()
    {
        Place();
        if (previous != pole.Pole)
        {
            previous = pole.Pole;
            Paint();
            Flash(transform.position,Vector3.up,1,false);
        }
        AnimateFlash();
        foreach (var pair in links)
            if (!pair.Key || !pair.Key.isActiveAndEnabled || !HasPartner(pair.Key))
                foreach (var line in pair.Value) line.enabled = false;
        foreach (var ball in active)
        {
            if (ball == this) continue;
            MagneticPole other = ball.pole;
            // Use the same component type on both sides so exactly one ball draws each link.
            if (other.fixedNorthPole!=pole.fixedNorthPole ? other.fixedNorthPole : pole.GetEntityId()>other.GetEntityId()) continue;
            var delta = ball.transform.position-transform.position;
            float d = delta.magnitude;
            links.TryGetValue(other,out var lines);
            if (!pole.isActiveAndEnabled || !other.isActiveAndEnabled ||
                pole.Pole==MagneticPoleState.None || other.Pole==MagneticPoleState.None ||
                d<radius+ball.radius || d>=pole.maxRange || pole.maxMagneticForce<=0 ||
                Shielded() || ball.Shielded())
            {
                if (lines!=null) foreach (var line in lines) line.enabled=false;
                continue;
            }
            if (lines == null)
                links[other]=lines=new[]{Line("Flux A"),Line("Flux B"),Line("Flux C")};
            float u = Mathf.InverseLerp(radius+ball.radius+pole.safeDistanceMargin,pole.maxRange,d);
            float falloff = 1-Mathf.SmoothStep(0,1,u);
            DrawLines(lines,delta,d,falloff,other.Pole==pole.Pole);
        }
    }

    static bool HasPartner(MagneticPole target)
    {
        foreach (var ball in active) if (ball.pole == target) return true;
        return false;
    }

    void DrawLines(LineRenderer[] lines, Vector3 delta, float d, float strength, bool repel)
    {
        Vector3 axis = delta / d;
        Vector3 right = Vector3.Cross(axis,Vector3.up);
        if (right.sqrMagnitude < .001f) right = Vector3.right;
        right.Normalize();
        Vector3 up = Vector3.Cross(axis,right);
        Vector3 pos = transform.position;
        float spread = Mathf.Min(1.8f,d*(repel ? .169f : .058f));
        Color hue = repel ? new Color(1,.294f,.051f) : new Color(.026f,.96f,.86f);
        block.Clear();
        block.SetFloat(Direction,repel ? 1 : -1);
        for (int j=0;j<3;j++)
        {
            bool main = j == 0;
            var line = lines[j];
            line.enabled = true;
            block.SetFloat(Phase,j*.205f);
            line.SetPropertyBlock(block);
            hue.a = (main ? .96f : .64f)*strength;
            line.startColor = line.endColor = hue;
            line.widthMultiplier = (.122f+.038f*strength+Mathf.Min(.15f,d*.006f))*(main ? 1 : .61f);
            float angle = j*2.094395f+Time.time*.66f;
            Vector3 outside = right*Mathf.Cos(angle)+up*Mathf.Sin(angle);
            Vector3 tangent = Vector3.Cross(axis,outside);
            for (int k=0;k<Samples;k++)
            {
                float t = k/(Samples-1f);
                float envelope = t*(1-t)*4;
                float noise = Mathf.Sin(14.3f*t+Time.time*3.2f+j)*.049f;
                float waist = repel ? 1 : Mathf.Abs(2*t-1);
                curve[k]=pos+delta*t+outside*((.1f+.123f*waist)+envelope*spread*waist)
                         +tangent*(noise*envelope);
            }
            line.SetPositions(curve);
        }
    }
}
