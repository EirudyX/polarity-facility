using UnityEngine;

namespace PolarityFacility
{
    public sealed partial class LastTrain
    {
        string DepotName()=>room==1?L("01    称重桥","01    Scales"):room==2?L("01    退信局","01    Mailroom"):room==3?L("01    弧轨井","01    Arc lift"):L("01    信号楼","01    Signals");

        string Caption()
        {
            bool hint=Input.GetKey(KeyCode.H) || age-idleSince>38;
            if(room==1)
            {
                if(!hint && age-entry<6) return L("车上落下了两封信。收件人只写着座号。","Two letters left on board. Only seat numbers.");
                if(heavy<0) return hint?L("两球各停一盘，异极时配重转给 N 极。","Park on separate scales. Opposites load N."):L("两侧的秤盘连在一起。","The scales share a counterweight.");
                if(standing[0]>=2 || standing[1]>=2) return L("隔岸也能交换配重。两球都要在右岸停稳。","Exchange weight across the gap. Park both on the right.");
                return L("重球压住秤盘，轻球过桥。","Keep the heavy ball on a scale to lift the bridge.");
            }
            if(room==2)
            {
                if(Delivered) return L("两封信已分好。双球停入 OUT 可离开。","Both sorted. Park on both OUT pads.");
                if(!hint && age-entry<6) return L("退件原因    /    本站已停运","Returned to sender    /    Station closed");
                return hint?L("两球停在 I、II。N 向上偏，S 向下偏。试试铜色信格。","Hold I and II. N bends up, S down. Try brass slots."):
                    L("给 01 和 02 各送一封。切极能改变航向。","Reach 01 and 02. Flip to bend the path.");
            }
            if(room==3)
            {
                if(sent==3) return L("两侧都收到了。回中央双盘放行。","Both received. Meet on the two centre pads.");
                if(!hint && age-entry<6) return L("通往信号楼的升降机停了。","The lift to the signal box has stopped.");
                return hint?L("两球就位。小车掉头时切换左球，顺势加速。","Hold both pads. Flip the left ball at each turn."):
                    L("两端各有一封信要送。让小车越荡越高。","Load both ends. Swing the cart higher.");
            }
            if(suggestion>=0 && age<hintUntil) return Advice();
            if(aligned) return L("信已送达。两球停在两端，给站台送电。","Delivered. Hold both end pads to power the station.");
            if(age-entry<6 && !hint) return L("两个空信箱，等着同一趟车。","Two empty mailboxes. One last train.");
            if(hint) return L("端盘锁同色车。跳起重踩可连走，切极反向。","End pads brake a car. Jump to repeat. Flip to reverse.");
            return L("踩箭头调车。与球同极的车顺行，另一辆逆行。","Step on arrows. Matching polarity follows, the other reverses.");
        }

        void DepotCaption()
        {
            FacilityConsole.Panel(new Rect(270,19,580,42));
            GUI.Label(new Rect(275,19,570,42),Caption(),key);
            if(room==4 && !aligned)
            {
                FacilityConsole.Panel(new Rect(21,75,218,35));
                GUI.Label(new Rect(33,75,200,35),L("退格  撤一步      F  提示一步","Backspace  Undo    F  Hint"),tiny);
            }
        }

        void DrawSorter(Vector3 origin,Rigidbody[] sources)
        {
            Frame(Vector3.zero,52,-8,5.31f);
            for(int i=0;i<2;i++)
            {
                int b=Here(4+i);
                coils[i].sharedMaterial=b<0?standby:north[b]?red:blue;
                Arc(i==0?field:induction,sources[liftStation&&b>=0?b:i].transform.position,origin+mailAxis*new Vector3(i==0?-1.83f:1.83f,.16f,0),b<0?0:.95f,.089f);
            }
            for(int i=0;i<4;i++) boxes[i].sharedMaterial=(mask&(1<<i))!=0?on:i==0||i==3?white:foil;
            piston.position=origin+mailAxis*Vector3.left*(flyingMail?0:.31f*(1-Mathf.Clamp01(reload/.86f)));
            mail.position=origin+mailAxis*(flyingMail?Point(letter):new Vector3(-3.991f,.404f,0));
            mail.rotation=mailAxis*Quaternion.Euler(0,flyingMail?-Mathf.Atan2(tangent.y,tangent.x)*Mathf.Rad2Deg:0,0);
            trace.enabled=hits>1;
            if(trace.enabled)
            {
                trace.positionCount=hits;
                trace.widthMultiplier=.115f;
                trace.startColor=new Color(.95f,.46f,.15f,.48f);
                trace.endColor=new Color(1,.8f,.34f,1);
                for(int i=0;i<hits;i++) trace.SetPosition(i,origin+mailAxis*history[i]);
            }
            seal.gameObject.SetActive(liftStation?mask==15:Stamped);
            seal.position=origin+mailAxis*new Vector3(-4.96f,.582f,.94f);
            seal.rotation=mailAxis*Quaternion.Euler(-32,0,0);
        }

