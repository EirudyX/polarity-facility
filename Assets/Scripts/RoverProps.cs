using UnityEngine;
using static PolarityFacility.RoverCourse;

namespace PolarityFacility
{
    public sealed partial class DetachPodRun
    {
        void BuildObject(Item o)
        {
            var a=objects[o]=new Prop();
            a.root=Child(o.kind.ToString(),transform);Place(a.root,o.s);
            a.body=Child("Breakable",a.root);
            float width=o.hi-o.lo;
            if(o.Supply){
                a.body.localPosition=new Vector3(o.Mid,1.15f,0);
                var mat=o.kind==Kind.Cell?coreCyan:o.kind==Kind.Warp?coreViolet:coreWarm;
                if(o.kind==Kind.Warp){
                    for(int i=-1;i<=1;i++)
                        Sheet("Field",a.body,new Vector3(i*5.9f,1.6f,0),new Vector2(7,7),SignalMat("Warp",CannonColor,1,true,true));
                    return;
                }
                Box(a.body,Vector3.zero,new Vector3(1.18f,1.32f,.66f),matSpine,.17f);
                if(o.kind==Kind.Cell){
                    for(int i=-1;i<=1;i++)Box(a.body,new Vector3(0,i*.32f,-.36f),new Vector3(.83f,.21f,.11f),mat);
                    Box(a.body,Vector3.up*.71f,new Vector3(.49f,.16f,.35f),mat);
                }else{
                    Box(a.body,new Vector3(0,0,-.35f),new Vector3(.82f,.25f,.09f),mat);
                    Box(a.body,new Vector3(0,0,-.35f),new Vector3(.25f,.82f,.09f),mat);
                }
                Sheet("Supply",a.body,Vector3.forward*.2f,new Vector2(3,3),SignalMat("Pickup",o.kind==Kind.Cell?ChargeColor:WarmLight,1,true,true));
                return;
            }
            if(o.Door){
                for(int side=-1;side<=1;side+=2){
                    Box(a.root,new Vector3(side*9.72f,4,0),new Vector3(1.22f,9,2.4f),matSteel,.15f);
                    Box(a.root,new Vector3(side*9.72f,4,-1.21f),new Vector3(.54f,7,.16f),matGold);
                }
                Box(a.root,new Vector3(0,8.15f,0),new Vector3(20,1.15f,2.35f),matHullMid);
                Box(a.root,new Vector3(0,7.72f,-1.24f),new Vector3(15,.1f,.08f),coreWarm);
                for(int j=0;j<6;j++){
                    Box(a.body,new Vector3(0,.6f+1.22f*j,0),new Vector3(18,1.19f,.72f),j%2==0?matHullMid:matSteel);
                }
                for(int side=-1;side<=1;side+=2){
                    Box(a.body,new Vector3(side*8.4f,3.65f,-.42f),new Vector3(.66f,7.24f,.27f),matGold);
                    for(int j=0;j<6;j++)Box(a.body,new Vector3(side*8.4f,.65f+1.2f*j,-.59f),new Vector3(.68f,.27f,.1f),matSpine).localRotation=Quaternion.Euler(0,0,side*27);
                }
                for(int j=0;j<2;j++)if((o.need&(1<<j))!=0){
                    var pos=new Vector3(j==0?o.red:o.blue,3,-.85f);
                    var t=a.targets[j]=Child("Lock",a.body);t.localPosition=pos;
                    var color=j==0?ZoneLightPos:ZoneLightNeg;
                    Box(a.body,pos+Vector3.forward*.42f,new Vector3(3.4f,5.55f,.25f),j==0?matWallRed:matWallBlue);
                    VehiclePart(t,"lock",Vector3.zero,color);
                    VehiclePart(t,"lock.Timer",Vector3.zero,color);
                    t.localScale=Vector3.one*1.35f;
                    if(j==1)Box(t,new Vector3(0,0,-.56f),new Vector3(.73f,.73f,.1f),matSpine);
                    Box(t,new Vector3(0,0,-.65f),new Vector3(.68f,.114f,.06f),coreWhite);
                    if(j==0)Box(t,new Vector3(0,0,-.65f),new Vector3(.114f,.68f,.06f),coreWhite);
                }
                return;
            }
            a.shadow=Child("Warning",a.root);
            if(o.kind!=Kind.Rift)Box(a.shadow,new Vector3(o.Mid,.045f,0),new Vector3(width,.05f,o.Half*2),matSpine);
            for(int j=0;j<9;j++)Box(a.shadow,new Vector3(o.lo+width*(j+.5f)/9,.08f,-o.Half),
                new Vector3(width/16,.06f,.5f),coreGold).localRotation=Quaternion.Euler(0,22,0);
            a.mark=Child("Fuse",a.root);
            a.mark.localPosition=new Vector3(o.Mid,o.Height,-o.Half-.24f);
            Box(a.mark,Vector3.zero,new Vector3(1.35f,1.35f,.28f),matSpine).localRotation=Quaternion.Euler(0,0,45);
            Box(a.mark,new Vector3(0,.17f,-.17f),new Vector3(.23f,.75f,.06f),coreGold);
            Box(a.mark,new Vector3(0,-.4f,-.17f),new Vector3(.23f,.23f,.06f),coreGold);
            if(o.kind==Kind.Rift){
                a.bridge=Child("Rescue shutter",a.root);
                a.bridge.localPosition=new Vector3(o.Mid,0,-3.55f);
                Box(a.root,new Vector3(o.Mid,-6,0),new Vector3(width,.4f,7),matSpine);
                for(int side=-1;side<=1;side+=2){
                    Box(a.root,new Vector3(o.Mid,-3,side*3.6f),new Vector3(width,6,.22f),matHullDark);
                    Box(a.root,new Vector3(o.Mid+side*6,-3,0),new Vector3(.18f,6,7),matSpine);
                    for(int j=0;j<4;j++)
                        Box(a.root,new Vector3(o.Mid+side*5.86f,-.45f-j*1.3f,0),new Vector3(.14f,.09f,6.8f),coreRed);
                    for(int j=0;j<6;j++)
                        Box(a.shadow,new Vector3(5.96f+side*.6f,.06f,-10+j*2.5f),new Vector3(1.5f,.04f,.23f),coreCyan).localRotation=Quaternion.Euler(0,side*34,0);
                }
                for(int j=0;j<12;j++){
                    float x=o.lo+j+.5f;
                    Box(a.root,new Vector3(x,-2.5f,3.35f),new Vector3(.88f,4.6f,.42f),j%2==0?matSteel:matHullDark);
                    Box(a.root,new Vector3(x,-.16f,3.22f),new Vector3(.76f,.13f,.3f),coreRed);
                    float z=(j+.5f)*7.1f/12;
                    Box(a.bridge,new Vector3(0,-.09f,z),new Vector3(width,.26f,.58f),j%2==0?matPlate:matSteel);
                    for(int side=-1;side<=1;side+=2)
                        Box(a.bridge,new Vector3(side*5.55f,.06f,z),new Vector3(.21f,.04f,.49f),coreCyan);
                }
                Box(a.body,new Vector3(o.Mid,1,-3.74f),new Vector3(.22f,2,.22f),matGold);
            }else if(o.kind==Kind.Wreck){
                var wreck=VehiclePart(a.body,"rover.Base",new Vector3(o.Mid,1.4f,0),WarnColor);
                wreck.localRotation=Quaternion.Euler(0,90,174);wreck.localScale=Vector3.one*.84f;
                for(int j=-1;j<=1;j+=2)Cyl("Broken axle",a.body,new Vector3(o.Mid+j*1.7f,1,-1.6f),.66f,.48f,matRubber,2);
            }else if(o.kind==Kind.Post || o.kind==Kind.Falling){
                for(int j=0;j<Mathf.RoundToInt(width/6);j++){
                    var post=VehiclePart(a.body,"pylon",new Vector3(o.lo+.16f+j*6,.86f,0),WarnColor);
                    post.localRotation=Quaternion.Euler(0,0,-90);post.localScale=Vector3.one*.91f;
                }
            }else{
                int count=Mathf.RoundToInt(width/2);
                for(int j=0;j<count;j++){
                    var v=new Vector3(o.lo+1+j*2,1.15f,0);
                    Box(a.body,v,new Vector3(1.95f,2.26f+(j%3)*.36f,1.91f),j%2==1?matHullMid:matSteel,.13f);
                    Box(a.body,v-Vector3.forward,new Vector3(1.54f,.56f,.15f),matGold);
                    if(o.kind==Kind.Console)Cyl("Motor",a.body,v+Vector3.up*1.37f,.56f,1.47f,matCopper,2);
                }
            }
            for(int i=0;i<8;i++){
                var shard=a.chips[i]=Child("Released component",a.root);
                if(o.kind==Kind.Wreck && i%2==0){
                    Cyl("Torn tyre",shard,Vector3.zero,.52f,.42f,matRubber,1);
                    Cyl("Broken hub",shard,Vector3.zero,.25f,.46f,matSteel,1);
                }else if(o.kind==Kind.Falling || o.kind==Kind.Post){
                    Cyl("Sheared strut",shard,Vector3.zero,.21f,.82f+.27f*(i%4),i%3==0?matGold:matSteel,1);
                    Cyl("Collar",shard,Vector3.zero,.26f,.16f,matSpine,1);
                }else{
                    Box(shard,Vector3.zero,new Vector3(.86f,.16f,.71f),i%3==0?matGold:matSteel);
                    Box(shard,new Vector3(0,.09f,0),new Vector3(.55f,.03f,.12f),coreWarm);
                }
            }
        }

