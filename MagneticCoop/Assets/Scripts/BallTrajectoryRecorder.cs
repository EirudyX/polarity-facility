using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class BallTrajectoryRecorder : MonoBehaviour
{
    public Color trajectoryColor = Color.yellow;
    [Min(0.005f)] public float sampleDistance = 0.05f;
    [Min(0.005f)] public float lineWidth = 0.04f;

    LineRenderer trajectory;
    Material trajectoryMaterial;
    Rigidbody body;
    Vector3 lastPosition;
    int pointCount;

    void Start()
    {
        body = GetComponent<Rigidbody>();
        var path = new GameObject(gameObject.name + "_运动轨迹");
        path.transform.SetParent(transform, false);
        trajectory = path.AddComponent<LineRenderer>();
        trajectory.useWorldSpace = true;
        trajectory.loop = false;
        trajectory.widthMultiplier = lineWidth;
        trajectory.numCornerVertices = 3;
        trajectory.numCapVertices = 3;
        trajectory.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        trajectory.receiveShadows = false;
        trajectoryMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        trajectoryMaterial.SetColor("_BaseColor", trajectoryColor);
        trajectory.sharedMaterial = trajectoryMaterial;
        lastPosition = body.position;
        trajectory.positionCount = 1;
        trajectory.SetPosition(0, lastPosition);
        pointCount = 1;
    }

    void LateUpdate()
    {
        Vector3 position = body.position;
        if ((position - lastPosition).sqrMagnitude < sampleDistance * sampleDistance) return;
        trajectory.positionCount = ++pointCount;
        trajectory.SetPosition(pointCount - 1, position);
        lastPosition = position;
    }

    public void ClearPath()
    {
        if (!trajectory || !body) return;
        lastPosition = body.position;
        trajectory.positionCount = pointCount = 1;
        trajectory.SetPosition(0, lastPosition);
    }

    public void ShowPath(bool visible)
    {
        if (trajectory) trajectory.enabled = visible;
    }

    void OnDestroy()
    {
        if (trajectoryMaterial != null) Destroy(trajectoryMaterial);
    }
}
