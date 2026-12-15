using UnityEngine;

namespace PolarityFacility
{
    public sealed partial class LastTrain
    {
        void DrawWorkshop(float dt)
        {
            float t=departure;
            TrackAudio(t>0 ? 5*Ease(.32f,1.5f,t)*(1-Ease(1.5f,2.65f,t)) : Mathf.Abs(velocity));
            float flicker=Mathf.Sin(age*5);
            float load=Home && seats[0]>=0 && seats[1]>=0 && strain>entry ? Ease(0,.31f,age-strain)*(1-Ease(.31f,.82f,age-strain)):0;
            float motion=13*Ease(.41f,3.32f,t);
            float x=axle+motion+.042f*load;
            emptyLift=Mathf.MoveTowards(emptyLift,Vacant?1:0,dt*3.6f);
            car.position=new Vector3(x,.072f*emptyLift,0);
            flywheel.localRotation=Quaternion.Euler(0,-x*89-177*load,0);
            pawl.position=Vector3.MoveTowards(pawl.position,Vector3.down*(ratcheted?0:.93f),dt*4);
            bool compressed=Home && rider>=0 && balls[1-rider].position.z< -2.5f && Coil(1-rider,false)<-.1f;
            buffer.position=Vector3.Lerp(buffer.position,Vector3.left*(compressed?.12f:0),dt*14);
            for(int i=0;i<3;i++)
            {
                float sign=i<2?-1:1;
                bool open=Door(i);
                float h=open?-.49f:0;
                float z=2.01f*sign;
                shutters[i].position=new Vector3(i*3,Mathf.MoveTowards(shutters[i].position.y,h,dt*2.8f),z);
                float hint=i==1 && leg==Leg.Empty?Ease(0,.24f,age-retryTime)*(1-Ease(.34f,.69f,age-retryTime)):0;
                bridges[i].position=new Vector3(i*3,Mathf.MoveTowards(bridges[i].position.y,open?0:-.62f+hint*.45f,dt*3),z);
                dockLamps[i].sharedMaterial=open?on:((i==1 && leg==Leg.Empty || i==2 && !Vacant) && flicker>0)?white:off;
            }
            for(int i=0;i<2;i++)
            {
                bool present=seats[i]>=0;
                fenders[i].localPosition=Vector3.MoveTowards(fenders[i].localPosition,
                    Vector3.down*((i==0?Door(2):Door(0)||Door(1))?.54f:0),dt*3);
                lights[i].sharedMaterial=present?on:off;
                rims[i].sharedMaterial=present?on:Home && Mathf.Sin(age*5-i*1.7f)<0?amber:white;
                trails[i].emitting=t==0 && balls[i].linearVelocity.sqrMagnitude>10;
                trails[i].startColor=north[i]?FacilityConsole.Red:FacilityConsole.Cyan;
                trails[i].endColor=Color.clear;
                if(t>0)
                {
                    var p=balls[seats[i]].transform;
                    p.localPosition=Vector3.Lerp(p.localPosition,new Vector3(i==0?-SeatX:SeatX,.54f,0),dt*11);
                }
            }
            bool push=rider>=0 && t==0 && (leg==Leg.Inbound || leg==Leg.Outbound &&
                (!Home || balls[1-rider].position.z< -2.36f));
            shoe.gameObject.SetActive(push);
            for(int i=0;i<flux.Length;i++) flux[i].gameObject.SetActive(false);
            fixedPole.gameObject.SetActive(emptyLift>.02f);
            fixedPole.position=new Vector3(x,.49f*emptyLift-.023f,0);
            fixedPole.rotation=Quaternion.Euler((1-emptyLift)*90,0,0);
            fixedPole.localScale=Vector3.one*emptyLift;
            field.enabled=induction.enabled=false;
            if(push)
            {
                bool n=north[rider];
                shoeFace.sharedMaterial=n?red:blue;
                shoeLetter.text=n?"N":"S";
                shoe.position=new Vector3(x-1.19f,.329f,leg==Leg.Outbound?-.85f:.85f);
                DrawCoil(field,1-rider,shoe.position+Vector3.up*.21f,false);
            }
            else if(leg==Leg.Empty)
            {
                DrawCoil(field,0,fixedPole.position+Vector3.up*.2f,true);
                DrawCoil(induction,1,fixedPole.position+Vector3.up*.2f,true);
            }
            for(int i=0;i<railLamps.Length;i++)
            {
                float u=-1.15f+i/2*.535f;
                float d=leg==Leg.Empty?axle-u:u-axle;
                railLamps[i].sharedMaterial=Mathf.Abs(d)<.98f?on:
                    d>0 && d<3.4f && Mathf.Repeat(d-age*1.62f,2.14f)<.55f?white:off;
            }
            for(int i=0;i<exitLamps.Length;i++)
                exitLamps[i].sharedMaterial=t>4.5f+i*.032f || (i<4 && (leg==Leg.Reunion || ratcheted && i<2))?on:off;
            bool pressing=Resting(South,ReleasePad,.57f);
            releasePedal.position=ReleasePad-Vector3.up*(pressing?.07f:0);
            releaseRing.sharedMaterial=leg==Leg.Pickup?white:pressing?on:off;
            float brush=tickle>0 ? Ease(0,.16f,age-tickle)*(1-Ease(.49f,.89f,age-tickle)):0;
            feeler.position=Vector3.down*.23f*Mathf.Max(brush,Mathf.Clamp01(balance/.6f));
            drawer=Mathf.MoveTowards(drawer,unlocked?1:brush*.49f,dt*3);
            cabinet.position=CabinetMouth+Vector3.forward*(1-drawer)*1.18f;
            Vector3 recess=car.position+new Vector3(.684f,.527f,-.861f);
            bool flying=tokenTime>0 && age-tokenTime<.86f;
            token.gameObject.SetActive((!HasPlate && drawer>.12f)||flying);
            float f=flying?Ease(0,.86f,age-tokenTime):0;
            token.position=Vector3.Lerp(cabinet.position+Vector3.up*(drawer*.34f+.034f*flicker),recess,f)
                +Vector3.up*(1.42f*Mathf.Sin(f*Mathf.PI));
            token.rotation=Quaternion.Euler(-33+33*f,360*f,0);
            token.localScale=Vector3.one*(1-.28f*f);
            inlay.gameObject.SetActive(HasPlate && !flying);
            inlay.position=recess;
            inlay.localScale=Vector3.one*.72f;
            patch.gameObject.SetActive(collected);
            impression.sharedMaterial=collected?foil:off;
            nextSheet.localPosition=new Vector3(0,.086f,.314f);
            stamp.localPosition=Vector3.down*.257f*Ease(2.93f,3.2f,t)
                +(Vector3.up*.28f+Vector3.forward*.265f)*Ease(3.33f,3.77f,t);
            marks.gameObject.SetActive(t>=3.2f);
            float follow=Ease(0,1.49f,t), focus=Ease(1.42f,2.98f,t), wide=Ease(4.47f,6,t);
            Vector3 target=Vector3.Lerp(new Vector3(3.33f,.02f,0),new Vector3(8,.25f,-.1f),follow);
            target=Vector3.Lerp(target,Register,focus);
            target=Vector3.Lerp(target,new Vector3(8.87f,.31f,1.89f),wide);
            float size=Mathf.Lerp(Mathf.Lerp(5.32f,2.55f,follow),1.25f,focus);
            Frame(target,47+13*focus-14*wide,-11+8*focus-9*wide,Mathf.Lerp(size,3.81f,wide));
        }