        void DrawDepot(float dt)
        {
            for(int i=0;i<2;i++)
            {
                trails[i].emitting=departure==0 && balls[i].linearVelocity.sqrMagnitude>10;
                trails[i].startColor=north[i]?FacilityConsole.Red:FacilityConsole.Cyan;
                trails[i].endColor=Color.clear;
            }
            for(int p=Begin;p<EndPad;p++)
            {
                int who=Here(p);
                switches[p].sharedMaterial=who>=0?on:p==6||p==7?Delivered?white:off:
                    p>=12 && aligned?white:amber;
            }
            for(int i=0;i<padText.Length;i++)
                if(padText[i]!=null) padText[i].gameObject.SetActive(Here(i)<0);
            TrackAudio(0);
            if(room==1)
            {
                Frame(Vector3.zero,45,-12,5.05f);
                span.position=Vector3.down*(1-lift)*1.66f;
                for(int i=0;i<2;i++)
                {
                    weights[i].gameObject.SetActive(heavy<0 || i==heavy);
                    weights[i].position=balls[i].transform.position-Vector3.up*.43f;
                    weights[i].localScale=Vector3.one*(heavy<0?.76f:1);
                }
                Arc(field,balls[0].transform.position,balls[1].transform.position,contactTime>0?.91f:0,.114f);
                if(heavy>=0) Arc(induction,balls[heavy].transform.position,span.position,lift,.096f);
            }
            if(room==2)
            {
                DrawSorter(Vector3.zero,balls);
            }
            if(room==3) { DrawPump(); return; }
            if(room!=4) return;
            float t=departure;
            float zoom=Ease(.18f,2.15f,t),wide=Ease(3.8f,5.92f,t);
            var target=Vector3.Lerp(new Vector3(0,.14f,.04f),new Vector3(0,.52f,4.12f),zoom);
            Frame(Vector3.Lerp(target,new Vector3(0,1.19f,5.41f),wide),51-17*zoom+1*wide,-5+5*zoom,5.48f-3.04f*zoom+1.65f*wide);
            for(int k=0;k<28;k++) pathLights[k].sharedMaterial=location[0]==k?red:location[1]==k?blue:age-rejection<.18f?amber:off;
            for(int i=0;i<2;i++)
            {
                Vector3 p=Cell(23+2*i);
                float open=Ease(.24f,.89f,solved);
                fins[i].position=p+new Vector3(0,.734f+.848f*open,.784f);
                couriers[i].position=Vector3.Lerp(Cell(prior[i]),Cell(location[i]),1-Ease(0,.31f,advance));
                lanterns[i].position=p+Vector3.up*(.21f+.421f*Ease(1.3f,2.36f,t));
                lanterns[i].gameObject.SetActive(t>1.25f);
                float send=Ease(.35f,1.43f,t);
                envelopes[i].position=Vector3.Lerp(couriers[i].position+Vector3.up*.614f,p+new Vector3(0,.74f,1.11f),send);
                envelopes[i].gameObject.SetActive(send<1);
                Arc(i==0?field:induction,Switches[12+i]+Vector3.up*.39f,couriers[i].position+Vector3.up*.5f,
                    Here(12+i)>=0?.87f:0,.099f);
            }
            for(int i=0;i<windows.Length;i++) windows[i].sharedMaterial=t>1.51f+(i%6)*.28f?foil:off;
            homeTrain.position=new Vector3(Mathf.Lerp(-12,2.92f,Ease(2.13f,5.47f,t)),1.17f,6.2f);
            TrackAudio(3*Ease(2,3,t)*(1-Ease(4.3f,5.51f,t)));
        }
    }
}