        void DrawObjects()
        {
            foreach(var o in rover.Items){
                Prop a=objects[o];float d=o.s-rover.S;
                bool visible=d>(o.Door?-1:-11) && d<183;
                if(a.root.gameObject.activeSelf!=visible)a.root.gameObject.SetActive(visible);
                if(!visible)continue;
                if(o.Supply){
                    a.body.gameObject.SetActive(!o.gone);
                    if(o.kind!=Kind.Warp)a.body.localRotation=Quaternion.Euler(0,Mathf.Sin(rover.Clock*3)*35,0);
                }else if(o.Door){
                    a.body.localPosition=Vector3.up*(o.gone?Mathf.SmoothStep(0,7.6f,o.age/.24f):0);
                    for(int j=0;j<2;j++)if(a.targets[j]){
                        a.targets[j].gameObject.SetActive((o.hit&(1<<j))==0);
                    }
                }else{
                    a.body.gameObject.SetActive(!o.gone);
                    a.shadow.gameObject.SetActive(!o.gone);
                    a.mark.gameObject.SetActive(!o.gone);
                    if(a.bridge){
                        a.bridge.gameObject.SetActive(o.gone);
                        a.bridge.localScale=new Vector3(1,1,Mathf.Max(.001f,Mathf.SmoothStep(0,1,o.age/.30f)));
                    }
                    if(o.kind==Kind.Falling)
                        {
                            float fall=Mathf.InverseLerp(1.15f,.55f,(d-Nose-o.Half)/Mathf.Max(16,rover.Speed));
                            a.body.localPosition=Vector3.up*(11*(1-fall*fall));
                            a.shadow.localScale=new Vector3(1,1,.36f+.64f*fall);
                        }
                    if(o.kind==Kind.Post)
                        for(int k=0;k<a.body.childCount;k++)
                            a.body.GetChild(k).localRotation=Quaternion.Euler(0,0,Mathf.SmoothStep(-90,0,Mathf.InverseLerp(.7f,1.7f,(d-Nose-o.Half)/Mathf.Max(16,rover.Speed))));
                    for(int i=0;i<8;i++){
                        float t=o.age;var c=a.chips[i];
                        c.gameObject.SetActive(!a.bridge && o.gone && t<.75f);
                        if(!c.gameObject.activeSelf)continue;
                        float h=1+t*(4+i%4)-14*t*t;
                        if(h<.35f)h=.35f+(.35f-h)*.22f;
                        c.localScale=Vector3.one*(1-Mathf.SmoothStep(0,1,(t-.48f)/.27f));
                        c.localPosition=new Vector3(Mathf.Clamp(o.Mid+(i-3.5f)*(.35f+2.8f*t),-8.4f,8.4f),h,4*t);
                        c.localRotation=o.kind==Kind.Wreck && i%2==0?Quaternion.Euler(t*540,i*20,15):
                            Quaternion.Euler(125*t,55*i,380*t);
                    }
                }
            }
        }
    }
}
