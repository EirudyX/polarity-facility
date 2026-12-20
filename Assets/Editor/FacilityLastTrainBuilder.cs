using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using static PolarityFacility.LastTrain;

namespace PolarityFacility
{
    public static partial class FacilityBuilder
    {
        private const string LastTrainPath = "Assets/Scenes/LastTrain.unity";

        public static void BuildTrainPatchWindows()
        {
            CheckDispatch();
            BuildWindowsPlayer(RebuildFoundryDemos(), "Windows-LastTrain-v0.3.1");
        }

        public static void BuildTrainWindows()
        {
            CheckDispatch();
            CreateLastTrain();
            BuildDemoMenuWindows();
        }

        private static string StationForBuild()
        {
            if (!System.IO.File.Exists(LastTrainPath)) CreateLastTrain();
            return LastTrainPath;
        }

        [MenuItem("Tools/Polarity Facility/Rebuild Last Train")]
        public static void CreateLastTrain() =>
            PopulateStation(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single));

        private static void PopulateStation(UnityEngine.SceneManagement.Scene scene)
        {
            // The campaign scene must also work on a checkout with no generated demo previews.
            FoundryArt.AssetFolder = "Assets/Art/LastTrain";
            try
            {
                if (!AssetDatabase.IsValidFolder(FoundryArt.AssetFolder))
                    AssetDatabase.CreateFolder("Assets/Art", "LastTrain");
                new FoundryArt("Station").MakeStation();
                SavePlayableScene(scene, LastTrainPath);
            }
            finally { FoundryArt.AssetFolder = PreviewFolder; }
        }

        private sealed partial class FoundryArt
        {
            Transform station;
            SerializedObject sim;
            Material copper, frost, ruby, glass, paper;
            static Vector3 V(float x, float y, float z) => new(x,y,z);

            Transform Group(string name, Transform parent = null)
            {
                var t = new GameObject(name).transform;
                t.SetParent(parent != null ? parent : station);
                return t;
            }

            Transform Part(Transform group, string name, Vector3 center, Vector3 size, Material mat, float bevel = 0)
            {
                Transform t = Box(name, center, size, mat, group, false);
                if (bevel > 0) Refinish(t, mat, bevel);
                return t;
            }

            BoxCollider Stop(string name, Vector3 center, Vector3 size)
            {
                Transform t = Group(name, geometry);
                t.position = center;
                var box = t.gameObject.AddComponent<BoxCollider>();
                box.size = size;
                return box;
            }

            Renderer Strip(Transform group, Vector3 center, Vector3 size, Material mat)
                => Part(group, "Lamp", center, size, mat).GetComponent<Renderer>();

