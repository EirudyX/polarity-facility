using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public sealed class FluxField : MonoBehaviour
{
    public MagneticFieldZone zone;
    public MeshRenderer particles;
    MaterialPropertyBlock props;
    MeshRenderer surface;
    static readonly int Tint = Shader.PropertyToID("_Tint");
    static readonly int Axis = Shader.PropertyToID("_Axis");
    static readonly int Scale = Shader.PropertyToID("_Scale");
    static readonly int Sign = Shader.PropertyToID("_Sign");

    void Awake()
    {
        props = new MaterialPropertyBlock();
        surface = GetComponent<MeshRenderer>();
    }

    void LateUpdate()
    {
        if (!zone) return;
        Vector3 axis = zone.northDirection.normalized;
        bool lift = zone.selectiveBrakeAndLift && axis.y < -.999f;
        bool idle = zone.ForcePaused || !zone.isActiveAndEnabled;
        Color c = idle ? new Color(.50f,.61f,.68f,.31f) :
            lift ? new Color(.018f,.44f,1,.91f) :
            zone.selectiveBrakeAndLift ? new Color(1,.232f,.035f,.86f) : new Color(.016f,.85f,.53f,.87f);
        props.SetVector(Axis,axis);
        props.SetVector(Scale,transform.lossyScale);
        props.SetFloat(Sign,idle ? 0 : zone.selectiveBrakeAndLift ? -1 : 1);
        props.SetVector(Tint,c);
        surface.SetPropertyBlock(props);
        if (particles)
        {
            particles.enabled = !idle;
            particles.SetPropertyBlock(props);
        }
    }
}
