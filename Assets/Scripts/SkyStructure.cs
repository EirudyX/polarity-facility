using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        sealed partial class Sky
        {
            readonly float[] radii={108,77,46};
            readonly Transform[] rotor=new Transform[3],stop=new Transform[3];
            readonly Transform[,] tongues=new Transform[3,2];
            readonly BoxCollider[] span=new BoxCollider[3];
            readonly Transform[] marks=new Transform[3];
            Transform dock,gangway,landingRail,coachRail;
            float arrival;
            Color Dark=>b.voidColor;
            Color Metal=>b.steel;
            Color Warm=>b.gold;
            Color Cool=>b.ice;
            Color Chalk=>b.white;
            Color Paint(int i)=>i==0?b.red:b.blue;
            // Assemble each machine in its own horizontal frame, then rotate the
            // complete hierarchy about the station centre, including its stops.
            readonly Transform[] frames=new Transform[11];
            Transform assembly;
            void Assemble(int id)
            {
                if(!frames[id])frames[id]=b.Group(titles[id],V.zero);
                assembly=frames[id];
            }
            void AlignMachines()
            {
                assembly=null;
                foreach(int id in practiceIds)
                    if(frames[id])frames[id].SetPositionAndRotation(P[id]-Basis(id)*P[id],Basis(id));
                ResetMachines();AnimateTransmission(0);
            }
            Transform G(string name,V p,Transform parent=null)
            {
                var t=b.Group(name,p);
                parent=parent?parent:assembly;
                if(parent){t.SetParent(parent,false);t.localPosition=p;}
                return t;
            }
            Transform Box(V p,V size,Color c,Transform parent=null,bool glow=false,bool block=false)
            {
                var t=b.Part(p,size,c,glow,parent?parent:assembly);
                if(block)t.gameObject.AddComponent<BoxCollider>();
                return t;
            }
            Transform Lamp(V p,V size,Color c,Transform parent=null)=>Box(p,size,c,parent,true);
            Transform Line(V a,V z,float w,Color c,Transform parent=null,bool lit=false)
                =>b.Beam(a,z,w,w,c,lit,parent?parent:assembly);
            Transform Disk(V p,float r,float h,Color c,Transform parent=null,bool lit=false)
                =>b.Part(p,new V(2*r,h*.5f,2*r),c,lit,parent?parent:assembly,PrimitiveType.Cylinder);
            Transform Loop(V p,float radius,float w,Color c,Transform parent=null,bool vertical=false)
            {
                var g=G("Coil",p,parent);b.Hoop(g,V.zero,radius,w,c,true,36);
                if(vertical)g.localRotation=Quaternion.Euler(90,0,0);
                return g;
            }
            void ColorOf(Transform t,Color c,bool lit=true)=>t.GetComponent<Renderer>().sharedMaterial=b.Mat(c,lit);
            void BeamFence(V a,V z,Transform parent)
            {
                var t=Line(a+U(.38f),z+U(.38f),.18f,Metal,parent);
                var col=t.gameObject.AddComponent<BoxCollider>();col.size=new V(1,10,1);col.center=U(3);
                Line(a+U(.86f),z+U(.86f),.085f,b.ochre,parent);
                Box(a+U(.44f),new V(.18f,.94f,.18f),Dark,parent);
            }
            void BuildMap()
            {
                b.fixtures=G("Fixed terraces",V.zero);
                Undercroft();
                for(int j=0;j<3;j++)
                {
                    float r=radii[j];Color c=j==0?Cool:j==1?Warm:b.purple;
                    Terrace(j,c);
                    BuildBridge(j,c);
                }
                Galleries();
                // Cut off unused service arcs with visible barriers.
                foreach(var pair in new[]{(108,203),(108,171),(77,192),(77,80),(46,104),(46,-15)})
                {
                    var q=Quaternion.Euler(0,pair.Item2,0);
                    V p=At(pair.Item1,pair.Item2);
                    Box(p+U(.72f),X(.36f,16,1.6f),b.navy,null,false,true).rotation=q;
                    for(int i=-7;i<=7;i++)Box(p+q*X(0,i,1.54f),X(.48f,.6f,.14f),b.ochre).rotation=q;
                }
                dock=G("Shuttle at rest",X(0,16.05f));
                Box(U(-.16f),X(4.9f,3,.32f),Metal,dock,false,true);
                BeamFence(X(-2.36f,-1.38f),X(2.36f,-1.38f),dock);
                for(int i=-1;i<=1;i+=2)
                {
                    BeamFence(X(2.36f*i,-1.4f),X(2.36f*i,1.6f),dock);
                    if(stage>0)
                    {
                        Disk(X(.85f*i,0,.01f),.68f,.025f,Dark,dock);
                        Loop(X(.85f*i,0,.04f),.64f,.055f,Cool,dock);
                    }
                }
                gangway=Box(X(0,1.5f,-.09f),X(4.7f,1.3f,.18f),b.aged,dock,false,true);
                landingRail=Box(X(0,1.42f,.7f),X(4.72f,.15f,1.45f),b.ochre,dock,false,true);
                dock.gameObject.SetActive(stage!=0);
                landingRail.gameObject.SetActive(false);
                gangway.localPosition=X(0,1.83f,-.09f);
                BuildCab();BuildMachines();BuildGuide();Transmission();AlignMachines();ResetSpans();Batch(b.fixtures);
            }
            void ArrivalStep(float dt)
            {
                arrival+=dt;
                if(coachRail)coachRail.localPosition=U(-.72f*Ease((arrival-.56f)/.43f));
                gangway.localPosition=X(0,Lerp(.8f,1.83f,Ease(arrival/.65f)),-.09f);
                landingRail.gameObject.SetActive(arrival<1);
                landingRail.localPosition=X(0,1.42f,.7f-1.6f*Ease((arrival-.62f)/.38f));
                if(arrival>1&&pos[0].z>19&&pos[1].z>19)Next();
            }
            void BuildBridge(int j,Color color)
            {
                float edge=radii[j]-8,inner=j==2?10:radii[j+1]+8,mid=(edge+inner)/2;
                float length=edge-inner;
                Transform root=rotor[j]=G("Rotary span "+j,C);
                b.Hoop(root,U(-2),mid,.48f,b.navy,false,96);
                b.Hoop(root,U(-1.72f),mid,.10f,color,true,96);
                for(int i=0;i<48;i++)
                {
                    var q=Quaternion.Euler(0,7.5f*i,0);
                    Box(q*X(0,mid,-1.96f),X(.42f,1.95f,.42f),Metal,root).localRotation=q;
                }
                var girder=Box(X(0,mid,-.25f),X(4.9f,length-2,.5f),Metal,root);
                span[j]=root.gameObject.AddComponent<BoxCollider>();
                span[j].center=X(0,mid,-.16f);span[j].size=X(4.92f,length+.62f,.32f);
                for(int d=0;d<2;d++)
                {
                    int sign=d*2-1;
                    tongues[j,d]=Box(X(0,mid+sign*(length/2-.5f),-.105f),X(4.92f,1.58f,.2f),b.aged,root);
                    BeamFence(X(2.4f*sign,inner+.35f),X(2.4f*sign,edge-.35f),root);
                    Lamp(X(1.76f*sign,mid,.026f),X(.14f,length-2,.04f),color,root);
                }
                for(int i=-(int)(length*.5f-1);i<length*.5f-1;i++)Box(X(0,mid+i,.016f),X(3,.12f,.022f),b.brass,root);
                var frame=G("Lock "+j,C);frame.rotation=Quaternion.Euler(0,directions[j]*90,0);
                stop[j]=Box(X(0,edge+.22f,.78f),X(5.12f,.27f,1.6f),b.ochre,frame,false,true);
                for(int d=-1;d<=1;d+=2)
                {
                    Box(X(d*2.62f,edge,.65f),X(.34f,.76f,1.3f),Dark,frame,false,true);
                    Lamp(X(d*2.62f,edge,1.37f),X(.34f,.76f,.19f),color,frame);
                }
                marks[j]=Lamp(X(0,edge+.52f,.03f),X(4,.3f,.05f),color,frame);
            }
            float sync;
            const float SyncTime=4.8f;
            float TravelFraction=>Ease((sync-.55f)/2.65f);
            void ResetSpans()
            {
                sync=0;
                for(int k=0;k<3;k++)
                {
                    bool open=stage>locks[k];
                    if(open)run.heading[k]=directions[k];
                    rotor[k].rotation=Quaternion.Euler(0,run.heading[k]*90,0);
                    LockVisual(k,open?1:0);
                }
                if(Gate>=0)BeginConnection();
            }
            void BeginConnection()
            {
                sync=0;
                for(int i=0;i<2;i++)Freeze(i);
                b.Tone(247);Strike(vent);
            }
            void LockVisual(int k,float t)
            {
                // Retract into the annular channel during rotation. The span clears every bay.
                float inner=k==2?10:radii[k+1]+8;
                float outer=radii[k]-8;
                rotor[k].position=C-U(6.2f*(1-Ease(t/.51f)));
                float slide=Ease((t-.51f)/.28f);
                for(int d=0;d<2;d++)
                    tongues[k,d].localPosition=X(0,(d==0?inner+.44f:outer-.44f)+(d==0?1:-1)*(1-slide),-.11f-.28f*(1-slide));
                span[k].enabled=t>=.79f;
                stop[k].localPosition=X(0,outer+.22f,.78f-1.8f*Ease((t-.8f)/.2f));
                stop[k].gameObject.SetActive(t<1);
                ColorOf(marks[k],t>=1?Cool:Warm);
            }
            int Near(V p,float r)
            {
                for(int i=0;i<2;i++)if(D(p,pos[i])<r&&b.grounded[i])return i;
                return -1;
            }
            void Connect(float dt)
            {
                int k=Gate;
                float prev=sync;sync+=dt;
                float yaw=run.heading[k]*90+DeltaAngle(run.heading[k]*90,directions[k]*90)*TravelFraction;
                rotor[k].rotation=Quaternion.Euler(0,yaw,0);
                LockVisual(k,Clamp01((sync-3.2f)/1.6f));
                if(prev<3.2f&&sync>=3.2f){b.Tone(185);Strike(vent,.9f);}
                if(prev<4.4f&&sync>=4.4f)
                {
                    b.Tone(698);Strike(lockBar);
                    for(int d=-1;d<=1;d+=2)Pulse(P[stage]-Dir(directions[k])*8+rotor[k].right*2.3f*d+U(.5f),Warm,3.6f,29);
                }
                if(sync<SyncTime)return;
                run.heading[k]=directions[k];
                for(int i=0;i<2;i++){rb[i].isKinematic=false;b.drive[i]=V.zero;}
                sync=0;Next();
            }
        }
    }
}