            void Stencil(Transform group, string label, Vector3 position, float size, Color color, float angle = 90)
            {
                Engrave(group, label, position, size);
                var t = group.GetChild(group.childCount-1);
                t.localRotation = Quaternion.Euler(angle,0,0);
                t.GetComponent<TextMesh>().color = color;
                t.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            internal void MakeStation()
            {
                station = new GameObject("01   Last train").transform;
                geometry = Group("Safety stops and running surfaces");
                sim = new SerializedObject(station.gameObject.AddComponent<LastTrain>());
                copper = ArtMaterial("Ticket foil","Standard",241,143,52,.44f,.56f,new Color(.59f,.15f,.012f));
                frost = ArtMaterial("Porcelain contact","Standard",219,239,255,0,.32f,new Color(.67f,.91f,1.18f));
                ruby = ArtMaterial("North winding","Standard",222,16,36,.21f,.54f,new Color(1,.008f,.025f));
                paper = ArtMaterial("Punch paper","Polarity/Facility Plate",227,207,161,.02f,.22f);
                glass = ArtMaterial("Instrument glass","Polarity/Field Volume",138,221,255);
                glass.color = new Color(.32f,.84f,1,.205f);
                Put(sim,"standby",brass); Put(sim,"white",frost); Put(sim,"amber",idle); Put(sim,"on",live); Put(sim,"off",recess);
                Put(sim,"foil",copper); Put(sim,"red",north); Put(sim,"blue",south);
                var camera = Lighting(false);
                camera.gameObject.AddComponent<AudioListener>();
                camera.transform.position = V(4.6f,17,-18);
                camera.transform.LookAt(V(0,0,1.2f));
                camera.orthographicSize = 5.43f;
                LightScene(camera, station, false);
                BuildFoundry(station, new Vector3(0,-3,5));
                Put(sim,"view",camera);
                var balls = new Rigidbody[2];
                var cores = new Renderer[2];
                var trails = new TrailRenderer[2];
                glow = signal;
                for (int i=0; i<2; i++)
                {
                    var mat = i==0 ? north : south;
                    balls[i] = Ball(i==0?"A":"B",Spawn(i),mat,out cores[i], out var ring,out trails[i]);
                    Object.DestroyImmediate(ring.gameObject);
                    DressCore(station,balls[i],mat);
                }
                PutArray(sim,"balls",balls); PutArray(sim,"cores",cores); PutArray(sim,"trails",trails);
                Put(sim,"field",MakeSignal(station));
                Put(sim,"induction",MakeSignal(station));
                var root = station;
                station = Group("Original platform", root);
                geometry.SetParent(station);
                Put(sim,"originDeck",station);
                MakeDeck();
                MakeRelay();
                MakeCar();
                MakePunch();
                station = root;
                MakeTransfer();
                MakeDepot();
                sim.ApplyModifiedPropertiesWithoutUndo();
            }

            void MakeDeck()
            {
                Transform g = Group("01   Embarkation deck");
                Stop("Continuous deck",V(0,-.2f,-.225f),V(11.6f,.4f,8.75f));
                Part(g,"Suspended chassis",V(0,-2,-.225f),V(11.55f,3.8f,8.73f),shell,.09f);
                Part(g,"Steel rim",V(0,-.112f,-.225f),V(11.66f,.2f,8.81f),edge,.033f);
                DeckFacade(g,-5.8f,5.8f,-4.6f,0,3.8f,"01");
                for (int x=0;x<10;x++)
                for (int z=0;z<7;z++)
                    Part(g,"Worn ceramic",V(-5.22f+x*1.16f,-.03f,-3.975f+z*1.25f),
                        V(1.149f,.06f,1.239f),(x*7+z*11)%6==0?top:lightTop);
                Stop("Front guard",V(0,1.75f,-4.7f),V(12,4,.2f));
                Part(g,"Front bumper",V(0,.048f,-4.56f),V(11.7f,.1f,.105f),armor);
                for(int s=-1;s<=1;s+=2)
                {
                    Stop("Side guard",V(5.85f*s,1.75f,0),V(.2f,4,10));
                    Stop("Rear guard",V(3.94f*s,1.75f,4.24f),V(4.28f,4,.18f));
                    Hazard(g,s*5.7f,0,-4.35f,4,-s);
                    for (int k=0;k<=4;k++)
                    {
                        Vector3 at = V(5.78f*s,.22f,-4.48f+2.12f*k);
                        Part(g,"Guard bollard",at,V(.22f,.54f,.25f),shell,.03f);
                        Strip(g,at+Vector3.up*.28f,V(.14f,.03f,.17f),pilot);
                    }
                    Pipe(g,V(s*5.78f,.29f,-4.48f),V(s*5.78f,.29f,4),.05f,edge);
                    Part(g,"Platform sill",V(s*3.84f,.13f,4.1f),V(3.88f,.29f,.18f),shell,.032f);
                    Part(g,"Platform yellow line",V(s*3.84f,.279f,4.1f),V(3.64f,.02f,.105f),safety);
                    for(int k=0;k<4;k++)
                    {
                        Vector3 at=V(s*(1.94f+k*1.27f),.44f,4.11f);
                        Part(g,"Barrier strut",at,V(.14f,.89f,.2f),armor);
                        Strip(g,at+Vector3.up*.46f,V(.13f,.05f,.19f),pilot);
                    }
                    Pipe(g,V(s*1.94f,.78f,4.11f),V(s*5.75f,.78f,4.11f),.053f,edge);
                    var well=Spawn(s<0?0:1);
                    well.y=.008f;
                    Disc(g,"Maintenance well",well,1.25f,.016f,armor,lampCollar);
                    Disc(g,"Wheel recess",well,1.04f,.016f,top);
                    for(int line=-1;line<=1;line+=2)
                    {
                        float x = s*1.2f+line*.069f;
                        Part(g,"Scuff",V(x,.006f,-1.47f),V(.036f,.007f,3.66f),top);
                        float length=s<0?.97f:2.25f;
                        Part(g,"Worn runout",V(x,.009f,1.72f+length/2),V(.043f,.01f,length),s<0?top:edge);
                    }
                }
                for(int i=0;i<4;i++)
                    Part(g,"Copper gouge",V(-1.2f+.06f*i,.019f,2.73f+.056f*i),V(.51f-.09f*i,.01f,.037f),
                        i==0?copper:brass).rotation=Quaternion.Euler(0,31,0);
                Stencil(g,"01", V(4.27f,.024f,-2.66f),.215f,new Color32(95,111,126,255));
                Stencil(g,"TRANSIT", V(4.27f,.019f,-3.53f),.054f,new Color32(95,111,126,255));
                // Raised shelf and a slope whose top face meets the left edge at the same height.
                var shelf = Shelf-Vector3.up*.125f;
                Part(g,"Inspection tray",shelf,V(1.46f,.25f,1.55f),armor,.04f);
                Stop("Inspection tray",shelf,V(1.46f,.25f,1.55f));
                float a=Mathf.Atan(.25f/1.14f);
                var slope=V(-4.85f,.125f,Shelf.z)+Quaternion.Euler(0,0,a*Mathf.Rad2Deg)*Vector3.down*.08f;
                var size=V(1.14f/Mathf.Cos(a),.16f,1.55f);
                var rot=Quaternion.Euler(0,0,a*Mathf.Rad2Deg);
                Part(g,"Walk-up",slope,size,edge).rotation=rot;
                Stop("Walk-up",slope,size).transform.rotation=rot;
                for(int k=-2;k<=2;k++)
                    Part(g,"Ramp grip",slope+rot*V(k*.19f,.084f,0),V(.047f,.012f,1.38f),rib).rotation=rot;
                Disc(g,"Foil receiver",Shelf+Vector3.up*.012f,.97f,.03f,brass,lampCollar);
                for(int k=-2;k<=2;k++)
                    Part(g,"Caution",Shelf+V(.26f*k,.01f,-.695f),V(.135f,.022f,.145f),safety).rotation=Quaternion.Euler(0,29,0);
            }

            void MakeRelay()
            {
                Transform g=Group("02   Glass busway");
                Stop("Sealed magnetic cell",V(0,1.9f,RailZ),V(5.96f,4,1.18f));
                Part(g,"Cradle",V(0,.105f,1),V(6.07f,.21f,1.26f),rib,.051f);
                Part(g,"Guide bed",V(0,.219f,1),V(5.83f,.045f,1.1f),armor);
                Part(g,"Linear slot",V(0,.246f,1),V(4.61f,.026f,.21f),recess);
                var window=Part(g,"Safety glass",V(0,.78f,1),V(5.95f,1.2f,1.18f),glass);
                window.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                for(int i=-1;i<=1;i+=2)
                {
                    Pipe(g,V(-2.9f,.32f,1+i*.29f),V(2.9f,.32f,1+i*.29f),.058f,edge);
                    Part(g,"Glazing bead",V(0,1.38f,1+i*.59f),V(5.99f,.026f,.023f),edge);
                    Strip(g,V(0,1.39f,1+i*.58f),V(5.56f,.009f,.014f),live);
                    Part(g,"Contact housing",V(i*2.89f,.73f,1),V(.23f,1.37f,1.32f),shell,.049f);
                    for(int j=-1;j<=1;j++)
                        Part(g,"Bus bar",V(i*2.89f,1.42f,1+j*.29f),V(.184f,.034f,.16f),i<0?copper:frost);
                    Strip(g,V(i*2.89f,.72f,.32f),V(.105f,.91f,.04f),i<0?copper:frost);
                    for(int k=0;k<3;k++)
                        Part(g,"Contact fingers",V(i*2.67f,.54f,.74f+k*.26f),V(.23f,.109f,.106f),brass);
                }
                for(int i=-12;i<=12;i++)
                    Part(g,"Scale",V(i*.2f,.148f,.359f),V(.024f,i%5==0?.115f:.054f,.02f),edge);
                var power=Disc(g,"Pickup",V(End,.384f,1),.86f,.06f,frost,collar);
                Put(sim,"contact",power);
                Disc(g,"Pickup pin",V(End,.38f,1),.26f,.08f,frost);
                for(int i=0;i<4;i++)
                    Part(g,"Rollback detent",V(-End,.39f,1)+Quaternion.Euler(0,i*90+45,0)*V(.324f,0,0),
                        V(.08f,.06f,.685f),copper).rotation=Quaternion.Euler(0,i*90+45,0);
                var shuttle=Group("N   Slider",g);
                Part(shuttle,"Bearing",V(0,.425f,1),V(.91f,.13f,.87f),edge,.04f);
                Part(shuttle,"North magnet",V(0,.624f,1),V(.8f,.36f,.8f),ruby,.068f);
                Part(shuttle,"Pole face",V(0,.815f,1),V(.64f,.038f,.65f),recess);
                Stencil(shuttle,"N",V(0,.848f,1),.077f,Color.white);
                for(int i=-1;i<=1;i+=2)
                    Strip(shuttle,V(.36f*i,.82f,1),V(.065f,.045f,.59f),ruby);
                Put(sim,"shuttle",shuttle);
                var clamp=Group("Brake jaws",g);
                for(int s=-1;s<=1;s+=2)
                {
                    Part(clamp,"Shoe",V(.508f*s,.67f,1),V(.137f,.49f,1.03f),armor,.021f);
                    Part(clamp,"Claw",V(.46f*s,.92f,1),V(.224f,.09f,.99f),safety,.018f);
                    for(int k=-1;k<=1;k++)
                        Part(clamp,"Grip",V(.46f*s,.975f,1+k*.258f),V(.22f,.012f,.08f),rib);
                }
                Put(sim,"clamp",clamp);
                Part(g,"Brake channel",V(0,.013f,-.817f),V(.45f,.027f,2.42f),recess);
                var rod=Group("Telescopic pull rod",g);
                for(int i=-1;i<=1;i+=2)
                    Pipe(rod,V(i*.139f,.054f,-1.94f),V(i*.139f,.054f,.37f),.052f,edge);
                for(int i=0;i<4;i++)
                    Part(rod,"Clevis",V(0,.075f,-1.54f+.53f*i),V(.403f,.08f,.093f),brass);
                Put(sim,"linkage",rod);
                Put(sim,"linkLamp",Strip(g,V(0,.069f,-.8f),V(.087f,.025f,2.42f),idle));
                var foot=SocketSkin(g,Pad,.87f,idle,out var ring);
                Put(sim,"foot",foot); Put(sim,"footRing",ring);
                var cable=new List<Renderer>();
                Part(g,"Cable chase",V(3.61f,.02f,1),V(1.32f,.04f,.19f),rib);
                Part(g,"Cable chase",V(4.21f,.02f,2.02f),V(.19f,.04f,2.1f),rib);
                Part(g,"Cable chase",V(3.04f,.02f,3.03f),V(2.53f,.04f,.19f),rib);
                Part(g,"Cable chase",V(1.86f,.02f,3.6f),V(.19f,.04f,1.2f),rib);
                for(int k=0;k<5;k++) cable.Add(Strip(g,V(3.105f+.245f*k,.05f,1),V(.219f,.021f,.072f),brass));
                for(int k=0;k<8;k++) cable.Add(Strip(g,V(4.21f,.05f,1.15f+.247f*k),V(.072f,.021f,.219f),brass));
                for(int k=0;k<10;k++) cable.Add(Strip(g,V(4.175f-.239f*k,.05f,3.03f),V(.217f,.021f,.072f),brass));
                for(int k=0;k<5;k++) cable.Add(Strip(g,V(1.86f,.05f,3.18f+.22f*k),V(.072f,.021f,.2f),brass));
                PutArray(sim,"cable",cable.ToArray());
            }

            void MakeCar()
            {
                Transform g=Group("03   Shuttle line");
                Put(sim,"barrier",Stop("Platform screen",V(0,1.85f,4.22f),V(3.76f,4,.14f)));
                Stop("Gangplank and dock",V(0,-.15f,5.25f),V(3.6f,.3f,2.25f));
                Stop("End stop",V(0,1.9f,6.45f),V(4,4,.2f));
                var guide=new List<Renderer>();
                for(int k=0;k<24;k++)
                {
                    float z=4.51f+k*.79f;
                    Part(g,"Sleeper",V(0,-.79f,z),V(3.54f,.24f,.22f),armor);
                    for(int i=-1;i<=1;i+=2)
                        guide.Add(Strip(g,V(i*1.63f,-.65f,z),V(.22f,.05f,.176f),recess));
                }
                PutArray(sim,"guide",guide.ToArray());
                for(int s=-1;s<=1;s+=2)
                {
                    Stop("Car guard",V(s*1.9f,1.9f,5.28f),V(.2f,4,2.43f));
                    Part(g,"Rail bearer",V(s*1.08f,-.6f,13),V(.24f,.4f,19),rib);
                    Part(g,"Rail",V(s*1.08f,-.367f,13),V(.25f,.071f,19),edge);
                    Part(g,"Rail flange",V(s*1.18f,-.39f,13),V(.054f,.18f,19),patina);
                    Part(g,"Track portal",V(s*2.19f,0,11.8f),V(.77f,8.7f,1.27f),shell,.09f);
                    Strip(g,V(s*2.19f,1.7f,11.13f),V(.144f,2.21f,.07f),pilot);
                }
                Part(g,"Tunnel",V(0,1.8f,13.29f),V(5,5.66f,.22f),recess);
                Part(g,"Portal header",V(0,3.98f,11.85f),V(5,.82f,1.51f),armor);
                Transform shutter=Group("Retractable threshold",g);
                Part(shutter,"Screen",V(0,.323f,4.15f),V(3.6f,.71f,.14f),armor,.032f);
                for(int i=-6;i<=6;i++)
                    Part(shutter,"Warning",V(i*.246f,.34f,4.067f),V(.105f,.421f,.029f),safety).rotation=Quaternion.Euler(0,0,-26);
                Strip(shutter,V(0,.68f,4.15f),V(3.55f,.04f,.11f),idle);
                Put(sim,"gate",shutter);
                var step=Group("Boarding step",g);
                Part(step,"Step",V(0,-.082f,4.41f),V(3.59f,.157f,.61f),edge,.023f);
                for(int k=0;k<4;k++)
                    Part(step,"Grip",V(0,.008f,4.217f+.129f*k),V(3.51f,.02f,.044f),armor);
                Put(sim,"step",step);

                Transform car=Group("Last train",g);
                Part(car,"Bogie",V(0,-.29f,0),V(3.44f,.31f,1.78f),rib,.07f);
                Part(car,"Coachwork",V(0,-.093f,0),V(3.77f,.19f,1.89f),edge,.051f);
                Part(car,"Liner",V(0,.012f,0),V(3.56f,.041f,1.74f),armor);
                Part(car,"Rear bumper",V(0,.215f,.917f),V(3.82f,.51f,.19f),shell,.04f);
                Part(car,"Top rail",V(0,.479f,.917f),V(3.47f,.043f,.16f),safety);
                var lights=new Renderer[2];
                var rims=new Renderer[2];
                var fenders=new Transform[2];
                for(int i=0;i<2;i++)
                {
                    float s=i*2-1;
                    fenders[i]=Group("Drop end",car);
                    SocketSkin(car,V(SeatX*s,0,0),.738f,idle,out rims[i]);
                    Part(fenders[i],"Fender",V(s*1.818f,.18f,0),V(.197f,.414f,1.9f),shell,.047f);
                    Part(fenders[i],"Bumper rail",V(s*1.818f,.395f,0),V(.138f,.031f,1.64f),safety);
                    for(int k=-1;k<=1;k+=2)
                    {
                        Part(car,"Corner guard",V(s*1.816f,.244f,.79f*k),V(.253f,.57f,.275f),armor,.039f);
                        Strip(car,V(s*1.816f,.54f,.79f*k),V(.18f,.039f,.186f),frost);
                    }
                    lights[i]=Strip(car,V(SeatX*s,.28f,.803f),V(.702f,.135f,.048f),idle);
                    Strip(car,V(SeatX*s,-.11f,-.952f),V(.65f,.076f,.032f),pilot);
                }
                PutArray(sim,"fenders",fenders);
                car.position=V(0,0,Waiting);
                Put(sim,"car",car); PutArray(sim,"rims",rims); PutArray(sim,"lights",lights);
            }

            void MakePunch()
            {
                var g=Group("04   Punch register");
                var spool=Group("Rewind spindle",g);
                Disc(spool,"Drum",Vector3.zero,.46f,.31f,brass);
                Disc(spool,"Reel",V(0,.18f,0),.5f,.08f,edge,collar);
                Part(spool,"Witness stripe",V(0,.2f,0),V(.091f,.06f,.46f),copper);
                spool.position=V(-2.187f,.25f,.369f);
                Put(sim,"spool",spool);
                var ticket=Group("Half ticket",g);
                Part(ticket,"Copper stub",Vector3.zero,V(.725f,.05f,.431f),copper,.018f);
                for(int j=-1;j<=1;j+=2)
                {
                    Disc(ticket,"Impression",V(j*.145f,.035f,0),.188f,.025f,j<0?recess:brass,j<0?null:lampCollar);
                    for(int k=-1;k<=1;k++)
                        Part(ticket,"Perforation",V(.305f*j,.031f,.122f*k),V(.024f,.019f,.059f),brass);
                }
                Put(sim,"ticket",ticket);
                ticket.position=V(-2.28f,.273f,.76f);
                Part(g,"Receipt chute",V(-2.89f,.025f,-.39f),V(.263f,.048f,1.81f),armor)
                    .rotation=Quaternion.Euler(0,22,0);
                for(int k=0;k<7;k++)
                    Part(g,"Sprocket",V(-2.61f-k*.097f,.061f,.318f-k*.239f),V(.174f,.032f,.052f),brass)
                        .rotation=Quaternion.Euler(0,22,0);
                var register=Group("Manifest",g);
                Part(register,"Counter pedestal",V(0,-2.01f,0),V(2.16f,3.94f,1.87f),rib,.073f);
                Part(register,"Press bed",V(0,-.074f,0),V(2.24f,.18f,1.92f),edge,.041f);
                Part(register,"Paper guide",V(0,.034f,0),V(1.74f,.073f,1.86f),recess);
                Part(register,"Previous run",V(-.379f,.086f,-.411f),V(.752f,.033f,.705f),paper);
                Part(register,"Torn backing",V(.379f,.086f,-.411f),V(.752f,.033f,.705f),top);
                var patch=Group("Repaired corner",register);
                Part(patch,"Recovered foil",V(.376f,.104f,-.411f),V(.746f,.008f,.699f),paper);
                for (int k=0;k<6;k++)
                    Part(patch,"Copper staple",V(.015f,.112f,-.69f+k*.112f),V(.074f,.008f,.022f),brass);
                for (int k=-1;k<=1;k+=2)
                    Part(patch,"Foil border",V(.298f,.111f,-.411f+.308f*k),V(.52f,.008f,.021f),copper);
                patch.gameObject.SetActive(false);
                Put(sim,"patch",patch);
                Put(sim,"nextSheet",Part(register,"Next run",V(0,.086f,.314f),V(1.51f,.033f,.689f),lightTop));
                for(int i=-1;i<=1;i+=2)
                {
                    for(int k=0;k<10;k++)
                        Disc(register,"Feed hole",V(.682f*i,.111f,-.7f+k*.14f),.064f,.018f,armor);
                    Part(register,"Stamp guide",V(i*.958f,.262f,.686f),V(.21f,.69f,.39f),shell,.026f);
                    Disc(register,"Guide cap",V(i*.958f,.61f,.686f),.17f,.06f,brass);
                    Strip(register,V(i*.949f,.091f,-.147f),V(.071f,.034f,1.14f),idle);
                }
                Disc(register,"Previous punch",V(-.289f,.111f,-.412f),.372f,.02f,recess);
                var trace=Disc(register,"Shallow impression",V(.289f,.111f,-.412f),.372f,.021f,brass,lampCollar);
                Put(sim,"impression",trace);
                Transform stamp=Group("Twin punch",register);
                Part(stamp,"Plunger",V(0,.68f,.606f),V(1.83f,.22f,.338f),shell,.041f);
                Strip(stamp,V(0,.681f,.43f),V(1.53f,.043f,.027f),pilot);
                var marks=Group("Two new holes",register);
                for(int s=-1;s<=1;s+=2)
                {
                    Disc(stamp,"Punch pin",V(.289f*s,.453f,.324f),.348f,.165f,brass);
                    Part(stamp,"Punch arm",V(.289f*s,.565f,.464f),V(.234f,.163f,.482f),edge);
                    Disc(marks,"Complete punch",V(.289f*s,.113f,.305f),.372f,.02f,recess);
                    Disc(marks,"Fresh burr",V(.289f*s,.118f,.305f),.418f,.015f,live,lampCollar);
                }
                marks.gameObject.SetActive(false);
                Put(sim,"marks",marks); Put(sim,"stamp",stamp);
                register.position=Counter;
            }
        }
    }
}
