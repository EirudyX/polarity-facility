using UnityEngine;

namespace PolarityFacility
{
    // Built-in pipeline, per camera. Keep the Last Train grading and its materials intact.
    [RequireComponent(typeof(Camera))]
    public sealed class SkyLens : MonoBehaviour
    {
        Camera eye;
        Material film;
        internal float Daylight, Clock;
        void Awake()
        {
            eye=GetComponent<Camera>();
            eye.depthTextureMode|=DepthTextureMode.Depth;
            var shader=Resources.Load<Shader>("SkyLens");
            if(shader && shader.isSupported)film=new Material(shader);
        }
        void OnDestroy(){if(film)Destroy(film);}
        void OnRenderImage(RenderTexture source,RenderTexture target)
        {
            if(!film){Graphics.Blit(source,target);return;}
            Transform t=eye.transform;
            film.SetVector("_Eye",t.position);
            film.SetVector("_Right",t.right*(eye.orthographicSize*eye.aspect));
            film.SetVector("_Up",t.up*eye.orthographicSize);
            film.SetVector("_Look",t.forward);
            film.SetFloat("_Day",Daylight);
            film.SetFloat("_Clock",Clock);
            film.SetFloat("_Size",eye.orthographicSize);
            RenderTexture Temp(int scale)=>RenderTexture.GetTemporary(Mathf.Max(1,source.width/scale),
                Mathf.Max(1,source.height/scale),0,RenderTextureFormat.ARGBHalf);
            var haze=Temp(2);var light=Temp(4);var blur=Temp(4);var veil=Temp(12);var wide=Temp(12);
            Graphics.Blit(source,haze,film,0);
            Graphics.Blit(source,light,film,1);
            void Blur(RenderTexture from,RenderTexture temp,RenderTexture to,float width)
            {
                film.SetVector("_Axis",new Vector4(width,0,0,0));
                Graphics.Blit(from,temp,film,2);
                film.SetVector("_Axis",new Vector4(0,width,0,0));
                Graphics.Blit(temp,to,film,2);
            }
            Blur(light,blur,light,1.08f);
            Blur(light,veil,wide,2.45f);
            film.SetTexture("_Haze",haze);film.SetTexture("_Light",light);film.SetTexture("_Wide",wide);
            Graphics.Blit(source,target,film,3);
            RenderTexture.ReleaseTemporary(blur);RenderTexture.ReleaseTemporary(light);
            RenderTexture.ReleaseTemporary(haze);RenderTexture.ReleaseTemporary(veil);RenderTexture.ReleaseTemporary(wide);
        }
    }
}
