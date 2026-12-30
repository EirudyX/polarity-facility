using System;
using static PolarityFacility.TransitInk;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PolarityFacility
{
    public sealed class LevelNavigation : MonoBehaviour
    {
        private const string MenuScene = "LevelMenu";
        public const string FoundrySceneFolder = "Assets/Art/FacilityPreviewGenerated";
        internal const float LayoutWidth = 1120;
        private const float LayoutHeight = 630;

        private readonly struct Demo
        {
            public readonly string Scene, Name, EnglishName, Description, EnglishDescription;
            public Demo(string scene, string name, string englishName, string description, string englishDescription)
            {
                Scene = scene;
                Name = name;
                EnglishName = englishName;
                Description = description;
                EnglishDescription = englishDescription;
            }
        }

        // Add new mechanics here as they become playable; formal levels have their own slots.
        private static readonly Demo[] Demos =
        {
            new Demo("PolarityFacility", "双球磁力", "Dual-sphere magnetism",
                "切换极性，体验吸引、锁定和排斥弹射。", "Switch polarity to attract, latch and launch."),
            new Demo("MassTransfer", "配重转移", "Mass transfer",
                "转移两球间的配重，比较弹射距离。", "Transfer weight between spheres to change their launch range."),
            new Demo("RailRelay", "可翻转磁轨", "Reversible rail",
                "踩住开关翻转磁轨，让另一颗球改变路线。", "Reverse a magnetic rail to reroute the other sphere."),
            new Demo("PumpSurge", "泵涌", "Magnetic pumping",
                "控制 B 球跨过斜坡后的断口，启动接收台。", "Get B up the ramp and across the gap to the receiver."),
            new Demo("MagneticClimb", "磁吸攀壁", "Magnetic climb",
                "沿墙与顶棚移动，切极落到对岸，为另一颗球开路。",
                "Climb the wall and ceiling, then flip to land and open the other sphere's route."),
            new Demo("ElasticLauncher", "弹性装置", "Spring launcher",
                "压缩弹簧，把 B 球弹上对岸接收台。", "Compress the spring to launch B onto the raised receiver."),
            new Demo("MagneticRamp", "磁力爬坡弹射", "Magnetic ramp",
                "借吸引上坡，切极加速飞向对岸。", "Climb by attraction, then flip to accelerate across the gap."),
            new Demo("MagneticField", "磁场偏转", "Magnetic deflection",
                "改变场向、入射方向与电荷，观察弧线和出场切线。", "Change the field, heading and charge to compare paths.")
        };

        private static bool reopenDemos;
        private static int proofIndex, lastDemoIndex;
        private bool showingDemos;
        internal bool sections;
        internal static bool ChapterReturned;
        private int selected, previousSelection, pendingDemo = -1;
        private float pageOpened, previewChanged, transitionAt;
        private readonly Texture2D[] previews = new Texture2D[Demos.Length];
        private Font menuFont;
        private Texture2D moon, archive;
        private bool chapters;
        private int focus, homeRow;
        private static bool returning;
        private static int lastChapter;
        internal void ShowChapters() { chapters=true; sections=false; pageOpened=Time.unscaledTime; }
        internal void Launch(int index)
        {
            lastChapter=index;
            if(index==0) OpenTrain();
            else OpenImported(index==1?"BackPlatform":"SampleScene");
        }
        private void ChooseHome(int i)
        {
            switch(i)
            {
                case 0: ShowChapters(); break;
                case 1: sections=true; break;
                case 2: ShowDemoList(); break;
                case 3: Application.Quit(); break;
            }
        }
        private static bool checkingTrain;
        internal static bool Muted, Steady;
        internal static readonly int ChapterProof = Array.IndexOf(Environment.GetCommandLineArgs(), "-chapterProof");
        internal static bool Confirm => Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);

        internal static void ContinueFromTrain()
        {
            if (!OpenImported(CollapseRun.SceneName)) ReturnToLevels();
        }

        internal static void ReturnToLevels()
        {
            returning=true;
            reopenDemos = false;
            SceneManager.LoadScene(MenuScene);
        }

        private static void OpenTrain(bool workshop = false,int room=0)
        {
            lastChapter=0;
            LastTrain.startRoom=room;
            LastTrain.startInWorkshop = workshop;
            SceneManager.LoadScene("LastTrain");
        }


        internal static bool MenuAvailable => Application.CanStreamedLevelBeLoaded(MenuScene);
        internal static bool DemoTourProof { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetNavigation()
        {
            returning = Muted = Steady = checkingTrain = reopenDemos = DemoTourProof = false;
            lastChapter = proofIndex = lastDemoIndex = 0;
        }

        internal static void ReturnToDemoList()
        {
            if (!MenuAvailable) return;
            reopenDemos = true;
            SceneManager.LoadScene(MenuScene);
        }

        private void Awake()
        {
            focus=lastChapter;
            chapters=returning;
            returning=false;
            moon=Resources.Load<Texture2D>("Moon");
            archive=Resources.Load<Texture2D>("Archive");
            previousPointer=Input.mousePosition;
            showingDemos = reopenDemos;
            reopenDemos = false;
            selected = previousSelection = lastDemoIndex;
            pageOpened = previewChanged = Time.unscaledTime;
            menuFont = FindChineseFont();
            for (int i = 0; i < Demos.Length; i++)
                previews[i] = Resources.Load<Texture2D>("FoundryInterface/" + Demos[i].Scene);
        }

        internal static Font FindChineseFont()
        {
            string[] installedFonts = Font.GetOSInstalledFontNames();
            foreach (string family in new[] { "Microsoft YaHei UI", "Microsoft YaHei", "Noto Sans CJK SC", "PingFang SC" })
            {
                if (!Array.Exists(installedFonts,
                        installed => string.Equals(installed, family, StringComparison.OrdinalIgnoreCase))) continue;
                Font font = Font.CreateDynamicFontFromOSFont(family, 22);
                if (font != null) return font;
            }
            return null;
        }

        private void OnDestroy()
        {
            if (menuFont != null) Destroy(menuFont);
        }

        private bool OpenDemo(int index)
        {
            if (!showingDemos || index < 0 || index >= Demos.Length) return false;
            string scene = Demos[index].Scene;
            lastDemoIndex = index;
#if UNITY_EDITOR
            string foundryPath = $"{FoundrySceneFolder}/{scene}.unity";
            if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(foundryPath) != null)
            {
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(foundryPath,
                    new LoadSceneParameters(LoadSceneMode.Single));
                return true;
            }
#endif
            if (!Application.CanStreamedLevelBeLoaded(scene)) return false;
            SceneManager.LoadScene(scene);
            return true;
        }

        private IEnumerator Start()
        {
            string[] args = Environment.GetCommandLineArgs();
            if (ChapterReturned)
            {
                Debug.Log("PASS three sections: returned to the formal level menu");
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(args, "-collapseProof") >= 0 &&
                Application.CanStreamedLevelBeLoaded(CollapseRun.SceneName))
            {
                OpenImported(CollapseRun.SceneName);
                yield break;
            }
            if ((Array.IndexOf(args, "-detachProof") >= 0 || Array.IndexOf(args, "-detachSectionProof") >= 0) &&
                Application.CanStreamedLevelBeLoaded(DetachPodRun.SceneName))
            {
                OpenImported(DetachPodRun.SceneName);
                yield break;
            }
            if (Array.IndexOf(args,"-platformProof")>=0)
            {
                yield return new WaitForSeconds(.4f);
                string dir=System.IO.Path.GetDirectoryName(Application.dataPath)+"/../../Logs/";
                System.IO.Directory.CreateDirectory(dir);
                if(Array.IndexOf(args,"-captureHud")>=0)yield return CaptureFrame(dir+"platform-menu.png");
                sections=true;
                if(Array.IndexOf(args,"-captureHud")>=0)yield return CaptureFrame(dir+"platform-sections.png");
                OpenImported("BackPlatform");yield break;
            }
            if (ChapterProof >= 0 || Array.IndexOf(args, "-lastTrainProof") >= 0)
            {
                if (checkingTrain && LastTrain.ReplayCheck)
                {
                    if (!LastTrain.Completed || LastTrain.Count != 1 || !LastTrain.Collected)
                    {
                        Debug.LogError("FAIL LastTrain replay unlock");
                        Application.Quit(1);
                        yield break;
                    }
                    Debug.Log("PASS LastTrain replay unlock from menu");
                    yield return new WaitForSeconds(.5f);
                    OpenTrain(true);
                    yield break;
                }
                if (checkingTrain)
                {
                    Debug.Log("PASS LastTrain returned to campaign");
                    Application.Quit(0);
                    yield break;
                }
                checkingTrain = true;
                yield return new WaitForSeconds(.4f);
                yield return CaptureFrame(LastTrain.ProofPrefix + "-menu.png");
                OpenTrain();
                yield break;
            }
            int proof = Array.IndexOf(args, "-facilityProof");
            if (Array.IndexOf(args, "-facilityCampaign") < 0 || proof < 0 || proof + 1 >= args.Length) yield break;

            if (!DemoTourProof)
            {
                if (showingDemos || OpenDemo(0))
                {
                    Debug.LogError("FAIL demo navigation: launch must begin at formal level select");
                    Application.Quit(1);
                    yield break;
                }
                DemoTourProof = true;
                Debug.Log("PASS launch: formal level select");
                yield return CaptureFrame(args[proof + 1] + "-level-select.png");
                ShowDemoList();
                yield return CaptureFrame(args[proof + 1] + "-demo-list.png");
            }
            else if (!showingDemos)
            {
                Debug.LogError("FAIL demo navigation: expected return to demo list");
                Application.Quit(1);
                yield break;
            }
            else
            {
                Debug.Log("PASS returned to demo list after " + Demos[proofIndex - 1].Scene);
            }

            if (proofIndex == Demos.Length)
            {
                Debug.Log("PASS demo navigation: all demos opened independently and returned to demo list");
                Application.Quit(0);
                yield break;
            }

            if (!OpenDemo(proofIndex++))
            {
                Debug.LogError("FAIL demo navigation: cannot open demo");
                Application.Quit(1);
            }
        }

        internal static IEnumerator CaptureFrame(string path)
        {
            yield return new WaitForEndOfFrame();
            Camera view = Camera.main;
            if (view != null && view.GetComponent<FacilityFoundryAtmosphere>() != null)
                CaptureSceneCamera(view, path);
            else
            {
                var image = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
                System.IO.File.WriteAllBytes(path, image.EncodeToPNG());
                Destroy(image);
            }
            yield return new WaitForEndOfFrame();
        }

        internal static void CaptureSceneCamera(Camera view, string path)
        {
            var target = RenderTexture.GetTemporary(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
            var previous = RenderTexture.active;
            var previousTarget = view.targetTexture;
            var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            try
            {
                view.targetTexture = target;
                view.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                System.IO.File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally
            {
                view.targetTexture = previousTarget;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Destroy(image);
            }
        }

        internal void ShowDemoList()
        {
            showingDemos = true;
            pageOpened = previewChanged = Time.unscaledTime;
            selected = previousSelection = lastDemoIndex;
        }

        private static bool OpenImported(string scene)
        {
            if (!Application.CanStreamedLevelBeLoaded(scene)) return false;
            SceneManager.LoadScene(scene);
            return true;
        }

        private bool confirmReset;
        private float resetNotice;

        private void ResetInventory()
        {
            LastTrain.ResetCollectibles();
            confirmReset=false;
            resetNotice=Time.unscaledTime+3;
        }

        private void Update()
        {
            if (DemoTourProof) return;
            if (confirmReset)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) confirmReset=false;
                else if (Input.GetKeyDown(KeyCode.Y)) ResetInventory();
                return;
            }
            if (!showingDemos && sections && Input.GetKeyDown(KeyCode.C) && LastTrain.Count>0)
            {
                confirmReset=true;
                return;
            }
            if (pendingDemo >= 0)
            {
                if (Time.unscaledTime - transitionAt >= .20f)
                {
                    int index = pendingDemo;
                    pendingDemo = -1;
                    OpenDemo(index);
                }
                return;
            }
            if (!showingDemos)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    if(sections) sections=false; else chapters=false;
                }
                else if(Input.GetKeyDown(KeyCode.Tab)) sections=!sections;
                else if(!sections && chapters && Input.GetKeyDown(KeyCode.LeftArrow)) focus=(focus+2)%3;
                else if(!sections && chapters && Input.GetKeyDown(KeyCode.RightArrow)) focus=(focus+1)%3;
                else if(!sections && !chapters && Input.GetKeyDown(KeyCode.UpArrow)) homeRow=(homeRow+3)%4;
                else if(!sections && !chapters && Input.GetKeyDown(KeyCode.DownArrow)) homeRow=(homeRow+1)%4;
                else if(Confirm)
                {
                    if(sections) OpenTrain();
                    else if(chapters) Launch(focus);
                    else ChooseHome(homeRow);
                }
                else if(Input.GetKeyDown(KeyCode.Alpha1)) OpenTrain();
                else if(!sections && Input.GetKeyDown(KeyCode.Alpha2)) Launch(1);
                else if(!sections && Input.GetKeyDown(KeyCode.Alpha3)) Launch(2);
                else if(sections && Input.GetKeyDown(KeyCode.Alpha2) && LastTrain.Completed) OpenTrain(true);
                else if (Input.GetKeyDown(KeyCode.P)) OpenImported(DetachPodRun.SceneName);
                else if (Input.GetKeyDown(KeyCode.L)) OpenImported(CollapseRun.SceneName);

                else if (Input.GetKeyDown(KeyCode.B)) Launch(1);
                else if (Input.GetKeyDown(KeyCode.D)) ShowDemoList();
                else if(sections) for(int i=1;i<=LastTrain.Access;i++)
                    if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha2+i))) OpenTrain(false,i);
                return;
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                ShowLevelSelect();
                return;
            }
            if (Input.GetKeyDown(KeyCode.UpArrow)) SelectDemo((selected + Demos.Length - 1) % Demos.Length);
            if (Input.GetKeyDown(KeyCode.DownArrow)) SelectDemo((selected + 1) % Demos.Length);
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                QueueDemo(selected);
                return;
            }
            for (int i = 0; i < Demos.Length && i < 9; i++)
            {
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)))
                {
                    QueueDemo(i);
                    return;
                }
            }
        }

        private string Local(string chinese, string english) => menuFont != null ? chinese : english;

        internal void ShowLevelSelect()
        {
            chapters=sections=showingDemos=false;
            pageOpened = Time.unscaledTime;
        }

        private void SelectDemo(int index)
        {
            if (index == selected) return;
            previousSelection = selected;
            selected = lastDemoIndex = index;
            previewChanged = Time.unscaledTime;
        }

        private void QueueDemo(int index)
        {
            if (pendingDemo >= 0 || !Application.CanStreamedLevelBeLoaded(Demos[index].Scene)) return;
            SelectDemo(index);
            pendingDemo = index;
            transitionAt = Time.unscaledTime;
        }

        private void OnGUI()
        {
            ink??=new TransitInk(menuFont);
            FacilityConsole.Fill(new Rect(0, 0, Screen.width, Screen.height), FacilityConsole.Background);
            Matrix4x4 previous = BeginScaledGUI();
            Color previousColor = GUI.color;
            float entrance = DemoTourProof ? 1 : FacilityConsole.Ease(Time.unscaledTime - pageOpened, .24f);
            GUI.color = previousColor * new Color(1, 1, 1, Mathf.Lerp(.64f, 1, entrance));
            GUI.matrix *= Matrix4x4.Translate(Vector3.up * ((1 - entrance) * 9));
            if (showingDemos) DrawDemoList();
            else if (confirmReset)
            {
                GUI.enabled=false;
                DrawLevelSelect();
                GUI.enabled=true;
                FacilityConsole.Fill(new Rect(0,0,1120,630),new Color(0,0,0,.74f));
                Box(294,184,532,251,Night);
                Hatches(314,201,12,Fire,6,9);
                Line(401,205,798,205,Fire);
                ink.Type("重置第一关全部藏品？",323,218,480,47,25,Snow);
                ink.Type(LastTrain.Inventory(menuFont!=null),323,268,470,33,16,Paper);
                ink.Type("清除后需要重新收集。通关记录和分段入口会保留。",323,301,485,36,16,Snow,0,false);
                if(QuietAction(321,368,185,"Esc","取消"))confirmReset=false;
                if(QuietAction(586,368,191,"Y","确认重置"))ResetInventory();
            }
            else DrawLevelSelect();

            GUI.color = previousColor;
            GUI.matrix = previous;
            if (pendingDemo >= 0)
                FacilityConsole.Fill(new Rect(0, 0, Screen.width, Screen.height),
                    new Color(.025f, .05f, .085f, FacilityConsole.Ease(Time.unscaledTime - transitionAt, .22f)));
        }

        TransitInk ink;
        readonly float[] raised = new float[3];
        Vector2 lastPoint, previousPointer;
        bool moved;
        static readonly string[] HomeItems={"开始游戏","分段与藏品","机制实验室","退出游戏"};
        static readonly string[] HomeEn={"PLAY","ARCHIVE","LAB","QUIT"};
        static readonly string[] Names={"末班车","背面的站台","反向蓄力"};
        static readonly string[] Reels={"LAST TRAIN","BACK PLATFORM","REVERSE CHARGE"};
        static readonly string[] Clues={"为站台通电，两球一同登车。","转动三环，翻过站台接回列车。","双球入槽，在落井中反向蓄力。"};
        static readonly Color[] Labels={new Color32(255,191,111,255),new Color32(182,220,255,255),Ice};
        static readonly Rect[] Tapes={new Rect(61,188,320,216),new Rect(406,187,315,216),new Rect(745,190,319,215)};
        static readonly float[] Pins={154,291,495,633,839,974};

        private void DrawLevelSelect()
        {
            if(Event.current.type==EventType.Repaint)
            {
                Vector2 pointer=Input.mousePosition;
                moved=Time.unscaledTime-pageOpened>.27f && (pointer-previousPointer).sqrMagnitude>.01f;
                previousPointer=pointer;
                lastPoint=Event.current.mousePosition;
            }
            if(sections){DrawStops();return;}
            if(chapters){DrawChapters();return;}
            DrawTitleScreen();
        }

        void DrawTitleScreen()
        {
            float t=Time.unscaledTime;
            float bleed=4+2.5f*Mathf.Sin(.29f*t);
            DrawPreview(new Rect(-bleed,-bleed*.5625f,1120+2*bleed,630+bleed*1.125f),moon,1);
            // The title shears about the axis of the moon, independent of menu input.
            var old=GUI.matrix;
            var logo=Matrix4x4.identity;
            logo.m01=-.21f;logo.m03=52;
            GUI.matrix=old*logo;
            for(int n=0;n<4;n++)
            {
                float x=352+n*111;
                var s="极性失控"[n].ToString();
                ink.Type(s,x+2,175,121,138,106,new Color32(59,184,206,145),1);
                ink.Type(s,x,172,121,138,106,n==2?new Color32(213,40,35,255):Night,1);
            }
            Box(359,307,389,3,Night);Box(750,307,32,3,Fire);
            for(int i=0;i<3;i++)Box(785+i*6,307,4,3,Fire);
            ink.Type("P O L A R I T Y      F A C I L I T Y",328,315,496,28,17,Night,1);
            GUI.matrix=old;
            // Ranging marks drift along the edge of the moon.
            for(int i=0;i<2;i++)
            {
                float theta=(i==0?1.34f:3.33f)+Mathf.Sin(t*.28f+i)*.13f;
                float x=577+269*Mathf.Cos(theta),y=264+269*Mathf.Sin(theta);
                Ring(x,y,6,Snow);Disc(x,y,2,i==0?Ice:Fire);
            }
            for(int i=0;i<4;i++)
            {
                float y=378+49*i;
                var hit=new Rect(43,y,252,44);
                if(moved && hit.Contains(lastPoint))homeRow=i;
                bool current=homeRow==i;
                float left=current?88:74;
                if(current)
                {
                    float u=62+Mathf.Sin(3*t)*3;
                    Disc(u,y+22,6,Fire);Ring(u,y+22,10,Snow);
                    Line(10,y+22,u-9,y+22,Snow);
                    Line(left,y+42,left+161,y+42,Fire,1.6f);
                    Hatches(left+164,y+39,3,Fire,5,5);
                }
                ink.Type(HomeItems[i],left,y,162,43,current?23:18,current?Snow:new Color32(195,211,226,255),0,current,true);
                ink.Type(HomeEn[i],left+137,y+3,82,40,10,current?Snow:new Color32(140,166,196,255),0,true,true);
                if(GUI.Button(hit,GUIContent.none,GUIStyle.none))ChooseHome(i);
            }
            ink.Type("↑  ↓   选择       ENTER   确认",74,585,264,25,12,Snow,0,false,true);
        }

        static Rect SheetUV(Rect r)=>new Rect(r.x/1120,1-r.yMax/630,r.width/1120,r.height/630);
        void DrawChapters()
        {
            Paint(archive,new Rect(0,0,1120,630),Color.white);
            Box(0,0,1120,630,new Color(0,.014f,.026f,.34f));
            ink.Type("选择关卡",59,48,360,64,43,Paper,0,true,true);
            ink.Type("M A G N E T I C    T A P E    A R C H I V E",64,110,462,22,12,Paper);
            Hatches(64,142,12,Labels[0],6,6);
            Line(148,145,445,145,Paper);
            if(QuietAction(732,52,137,"Tab","分段与藏品"))sections=true;
            if(QuietAction(889,52,164,"Esc","返回主页"))chapters=false;
            if(moved)
                for(int i=0;i<Tapes.Length;i++)
                    if(new Rect(Tapes[i].x-7,167,332,367).Contains(lastPoint)) focus=i;
            for(int i=0;i<3;i++)
            {
                bool live=focus==i;
                if(Event.current.type==EventType.Repaint)
                    raised[i]=Mathf.MoveTowards(raised[i],live?1:0,Time.unscaledDeltaTime*6);
                float k=Mathf.SmoothStep(0,1,raised[i]);
                Rect src=Tapes[i];
                Rect dst=new Rect(src.x-k*7,src.y-k*19,src.width+k*14,src.height+k*9);
                var hue=Labels[i];
                if(Event.current.type==EventType.Repaint)
                {
                    Color keep=GUI.color;
                    Box(src.x,src.y,src.width,src.height,new Color(.015f,.018f,.02f,.92f*k));
                    GUI.color=keep*Color.Lerp(new Color(.71f,.73f,.75f),Color.white,k);
                    GUI.DrawTextureWithTexCoords(dst,archive,SheetUV(src));
                    GUI.color=keep;
                    if(k>.02f)
                    {
                        for(int j=0;j<2;j++)
                        {
                            float xx=dst.x+(Pins[2*i+j]-src.x)*dst.width/src.width;
                            float yy=dst.y+(292-src.y)*dst.height/src.height;
                            var mat=GUI.matrix;
                            Rotate(Time.unscaledTime*58,new Vector2(xx,yy));
                            Rect hub=new Rect(Pins[2*i+j]-17,275,34,34);
                            GUI.DrawTextureWithTexCoords(new Rect(xx-17,yy-17,34,34),archive,SheetUV(hub));
                            GUI.matrix=mat;
                        }
                    }
                }
                float cx=src.center.x;
                if(live)
                {
                    Line(cx-142,425,cx-90,425,hue);Line(cx+90,425,cx+142,425,hue);
                    Disc(cx-84,425,2.8f,hue);Disc(cx+84,425,2.8f,hue);
                }
                ink.Type(Names[i],cx-140,403,280,44,live?27:23,live?hue:Snow,1,true,true);
                ink.Type(Reels[i],cx-142,447,284,22,12,live?hue:Snow,1,true,true);
                ink.Type(Clues[i],cx-164,472,328,26,14,Snow,1,false,true);
                if(live)
                {
                    Box(cx-75,512,150,34,hue);
                    ink.Type("播放    /    ENTER",cx-75,512,150,34,14,Night,1);
                }
                if(GUI.Button(new Rect(src.x,165,src.width,384),GUIContent.none,GUIStyle.none))Launch(i);
            }
            ink.Type("←   →    切换磁带          1   2   3    直接进入",294,578,538,29,13,Paper,1,true,true);
        }
        bool QuietAction(float x,float y,float w,string hotkey,string text)
        {
            var hit=new Rect(x,y,w,37);
            bool hot=hit.Contains(Event.current.mousePosition);
            Box(x,y,w,37,new Color32(8,16,23,213));
            ink.Type(hotkey,x+4,y,41,37,13,hot?Ice:Paper,1);
            ink.Type(text,x+48,y,w-48,37,14,Snow);
            if(hot)Box(x,y+36,w,1,Paper);
            return GUI.Button(hit,GUIContent.none,GUIStyle.none);
        }
        void DrawStops()
        {
            DrawPreview(new Rect(0,0,1120,630),archive,.18f);
            DrawPreview(new Rect(0,0,1120,630),moon,.17f);
            ink.Type("01    /    L A S T    T R A I N",68,56,380,28,14,Paper);
            ink.Type("分段与藏品",65,92,520,65,44,Snow);
            Line(68,179,1052,179,Paper);Hatches(68,174,15,Paper);
            if(QuietAction(903,79,149,"Esc","返回")) sections=false;
            string[] stage={"末班车","断层滑行","双仓电磁车"};
            for(int i=0;i<3;i++)
            {
                var r=new Rect(68,206+82*i,348,70);
                bool over=r.Contains(Event.current.mousePosition);
                if(over)Shade(r,new Color32(38,128,148,190));
                ink.Type("0"+(i+1),81,r.y,81,68,38,over?Ice:Paper);
                ink.Type(stage[i],164,r.y,203,68,22,Snow);
                ink.Type(i==0?"1":i==1?"L":"P",350,r.y,58,68,17,Snow,1);
                Line(68,r.yMax,416,r.yMax,Paper);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none))
                {
                    if(i==0)OpenTrain();
                    else OpenImported(i==1?CollapseRun.SceneName:DetachPodRun.SceneName);
                }
            }
            ink.Type("站点回放",521,206,370,43,23,Paper);
            string[] stops={"横移车间","称重桥","退信局","弧轨井","信号楼"};
            for(int i=0;i<5;i++)
            {
                var r=new Rect(520+i%3*177,265+i/3*70,163,50);
                bool open=LastTrain.Completed && i<=LastTrain.Access;
                Color c=open?(r.Contains(Event.current.mousePosition)?Ice:Snow):Color.gray;
                ink.Type(open?(i+2)+"    "+stops[i]:"—    "+stops[i],r.x,r.y,r.width,r.height,17,c);
                Line(r.x,r.yMax,r.xMax,r.yMax,c);
                if(open && GUI.Button(r,GUIContent.none,GUIStyle.none)) OpenTrain(i==0,i);
            }
            ink.Type("完成末班车后，可从已解锁的站点重玩。",520,414,540,40,15,Snow,0,false);
            ink.Type(LastTrain.Inventory(menuFont!=null),68,506,688,52,20,Paper);
            if(LastTrain.Count>0 && QuietAction(886,513,164,"C","重置藏品"))confirmReset=true;
            if(Time.unscaledTime<resetNotice)ink.Type("藏品已重置",850,510,195,42,17,Ice,2);
        }

        private void DrawDemoList()
        {
            var viewArea=new Rect(0,0,1120,630);
            float mix=FacilityConsole.Ease(Time.unscaledTime-previewChanged,.26f);
            if(mix<1) DrawPreview(viewArea,previews[previousSelection],.85f);
            DrawPreview(viewArea,previews[selected],.86f*mix);
            Shade(new Rect(0,-190,920,1050),new Color(0,.025f,.06f,1));
            Shade(new Rect(0,-190,581,1050),new Color(0,.025f,.05f,1));
            ink.Type("M A G N E T I C    L A B",57,44,380,30,14,Ice);
            ink.Type("机制实验室",53,73,392,64,38,Snow);
            if(QuietAction(895,43,167,"Esc","返回主页"))ShowLevelSelect();
            for(int i=0;i<Demos.Length;i++)
            {
                var r=new Rect(51,159+i*48,285,45);
                bool active=i==selected;
                bool over=r.Contains(Event.current.mousePosition);
                Color color=active?Ice:Snow;
                if(active || over)
                {
                    Line(16,r.y+22,42,r.y+22,color);
                    Ring(46,r.y+22,6,color);Disc(46,r.y+22,2,Fire);
                    Line(60,r.yMax-2,290,r.yMax-2,color);
                    Hatches(298,r.yMax-6,5,color,4,6);
                }
                ink.Type("0"+(i+1),65,r.y,52,42,15,color);
                ink.Type(Local(Demos[i].Name,Demos[i].EnglishName),116,r.y,225,42,active?22:18,color,0,active,true);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none))
                {
                    if(active)QueueDemo(i);else SelectDemo(i);
                }
            }
            ink.Type("↑  ↓    切换预览       1 – 8    直接进入",56,566,346,29,14,Snow);
            var item=Demos[selected];
            Box(414,476,645,112,new Color32(2,16,26,234));
            Hatches(419,460,9,Ice,7,9);
            ink.Type(Local(item.Name,item.EnglishName),438,489,407,39,23,Snow);
            ink.Type(Local(item.Description,item.EnglishDescription),438,534,612,35,15,Snow,0,false);
            if(QuietAction(871,490,172,"Enter","进入演示"))QueueDemo(selected);
        }

        private static void DrawPreview(Rect rect, Texture2D texture, float opacity)
        {
            if (texture == null || Event.current.type != EventType.Repaint) return;
            Color previous = GUI.color;
            GUI.color = previous * new Color(1, 1, 1, opacity);
            GUI.DrawTexture(rect, texture, ScaleMode.ScaleAndCrop);
            GUI.color = previous;
        }

        internal static Matrix4x4 BeginScaledGUI()
        {
            float scale = Mathf.Min(Screen.width / LayoutWidth, Screen.height / LayoutHeight);
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(
                new Vector3((Screen.width - LayoutWidth * scale) / 2, (Screen.height - LayoutHeight * scale) / 2, 0),
                Quaternion.identity, new Vector3(scale, scale, 1));
            return previous;
        }

        internal static void Fill(Rect rect, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
