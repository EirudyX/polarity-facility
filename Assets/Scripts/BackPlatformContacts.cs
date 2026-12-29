using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        sealed class Plunger
        {
            public Transform hub;
            public V point,home;
            public Color color;
            public Renderer lamp;
            public float stroke,show;
            public bool needed=true,small,permanent;
            public int station;
            public MeshCollider face;
        }
        readonly List<Plunger> plungers=new List<Plunger>();
        Mesh contactMesh;
        bool initialized;
        int buildingStation;
        Mesh ContactMesh()
        {
            if(contactMesh)return contactMesh;
            // Flat crown and a shallow, continuous bevel the ball can roll onto.
            const int n=32;
            var points=new List<V>{V.up*.15f};var indices=new List<int>();
            for(int k=0;k<n;k++)
            {
                V d=Quaternion.Euler(0,k*360f/n,0)*V.forward;
                points.Add(d*.68f+V.up*.15f);points.Add(d*1.38f-V.up*.015f);
                int a=1+k*2,b=1+((k+1)%n)*2;
                indices.AddRange(new[]{0,a,b,a,a+1,b,b,a+1,b+1});
            }
            contactMesh=new Mesh{name="Bevelled pressure plate"};
            contactMesh.SetVertices(points);contactMesh.SetTriangles(indices,0);
            trackMeshes.Add(contactMesh);return contactMesh;
        }
        Plunger Register(Transform hub,V v,Color c,Renderer lamp,bool small,bool permanent)
        {
            var face=hub.gameObject.AddComponent<MeshCollider>();face.sharedMesh=ContactMesh();
            var pad=new Plunger{hub=hub,point=v,color=c,lamp=lamp,small=small,face=face,
                station=small||permanent?-1:buildingStation,permanent=permanent,home=hub.localPosition,show=initialized&&!InstantProof?0:1};
            plungers.Add(pad);
            DrawPlate(pad,0);return pad;
        }
        void DrawPlate(Plunger p,float dt)
        {
            float appear=SmoothStep(0,1,p.show);
            bool occupied=Rest(0,p.point)||Rest(1,p.point);
            p.stroke=MoveTowards(p.stroke,occupied?1:0,dt*8);
            float width=p.small?.61f:1;
            p.hub.localScale=new V(width,.76f,width);
            V normal=p.hub.localRotation*V.up;
            p.hub.localPosition=p.home-normal*(.37f*(1-appear)+.065f*p.stroke);
            p.face.enabled=p.needed&&p.show>.55f;
            Color c=p.color;
            if(p.station==8&&s.step[8]==2&&p.point==site[0]+tasks[8][2].b)c=needle==0?blue:red;
            p.lamp.sharedMaterial=Mat(p.stroke>.38f?(p.small?ice:gold):c,true);
        }
        void AnimatePlates(float dt)
        {
            for(int i=plungers.Count-1;i>=0;i--)
            {
                var p=plungers[i];
                if(p.permanent&&!p.hub.gameObject.activeInHierarchy)continue;
                bool retract=p.station>=0&&moving==p.station&&Progress>(moving==7?.05f:.42f);
                if(p.station==1&&WorkingLift&&p.point.x>site[1].x)retract=true;
                bool up=p.needed&&!retract;
                p.show=MoveTowards(p.show,up?1:0,dt*(up?2.4f:4));
                if(p.station==7&&Flipping)
                {
                    p.show=Min(p.show,1-Segment(.04f,.14f));
                    if(p.show<=0)p.hub.gameObject.SetActive(false);
                }
                DrawPlate(p,dt);
                if(!p.needed&&p.show<=0){Destroy(p.hub.gameObject);plungers.RemoveAt(i);}
            }
        }
        void RetireUnused()
        {
            foreach(var p in plungers)if(!p.needed)
            {
                p.face.enabled=false;
                if(InstantProof){p.show=0;p.hub.gameObject.SetActive(false);}
            }
            initialized=true;
        }
    }
}
