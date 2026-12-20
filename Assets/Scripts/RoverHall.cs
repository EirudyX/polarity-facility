using UnityEngine;
using static PolarityFacility.RoverCourse;

namespace PolarityFacility
{
    public sealed partial class DetachPodRun
    {
        Camera rear;
        RenderTexture mirror;
        readonly Transform[] portals=new Transform[3];
        readonly Transform[] arrows=new Transform[6];
        readonly Vector2[] roadUv=new Vector2[18];
        bool ShowRear=>!reducedMotion && state==State.Running && !showControls &&
            (rover.S>9 && rover.S<24 || rover.S>145 && rover.S<160 || rover.S>282 && rover.S<299 ||
            rover.S>1010 && rover.S<1027 || rover.S>1438 && rover.S<1456);

        Transform endWall;
        readonly Transform[] fallingPlates=new Transform[6],shards=new Transform[18];
        void BuildHall(){
            endWall=Child("Impact wall",transform);
            Box(endWall,new Vector3(0,5,.5f),new Vector3(19,12,1),matSteel);
            for(int i=-4;i<=4;i++){
                Box(endWall,new Vector3(i*2,4,-.12f),new Vector3(1.8f,9,.34f),matSpine);
                Box(endWall,new Vector3(i*2,2,-.42f),new Vector3(1.7f,.42f,.28f),coreRed);
                Box(endWall,new Vector3(i*2,4,-.42f),new Vector3(1.8f,.42f,.28f),matGold).localRotation=Quaternion.Euler(0,0,35);
            }
            for(int i=0;i<fallingPlates.Length;i++){
                var plate=fallingPlates[i]=Child("Impact deck",transform);
                Box(plate,new Vector3(0,-.4f,0),new Vector3(18,.8f,2.97f),matSteel);
                for(int j=-1;j<=1;j+=2)
                    Box(plate,new Vector3(j*8.45f,.02f,0),new Vector3(.3f,.05f,2.85f),matGold);
            }
            for(int i=0;i<shards.Length;i++)
                shards[i]=Box(transform,Vector3.zero,new Vector3(.09f,.09f,.5f),i%3==0?coreGold:coreWarm);
            rear=Child("Trailing camera",transform).gameObject.AddComponent<Camera>();
            rear.fieldOfView=42;rear.farClipPlane=30;rear.nearClipPlane=.2f;
            rear.backgroundColor=view.backgroundColor;rear.clearFlags=CameraClearFlags.SolidColor;
            mirror=Own(new RenderTexture(416,130,16));
            rear.targetTexture=mirror;rear.enabled=false;
            for(int i=0;i<3;i++){
                int side=Sides[i];
                float s=Corners[i];
                for(int j=0;j<12;j++){
                    float at=s+Arc*(j+.5f)/12;
                    var group=Child("Turn bay",transform);
                    Place(group,at,-side*12.6f);
                    Box(group,new Vector3(0,1,0),new Vector3(1.1f,29,4.62f),matHullMid);
                    Box(group,new Vector3(side*.66f,3,0),new Vector3(.26f,4.7f,4.59f),matSpine);
                    for(int sign=-1;sign<=1;sign+=2){
                        Box(group,new Vector3(side*.84f,3+sign*.74f,0),new Vector3(.11f,.52f,2.58f),coreGold)
                            .localRotation=Quaternion.Euler(sign*43,0,0);
                    }
                    Box(group,new Vector3(side*.9f,6.55f,0),new Vector3(.33f,.22f,4.58f),coreCyan);
                    if(j%2==0)Box(group,new Vector3(side*.96f,6,-2.14f),new Vector3(.59f,21,.52f),matSteel);
                }
                var arch=portals[i]=Child("Direction portal",transform);
                Place(arch,s-6);
                for(int sign=-1;sign<=1;sign+=2)
                    Box(arch,new Vector3(sign*9.8f,5,0),new Vector3(.94f,10,1.2f),matGold);
                Box(arch,new Vector3(0,9,0),new Vector3(20,2.18f,1.31f),matSpine);
                for(int k=-1;k<=1;k+=2)
                    Box(arch,new Vector3(side*3,k*.45f+9,-.75f),new Vector3(1.48f,.31f,.21f),coreGold)
                        .localRotation=Quaternion.Euler(0,0,-side*k*39);
                Label(side<0?"+   +":"-   -",arch,new Vector3(0,9,-.81f),1.25f,side<0?ZoneLightPos:ZoneLightNeg);
            }
            for(int i=0;i<6;i++){
                var mark=arrows[i]=Child("Escape chevron",transform);
                Place(mark,1368+i*8.5f,5.8f,.06f);
                for(int sign=-1;sign<=1;sign+=2)
                    Box(mark,new Vector3(sign*.75f,0,0),new Vector3(1.99f,.052f,.38f),coreCyan,.015f)
                        .localRotation=Quaternion.Euler(0,sign*32,0);
            }
        }
        void DrawWreck(){
            bool wreck=rover.Miss>=0;
            endWall.gameObject.SetActive(wreck);
            float time=rover.Fall-rover.ImpactTime;
            var origin=Road(rover.S,out var rot);
            for(int i=0;i<fallingPlates.Length;i++){
                var piece=fallingPlates[i];
                piece.gameObject.SetActive(wreck);
                if(!wreck)continue;
                float t=Mathf.Max(0,time-.12f-.14f*i);
                piece.SetPositionAndRotation(origin+rot*new Vector3(0,-15*t*t,i*3-4.5f),
                    rot*Quaternion.Euler(-65*t,0,(i%2==0?1:-1)*32*t));
            }
            for(int i=0;i<shards.Length;i++){
                var spark=shards[i];
                bool live=wreck && time>=0 && time<.58f;
                spark.gameObject.SetActive(live);
                if(!live)continue;
                spark.SetPositionAndRotation(origin+rot*new Vector3(rover.X+Mathf.Sin(i*34)*(1+6*time),
                    .8f+(i%8+2)*time-12*time*time,11-(4+i%6)*time),rot*Quaternion.Euler(i*75,time*580,0));
            }
            for(int i=0;i<2;i++){
                var bumper=crumple[i];
                float crush= wreck?Mathf.SmoothStep(0,1,time/.12f):0;
                bumper.localPosition=new Vector3(i==0?-1.07f:1.07f,.77f+.24f*crush,3.33f-.34f*crush);
                bumper.localRotation=Quaternion.Euler(-35*crush,(i==0?-18:22)*crush,0);
                if(crush>0)guns[i].localRotation=Quaternion.Euler(-25*crush,(i==0?-23:32)*crush,0);
            }
            if(!wreck)return;
            endWall.SetPositionAndRotation(origin+rot*Vector3.forward*12.71f,rot);
            float drop=Mathf.Max(0,time-.85f);
            float tilt=Mathf.SmoothStep(0,18,(time-.48f)/.37f);
            float shock= time>0 && time<.3f && !reducedMotion?Mathf.Sin(time*20.94f)*Mathf.Exp(-time*9):0;
            float z=Mathf.Min(12-Nose,rover.Fall*16)-Mathf.SmoothStep(0,.55f,time/.48f);
            cart.SetPositionAndRotation(origin+rot*new Vector3(rover.X,-9*drop*drop-Mathf.Sin(tilt*Mathf.Deg2Rad)*2,z),
                rot*Quaternion.Euler(5*shock-tilt-24*drop,0,reducedMotion?0:drop*14));
            var pos=origin+rot*new Vector3(rover.X*.6f,7.4f,-9.5f-shock*.4f);
            var focus=origin+rot*new Vector3(rover.X,-Mathf.Min(drop*4,2),7);
            view.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(focus-pos));
        }
        void TrackCameras(){
            roadMat.SetVector("_Car",cart.position);
            roadMat.SetVector("_Axis",cart.right);
            for(int i=0;i<portals.Length;i++)
                portals[i].gameObject.SetActive(rover.S<Corners[i]-5);
            rear.enabled=ShowRear;
            rear.transform.SetPositionAndRotation(cart.TransformPoint(0,3.1f,-3.8f),cart.rotation*Quaternion.Euler(23,180,0));
            for(int i=0;i<arrows.Length;i++)arrows[i].gameObject.SetActive(rover.S<1370+i*8.5f && rover.S>1260);
        }
        void RearHud(){
            if(!ShowRear)return;
            FacilityConsole.Panel(new Rect(466,53,348,117));
            GUI.DrawTextureWithTexCoords(new Rect(472,59,336,105),mirror,new Rect(1,0,-1,1));
            Caption(640,162,"后视  /  路面断裂",GoldColor,144);
        }
    }
}
