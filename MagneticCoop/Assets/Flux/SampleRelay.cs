using UnityEngine;
using UnityEngine.InputSystem;

// 07 / One rider calls the lift, two riders unlock the drop shafts.
[DefaultExecutionOrder(-150)]
public sealed class SampleRelay : MonoBehaviour
{
    public Rigidbody[] balls; // A, B, fixed north
    public MagneticFieldButton button;
    public Renderer northIndicator, playerIndicator;
    public Material ready, idle, complete;

    [Header("Hold to raise")]
    public Renderer callPlate, callLight, liftLight;
    public Rigidbody lift;
    public float liftHeight;
    [Min(.5f)] public float travelSeconds=3.2f;
    [Header("Twin exit")]
    public Transform[] sockets;
    public Renderer[] rings;
    public Rigidbody[] covers;
    public float deckEdge;
    public bool Completed { get; private set; }
    public bool Calling { get; private set; }
    public float Travel { get; private set; }
    public int DockCount => (seat[0]>=0?1:0)+(seat[1]>=0?1:0);
    public bool Open { get; private set; }

    readonly Vector3[] start=new Vector3[3];
    readonly MagneticPole[] poles=new MagneticPole[3];
    Bounds finishDeck;
    bool onDeck;
    readonly int[] seat={-1,-1};
    readonly RigidbodyConstraints[] constraints=new RigidbodyConstraints[3];
    readonly Behaviour[] controls=new Behaviour[2];
    readonly Vector3[] closed=new Vector3[2];
    BoxCollider cabin;
    Vector3 low, plateRest;
    MaterialPropertyBlock props;
    float previousStep, press, depth;
    bool reset, loading, loadFailed;

    void Awake()
    {
        for(int i=0;i<3;i++){
            start[i]=balls[i].position;
            poles[i]=balls[i].GetComponent<MagneticPole>();
            constraints[i]=balls[i].constraints;
        }
        controls[0]=balls[0].GetComponent<PlayerBallController>();
        controls[1]=balls[1].GetComponent<GamepadBallController>();
        low=lift.position;
        cabin=lift.GetComponent<BoxCollider>();
        plateRest=callPlate.transform.position;
        props=new MaterialPropertyBlock();
        for(int j=0;j<2;j++)closed[j]=covers[j].position;
        // The fixed tiles surround both apertures. Include the recessed seats
        // when testing occupancy, even while their moving covers are down.
        finishDeck=new Bounds(sockets[0].position,Vector3.zero);
        foreach(var tile in sockets[0].parent.GetComponentsInChildren<BoxCollider>())
            if(!tile.isTrigger && !tile.attachedRigidbody)finishDeck.Encapsulate(tile.bounds);
    }

    void OnEnable(){previousStep=Time.fixedDeltaTime;Time.fixedDeltaTime=.01f;}
    void OnDisable(){Time.fixedDeltaTime=previousStep;}

    void Update()
    {
        if(loading)return;
        if((Keyboard.current!=null && Keyboard.current.rKey.wasPressedThisFrame) ||
           (Gamepad.current!=null && Gamepad.current.selectButton.wasPressedThisFrame))reset=true;
        if(Completed && !reset && !loadFailed){
            loading=RelayDrop.Begin(balls,covers);
            loadFailed=!loading;
        }
    }

    void Release(int i)
    {
        seat[i]=-1;
        balls[i].constraints=constraints[i];
        controls[i].enabled=true;
    }

    void Restart()
    {
        for(int i=0;i<3;i++){
            var body=balls[i];
            poles[i].SetNonMagnetic();
            if(i<2){
                Release(i);
                covers[i].position=closed[i];
            }
            body.position=start[i];
            body.linearVelocity=body.angularVelocity=Vector3.zero;
            if(body.TryGetComponent<BallTrajectoryRecorder>(out var path))path.ClearPath();
        }
        lift.position=low;
        press=Travel=depth=0;
        Open=Calling=Completed=reset=loadFailed=false;
    }

    static void Light(Renderer lamp,Material value)
    {
        if(lamp.sharedMaterial!=value)lamp.sharedMaterial=value;
    }

