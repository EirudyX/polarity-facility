using UnityEngine;
namespace PolarityFacility
{
    public sealed class RoverLens:MonoBehaviour
    {
        Material filter;
        internal Vector3 center;
        internal Vector4 edge;
        internal float power;
        void OnRenderImage(RenderTexture input,RenderTexture output)
        {
            if(power<=0 || center.z<=0 || center.x<0 || center.y<0 || center.y>1 || center.x>1){Graphics.Blit(input,output);return;}
            if(!filter)filter=new Material(Resources.Load<Shader>("RoverLens"));
            filter.SetVector("_Edge",edge);
            filter.SetVector("_Center",new Vector4(center.x,center.y,power,(float)input.width/input.height));
            Graphics.Blit(input,output,filter);
        }
        void OnDestroy(){if(filter)Destroy(filter);}
    }
}
