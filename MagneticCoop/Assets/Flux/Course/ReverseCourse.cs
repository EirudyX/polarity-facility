using UnityEngine;
using UnityEngine.InputSystem;

// A local circuit controller. All launch velocities come from the existing fields and ball physics.
[DefaultExecutionOrder(-210)]
public sealed class ReverseCourse : MonoBehaviour
{
    public Rigidbody[] balls;
    public Transform[] starts;
    public Transform iris, button;
    public Collider shutter;
    public Transform[] leaves;
    public Rigidbody lift;
    public Transform[] sockets;
    public Renderer[] goalLights;
    public Material lit;
    public float liftHeight=5.8f;
    public float travelTime=3.6f;
    public float holeRadius=1.56f;

    [Header("03 / Twin arc")]
    [Min(1)] public float twinRange=20f;
    [Min(0)] public float twinPeak=10.95f;
    [Header("04 / Cycle")]
    [Min(1)] public float cycleRange=8f;
    [Header("Bowl steering")]
    [Range(0,1)] public float longitudinalDrive=.08f;
    [Range(0,1)] public float cycleDrive=0f;
    const float TwinExitZ=86.59f;
    const float TwinExitY=20.75f;
    readonly Vector2[] levelDefaults=new Vector2[2];
    public bool Sealed {get;private set;}
    public bool Pressed {get;private set;}
    public bool Completed {get;private set;}
    public int Stage {get;private set;}
    public float LiftProgress {get;private set;}
    readonly bool[] approached=new bool[2];
    readonly bool[] docked=new bool[2];
    readonly MagneticPole[] poles=new MagneticPole[2];
    readonly Vector3[] saved=new Vector3[2];
    Vector3 low,buttonStart;
    Material off;
    float sealTravel,pressTravel;
    bool reset;
    MaterialPropertyBlock props;
    Renderer buttonFace;
    GUIStyle caption,readout;
    PlayerBallController playerA;
    GamepadBallController playerB;
    readonly BallTrajectoryRecorder[] recorders = new BallTrajectoryRecorder[2];
    bool traces=true;
    float previousStep;

    void OnEnable()
    {
        previousStep=Time.fixedDeltaTime;
        Time.fixedDeltaTime=.01f;
        if(playerA)playerA.courseHud=true;
        if(playerB)playerB.courseHud=true;
    }
    void OnDisable()
    {
        Time.fixedDeltaTime=previousStep;
        if(playerA){playerA.courseHud=false;playerA.courseDrive=Vector2.one;}
        if(playerB){playerB.courseHud=false;playerB.courseDrive=Vector2.one;}
        for(int i=0;i<2;i++)if(poles[i]){
            poles[i].maxRange=levelDefaults[i].x;
            poles[i].maxMagneticForce=levelDefaults[i].y;
        }
    }

    void Awake()
    {
        low=lift.position;
        buttonStart=button.position;
        buttonFace=button.GetComponent<Renderer>();
        off=goalLights[0].sharedMaterial;
        playerA=balls[0].GetComponent<PlayerBallController>();
        playerB=balls[1].GetComponent<GamepadBallController>();
        props=new MaterialPropertyBlock();
        for(int i=0;i<2;i++)
        {
            poles[i]=balls[i].GetComponent<MagneticPole>();
            levelDefaults[i]=new Vector2(poles[i].maxRange,poles[i].maxMagneticForce);
            recorders[i]=balls[i].GetComponent<BallTrajectoryRecorder>();
            saved[i]=balls[i].position;
        }
        RelayDrop.Arrive(balls,saved);
    }

    void Update()
    {
        if(RelayDrop.Active)return;
        if((Keyboard.current!=null && Keyboard.current.rKey.wasPressedThisFrame) ||
           (Gamepad.current!=null && Gamepad.current.selectButton.wasPressedThisFrame)) reset=true;
        if(Keyboard.current!=null && Keyboard.current.tKey.wasPressedThisFrame)
        {
            traces=!traces;
            foreach(var recorder in recorders)if(recorder)recorder.ShowPath(traces);
        }
    }

