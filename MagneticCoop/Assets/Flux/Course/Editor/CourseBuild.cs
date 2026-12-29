using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using System.Linq;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public static partial class FluxBuild
{
    static void Palette()
    {
        cube=Resources.GetBuiltinResource<Mesh>("Cube.fbx");ground=LayerMask.NameToLayer("Ground");
        grain=GrainMap();china=Mat("Ceramic");slate=Mat("Anthracite");metal=Mat("Titanium");lamp=Mat("Ice");
        vent=Mat("Louvre");window=Mat("Sky light");orange=Mat("Running amber");
        clear=BuildMaterial("Side glazing","Flux/Laminate","7DD4FF40");clear.SetColor("_Tint",Hex("7DD4FF40"));
        split=BuildMaterial("Divider","Flux/Laminate","E087FFAE");split.SetColor("_Tint",Hex("E087FFAE"));
        rose=Porcelain("Rose ceramic","FC8DAA",1.9f,0);
        lavender=BuildMaterial("Elevator pad","Flux/Socket","B458FF");
        bridge=Porcelain("Lift enamel","409CEA",2,0);
        green=Mat("Drift");
        const string path=courseFolder+"Track.physicMaterial";
        ice=AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
        if(!ice){
            ice=new PhysicsMaterial("Track"){dynamicFriction=0,staticFriction=0,bounciness=0,frictionCombine=PhysicsMaterialCombine.Minimum};
            AssetDatabase.CreateAsset(ice,path);
        }
    }
    static void LevelOne()
    {
        Slab("01   /   Entrance",-15,-4,-3.4f,3.4f,0,5,china);
        Slab("浮升顶板",-7.4f,-2.78f,-3.4f,3.4f,6.34f,.34f,china);
        Guard("下冲导板",new V(-2.86f,3,0),new V(.18f,6,6.8f));
        Guard("上冲导板",new V(4.08f,2.94f,0),new V(.16f,5.88f,6.8f));
        Guard("出井导向",new V(2.79f,3.28f,0),new V(.16f,5.15f,3.05f));
        for(int s=-1;s<=1;s+=2){
            Guard("起点护板",new V(-10,1,s*3.37f),new V(10,2,.09f));
            Guard("落井导轨",new V(-.15f,1,s*1.47f),new V(9.51f,10.8f,.12f));
            var funnel=Guard("入井收口",new V(-5.82f,2.95f,2.36f*s),new V(2.79f,6.1f,.12f));
            funnel.rotation=Quaternion.Euler(0,s*42,0);
        }
        var path=new System.Collections.Generic.List<V>();
        for(int j=0;j<=144;j++){
            float angle=(-90+180*j/144f)*Deg2Rad;
            path.Add(new V(4*Sin(angle),-4*Cos(angle),0));
        }
        Rail("01 Arc",path,V.back,3,china);
        Zone("01   上浮下冲",new V(-5,3,0),new V(4.78f,6,6.8f),V.down,25,2.75f,2.7f);
        VectorMark(new V(-3.66f,3,2.13f),V.down,4.15f);
        Hatch(new V(3.5f,7.95f,0));
    }
    static void AddStagingMarks()
    {
        var marks=Node("02   Staging marks",V.zero);
        var dark=Mat("Anthracite");
        var yellow=Mat("Hazard");
        // Mark the edge and a single-file centre line without adding colliders.
        Box(marks,new V(11.94f,5.811f,-3.36f),new V(.10f,.016f,18.85f),dark);
        for(int j=0;j<16;j++)
            Box(marks,new V(11.94f,5.825f,-12.25f+1.18f*j),new V(.084f,.009f,.56f),yellow);
        for(int side=-1;side<=1;side+=2){
            Box(marks,new V(14.25f+side*.61f,5.811f,-2.7f),new V(.048f,.016f,19.2f),dark);
            for(int i=0;i<2;i++)
                Box(marks,new V(14.25f+side*.51f,5.816f,.25f-i*2.3f),new V(.126f,.02f,1.02f),yellow);
        }
    }
    static void LevelTwo()
    {
        Slab("02   /   Receiver",6.23f,18,-12.8f,7.5f,5.8f,10.65f,china).GetComponent<Collider>().sharedMaterial=ice;
        Block("接应位",new V(8.02f,6.275f,0),new V(1.26f,.95f,2.85f),slate);
        Block("接应靠挡",new V(7.45f,7.07f,0),new V(.18f,.64f,2.85f),metal);
        DetailBox(new V(7.45f,7.4f,0),new V(.155f,.03f,2.81f),lamp);
        DetailBox(new V(8.06f,6.76f,0),new V(.81f,.013f,1.63f),orange);
        Rail("01 Return incline",new System.Collections.Generic.List<V>{new V(8.02f,6.75f,1.425f),new V(8.02f,5.8f,4.43f)},V.right,1.26f,china);
        Slab("反向止挡",8.5f,18,-13.13f,-12.8f,10.8f,5,slate);
        Guard("斜坡侧板",new V(18.04f,7,-.3f),new V(.1f,2.65f,24.95f));
        Guard("回退侧板",new V(12.05f,7,-8.76f),new V(.12f,2.5f,8.1f));
        Zone("02   水平蓄力",new V(15,8.3f,-3.36f),new V(6,5.2f,18.88f),V.forward,14.5f,1,1);
        AddStagingMarks();
        VectorMark(new V(17.77f,7.22f,-3.36f),V.forward,12);
        var ramp=new System.Collections.Generic.List<V>();
        float theta=11.6f*Deg2Rad;
        for(int i=0;i<=28;i++){
            float a=theta*i/28;
            ramp.Add(new V(12,5.8f+11*(1-Cos(a)),7.5f+11*Sin(a)));
        }
        V end=ramp.Last();
        ramp.Add(new V(12,end.y+(13-end.z)*Tan(theta),13));
        Rail("02 Launch",ramp,V.right,12,Mat("Slipway"));
        const float landing=47;
        var deck=Block("02   /   蓝色升降台",new V(12,-.29f,30.0f),new V(13.6f,.58f,33.94f),bridge);
        course.lift=deck.gameObject.AddComponent<Rigidbody>();
        course.lift.isKinematic=true;course.lift.useGravity=false;
        course.lift.interpolation=RigidbodyInterpolation.Interpolate;
        Block("Lift return stop",new V(12,.42f,13.19f),new V(13.55f,.87f,.16f),bridge,true,deck);
        for(int s=-1;s<=1;s+=2){
            DetailBox(new V(12+s*6.52f,.009f,30),new V(.084f,.016f,33.5f),lamp,deck);
            DetailBox(new V(12+s*6.78f,-.34f,30),new V(.159f,.36f,33.79f),metal,deck);
            DetailBox(new V(12+s*6.86f,-.34f,30),new V(.042f,.11f,33.62f),lamp,deck);
        }
        Slab("02   /   Landing",4,20,landing,66,5.8f,10.85f,china);
        course.button=Block("02   /   紫色升降按钮",new V(12,5.855f,53),new V(3.9f,.115f,3.2f),lavender);
    }
    static void CatchDeck()
    {
        // Keep the first arrival in reach until the other player clears the lip.
        Guard("03   /   接应缓冲玻璃",new V(12,25.4f,88.4f),new V(3.65f,10,.15f));
        var trim=Node("03   Exit guides",V.zero);
        var ink=Mat("Anthracite");
        var arrow=Mat("Hazard");
        for(int s=-1;s<=1;s+=2){
            float edge=12+s*1.82f;
            Box(trim,new V(edge,25.4f,88.4f),new V(.06f,10,.12f),ink);
            Box(trim,new V(edge,21.12f,88.332f),new V(.064f,1.42f,.017f),arrow);
            for(int j=0;j<3;j++)
                for(int k=-1;k<=1;k+=2){
                    var p=new V(12+s*(1.6f+j*.53f),20.414f,87.28f+k*.23f);
                    Box(trim,p,new V(.131f,.017f,.66f),ink,-s*k*41);
                }
            Box(trim,new V(12+s*3.48f,20.412f,89.6f),new V(.084f,.016f,3.35f),arrow);
        }
        Box(trim,new V(12,30.38f,88.4f),new V(3.68f,.065f,.16f),ink);
    }
    static void TransferSides()
    {
        for(int side=-1;side<=1;side+=2)
            Guard("03   /   转向护板 "+side,new V(12+side*7.02f,21.52f,97.72f),new V(.105f,2.24f,24.54f));
    }
    static void LevelThree()
    {
        const float width=3.35f;
        float exit=BowlEnd(66,5.8f,20.4f);
        Bowl("03 Twin arc",66,5.8f,20.4f,width);
        Guard("03   /   回程背板",new V(12,23.55f,65.917f),new V(3.5f,32.9f,.166f));
        Guard("03   /   入槽导板",new V(12,26.91f,67.17f),new V(3.47f,44.18f,.10f));
        Guard("03   /   中央透明板",new V(12,12,73.8f),new V(.135f,24.8f,29.9f),split);
        Guard("03   /   玻璃上沿",new V(12,33.2f,73.8f),new V(.135f,17.6f,29.9f));
        for(int s=-1;s<=1;s+=2){
            Guard("03   /   安全玻璃",new V(12+s*1.72f,20.75f,(exit+66)/2),new V(.1f,42.5f,exit-66));
            var guide=Guard("03   /   分道入口",new V(12+s*3.75f,7,63.8f),new V(.15f,2.48f,6.1f));
            guide.rotation=Quaternion.Euler(0,-s*43,0);
            Slab("03   /   分道止挡",s>0?13.68f:4,s>0?20:10.32f,65.53f,66,8,2.2f,slate);
            DetailBox(new V(12+s*1.685f,6.55f,66),new V(.085f,1.5f,.119f),lamp);
        }
        Slab("03   /   Transfer",5,19,exit,110,20.4f,22.8f,china);
        Block("03   /   接力挡边",new V(12,20.775f,exit+.721f),new V(3.49f,.75f,.14f),metal);
        DetailBox(new V(12,21.156f,exit+.721f),new V(3.41f,.025f,.125f),orange);
        CatchDeck();
        TransferSides();
    }
    static void LevelFour()
    {
        float exit=BowlEnd(110,20.4f,36);
        Bowl("04 Cycle",110,20.4f,36,14);
        Guard("04   /   回程背板",new V(12,36.85f,109.92f),new V(14,30.3f,.16f));
        Guard("04   /   入槽导板",new V(12,34.21f,111.17f),new V(14,29.58f,.1f));
        Zone("04   循环蓄力",new V(12,17.19f,116),new V(14,5.77f,12.4f),V.down,3f,5f,50);
        VectorMark(new V(18.78f,17,116),V.down,4.2f);
        for(int s=-1;s<=1;s+=2){
            Guard("04   /   弧槽挡板",new V(12+s*7.05f,26,(110+exit)/2),new V(.12f,24.1f,exit-110));
            Guard("04   /   终点侧板",new V(12+s*7,37,140),new V(.16f,2.1f,22));
        }
        Slab("04   /   Arrival",5,19,exit,142,36,23,china);
        Slab("04   /   Dock left",5,8,142,146,36,23,china);
        Slab("04   /   Dock right",16,19,142,146,36,23,china);
        Slab("04   /   Dock end",5,19,146,151,36,23,china);
        Slab("04   /   End rail",5,19,151,151.32f,38.8f,2.8f,slate);
        course.sockets=new Transform[2];course.goalLights=new Renderer[2];course.lit=Mat("Ice");
        for(int i=0;i<2;i++){
            V p=new V(10+i*4,36,144);
            course.sockets[i]=Node("Dock "+(1+i),p);
            Aperture("Dock "+(1+i)+" mouth",p,2,.78f,slate);
            course.goalLights[i]=Block("Socket "+i,p-V.up*.937f,new V(4,.15f,4),metal).GetComponent<Renderer>();
            DetailBox(p+V.back*1.58f+V.up*.01f,new V(1.39f,.015f,.06f),orange);
        }
    }
    public static void BuildCourse()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        // Only the new scene is written, leaving both previous levels intact.
        if(!EditorSceneManager.SaveScene(scene,coursePath,true))throw new System.Exception("Could not make working scene");
        scene=EditorSceneManager.OpenScene(coursePath);
        var keep=new[]{"Main Camera","PlayerBCamera","plyerA","plyerB","Directional Light","Global Volume"};
        foreach(var root in scene.GetRootGameObjects())if(!keep.Contains(root.name))Object.DestroyImmediate(root);
        Palette();
        stage=new GameObject("08  /  REVERSE CHARGE").transform;
        course=stage.gameObject.AddComponent<ReverseCourse>();
        course.balls=new Rigidbody[2];course.starts=new Transform[6];
        for(int i=0;i<2;i++){
            var player=GameObject.Find(i==0?"plyerA":"plyerB");
            var p=new V(i==0?-11.1f:-9.9f,.54f,i==0?-.84f:.84f);
            player.transform.position=p;
            // The project's keyboard controller only accepts Ground when the optional ball layer is absent.
            if(LayerMask.NameToLayer("MagneticBall")<0)player.layer=ground;
            player.GetComponent<MagneticPole>().pole=MagneticPoleState.None;
            course.balls[i]=player.GetComponent<Rigidbody>();
            var camera=GameObject.Find(i==0?"Main Camera":"PlayerBCamera");
            camera.GetComponent<ThirdPersonCamera>().enabled=false;
            camera.AddComponent<CourseView>();
            camera.transform.position=p+new V(0,3,-7);
            camera.transform.LookAt(p+V.up*.27f);
            camera.GetComponent<Camera>().nearClipPlane=.05f;
            course.starts[i]=Node("Checkpoint 02."+i,new V(14.25f,6.36f,.25f-2.3f*i),stage);
            course.starts[2+i]=Node("Checkpoint 03."+i,new V(11+i*2,6.36f,56.5f),stage);
            course.starts[4+i]=Node("Checkpoint 04."+i,new V(10+i*4,20.96f,96),stage);
        }
        scenery=Node("Lighting and trims",V.zero);
        LevelOne();LevelTwo();LevelThree();LevelFour();
        DecorateCourse();
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Save failed");
        Debug.Log("COURSE CREATED "+scene.path);
        PreviewCourse();
    }
    public static void PreviewCourse()
    {
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=coursePath)
            throw new System.InvalidOperationException("Open ReverseCharge before taking previews.");
        System.IO.Directory.CreateDirectory("ArtReview");
        Capture(new V(-19,9,-12),new V(-1,3,0),"FirstLight");
        Capture(new V(-17,14,-16),new V(-1,3,0),"Start");
        Capture(new V(-10,15,5),new V(12,5,33),"Jump");
        Capture(new V(-8,18,57),new V(12,9,73),"Divider");
        Capture(new V(-11,39,106),new V(12,23,121),"Final");
        var hall=Object.FindObjectsByType<Transform>().First(t=>t.name=="08   /   Test hall");
        float oldDensity=RenderSettings.fogDensity;
        try{
            hall.gameObject.SetActive(false);
            RenderSettings.fogDensity=.0009f;
            Capture(new V(109,94,9),new V(7,14,61),"Overview");
        }finally{
            RenderSettings.fogDensity=oldDensity;
            hall.gameObject.SetActive(true);
        }
    }
}