    void Shuttle()
    {
        Calling=false;
        bool blocked=false;
        var plate=callPlate.bounds;
        var car=cabin.bounds;
        for(int i=0;i<balls.Length;i++){
            Vector3 p=balls[i].position;
            if(i<2 && Mathf.Abs(p.x-plate.center.x)<=plate.extents.x && Mathf.Abs(p.z-plate.center.z)<=plate.extents.z
                && p.y-plateRest.y>=.42f && p.y-plateRest.y<=.55f)Calling=true;
            // If a rider missed the car, wait above them until they roll clear.
            if(p.y<car.min.y && p.y+.62f>=car.min.y &&
                Mathf.Abs(p.x-car.center.x)<car.extents.x+.5f && Mathf.Abs(p.z-car.center.z)<car.extents.z+.5f)blocked=true;
        }
        press=Mathf.MoveTowards(press,Calling?1:0,Time.fixedDeltaTime/.16f);
        callPlate.transform.position=plateRest-Vector3.up*(.006f*press);
        props.SetFloat("_Progress",press);
        callPlate.SetPropertyBlock(props);
        if(Calling || !blocked){
            Travel=Mathf.MoveTowards(Travel,Calling?1:0,Time.fixedDeltaTime/travelSeconds);
            lift.MovePosition(low+Vector3.up*(liftHeight*Mathf.SmoothStep(0,1,Travel)));
        }
        var signal=Travel>=1?complete:Calling || Travel>0?ready:idle;
        Light(callLight,signal);
        Light(liftLight,signal);
    }

    bool OnFinishDeck(Vector3 p)
    {
        float height=p.y-sockets[0].position.y;
        return height>=-1f && height<=.8f && p.z>=deckEdge+.5f && p.z<=finishDeck.max.z
            && p.x>=finishDeck.min.x && p.x<=finishDeck.max.x;
    }

    void Docks()
    {
        // A lone player must remain free to call the car. Once both arrive,
        // only their current positions matter, regardless of polarity or route.
        bool a=OnFinishDeck(balls[0].position);
        bool b=OnFinishDeck(balls[1].position);
        onDeck=a || b;
        Open=a && b;
        depth=Mathf.MoveTowards(depth,Open?1:0,Time.fixedDeltaTime/.68f);
        for(int j=0;j<2;j++){
            covers[j].MovePosition(closed[j]-Vector3.up*(.86f*Mathf.SmoothStep(0,1,depth)));
            if(!Open && seat[j]>=0)Release(j);
        }
        if(Open && depth>=1){
            for(int i=0;i<2;i++){
                if(seat[i]>=0)continue;
                for(int j=0;j<2;j++){
                    if(seat[1-i]==j)continue;
                    Vector3 d=balls[i].position-sockets[j].position;
                    if(d.x*d.x+d.z*d.z>.18f || d.y>-.29f || d.y<-.58f)continue;
                    poles[i].SetNonMagnetic();
                    controls[i].enabled=false;
                    balls[i].linearVelocity=balls[i].angularVelocity=Vector3.zero;
                    balls[i].position=sockets[j].position-Vector3.up*.36f;
                    balls[i].constraints=RigidbodyConstraints.FreezeAll;
                    seat[i]=j;
                    break;
                }
            }
        }
        for(int j=0;j<2;j++)
            Light(rings[j],seat[0]==j || seat[1]==j?complete:Open?ready:idle);
        Completed=DockCount==2;
    }

    GUIStyle badge;
    void OnGUI()
    {
        if(loading || !(onDeck || Calling))return;
        float scale=Mathf.Clamp(Screen.width/1500f,.72f,1.35f);
        float w=228*scale;
        var rect=new Rect((Screen.width-w)*.5f,Screen.height-56*scale,w,34*scale);
        var prev=GUI.color;
        GUI.color=new Color(.024f,.047f,.076f,.9f);
        GUI.DrawTexture(rect,Texture2D.whiteTexture);
        badge??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
        badge.fontSize=Mathf.RoundToInt(15*scale);
        GUI.color=Color.white;
        float travel=Mathf.SmoothStep(0,1,Travel);
        string label=Open ? $"07    /    DOCK     {DockCount}  /  2" :
            $"07    /    LIFT     {Mathf.RoundToInt(travel*100)} %";
        GUI.Label(rect,label,badge);
        GUI.color=Open?new Color(1,.59f,.18f):new Color(.2f,.78f,1);
        GUI.DrawTexture(new Rect(rect.x,rect.yMax-2*scale,w*(Open?DockCount*.5f:travel),2*scale),Texture2D.whiteTexture);
        GUI.color=prev;
    }

    void FixedUpdate()
    {
        if(loading)return;
        if(reset || balls[0].position.y< -5 || balls[1].position.y< -5 || balls[2].position.y< -5)Restart();
        if(Completed)return;
        bool vertical=button.Progress>=1 && button.NorthOnPad && button.IsPressed;
        Light(northIndicator,button.NorthOnPad?ready:idle);
        Light(playerIndicator,button.PlayerOnPad || vertical?complete:idle);
        Shuttle();
        Docks();
    }
}
