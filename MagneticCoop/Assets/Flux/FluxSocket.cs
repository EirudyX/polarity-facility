using UnityEngine;

// Feedback follows the physical components, including a partially folded clamp.
public sealed class FluxSocket : MonoBehaviour
{
    public MagneticClamp latch;
    public MagneticFieldButton button;
    Renderer plate;
    MaterialPropertyBlock block;
    float last = -1;

    void Awake()
    {
        plate = GetComponent<Renderer>();
        block = new MaterialPropertyBlock();
    }

    void LateUpdate()
    {
        float progress = button ? button.Progress : latch ? latch.FoldAngle / 90f : 0;
        if (Mathf.Approximately(progress, last)) return;
        block.SetFloat("_Progress", progress);
        plate.SetPropertyBlock(block);
        last = progress;
    }
}
