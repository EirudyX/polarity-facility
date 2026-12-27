using UnityEngine;
using System.Collections.Generic;
using static PolarityFacility.RoverCourse;

namespace PolarityFacility
{
    public sealed partial class DetachPodRun
    {
        readonly RoverCourse rover=new RoverCourse();
        readonly Transform[] wheels=new Transform[4], actors=new Transform[2], bolts=new Transform[2];
        readonly Transform[,] sockets=new Transform[2,3];
        const int DeckCount=84,WallCount=22;
        readonly Transform[] decks=new Transform[DeckCount], walls=new Transform[WallCount];
        readonly Transform[,] arcs=new Transform[2,12];
        readonly Mesh[] bedMeshes=new Mesh[DeckCount];
        readonly int[] roadKeys=new int[DeckCount];
        readonly Vector3[] bedV=new Vector3[18];
        Transform cart,fold,well,particles,berth;
        RoverLens lens;
        readonly Light[] pilotLights = new Light[2];
        Material roadMat,icePanel;
        class Prop
        {
            internal Transform root,body,shadow,mark,bridge;
            internal Transform[] targets=new Transform[2],chips=new Transform[8];
        }
        readonly Dictionary<Item,Prop> objects=new Dictionary<Item,Prop>();

        static Vector3 At(float s,float x=0,float y=0){
            Vector3 center=Road(s,out Quaternion q);
            return center+q*new Vector3(x,y,0);
        }
        static void Place(Transform parent,float s,float x=0,float y=0){
            var c=Road(s,out var q);
            parent.SetPositionAndRotation(c+q*new Vector3(x,y,0),q);
        }
        Transform Box(Transform root,Vector3 p,Vector3 size,Material m,float bevel=.04f)=>
            Solid("Assembly",root,p,size,m,bevel).transform;

