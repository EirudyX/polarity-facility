using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        sealed partial class Sky
        {
            readonly Material[] fields=new Material[2];
            readonly Transform[] levels=new Transform[3],caps=new Transform[3],returnLamps=new Transform[38];
            readonly Transform[] coils=new Transform[3],receiver=new Transform[12];
            Transform scanner,magneticShoe;
            BoxCollider boreLock;
            void BuildFields()
            {
                var root=G("Uniform fields",P[1]);
                root.rotation=Basis(1);
                var shader=Resources.Load<Shader>("SkyFlux");
                for(int i=0;i<2;i++)
                {
                    fields[i]=new Material(shader);
                    // Parallel vertical vectors normal to the sorting bed. The
                    // direction of the field determines the sign of the curvature.
                    for(int x=0;x<4;x++)
                    for(int z=-1;z<=1;z++)
                    {
                        V p=X((i*2-1)*1.83f+(x-1.5f)*.86f,z*1.21f,.91f);
                        var ribbon=GameObject.CreatePrimitive(PrimitiveType.Quad);
                        var col=ribbon.GetComponent<Collider>();col.enabled=false;UnityEngine.Object.Destroy(col);
                        ribbon.transform.SetParent(root,false);
                        ribbon.transform.localPosition=p;
                        ribbon.transform.localScale=X(.26f,1,1.39f);
                        var mesh=ribbon.GetComponent<MeshRenderer>();
                        mesh.sharedMaterial=fields[i];mesh.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                }
                SetFields(false);
            }
            void SetFields(bool live)
            {
                for(int i=0;i<2;i++)
                {
                    int pole=live?rooms.CoilPole(i):0;
                    fields[i].color=pole==0?new Color(.26f,.84f,1,.24f):
                        pole>0?new Color(1,.22f,.15f,.92f):new Color(.08f,.66f,1,.97f);
                    fields[i].SetFloat("_Flow",pole);
                }
            }

            // Centreline shared by the inset return rail, its chase lamps and the
            // travelling magnetic shoe. A rejected ball takes the shorter branch.
            static V Recycle(float t,bool accepted)
            {
                float x=accepted?4.77f:1.86f;
                float u=Clamp01(t)*5;
                if(u<1)return X(x,Lerp(-1,-5.35f,u));
                if(u<1.48f)
                {
                    float a=(u-1)*PI/.96f;
                    return X(x-1+Cos(a),-5.35f-Sin(a));
                }
                if(u<3.52f)return X(Lerp(x-1,-2.673f,(u-1.48f)/2.04f),-6.35f);
                if(u<4)
                {
                    float a=(u-3.52f)*PI/.96f;
                    return X(-2.673f-Sin(a),-5.35f-Cos(a));
                }
                return X(-3.673f,Lerp(-5.35f,-1,u-4));
            }
            void BuildRecovery()
            {
                var g=G("Hydraulic circuit",P[5]);
                // Three accumulators are charged in order by successful passes.
                Box(X(-3.65f,4.2f,.19f),X(6.5f,2.16f,.38f),b.navy,g,false,true);
                StopBox(P[5]+X(-3.65f,4.2f,1.8f),X(6.5f,2.16f,3.65f));
                for(int i=0;i<3;i++)
                {
                    V p=X(-5.66f+i*2,4.15f);
                    Disk(p+U(1.93f),.69f,3.1f,Dark,g);
                    for(int k=0;k<2;k++)
                    {
                        float y=.57f+k*2.84f;
                        Disk(p+U(y),.84f,.36f,Metal,g);
                        Disk(p+U(y+.23f),.73f,.12f,b.brass,g);
                        Disk(p+U(y+.323f),.64f,.092f,b.navy,g);
                    }
                    for(int k=0;k<8;k++)
                    {
                        var q=Quaternion.Euler(0,45*k,0);
                        Disk(p+q*X(0,.75f,2.03f),.049f,3.23f,b.brass,g);
                        Disk(p+q*X(0,.75f,3.63f),.073f,.08f,Chalk,g);
                    }
                    for(int k=0;k<9;k++)
                        Box(p+X(.43f,-.58f,.98f+k*.25f),X(k%4==0?.25f:.14f,.076f,.034f),Chalk,g);
                    levels[i]=Disk(p+U(.96f),.703f,.1f,Cool,g,true);
                    caps[i]=Disk(p+U(3.78f),.44f,.085f,Metal,g);
                    Line(p+U(3.72f),p+X(0,1.57f,3.72f),.18f,b.brass,g);
                }
                // Raised manifold feeds the rear cylinder. Leave the exit lane open.
                Line(X(-6.2f,5.72f,3.72f),X(-1.5f,5.72f,3.72f),.28f,Metal,g);
                Line(X(-6.2f,5.72f,3.72f),X(-6.2f,5.72f,.31f),.22f,b.brass,g);
                for(int i=0;i<2;i++)
                {
                    float x=-6.21f+i*.37f;
                    Line(X(x,3.21f,.11f),X(x,.16f,.11f),.17f,Metal,g);
                    Line(X(x,3.21f,.2f),X(x,.16f,.2f),.046f,i==0?Warm:Cool,g,true);
                    for(int k=0;k<6;k++)Box(X(x,.41f+.48f*k,.15f),X(.23f,.11f,.2f),b.brass,g);
                }
                // Induction collars follow the ballistic tangent, keeping the bore clear.
                for(int i=0;i<3;i++)
                {
                    float t=.18f+.062f*i;
                    V center=X(-3.673f+9.02f*t,-1,.49f+6.29f*t-4.905f*t*t);
                    var q=Quaternion.FromToRotation(V.up,new V(9.02f,6.29f-9.81f*t,0).normalized);
                    var segment=G("Induction collar",center,g);segment.localRotation=q;
                    b.Hoop(segment,V.zero,.91f,.153f,Metal,false,24);
                    b.Hoop(segment,U(.136f),.876f,.08f,b.brass,false,24);
                    coils[i]=G("Pulse",U(-.102f),segment);
                    b.Hoop(coils[i],V.zero,.839f,.062f,Cool,true,24);
                    for(int d=-1;d<=1;d+=2)
                    {
                        V anchor=center+X(0,d*.87f);
                        Line(anchor,new V(anchor.x,.08f,anchor.z),.161f,Metal,g);
                        Disk(new V(anchor.x,.14f,anchor.z),.164f,.235f,b.brass,g);
                    }
                }
                // Both balls are seated during the launch. Open the safety interlock
                // only for the fired ball, then close it again on the return stroke.
                boreLock=g.gameObject.AddComponent<BoxCollider>();
                boreLock.center=X(-1.49f,-1,1.35f);
                boreLock.size=X(1.73f,2.05f,2.7f);
                // Slotted receiver with a rotating index and a three-state rim.
                var catchPlate=G("Receiver",X(5.42f,-1,1.73f),g);
                catchPlate.localRotation=Quaternion.Euler(0,0,90);
                Disk(V.zero,1.32f,.12f,Dark,catchPlate);
                b.Hoop(catchPlate,U(.084f),1.28f,.105f,b.brass,false,36);
                for(int i=0;i<12;i++)
                {
                    var q=Quaternion.Euler(0,30*i,0);
                    receiver[i]=Box(q*X(0,1.02f,.12f),X(.31f,.22f,.064f),Metal,catchPlate);
                    receiver[i].localRotation=q;
                }
                scanner=G("Capture rotor",U(.16f),catchPlate);
                b.Hoop(scanner,V.zero,.59f,.067f,Cool,true,24);
                for(int i=0;i<3;i++)
                {
                    var q=Quaternion.Euler(0,i*120,0);
                    Box(q*X(0,.55f,.049f),X(.27f,.43f,.082f),b.brass,scanner).localRotation=q;
                }
                // Flush return channel stays traversable when the shoe is parked.
                for(int k=0;k<2;k++)
                for(int i=0;i<(k==0?80:24);i++)
                {
                    V a=Recycle(i/80f,k==0),z=Recycle((i+1)/80f,k==0);
                    V across=V.Cross(V.up,(z-a).normalized);
                    var t=Line(a,z,.49f,Dark,g);t.localScale=X(.49f,(z-a).magnitude+.045f,.036f);
                    for(int d=-1;d<=1;d+=2)
                    {
                        V shift=across*(d*.218f)+U(.028f);
                        Line(a+shift,z+shift,.042f,Metal,g);
                    }
                }
                for(int i=0;i<returnLamps.Length;i++)
                {
                    float t=i/(float)returnLamps.Length;
                    returnLamps[i]=Line(Recycle(t,true)+U(.043f),Recycle(t+.014f,true)+U(.043f),.059f,b.brass,g);
                }
                magneticShoe=G("Recovery shoe",V.zero,g);
                Disk(V.zero,.56f,.105f,Dark,magneticShoe);
                b.Hoop(magneticShoe,U(.064f),.483f,.072f,Cool,true,24);
            }
            void PumpVisuals()
            {
                float progress=stage>5?3:stage==5?run.progress+(clean&&shot==3?Clamp01(shotTime/.92f):0):0;
                for(int i=0;i<3;i++)
                {
                    float h=.08f+2.14f*Clamp01(progress-i);
                    levels[i].localScale=X(1.403f,1.403f,h*.5f);
                    var p=levels[i].localPosition;p.y=.94f+h*.5f;levels[i].localPosition=p;
                    ColorOf(caps[i],progress>=i+1?Cool:progress>=i?Warm:Dark,progress>=i);
                    coils[i].gameObject.SetActive(shot==1&&shotTime>.07f*i||shot==2&&shotTime<.3f+.07f*i);
                }
                scanner.localRotation=Quaternion.Euler(0,rigTime*(shot==2?213:34),0);
                for(int i=0;i<12;i++)
                    ColorOf(receiver[i],shot==3?(clean?Cool:b.red):shot==2?Warm:Metal,shot>=2);
                magneticShoe.gameObject.SetActive(shot==3);
                if(shot==3)magneticShoe.localPosition=Recycle(RecoveryT,clean)+U(.108f);
                for(int i=0;i<returnLamps.Length;i++)
                {
                    bool lit=shot==3&&Abs(i/(float)returnLamps.Length-RecoveryT)<.108f;
                    ColorOf(returnLamps[i],lit?Cool:b.ochre,lit);
                }
            }
            float RecoveryT=>Ease((shotTime-.25f)/1.38f);
        }
    }
}
