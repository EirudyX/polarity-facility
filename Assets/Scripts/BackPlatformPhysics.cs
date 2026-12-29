using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        const int SolidLayer=9, Solids=1<<SolidLayer;
        readonly Rigidbody[] bodies=new Rigidbody[2];
        readonly V[] drive=new V[2],floorNormal=new V[2];
        readonly bool[] grounded=new bool[2],leap=new bool[2];
        readonly List<V> pads=new List<V>();
        readonly int[] resting={-1,-1};

        PhysicsMaterial shellMaterial;
        MeshCollider surfaceCollider;
        Mesh road;
        bool coupled,heldByMachine;
        float cooldown,surge;
        readonly bool[] sprint=new bool[2];
        readonly int[] contactPole=new int[2];
        int terrainKey=-1;

        // Solid envelopes are attached to their moving parent, not to decorative
        // lamps, screws or material strips. The running surface is one welded mesh.
        BoxCollider Block(Transform parent,V local,V span,string name="Machine housing")
        {
            var t=Group(name,V.zero);t.SetParent(parent,false);t.localPosition=local;
            t.gameObject.layer=SolidLayer;
            var box=t.gameObject.AddComponent<BoxCollider>();box.size=span;return box;
        }
        void WorldBlock(V p,V span)=>Block(fixtures,p,span);
        void FitMachineColliders()
        {
            Block(train,V.up*1.28f,new V(3.5f,2.85f,11.15f),"Car body");
            Block(parcel,V.zero,new V(1,2,1));
            Block(pressDesk,V.up*1.26f,new V(8.83f,2.52f,1.82f));
            Block(bucket,V.up*.7f,new V(3,1.4f,2));
            Block(counter,V.up*.55f,new V(2.21f,1.48f,1.74f));
            for(int side=-1;side<=1;side+=2)Block(lift,new V(side*1.46f,.51f,0),new V(.17f,.72f,3.25f));
            Block(pressBeam,V.zero,new V(12,.63f,1));
            Block(arm,V.down*2.6f,new V(.24f,5.2f,.21f));
            Block(arm,V.down*5,new V(2.1f,2,.42f));
            Block(wheel,V.zero,new V(6.15f,6.15f,1.18f));
            for(int i=0;i<2;i++)
            {
                int d=i*2-1;
                Block(locks[i],V.up*.71f,new V(1.61f,1.26f,2.42f));
                Block(carts[i],V.up*.13f,new V(1,1.39f,1));
                for(int end=-1;end<=1;end+=2)WorldBlock(site[0]+new V(d*9,.54f,end*5.9f),new V(.65f,1.12f,3.6f));
                for(int k=-1;k<=1;k+=2)
                {
                    WorldBlock(site[0]+new V(d*10.9f,2,k*7),new V(1.39f,4.6f,1.39f));
                    V a=site[6]+new V(d*5.5f,0,k*6);
                    WorldBlock(Ground(a)+V.up*2,new V(.56f,4.45f,.56f));
                }
                for(int j=1;j<=3;j++)WorldBlock(site[j]+new V(d*7,3,8),new V(.84f,7,.84f));
                WorldBlock(site[1]+new V(d*7,1.8f,5.84f),new V(1.25f,3.75f,1.75f));
                WorldBlock(site[3]+new V(i==0?-3:1,.5f,3.42f),new V(1.78f,.78f,.55f));
                for(int n=0;n<16;n++)
                {
                    var turn=Quaternion.Euler(0,n*22.5f,0);
                    Block(ports[i],turn*V.forward*1.23f,new V(.49f,.36f,.32f)).transform.localRotation=turn;
                }
            }
            WorldBlock(site[2]+new V(0,5.8f,7.65f),new V(11.21f,11.31f,.33f));
            WorldBlock(site[3]+new V(5,1.98f,6),new V(2.38f,4.22f,2.4f));
            for(int j=0;j<3;j++)
            {
                V w=j==0?V.left:V.Cross(V.up,site[j+4].normalized);
                Block(sockets[j],w*6.5f+V.up*.68f,new V(1.7f,1.78f,1.73f));
                for(int k=-1;k<=(j==0?-1:1);k+=2)WorldBlock(Ground(site[j+4]+w*k*5.46f)+V.up*.91f,new V(.56f,2.38f,.59f));
            }
            WorldBlock(site[0]+new V(-6,.51f,-4.2f),new V(2.1f,.51f,2.8f));
            // End stops on the cantilever. The two side exits stay open.
            WorldBlock(site[0]+new V(0,.8f,-8.89f),new V(18,1.29f,.17f));
            for(int i=-1;i<=1;i+=2)WorldBlock(site[0]+new V(i*6.12f,.8f,8.66f),new V(5.22f,1.05f,.19f));
        }
        void CreateBody(int i)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball[i]=g.transform;g.name=i==0?"A":"B";g.layer=8;
            ball[i].localScale=V.one*(MagnetRules.Radius*2);
            g.GetComponent<Renderer>().sharedMaterial=Mat(i==0?red:blue,true);
            if(!shellMaterial)shellMaterial=new PhysicsMaterial("Rolling shell"){
                dynamicFriction=.16f,staticFriction=.22f,bounciness=.04f,frictionCombine=PhysicsMaterialCombine.Minimum};
            g.GetComponent<SphereCollider>().sharedMaterial=shellMaterial;
            var b=bodies[i]=g.AddComponent<Rigidbody>();
            b.mass=1;b.interpolation=proof?RigidbodyInterpolation.None:RigidbodyInterpolation.Interpolate;
            b.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            b.angularDamping=.65f;b.maxAngularVelocity=35;
            var seam=Disc(V.zero,.5025f,voidColor,false,ball[i]);
            seam.localScale=new V(1.005f,.038f,1.005f);seam.localRotation=Quaternion.Euler(0,0,90);
            for(int d=-1;d<=1;d+=2)
            {
                var cap=Disc(V.right*(d*.48f),.12f,steel,false,ball[i]);
                cap.localScale=new V(.24f,.025f,.24f);cap.localRotation=Quaternion.Euler(0,0,90);
            }
            core[i]=CollapseCameraFinish.CoreLight(ball[i],2.3f);
            halo[i]=Group("Induction / "+i,V.zero);Hoop(halo[i],V.zero,.69f,.033f,i==0?red:blue,true,32);
        }
        float DeckY(V p)
        {
            float h=Height(p);
            if(Abs(p.x)<10&&p.z< -71)return h+.314f;
            float top=OnExtension(p)?.185f:0;
            for(int j=1;j<=6;j++)
            {
                V d=p-site[j];
                top=Max(top,.185f*Clamp01((j<4?10:8)-Max(Abs(d.x),Abs(d.z))+.5f));
            }
            float r=p.magnitude;
            if(Min(Abs(p.x),Abs(p.z))<=7&&Abs(Max(Abs(p.x),Abs(p.z))-69)<=7)top=Max(top,.185f);
            if(Min(Abs(p.x),Abs(p.z))<3.4f&&r<60)top=Max(top,.145f);
            return h+top+LiftHeight(p);
        }
        V Deck(V p)=>p+V.up*DeckY(p);
        V DeckNormal(V p)=>new V(DeckY(p-V.right*.25f)-DeckY(p+V.right*.25f),.5f,
            DeckY(p-V.forward*.25f)-DeckY(p+V.forward*.25f)).normalized;
        V BallRest(V p)=>Deck(p)+V.up*((MagnetRules.Radius+.032f+(pads.Exists(v=>Dist(v,p)<.83f)?.093f:0))/Max(.6f,DeckNormal(p).y));
        void BakeSurface()
        {
            int key=Done(0)?1:0;
            for(int i=1;i<=6;i++)if(Open(i)&&(i>3||Done(i)))key|=1<<i;
            if(s.step[1]==1||s.step[1]==2)key|=128;
            for(int j=4;j<=6;j++)if(Done(j))key|=1<<(j+4);
            if(key==terrainKey)return;terrainKey=key;
            if(!surfaceCollider)surfaceCollider=Group("Continuous running surface",V.zero).gameObject.AddComponent<MeshCollider>();
            var vertices=new List<V>();var triangles=new List<int>();
            var slots=new Dictionary<int,int>();
            int Point(int x,int z)
            {
                int k=(x+201)*403+z+201;
                if(slots.TryGetValue(k,out int found))return found;
                int n=vertices.Count;vertices.Add(Deck(new V(x,0,z)*.5f));slots.Add(k,n);return n;
            }
            int range=Done(0)?182:20;
            for(int x=-range;x<range;x++)for(int z=-182;z<(Done(0)?182:-140);z++)
            {
                if(!Floor(new V(x+.5f,0,z+.5f)*.5f))continue;
                int a=Point(x,z),b=Point(x,z+1),c=Point(x+1,z+1),d=Point(x+1,z);
                triangles.Add(a);triangles.Add(b);triangles.Add(c);triangles.Add(a);triangles.Add(c);triangles.Add(d);
            }
            if(road)Destroy(road);
            road=new Mesh{name="Station deck",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            road.SetVertices(vertices);road.SetTriangles(triangles,0);surfaceCollider.sharedMesh=road;
        }
        V ClearSpawn(int i,V start)
        {
            for(int n=0;n<9;n++)for(int d=0;d<8;d++)
            {
                V v=start+Quaternion.Euler(0,d*45,0)*V.forward*n*.85f;
                if(Floor(v)&&Dist(v,pos[1-i])>1.05f&&!Physics.CheckSphere(Deck(v)+V.up*.55f,.51f,Solids))return v;
            }
            return site[0]+V.back*3+V.right*(i*4-2);
        }
        void PutBody(int i,V p)
        {
            pos[i]=p;vel[i]=V.zero;grounded[i]=false;
            if(!bodies[i])return;
            var b=bodies[i];b.transform.position=BallRest(p);
            b.position=b.transform.position;
            if(!b.isKinematic){b.linearVelocity=V.zero;b.angularVelocity=V.zero;}
            coupled=false;surge=0;resting[i]=-1;
        }
        void MachineControl(bool active)
        {
            if(active==heldByMachine)return;
            heldByMachine=active;coupled=false;surge=0;
            for(int i=0;i<2;i++)
            {
                var b=bodies[i];
                if(active){b.linearVelocity=V.zero;b.angularVelocity=V.zero;}
                b.isKinematic=active;leap[i]=false;
                if(!active)
                {
                    b.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
                    b.position=BallRest(pos[i]);
                    b.linearVelocity=V.zero;b.angularVelocity=V.zero;
                }
            }
        }
        void FixedUpdate()
        {
            if(sky!=null){sky.PhysicsTick();return;}
            if(proof||heldByMachine||resetAsk||ended||restartFade>0)return;
            PhysicsStep(Time.fixedDeltaTime);
        }
        void PhysicsStep(float dt)
        {
            for(int i=0;i<2;i++)
            {
                var b=bodies[i];pos[i]=MagnetRules.Planar(b.position);vel[i]=MagnetRules.Planar(b.linearVelocity);
                if(b.position.y<Height(pos[i])-2.8f||b.position.y< -3)
                {Respawn(i);Cancel();Tone(110);continue;}
                // On a change of grade the old tangent points away from the new face.
                // Allow for the solver deflecting a rolling ball at the lip. The 12 cm
                // gap is smaller than the normal landing probe's 14 cm allowance.
                bool rolling=Done(0)&&grounded[i]&&surge<=0;
                bool hit=rolling?
                    Physics.SphereCast(b.position+V.up*.2f,MagnetRules.Radius,V.down,out var info,.32f,1,QueryTriggerInteraction.Ignore):
                    Physics.SphereCast(b.position,.36f,V.down,out info,.26f,1,QueryTriggerInteraction.Ignore);
                grounded[i]=hit&&(rolling?info.normal.y>RollingNormal:info.normal.y>.62f&&V.Dot(b.linearVelocity,info.normal)<.65f);
                floorNormal[i]=grounded[i]?info.normal:V.up;
                if(leap[i]&&grounded[i])
                {b.linearVelocity=vel[i]+V.up*4.07f;grounded[i]=false;Tone(510,.13f);}
                leap[i]=false;
                if(grounded[i]&&!InstantProof)Checkpoint(i);
            }
            PairDrive(dt);
            if(!Done(0)){zone=0;EntranceStep(dt);return;}
            PressureStep(dt);
        }
        void PairDrive(float dt)
        {
            cooldown-=dt;surge-=dt;
            V delta=bodies[1].position-bodies[0].position;
            float distance=MagnetRules.Planar(delta).magnitude;
            V axis=MagnetRules.Planar(delta).normalized;
            bool same=!Pair;
            if(MagnetRules.IsRelease(coupled,same))
            {
                coupled=false;surge=.32f;cooldown=.52f;
                for(int i=0;i<2;i++)bodies[i].linearVelocity=V.up*bodies[i].linearVelocity.y+axis*(i==0?-5.2f:5.2f);
                Released(axis);Tone(156,.36f);
            }
            bool blocked=delta.sqrMagnitude>MagnetRules.Range*MagnetRules.Range||
                Physics.Linecast(bodies[0].position,bodies[1].position,Solids,QueryTriggerInteraction.Ignore);
            if(!blocked&&MagnetRules.CanLatch(same,distance,Abs(delta.y),cooldown))coupled=true;
            if(blocked||distance>1.6f||Abs(delta.y)>.7f)coupled=false;
            float sep=V.Dot(bodies[1].linearVelocity-bodies[0].linearVelocity,axis);
            float pair=blocked?0:coupled?Clamp((distance-.96f)*34+sep*5,-10,26):MagnetRules.PairForce(same,delta.magnitude);
            for(int i=0;i<2;i++)
            {
                var b=bodies[i];V planar=MagnetRules.Planar(b.linearVelocity);
                bool coast=drive[i]==V.zero;
                float damping=surge>0?.55f:!grounded[i]?.22f:coast?10:5.1f;
                float strength=surge>0?4:grounded[i]?21:5;
                if(grounded[i]&&surge<=0)
                {
                    bool express=sky==null&&Done(0)&&pos[i].magnitude>82;
                    strength=sprint[i]?(express?62:46):(express?49:21);
                }
                V force=drive[i]*strength+axis*(i==0?pair:-pair)-planar*damping;
                if(grounded[i]&&coast&&surge<=0)
                {
                    int pad=PadAt(i,.88f);
                    if(pad>=0&&!coupled)force=(pads[pad]-pos[i])*64-planar*15;
                    else if(planar.sqrMagnitude<.035f&&Abs(pair)<2&&!coupled)force=-planar*24;
                }
                if(grounded[i])force-=V.ProjectOnPlane(Physics.gravity,floorNormal[i]);
                b.AddForce(force,ForceMode.Acceleration);
                if(planar.magnitude>MagnetRules.SpeedLimit)b.linearVelocity=planar.normalized*MagnetRules.SpeedLimit+V.up*b.linearVelocity.y;
                if(sky==null&&Done(0)&&grounded[i]&&surge<=0)FollowDeck(b,dt);
            }
        }
        // The 8:7 south grade plus the plate bevel is steeper than the bare ramp.
        const float RollingNormal=.48f;
        // At a crest PhysX carries the uphill velocity onto the next face. Probe one
        // step ahead with the rolling radius. Never pull an airborne ball onto a deck.
        static void FollowDeck(Rigidbody body,float dt)
        {
            V velocity=body.linearVelocity;
            V step=MagnetRules.Planar(velocity)*dt;
            if(step.sqrMagnitude<.0001f)return;
            const float lift=.55f;
            float reach=step.magnitude*1.84f+.12f;
            if(!Physics.SphereCast(body.position+step+V.up*lift,MagnetRules.Radius,V.down,
                out var support,lift+reach,1,QueryTriggerInteraction.Ignore)||support.normal.y<RollingNormal)return;
            float rise=lift-support.distance;
            if(velocity.y*dt<=rise+.001f)return;
            velocity.y=rise/dt;
            body.linearVelocity=velocity;
        }
        int PadAt(int i,float radius)
        {
            int id=-1;
            for(int j=0;j<pads.Count;j++)
            {
                float d=Dist(pos[i],pads[j]);if(d>=radius)continue;
                radius=d;id=j;
            }
            return id;
        }
        bool Rest(int i,V p)=>grounded[i]&&Dist(pos[i],p)<.82f;
        void PressureStep(float dt)
        {
            for(int i=0;i<2;i++)
            {
                int id=PadAt(i,.84f);
                if(id>=0&&!InstantProof&&plungers.Exists(p=>p.needed&&p.point==pads[id]&&p.show<.85f))id=-1;
                if(id>=0&&!Rest(i,pads[id]))
                {
                    // A small solver bounce must not count as a second landing.
                    if(id==resting[i]&&bodies[i].position.y<DeckY(pos[i])+.64f&&Abs(bodies[i].linearVelocity.y)<1.5f)
                    {press[i]=false;continue;}
                    id=-1;
                }
                bool changed=id!=resting[i];
                if(changed){resting[i]=id;if(id>=0)Tone(380+90*i,.1f);}
                press[i]=id>=0&&(changed||contactPole[i]!=pole[i]);

                contactPole[i]=pole[i];
            }
            Interact();
        }
    }
}