        void BuildConvoy()
        {
            LoadKit();
            RenderSettings.fog=true;
            RenderSettings.fogMode=FogMode.Linear;
            RenderSettings.fogColor=new Color(.055f,.12f,.235f);
            RenderSettings.fogStartDistance=24;RenderSettings.fogEndDistance=180;
            RenderSettings.ambientLight=new Color(.34f,.47f,.71f);
            view.backgroundColor=RenderSettings.fogColor;
            view.farClipPlane=220;
            view.allowHDR=true;
            lens=view.gameObject.AddComponent<RoverLens>();
            CollapseCameraFinish.Attach(view);
            roadMat=Own(new Material(Resources.Load<Shader>("RoverDeck")));
            BuildHall();
            icePanel=Surface("ceramic trim",0,new Color(.83f,.87f,.88f),.32f,.43f);
            cart=Child("Twin induction rover",transform);cart.localScale=Vector3.one*Scale;
            var chassis=Child("Chassis",cart);
            chassis.localRotation=Quaternion.Euler(0,180,0);
            int w=0;
            foreach(var key in roverMeshes.Keys)
            {
                if(!key.StartsWith("rover."))continue;
                if(key.Contains("Wheel")){
                    var pivot=wheels[w++]=Child("Axle",chassis);
                    float x=key.Contains("Wheel_-")?-2.28f:2.28f;
                    float z=key.Contains("_-2.23")?2.23f:-2.23f;
                    pivot.localPosition=new Vector3(x,.63f,z);
                    VehiclePart(pivot,key,-pivot.localPosition,IceTint(),.92f);
                }else VehiclePart(chassis,key,Vector3.zero,IceTint(),.92f);
            }
            for(int n=0;n<slipstream.Length;n++){
                slipstream[n]=Box(transform,Vector3.zero,Vector3.one,n%4==0?coreWarm:coreCyan);
            }
            for(int i=0;i<2;i++)
            {
                float x=i==0?-1.06f:1.06f;
                var charge=i==0?corePos:coreNeg;
                crumple[i]=Child("Front crush plate",cart);
                Box(crumple[i],Vector3.zero,new Vector3(1.91f,.42f,.19f),matGold);
                Box(crumple[i],new Vector3(0,0,.11f),new Vector3(1.64f,.16f,.035f),matSpine);
                var turret=guns[i]=Child("Polar gimbal",cart);
                turret.localPosition=new Vector3(x,1.19f,3.01f);
                Cyl("Pivot",cart,turret.localPosition,.30f,.17f,matGold);
                var sleeve=muzzles[i]=Child("Recoil slide",turret);
                for(int sign=-1;sign<=1;sign+=2){
                    Box(sleeve,new Vector3(sign*.19f,.14f,.28f),new Vector3(.15f,.24f,.78f),matSteel,.025f);
                    Box(sleeve,new Vector3(sign*.18f,.27f,.29f),new Vector3(.05f,.032f,.66f),charge,.006f);
                }
                Cyl("Magnetic bore",sleeve,new Vector3(0,.14f,.29f),.105f,.68f,matCopper,2);
                driveJets[i]=Box(cart,Vector3.zero,Vector3.one,coreCyan);
                for(int k=0;k<5;k++)
                    Box(cart,new Vector3(x+.17f*(k-2),1.11f,-3.01f),new Vector3(.09f,.15f,.43f),matSpine,.02f);
                for(int axle=-1;axle<=1;axle+=2){
                    var side=new Vector3(i==0?-2.16f:2.16f,1.04f,axle*2.18f);
                    Box(cart,side,new Vector3(.57f,.36f,1.5f),matHullDark,.12f);
                    Box(cart,side+Vector3.up*.2f,new Vector3(.34f,.06f,1.12f),matGold);
                    for(int k=0;k<3;k++)
                        Box(cart,side+new Vector3(0,.24f,(k-1)*.26f),new Vector3(.37f,.025f,.075f),matSpine,.005f);
                }
                actors[i]=Sphere("Pilot",cart,Vector3.zero,.34f,i==0?corePos:coreNeg).transform;
                pilotLights[i]=CollapseCameraFinish.CoreLight(actors[i],2.6f);
                Cyl("Copper equator",actors[i],Vector3.zero,.51f,.052f,matGold);
                for(int j=0;j<3;j++){
                    var q=new Vector3(x,1.197f,Sockets[j]/Scale);
                    var mat=j==0?sigCyan:j==1?sigGold:sigViolet;
                    var ring=SignalMat("Socket "+j,j==0?ChargeColor:j==1?GoldColor:CannonColor,1,true,true);
                    sockets[i,j]=Sheet("Magnetic collar",cart,q,new Vector2(1.1f,1.1f),ring,Quaternion.Euler(90,0,0)).transform;
                    Box(cart,q+new Vector3(.61f,0,0),new Vector3(.15f,.04f,.54f),j==0?coreCyan:j==1?coreGold:coreViolet);
                }
                for(int n=0;n<12;n++)
                    arcs[i,n]=Box(transform,Vector3.zero,Vector3.one,n%3==0?coreWhite:i==0?corePos:coreNeg);
                bolts[i]=Box(transform,Vector3.zero,Vector3.one,i==0?corePos:coreNeg);
                Box(cart,new Vector3(x,.72f,-3.43f),new Vector3(1.04f,.11f,.08f),coreRed);
                Sheet("Rear reflector",cart,new Vector3(x,.74f,-3.51f),new Vector2(1.45f,.61f),sigRed);
            }
            fold=Sphere("Warp bubble",cart,new Vector3(0,.88f,0),1,Own(new Material(Resources.Load<Shader>("RoverShell")))).transform;
            fold.localScale=new Vector3(6.3f,3.8f,8.5f);
            for(int i=0;i<decks.Length;i++)BuildDeck(i);
            for(int i=0;i<walls.Length;i++)BuildSide(i);
            foreach(var o in rover.Items)BuildObject(o);
            foreach(float at in new[]{38f,310,802,1030,1310,1650,1910}){
                var zone=Child("Sector identification",transform);
                Place(zone,at);
                var accent=at<300?coreCyan:at<800?coreGold:at<1300?coreWhite:at<1600?coreViolet:coreCyan;
                string id=at<300?"01   /   DOCK":at<800?"02   /   COILS":at<1300?"03   /   RELAY":at<1600?"04   /   WELL":"05   /   EXIT";
                for(int side=-1;side<=1;side+=2){
                    var marker=Child("Code panel",zone);
                    marker.localPosition=new Vector3(10.9f*side,4,0);
                    marker.localRotation=Quaternion.Euler(0,side*65,0);
                    Box(marker,Vector3.zero,new Vector3(6.4f,2.3f,.27f),matSpine);
                    Box(marker,new Vector3(0,1,-.18f),new Vector3(6.36f,.1f,.12f),accent);
                    Label(id,marker,new Vector3(0,0,-.18f),.82f,Color.white);
                    for(int k=0;k<3;k++)Cyl("Pressure pipe",zone,new Vector3(side*(11.45f+.36f*k),1.2f+k*.54f,0),.2f,23,at<780?matCopper:matSteel,2);
                }
            }
            well=Child("Gravity well",transform);
            Place(well,WellStart+32,-6.1f,3.1f);
            var dark=Own(new Material(Resources.Load<Shader>("RoverVoid")));
            Sphere("Event horizon",well,Vector3.zero,1.6f,dark);
            Sheet("Photon ring",well,new Vector3(0,0,-.15f),new Vector2(4.5f,4.5f),
                SignalMat("Photon",new Color(.8f,.56f,1),1,true,true));
            Sheet("Accretion",well,Vector3.zero,new Vector2(9,.85f),sigViolet,Quaternion.Euler(0,0,14));
            for(int j=0;j<2;j++){
                var orbit=Child("Accretion orbit",well);
                orbit.localRotation=Quaternion.Euler(j==0?18:-12,0,j==0?16:-9);
                float radius=j==0?2.35f:3.14f;
                for(int n=0;n<64;n++){
                    float a=n*Mathf.PI/32;
                    var segment=Box(orbit,new Vector3(radius*Mathf.Sin(a),0,radius*Mathf.Cos(a)),
                        new Vector3(radius*.099f,.043f,.045f),n%11==0?coreWhite:j==0?coreViolet:coreCyan,.002f);
                    segment.localRotation=Quaternion.Euler(0,a*Mathf.Rad2Deg,0);
                }
            }
            particles=Child("Ejecta",well);
            for(int i=0;i<48;i++){
                if(i%6==0){
                    var scrap=Child("Drawn bearing",particles);
                    Cyl("Retaining ring",scrap,Vector3.zero,.17f,.09f,matGold,2,null,8);
                    Cyl("Spindle",scrap,Vector3.zero,.09f,.13f,matSpine,2);
                }else Box(particles,Vector3.zero,new Vector3(.09f,.08f,.34f),i%4==0?coreViolet:icePanel);
            }
            berth=Child("Receiving dock",transform);Place(berth,Finish);
            Cyl("Dock",berth,new Vector3(0,-.74f,0),14,1.42f,matHullMid,0,null,56);
            for(int side=-1;side<=1;side+=2){
                Box(berth,new Vector3(7*side,6,3),new Vector3(2.5f,12,2.6f),matSteel);
                Box(berth,new Vector3(7*side,6,1.6f),new Vector3(.45f,10,.15f),coreCyan);
            }
            Box(berth,new Vector3(0,10,3),new Vector3(15,2,1.4f),matHullMid);
            Label("04   /   RECEIVER",berth,new Vector3(0,10,2.23f),1,Color.white);
        }
        static Color IceTint()=>new Color(.26f,.76f,1);
        void BuildDeck(int i)
        {
            var d=decks[i]=Child("Breakaway road",transform);
            roadKeys[i]=int.MinValue;
            var mesh=bedMeshes[i]=Own(new Mesh());
            mesh.MarkDynamic();
            int[] triangles=new int[48];
            for(int k=0;k<8;k++){
                int n=k*2,t=k*6;
                triangles[t]=n;triangles[t+1]=n+2;triangles[t+2]=n+1;
                triangles[t+3]=n+1;triangles[t+4]=n+2;triangles[t+5]=n+3;
            }
            mesh.vertices=bedV;mesh.triangles=triangles;
            d.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            d.gameObject.AddComponent<MeshRenderer>().sharedMaterial=roadMat;
            Box(d,new Vector3(0,-.4f,0),new Vector3(17.92f,.71f,2.94f),matSteelDark);
            for(int side=-1;side<=1;side+=2){
                Box(d,new Vector3(side*2.95f,.012f,0),new Vector3(.086f,.02f,2.55f),matHullMid,.005f);
                Box(d,new Vector3(side*8.47f,.014f,0),new Vector3(.28f,.024f,3.1f),matGold,.008f);
                Box(d,new Vector3(side*9.27f,.34f,0),new Vector3(.42f,.86f,3.15f),matHullDark);
                Box(d,new Vector3(side*9.23f,.79f,0),new Vector3(.44f,.09f,2.78f),i%4==0?coreWarm:matGold);
                Box(d,new Vector3(side*8.99f,.42f,0),new Vector3(.13f,.11f,2.4f),coreCyan);
            }
        }
        readonly Transform[] crumple=new Transform[2];
        readonly Transform[] guns=new Transform[2],muzzles=new Transform[2],driveJets=new Transform[2];
        readonly Transform[] slipstream=new Transform[30];
        readonly Renderer[,] sectorLamps=new Renderer[WallCount,2];
        readonly Transform[,] rotors=new Transform[WallCount,2];
        void BuildSide(int i)
        {
            var root=walls[i]=Child("Service hall",transform);
            for(int side=-1;side<=1;side+=2){
                var pier=Child("Pier",root);
                pier.localPosition=Vector3.right*(side*13);
                Box(pier,new Vector3(0,1,0),new Vector3(1.73f,32,1.7f),matSteel);
                Box(pier,new Vector3(-side*.94f,3,0),new Vector3(.23f,11,.62f),matGold);
                Box(pier,new Vector3(4*side,0,0),new Vector3(.86f,40,13),matHullMid);
                sectorLamps[i,side<0?0:1]=Box(pier,new Vector3(-side*1.12f,4,.42f),new Vector3(.21f,6.7f,.23f),coreCyan).GetComponent<Renderer>();
                for(int j=0;j<3;j++){
                    Box(pier,new Vector3(side*1.8f,j*6-3,0),new Vector3(1.7f,.42f,12.2f),matSpine);
                    Box(pier,new Vector3(side*1.15f,j*6-2.72f,0),new Vector3(.34f,.16f,10.3f),j==2?coreWarm:coreCyan);
                }
                if(i%3==1){
                    var fan=Child("Pump",pier);
                    fan.localPosition=new Vector3(1.72f*side,5,5);
                    fan.localRotation=Quaternion.Euler(0,90*side,0);
                    VehiclePart(fan,"turbine",Vector3.zero,new Color(.2f,.44f,.52f),.73f);
                    rotors[i,side<0?0:1]=VehiclePart(fan,"turbine.Rotor",Vector3.zero,new Color(.15f,.61f,.75f),.86f);
                }else{
                    for(int j=0;j<5;j++)Box(pier,new Vector3(3.43f*side,5,2+j*1.9f),new Vector3(.3f,2.48f,1.55f),i%2==0?matGold:matPlate);
                }
            }
            Box(root,new Vector3(0,15,0),new Vector3(27,1.5f,1.6f),matHullDark);
            Box(root,new Vector3(0,14,0),new Vector3(17,.18f,.8f),coreWarm);
            Box(root,new Vector3(0,-6,0),new Vector3(29,1.4f,1.5f),matSteel);
        }