        void DrawCoil(LineRenderer line,int i,Vector3 pole,bool empty)
        {
            float force=Coil(i,empty);
            bool repel=north[i]==(empty || north[rider]);
            Vector3 ball=balls[i].transform.position;
            float range=MagnetRules.Distance(ball,new Vector3(axle,0,Mathf.Sign(ball.z)*SeatX));
            float brightness=empty?Mathf.Clamp01((3.4f-range)*4):1;
            Arc(line,repel?ball:pole,repel?pole:ball,brightness,.084f+.012f*Mathf.Abs(force));
            if(!line.enabled) return;
            Color color=repel?new Color(1,.46f,.24f):new Color(.34f,.88f,1);
            color.a=brightness*(.8f+.2f*Mathf.Sin(age*9));
            line.startColor=color;
            color.a*=.63f;
            line.endColor=color;
            // The pulse travels from the source of the push towards the body being pushed.
            float phase=Mathf.Repeat(age*1.34f,1);
            var spark=flux[i];
            spark.gameObject.SetActive(true);
            float u=phase*28;
            int k=Mathf.Min((int)u,27);
            spark.position=Vector3.Lerp(line.GetPosition(k),line.GetPosition(k+1),u-k);
            spark.localScale=Vector3.one*(brightness*.124f*Mathf.Sin(Mathf.PI*phase));
        }
    }
}
