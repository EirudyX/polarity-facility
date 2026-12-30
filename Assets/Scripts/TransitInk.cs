using UnityEngine;

namespace PolarityFacility
{
    // Transparent instrument markings shared by the station, split view and cockpit.
    internal sealed class TransitInk
    {
        internal static readonly Color Snow=new Color32(240,248,249,255), Ice=new Color32(125,238,250,255),
            Fire=new Color32(255,87,67,255), Night=new Color32(5,18,32,255), Paper=new Color32(255,234,190,255);
        readonly GUIStyle type;
        static Texture2D ring, disc, dial, falloff, softLine;
        internal TransitInk(Font face)
        {
            type=new GUIStyle(GUI.skin.label) { font=face?face:GUI.skin.font, padding=new RectOffset(),
                clipping=TextClipping.Clip,wordWrap=false,richText=false };
            if(!ring)
            {
                ring=Mask(128,(x,y)=>Mathf.Clamp01((.105f-Mathf.Abs(Mathf.Sqrt(x*x+y*y)-.85f))*64));
                disc=Mask(128,(x,y)=>Mathf.Clamp01((.98f-Mathf.Sqrt(x*x+y*y))*64));
                dial=Mask(256,(x,y)=>{
                    float r=Mathf.Sqrt(x*x+y*y);
                    float t=Mathf.Repeat(Mathf.Atan2(y,x)*.5f/Mathf.PI,1);
                    if(r>.84f && r<.97f && Mathf.Repeat(t*60,1)<.23f)return 1;
                    if(r>.71f && r<.77f && Mathf.Repeat(t*4,1)<.78f)return 1;
                    if(r>.60f && r<.62f)return .6f;
                    return 0;
                });
                falloff=Mask(64,(x,y)=>Mathf.Pow(1-(x+1)*.5f,1.55f)*Mathf.Clamp01((1-Mathf.Abs(y))*5));
                softLine=Mask(32,(x,y)=>Mathf.Clamp01((1-Mathf.Abs(y))*1.5f));
            }
        }
        static Texture2D Mask(int n,System.Func<float,float,float> opacity)
        {
            var t=new Texture2D(n,n,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp,
                filterMode=FilterMode.Trilinear,hideFlags=HideFlags.HideAndDontSave};
            Color32[] px=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
                px[y*n+x]=new Color(1,1,1,opacity((2f*x+1)/n-1,(2f*y+1)/n-1));
            t.SetPixels32(px);t.Apply(true,true);return t;
        }
        internal static void Paint(Texture2D tex,Rect r,Color c)
        {
            if(Event.current.type!=EventType.Repaint)return;
            Color before=GUI.color; GUI.color=before*c;
            GUI.DrawTexture(r,tex); GUI.color=before;
        }
        internal static void Box(float x,float y,float w,float h,Color c)=>Paint(Texture2D.whiteTexture,new Rect(x,y,w,h),c);
        internal static void Disc(float x,float y,float radius,Color c)=>Paint(disc,new Rect(x-radius,y-radius,2*radius,2*radius),c);
        internal static void Ring(float x,float y,float r,Color c)=>Paint(ring,new Rect(x-r,y-r,2*r,2*r),c);
        internal static void Shade(Rect r,Color c,bool flip=false)
        {
            if(flip){r.x+=r.width;r.width=-r.width;}
            Paint(falloff,r,c);
        }
        // Pivot is in design units, after the screen scaling has been applied.
        internal static void Rotate(float degrees,Vector2 pivot)
        {
            GUI.matrix=GUI.matrix*Matrix4x4.Translate(pivot)*Matrix4x4.Rotate(Quaternion.AngleAxis(degrees,Vector3.forward))*Matrix4x4.Translate(-pivot);
        }
        internal static void Dial(float x,float y,float r,Color c,float degrees=0)
        {
            if(Event.current.type!=EventType.Repaint)return;
            var m=GUI.matrix;
            Rotate(degrees,new Vector2(x,y));
            Paint(dial,new Rect(x-r,y-r,2*r,2*r),c);GUI.matrix=m;
        }
        internal static void Line(float x,float y,float u,float v,Color c,float weight=1)
        {
            if(Event.current.type!=EventType.Repaint)return;
            Vector2 delta=new Vector2(u-x,v-y);
            var m=GUI.matrix;
            Rotate(Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg,new Vector2(x,y));
            Paint(softLine,new Rect(x,y-weight,delta.magnitude,2*weight),c);
            GUI.matrix=m;
        }
        internal static void Hatches(float x,float y,int count,Color c,float pitch=5,float h=7)
        {
            for(int i=0;i<count;i++)Line(x+i*pitch,y+h,x+i*pitch+h*.6f,y,c,2);
        }
        internal void Type(string value,float x,float y,float w,float h,int size,Color c,int align=0,bool bold=true,bool shadow=false)
        {
            if(Event.current.type!=EventType.Repaint)return;
            type.alignment=align==0?TextAnchor.MiddleLeft:align==1?TextAnchor.MiddleCenter:TextAnchor.MiddleRight;
            type.fontSize=size;type.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            if(shadow){type.normal.textColor=new Color(0,0,0,.88f);GUI.Label(new Rect(x+1,y+1.2f,w,h),value,type);}
            type.normal.textColor=c;GUI.Label(new Rect(x,y,w,h),value,type);
        }
    }
}
