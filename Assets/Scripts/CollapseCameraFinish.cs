using UnityEngine;

namespace PolarityFacility
{
    [RequireComponent(typeof(Camera))]
    public sealed class CollapseCameraFinish : MonoBehaviour
    {
        private Material finish;

        internal void Configure(Shader shader)
        {
            if (shader != null && shader.isSupported) finish = new Material(shader);
        }

        internal void InspectLuminance(bool enabled)
        {
            if (finish != null) finish.SetFloat("_InspectLuminance", enabled ? 1 : 0);
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (finish == null)
            {
                Graphics.Blit(source, destination);
                return;
            }

            RenderTexture glow = RenderTexture.GetTemporary(Mathf.Max(1, source.width / 4),
                Mathf.Max(1, source.height / 4), 0, source.format);
            glow.filterMode = FilterMode.Bilinear;
            try
            {
                Graphics.Blit(source, glow, finish, 0);
                finish.SetTexture("_Glow", glow);
                Graphics.Blit(source, destination, finish, 1);
            }
            finally
            {
                RenderTexture.ReleaseTemporary(glow);
            }
        }

        private void OnDestroy()
        {
            if (finish != null) Destroy(finish);
        }
    }
}