    Vector2 Drive(Rigidbody ball)
    {
        Vector3 p=ball.position;
        // While the aperture is closed the returning ball needs a partner to bridge the gap.
        bool returnFlight=Stage==0 && Sealed && Mathf.Abs(p.z)<3.4f && p.x>2f && p.x<6.23f && p.y>3 && p.y<7.61f;
        float drive=1f;
        if(p.z>66f && p.z<TwinExitZ)drive=longitudinalDrive;
        // The final arc is driven by the vertical field. Allow a fresh push if
        // a missed switch has left the ball nearly stationary on the trough floor.
        if(p.z>110f && p.z<129.85f && !(p.y<16f && ball.linearVelocity.sqrMagnitude<1f))
            drive=cycleDrive;
        return new Vector2(returnFlight ? .35f : 1f,drive);
    }

    void ApplyTrackSettings()
    {
        float za=balls[0].position.z,zb=balls[1].position.z;
        playerA.courseDrive=Drive(balls[0]);
        playerB.courseDrive=Drive(balls[1]);
        // Always use one common profile for the pair, independent of who leads.
        bool cycle=Stage>=3 || Mathf.Max(za,zb)>109.95f;
        // A ball on the catch deck can reach back with its ordinary field.
        // The reduced pair strength applies only while charging in the twin lanes.
        bool onDeckA=za>=TwinExitZ && balls[0].position.y>=TwinExitY;
        bool onDeckB=zb>=TwinExitZ && balls[1].position.y>=TwinExitY;
        cycle |= onDeckA && onDeckB;
        bool twin=!cycle && !onDeckA && !onDeckB && (Stage>=2 || Mathf.Max(za,zb)>65.95f);
        for(int i=0;i<2;i++){
            var original=levelDefaults[i];
            poles[i].maxRange=cycle ? cycleRange : twin ? twinRange : original.x;
            poles[i].maxMagneticForce=twin ? twinPeak : original.y;
        }
    }

    void FixedUpdate()
    {
        if(reset)
        {
            Restart(Completed?0:Stage);
            reset=false;
        }
        else if(!Completed)
        {
            for(int i=0;i<balls.Length;i++)
                if(Lost(balls[i].position))RespawnBall(i,Stage);
        }
        ApplyTrackSettings();
        if(Completed)return;
        for(int i=0;i<2;i++)
        {
            Vector3 p=balls[i].position;
            if(!Sealed)
            {
                Vector3 r=p-iris.position;
                bool inside=r.x*r.x+r.z*r.z<holeRadius*holeRadius;
                if(inside && r.y<0 && r.y> -1.8f && balls[i].linearVelocity.y>0)approached[i]=true;
                if(approached[i] && inside && r.y>=.56f && balls[i].linearVelocity.y>0)
                {
                    Vector3 other=balls[1-i].position-iris.position;
                    if(Mathf.Abs(other.y)>.7f || other.x*other.x+other.z*other.z>4.7f)Sealed=true;
                }
                if(!inside || r.y< -2)approached[i]=false;
            }
            Vector3 d=p-buttonStart;
            if(Mathf.Abs(d.x)<1.87f && Mathf.Abs(d.z)<1.54f && d.y>=.35f && d.y<=.66f)
                Pressed=true;
        }
        Animate();
        if(Stage==0 && Sealed && Across(0) && Across(1))Stage=1;
        if(Stage==1 && Pressed && LiftProgress>=1 && Beyond(46.8f,6.15f))Stage=2;
        if(Stage==2 && Beyond(TwinExitZ,TwinExitY))Stage=3;
        for(int j=0;j<2;j++)
        {
            if(docked[j])continue;
            for(int i=0;i<2;i++)
            {
                Vector3 dp=balls[i].position-sockets[j].position;
                if(dp.x*dp.x+dp.z*dp.z>.49f || dp.y>-.08f || dp.y< -1.2f)continue;
                docked[j]=true;
                poles[i].SetNonMagnetic();
                balls[i].linearVelocity=Vector3.zero;
                balls[i].angularVelocity=Vector3.zero;
                balls[i].constraints=RigidbodyConstraints.FreezeAll;
                goalLights[j].sharedMaterial=lit;
                break;
            }
        }
        Completed=docked[0] && docked[1];
    }

    bool Across(int i)=>balls[i].position.x>6.28f && balls[i].position.y>6.08f;
    bool Beyond(float z,float y)=>balls[0].position.z>=z && balls[1].position.z>=z &&
        balls[0].position.y>=y && balls[1].position.y>=y;

    bool Lost(Vector3 p)
    {
        if(p.y< -6.2f)return true;
        if(p.z>87 && p.y<10)return true;
        return p.z>130 && p.y<25;
    }

