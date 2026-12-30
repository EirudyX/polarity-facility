using UnityEngine;

// Preserve player yaw (both controllers use the camera's horizontal basis).
[DefaultExecutionOrder(150)]
[RequireComponent(typeof(Camera),typeof(ThirdPersonCamera))]
public sealed class CourseView : MonoBehaviour
{
    ThirdPersonCamera rig;
    public float headingOffset;
    Camera lens;
    readonly RaycastHit[] hits=new RaycastHit[32];
    float boom=12f, lastPitch;
    bool initial=true;
    int solids;
    Collider liftCeiling;
    void Awake()
    {
        rig=GetComponent<ThirdPersonCamera>();
        lens=GetComponent<Camera>();
        liftCeiling=GameObject.Find("浮升顶板")?.GetComponent<Collider>();
        solids=1<<LayerMask.NameToLayer("Ground");
    }

    float Clearance(Vector3 center,Vector3 dir,float length)
    {
        int n=Physics.SphereCastNonAlloc(center,.38f,dir,hits,length,solids,QueryTriggerInteraction.Ignore);
        float distance=length;
        for(int j=0;j<n;j++)
        {
            var hit=hits[j];
            if(hit.collider.GetComponent<ClearGuard>() || hit.collider.GetComponent<MagneticPole>())continue;
            distance=Mathf.Min(distance,Mathf.Max(.82f,hit.distance-.14f));
        }
        return distance;
    }

    static Vector3 Direction(Vector3 back,float pitch)
    {
        float a=pitch*Mathf.Deg2Rad;
        return back*Mathf.Cos(a)+Vector3.up*Mathf.Sin(a);
    }

    void LateUpdate()
    {
        if(!rig.target || !(rig.controller is ILookController look))return;
        Vector3 center=rig.target.position;
        float intro=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2f,9f,center.x));
        Vector3 back=Quaternion.Euler(0,look.Yaw+headingOffset,0)*Vector3.back;
        Vector3 arm=Quaternion.Euler(look.Pitch,look.Yaw,0)*Vector3.back*(rig.distance+3.65f*intro)
            +Vector3.up*(rig.height-.27f+2.55f*intro);
        float reach=arm.magnitude;
        float pitch=Mathf.Asin(Mathf.Clamp(arm.y/reach,-1,1))*Mathf.Rad2Deg;
        // Look along the underside of the first ceiling instead of zooming into the shell.
        float ceiling=liftCeiling ? liftCeiling.bounds.min.y : 6;
        bool underRoof=center.x< -2.6f && center.x> -8.1f && center.y<ceiling-.34f;
        bool underIris=center.x>.2f && center.x<6.77f && center.y<7.44f;
        if(underRoof || underIris){
            float gap=(underRoof?ceiling-.43f:7.29f)-center.y;
            float limit=Mathf.Asin(Mathf.Clamp01(gap/reach))*Mathf.Rad2Deg;
            float blend=underRoof?Mathf.SmoothStep(0,1,Mathf.InverseLerp(-8.1f,-7.12f,center.x)):1;
            pitch=Mathf.Lerp(pitch,Mathf.Min(pitch,limit),blend);
        }

        // Search in the vertical plane only. A steep view over the lip is preferable
        // to a camera trapped between the ball and a vertical track.
        float preferred=pitch;
        float direct=Clearance(center,Direction(back,pitch),reach);
        float ideal=Mathf.Min(5.8f,reach);
        if(direct<ideal){
            float score=direct;
            for(int j=1;j<=13;j++){
                float candidate=Mathf.Min(83,preferred+j*10);
                float free=Clearance(center,Direction(back,candidate),reach);
                float rating=Mathf.Min(ideal,free)-.016f*Mathf.Abs(candidate-preferred);
                if(rating>score){pitch=candidate;score=rating;}
                if(free>=ideal || candidate>=83)break;
            }
        }
        if(!initial){
            float smooth=Mathf.MoveTowards(lastPitch,pitch,Time.deltaTime*178);
            float free=Clearance(center,Direction(back,smooth),reach);
            if(free>2.9f || free>=Clearance(center,Direction(back,pitch),reach)-.15f)pitch=smooth;
        }
        initial=false;
        lastPitch=pitch;
        var dir=Direction(back,pitch);
        float available=Clearance(center,dir,reach);
        boom=Mathf.Min(available,Mathf.MoveTowards(boom,available,Time.deltaTime*16));
        if(available>=3.2f)boom=Mathf.Max(boom,3.2f);
        float headroom=Mathf.InverseLerp(1,3.4f,boom);
        float offset=(.27f+.38f*intro)*headroom*Mathf.Clamp01(1-dir.y*dir.y);
        transform.position=center+dir*boom;
        transform.LookAt(center+Vector3.up*offset);
        lens.fieldOfView=Mathf.Lerp(78,61,headroom);
    }
}
