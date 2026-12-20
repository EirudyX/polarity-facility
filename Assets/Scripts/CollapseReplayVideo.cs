using System;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PolarityFacility
{
    public sealed partial class CollapseRun
    {
        private sealed class ProofVideo : IDisposable
        {
            private const int Width = 480, Height = 540;
            private readonly FileStream frames;
            private readonly Camera[] cameras;
            private readonly RenderTexture target;
            private readonly Texture2D composite;

            internal ProofVideo(Camera[] cameras, string path)
            {
                this.cameras = cameras;
                frames = File.Create(path);
                target = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.DefaultHDR);
                composite = new Texture2D(Width * 2, Height, TextureFormat.RGB24, false);
            }

            internal void Frame()
            {
                RenderTexture previous = RenderTexture.active;
                try
                {
                    for (int i = 0; i < cameras.Length; i++)
                    {
                        Camera camera = cameras[i];
                        RenderTexture gameplay = camera.targetTexture;
                        try
                        {
                            camera.targetTexture = target;
                            camera.Render();
                            RenderTexture.active = target;
                            composite.ReadPixels(new Rect(0, 0, Width, Height), i * Width, 0, false);
                        }
                        finally
                        {
                            camera.targetTexture = gameplay;
                        }
                    }
                    byte[] frame = composite.EncodeToJPG(72);
                    frames.Write(frame, 0, frame.Length);
                }
                finally
                {
                    RenderTexture.active = previous;
                }
            }

            public void Dispose()
            {
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(composite);
                frames.Dispose();
            }
        }

        private void RenderProofFrame(ProofVideo video)
        {
            if (video == null) return;
            snappedCameras = false;
            LateUpdate();
            video.Frame();
        }
    }
}