    void Animate()
    {
        shutter.enabled=Sealed;
        sealTravel=Mathf.MoveTowards(sealTravel,Sealed?1:0,Time.fixedDeltaTime/.16f);
        float offset=(1-Mathf.SmoothStep(0,1,sealTravel))*1.65f;
        for(int j=0;j<2;j++)leaves[j].localPosition=Vector3.right*(j==0?-offset:offset);
        pressTravel=Mathf.MoveTowards(pressTravel,Pressed?1:0,Time.fixedDeltaTime/.2f);
        button.position=buttonStart-Vector3.up*.075f*pressTravel;
        props.SetFloat("_Progress",pressTravel);
        buttonFace.SetPropertyBlock(props);
        if(Pressed && LiftProgress<1)
        {
            LiftProgress=Mathf.Min(1,LiftProgress+Time.fixedDeltaTime/travelTime);
            lift.MovePosition(low+Vector3.up*(liftHeight*Mathf.SmoothStep(0,1,LiftProgress)));
        }
    }

    void RespawnBall(int i,int stage)
    {
        approached[i]=false;
        balls[i].constraints=RigidbodyConstraints.None;
        balls[i].linearVelocity=balls[i].angularVelocity=Vector3.zero;
        balls[i].position=stage==0?saved[i]:starts[(stage-1)*2+i].position;
        poles[i].SetNonMagnetic();
        var trail=recorders[i];
        if(trail && trail.enabled)trail.ClearPath();
    }

    public void Restart(int stage)
    {
        Stage=stage;
        Completed=false;
        Sealed=stage>=1;
        Pressed=stage>=2;
        sealTravel=Sealed?1:0;
        LiftProgress=pressTravel=Pressed?1:0;
        lift.position=low+Vector3.up*(liftHeight*LiftProgress);
        for(int i=0;i<2;i++)
        {
            docked[i]=false;
            RespawnBall(i,stage);
            goalLights[i].sharedMaterial=off;
        }
        ApplyTrackSettings();
        Animate();
    }

    static void RectFill(Rect rect,Color color)
    {
        GUI.color=color;
        GUI.DrawTexture(rect,Texture2D.whiteTexture);
        GUI.color=Color.white;
    }

    void OnGUI()
    {
        if(RelayDrop.Active)return;
        Color old=GUI.color;
        caption??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,wordWrap=false};
        readout??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleLeft};
        float scale=Mathf.Clamp(Screen.width/1600f,.58f,1.45f);
        caption.fontSize=Mathf.RoundToInt(15*scale);
        readout.fontSize=Mathf.RoundToInt(15*scale);
        var dark=new Color(.025f,.06f,.085f,.83f);
        RectFill(new Rect(Screen.width*.5f-1,0,2,Screen.height),dark);
        for(int i=0;i<2;i++){
            float x=Screen.width*i*.5f+18*scale;
            var charge=poles[i].Pole;
            var dye=charge==MagneticPoleState.N?new Color(1,.45f,.125f):
                charge==MagneticPoleState.S?new Color(.1f,.79f,1):new Color(.75f,.8f,.84f);
            string badge=charge==MagneticPoleState.None?"–":charge.ToString();
            float distance=i==0?playerA.HorizontalDistanceFromStart:playerB.LastLandingDistance;
            RectFill(new Rect(x,18*scale,298*scale,37*scale),dark);
            RectFill(new Rect(x,18*scale,4*scale,37*scale),dye);
            GUI.color=dye;
            GUI.Label(new Rect(x+4*scale,18*scale,66*scale,37*scale),"0"+(i+1)+"   "+badge,caption);
            GUI.color=Color.white;
            GUI.Label(new Rect(x+74*scale,18*scale,228*scale,37*scale),
                $"{balls[i].linearVelocity.magnitude,4:0.0} m/s     {(i==0?"DIST":"LAND")}   {distance:0.0} m",readout);
        }
        float w=Mathf.Min(560*scale,Screen.width*.94f);
        var area=new Rect((Screen.width-w)*.5f,Screen.height-48*scale,w,32*scale);
        RectFill(area,dark);
        string state=Completed?"COMPLETE":Stage==0?(Sealed?"LINK":"RISE"):Stage==1?(Pressed?"LIFT":"SPLIT"):Stage==2?"RESONANCE":"CYCLE";
        GUI.Label(area,"0"+(Completed?5:Stage+1)+"   /   "+state+ "     •     T   PATH     •     R  /  SELECT   "+(Completed?"REPLAY":"RETRY"),caption);
        GUI.color=old;
    }
}
