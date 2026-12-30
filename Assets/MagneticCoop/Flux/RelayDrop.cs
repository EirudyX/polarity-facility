using UnityEngine;
using UnityEngine.SceneManagement;

// Keep the split-screen framing through the cut. Each shaft is seen from
// above, then the camera pulls back into that player's normal chase view.
[DefaultExecutionOrder(800)]
public sealed class RelayDrop : MonoBehaviour
{
    const string Next="Assets/MagneticCoop/Scenes/ReverseCharge.unity";
    const float ReleaseTime=.86f;
    static RelayDrop current;
    public static bool Active => current;
    enum Phase { Depart, Loading, Arrive }
    Phase phase;
    Rigidbody[] riders, doors;
    readonly Camera[] views=new Camera[2];
    readonly Behaviour[] input=new Behaviour[2];
    float clock, black, bars;
    bool released;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession() => current=null;

    public static bool Begin(Rigidbody[] players, Rigidbody[] covers)
    {
        if(current)return true;
        if(!Application.CanStreamedLevelBeLoaded(Next)){
            Debug.LogError("Add ReverseCharge to the scene list for the double drop.");
            return false;
        }
        var go=new GameObject("07 → 08  /  Transfer");
        DontDestroyOnLoad(go);
        current=go.AddComponent<RelayDrop>();
        current.doors=covers;
        current.Bind(players);
        return true;
    }

    void Bind(Rigidbody[] players)
    {
        riders=players;
        var a=players[0].GetComponent<PlayerBallController>();
        var b=players[1].GetComponent<GamepadBallController>();
        views[0]=a.viewCamera;
        views[1]=b.viewCamera;
        input[0]=a;
        input[1]=b;
        for(int i=0;i<2;i++){
            input[i].enabled=false;
            if(riders[i].TryGetComponent<BallTrajectoryRecorder>(out var path)){
                path.ShowPath(false);
                path.enabled=false;
            }
        }
    }

    // Called from ReverseCourse.Awake before its controllers sample their origin.
    // Playing ReverseCharge directly still uses its hand-placed test positions.
    public static void Arrive(Rigidbody[] players,Vector3[] restart)
    {
        if(!current || current.phase!=Phase.Loading)return;
        current.phase=Phase.Arrive;
        current.clock=0;
        current.Bind(players);
        for(int i=0;i<2;i++){
            var ball=players[i];
            restart[i]=new Vector3(i==0?-11.1f:-9.9f,.54f,i==0?-.84f:.84f);
            ball.transform.position=ball.position=restart[i]+Vector3.up*8;
            ball.constraints=RigidbodyConstraints.None;
            ball.linearVelocity=Vector3.down*4;
            ball.angularVelocity=Vector3.zero;
            ball.GetComponent<MagneticPole>().pole=MagneticPoleState.None;
            current.views[i].GetComponent<CourseView>().headingOffset=90;
        }
    }

    void Update()
    {
        if(phase==Phase.Loading)return;
        clock+=Time.deltaTime;
        if(phase==Phase.Depart){
            bars=Mathf.SmoothStep(0,1,clock/.4f);
            if(!released && clock>=ReleaseTime){
                released=true;
                for(int i=0;i<2;i++){
                    doors[i].gameObject.SetActive(false);
                    riders[i].constraints=RigidbodyConstraints.None;
                    riders[i].WakeUp();
                }
            }
            black=Mathf.SmoothStep(0,1,(clock-ReleaseTime-.73f)/.34f);
            if(black>=1){
                phase=Phase.Loading;
                SceneManager.LoadSceneAsync(Next,LoadSceneMode.Single);
            }
        }else{
            black=1-Mathf.SmoothStep(0,1,clock/.35f);
            bars=1-Mathf.SmoothStep(0,1,(clock-1.09f)/.48f);
            if(clock<1.58f)return;
            for(int i=0;i<2;i++){
                if(riders[i].TryGetComponent<BallTrajectoryRecorder>(out var path)){
                    path.enabled=true;
                    path.ClearPath();
                }
                input[i].enabled=true;
            }
            Destroy(gameObject);
        }
    }

    void LateUpdate()
    {
        if(phase==Phase.Loading)return;
        float weight=phase==Phase.Depart?Mathf.SmoothStep(0,1,clock/.8f)
            :1-Mathf.SmoothStep(0,1,(clock-.14f)/1.35f);
        for(int i=0;i<2;i++){
            var cam=views[i];
            var pivot=riders[i].transform.position;
            var arm=cam.transform.position-pivot;
            var direction=Vector3.Slerp(arm.normalized,Vector3.up,weight);
            var eye=pivot+direction*Mathf.Lerp(arm.magnitude,3.6f,weight);
            // CourseView has just placed this frame's camera. Keep its own yaw
            // even when the two cameras faced opposite directions on entry.
            var overhead=Quaternion.Euler(90,cam.transform.eulerAngles.y,0);
            var rotation=Quaternion.Slerp(cam.transform.rotation,overhead,weight);
            cam.transform.SetPositionAndRotation(eye,rotation);
            cam.fieldOfView=Mathf.Lerp(cam.fieldOfView,52,weight);
        }
    }

    void OnGUI()
    {
        if(Event.current.type!=EventType.Repaint)return;
        int oldDepth=GUI.depth;
        var old=GUI.color;
        GUI.depth=-1000;
        float w=Screen.width,h=Screen.height,b=h*.077f*bars;
        GUI.color=new Color(.014f,.027f,.042f);
        GUI.DrawTexture(new Rect(0,0,w,b),Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0,h-b,w,b),Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(w*.5f-1,0,2,h),Texture2D.whiteTexture);
        GUI.color=new Color(.014f,.027f,.042f,black);
        GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture);
        GUI.color=old;
        GUI.depth=oldDepth;
    }

    void OnDestroy(){if(current==this)current=null;}
}