        void DrawTrack()
        {
            int first=Mathf.FloorToInt(rover.S/3)-13;
            for(int k=first;k<first+decks.Length;k++)
            {
                int i=(k+DeckCount*100)%decks.Length;
                var d=decks[i]; float s=k*3;
                float t=Mathf.Max(0,(rover.S-s-5.5f)/10);
                bool visible=s<Finish+6 && s>=-15 && t<1.4f && (rover.Miss<0 || s<rover.S-1.5f);
                if(d.gameObject.activeSelf!=visible)d.gameObject.SetActive(visible);
                if(!visible)continue;
                Place(d,s);
                if(roadKeys[i]!=k){
                    roadKeys[i]=k;
                    bool cut=Mathf.Abs(s-Rift)<5;
                    // Remove the backing slab and paint under the service pit.
                    for(int part=0;part<=7;part++)
                        if(part<=2 || part>=6)d.GetChild(part).gameObject.SetActive(!cut);
                    for(int j=0;j<=8;j++)
                    for(int n=0;n<2;n++)
                        {
                            float at=s-1.5f+j*.375f;
                            float x=n==0?-9:9;
                            bedV[j*2+n]=d.InverseTransformPoint(At(at,x));
                            roadUv[j*2+n]=new Vector2(x,at);
                        }
                    bedMeshes[i].uv=roadUv;
                    bedMeshes[i].vertices=bedV;
                    bedMeshes[i].RecalculateNormals();bedMeshes[i].RecalculateBounds();
                }
                if(t>0){
                    d.position-=Vector3.up*t*t*14;
                    d.Rotate(100*t,0,32*t);
                }
            }
            for(int i=0;i<walls.Length;i++){
                int index=Mathf.FloorToInt(rover.S/12)-3;
                float s=(index+(i-index+walls.Length*20)%walls.Length)*12;
                bool straight=true;
                foreach(float bend in Corners)if(s>bend-8 && s<bend+Arc+8)straight=false;
                walls[i].gameObject.SetActive(s<Finish+5 && straight);
                if(straight){
                    Place(walls[i],s);
                    var lamp=s<280?coreCyan:s<780?coreGold:s<1250?coreWhite:s<1440?coreViolet:s<1700?coreGold:coreCyan;
                    for(int side=0;side<2;side++)
                        if(sectorLamps[i,side].sharedMaterial!=lamp)sectorLamps[i,side].sharedMaterial=lamp;
                    if(!reducedMotion && rotors[i,0])
                        for(int side=0;side<2;side++)
                            rotors[i,side].localRotation=Quaternion.Euler(0,0,rover.Clock*(side==0?75:-75));
                }
            }
        }
    }
}
