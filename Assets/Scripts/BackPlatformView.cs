using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        static readonly string[] items={"反印票","空斗砝码","慢一拍的簧片","盲文信封","水位尺","作废车签","另一面来信"};
        static readonly string[] lines={"票面左右各有一道压痕","回程不计重","两座闸机共用一根钟线","两行凸点指向相反方向","水线下也刻着身高","两张单程票印在同一秒","等你听见第二声，我就已经到了。"};
        static readonly V[] relic={new V(-56,0,-57),new V(-87,0,-1),new V(-3,0,84),new V(88,0,-1),new V(-52,0,-5),new V(34,0,6),new V(0,0,-86)};
        V Spot(int i,int sign)=>relic[i]+(i==4||i==5?V.right:V.Cross(V.up,relic[i].normalized))*sign*2;
        bool ItemOpen(int i)=>Done(0)&&(s.items&(1<<i))==0&&(i<4||Done(i==6?7:i));
        float TrainZ()
        {
            if(ended)return -74.2f;
            float u=moving==8?Progress:0;
            switch(s.step[8]){case 0:return -43*u;case 1:return -43-31.2f*u;default:return -74.2f;}
        }
        void LateUpdate()
        {
            float dt=Time.deltaTime;
            float flip=moving==7&&s.step[7]==1?Progress:Done(7)?1:0;
            platform.rotation=Quaternion.Euler(SmoothStep(0,1,(flip-.22f)/.56f)*180,0,0);
            foreach(var r in plateNames)r.enabled=r.transform.parent.up.y>.22f;
            water.position=V.down*(12+7*FinalMotion(4));
            DrawEntrance();TickMachinery();WorkshopVisuals(dt);AnimatePlates(dt);FloatRelics();Soundscape();
            for(int j=0;j<3;j++)
            {
                int w=j==0?1:j==1?3:2;
                bool access=Done(w)||Open(j+4);
                if(!access&&moving==w&&s.step[w]+1==limits[w])trackRise[j]=Progress;
                else trackRise[j]=MoveTowards(trackRise[j],access?1:0,dt*.84f);
                links[j].gameObject.SetActive(trackRise[j]>0);
                links[j].position=V.down*(1-SmoothStep(0,1,trackRise[j]))*3;
                float n=s.ring[j];
                if(moving==9)for(int i=0;i<2;i++)if(seat[i]==j)n+=Progress*pole[i];
                if(j==0&&!Done(7))n+=flip*2;
                rings[j].rotation=Quaternion.Euler(0,n*90,0);
            }
            for(int j=4;j<=6;j++)if(moving==j&&s.step[j]+1==limits[j])
            {
                bridges[j-4].gameObject.SetActive(true);
                bridges[j-4].position=V.down*3.5f*(1-Progress);
            }
            arm.rotation=Quaternion.Euler(0,0,Lerp(DialSwing*65,0,FinalMotion(2)));
            bucket.position=site[1]+new V(0,3*LoadHeight,7);
            DrawProjects(dt);
            DrawShipment();
            for(int i=0;i<2;i++)
            {
                float goal=workshop==5?(i==0?travelBlue:travelGold):(i==0?s.k:s.p);
                cartAt[i]=cartAt[i]<0?goal:MoveTowards(cartAt[i],goal,dt*2.5f);
                V at=site[5]+new V((cartAt[i]-3)*1.7f,0,i*2-1);
                carts[i].position=Ground(at)+V.up*.79f;carts[i].up=Normal(at);
            }
            DrawWaybill();
            float zTrain=TrainZ();
            train.position=Ground(V.forward*zTrain)+V.up*.54f;
            var grade=Quaternion.LookRotation(Ground(V.forward*(zTrain+4))-Ground(V.forward*(zTrain-4)));
            train.rotation=Quaternion.Slerp(Quaternion.identity,grade,InverseLerp(-74.2f,-69,zTrain));
            bool travel=moving==8&&s.step[8]<2;
            bool dismount=travel&&s.step[8]==1;
            if(relay&&(lane>=0||dismount))
            {
                float hide=lane>=0?SmoothStep(0,1,entry):SmoothStep(0,1,Progress*(travel?5:1));
                relay.position=V.down*hide*(travel||lane==8?7:4);
                relay.gameObject.SetActive(hide<.997f);
            }
            for(int i=0;i<2;i++)
            {
                V target=heldByMachine?BallRest(pos[i]):ball[i].position;
                if(lane>=0)target=RailBall(i);

                if(WorkingLift&&i!=operatorA)target=lift.position+V.up*.82f;
                if(workshop>=0)target=V.Lerp(dockStart[i],target,SmoothStep(0,1,docking));


                if(travel)
                {
                    V from=dismount?alighting[i]:target;
                    float side=dismount?i*2-1:from.x<0?-1:1;
                    V seatPoint=train.TransformPoint(new V(side*2.6f,.73f,0));
                    V landing=(dismount?site[0]:new V(0,0,-43))+V.right*(side*4);
                    float board=SmoothStep(0,1,Progress*8);
                    target=V.Lerp(from,seatPoint,board);
                    if(dismount&&side<0)target+=V.up*Sin(board*PI)*3.7f;
                    target=V.Lerp(target,Deck(landing)+V.up*.51f,SmoothStep(0,1,(Progress-.88f)/.12f));
                }

                if(moving==7&&s.step[7]==1)
                {
                    float sign=pos[i].x<0?-1:1;
                    float outwards=SmoothStep(0,1,flip/.22f),inwards=SmoothStep(0,1,(flip-.78f)/.22f);
                    float distance=Lerp(Lerp(6,10.86f,outwards),4,inwards);
                    target=site[0]+new V(sign*distance,Lerp(.85f,.54f,outwards-inwards),0);
                }
                if(moving==8&&s.step[8]==3)target=V.Lerp(target,train.TransformPoint(new V(pos[i].x<0?-.85f:.85f,1,-7.17f)),Progress);
                if(ended)target=train.TransformPoint(new V(pos[i].x<0?-.85f:.85f,1,-7.17f+SmoothStep(0,2.9f,(endTime-.43f-i*.36f)*.87f)));

                if(heldByMachine){ball[i].position=target;bodies[i].position=target;}
                core[i].color=pole[i]>0?new Color(1,.12f,.17f):new Color(.13f,.45f,1);
                core[i].intensity=ready[i]>=0?1.5f:.95f;
                halo[i].gameObject.SetActive(!heldByMachine&&grounded[i]);
                halo[i].position=Deck(pos[i])+V.up*(OnPad(i)||PadAt(i,1.6f)>=0?.20f:.06f);
                halo[i].up=DeckNormal(pos[i]);
                if(lastPole[i]!=pole[i])
                {
                    lastPole[i]=pole[i];
                    foreach(var r in halo[i].GetComponentsInChildren<Renderer>())r.sharedMaterial=Mat(pole[i]>0?red:blue,true);
                }

                ball[i].GetComponent<Renderer>().sharedMaterial=Mat(pole[i]>0?red:blue,true);
            }
            rod.gameObject.SetActive(lane>=0&&Pair);
            if(lane>=0)
            {
                rod.position=(ball[0].position+ball[1].position)/2;
                rod.rotation=Quaternion.LookRotation(ball[0].position-ball[1].position);
                rod.localScale=new V(.14f,.14f,Dist(ball[0].position,ball[1].position));
            }
            float gap=Dist(ball[0].position,ball[1].position);
            if(split?gap<9:gap>14&&moving!=7)splitTime+=dt;else splitTime=0;
            if(splitTime>(split?1:.7f)){split=!split;splitTime=0;}
            bool wide=map||moving==9||ended&&endTime>3;
            bool dual=split&&!wide&&!travel;
            bool changed=wasDual!=dual||wasMap!=map;
            if(changed)System.Array.Clear(slots,0,slots.Length);
            cams[1].enabled=dual;
            for(int i=0;i<(dual?2:1);i++)
            {
                Camera cam=cams[i];
                // The second camera may still be looking at the previous split location.
                if(changed)zoom[i]=0;
                cam.rect=dual?new Rect(i*.5f,0,.5f,1):new Rect(0,0,1,1);
                V focus=dual?ball[i].position:(ball[0].position+ball[1].position)/2;
                float size=dual?9.5f:Max(7.7f,5.1f+gap*.42f);

                if(pick>=0&&!dual&&!wide){focus=Deck(relic[pick])+V.up*.68f;size=5.8f;}
                if(!Done(0)){focus=site[0]+V.back*1.6f;size=7.35f;}
                if(pick<0&&!dual&&zone>0&&zone<9&&gap<15&&!travel&&!ended)
                {
                    focus=V.Lerp(focus,Ground(Center(zone)),.58f);
                    if(zone>=1&&zone<=6){focus+=V.up*1.4f;if(zone==2)focus+=V.forward*2.3f;size=Max(size,zone==2?12:10.7f);}
                }
                if(!dual&&moving>=4&&moving<=6&&s.step[moving]+1==limits[moving])size=Max(size,12.5f);
                if(ended&&!wide){focus=train.position-V.forward*4.4f;size=5.7f;}
                if(moving==7)size=Max(size,11.2f);
                if(!dual&&(workshop==3||moving==3)){focus=site[3]+new V(.7f,1.65f,1);size=8.55f;}
                if(!dual&&workshop==2){focus=site[2]+new V(0,2.6f,2.1f);size=11.7f;}
                if(!dual&&zone>=4&&zone<=6&&pick<0&&gap<14&&!Done(zone))
                {
                    focus=Ground(site[zone])+V.up*(zone==4?1.95f:1.18f)+V.forward*(zone==5?0:1);
                    size=zone==4?9.8f:zone==5?8.15f:8.35f;
                }
                if(wide){focus=V.up*6;size=110;}
                else if(intro>0)
                {
                    float t=SmoothStep(0,1,Clamp01((intro-.35f)/3.1f));
                    focus=V.Lerp(focus,V.up*22,t);
                    size=Lerp(size,8.6f,t)+35*Sin(PI*t);
                }
                Frame(cam,focus,size,wide,proof?1:dt);
            }
            wasDual=dual;wasMap=map;
        }
        bool wasDual,wasMap;
        GUIStyle style;
        void Text(float x,float y,float w,string text,Color c,int size=16,TextAnchor align=TextAnchor.MiddleCenter)
        {
            style.fontSize=size;style.normal.textColor=c;style.alignment=align;GUI.Label(new Rect(x,y,w,32),text,style);
        }
        void Panel(float x,float y,float w,float h)=>FacilityConsole.Panel(new Rect(x,y,w,h));
        readonly System.Collections.Generic.List<Rect> captions=new System.Collections.Generic.List<Rect>();
        readonly System.Collections.Generic.List<(Rect box,string text,Color color)> labelPanels=new System.Collections.Generic.List<(Rect,string,Color)>();
        bool measuringLabels;
        // Keep the last valid offset for each map landmark and each console in each view.
        readonly int[] slots=new int[12+2*12];
        static Rect PlaceLabel(System.Collections.Generic.List<Rect> occupied,float x,float y,int w,
            float left,float right,float top,float bottom,int preferred,out int slot)
        {
            // Search adjacent rows before giving up a crowded anchor. Bounds include padding.
            for(int attempt=-1;attempt<45;attempt++)
            {
                int k=attempt<0?preferred:attempt;
                if(attempt>=0&&k==preferred)continue;
                int row=k/5,col=k%5;
                float dx=col==0?0:col==1?116:col==2?-116:col==3?208:-208;
                float dy=(row%2==1?-1:1)*((row+1)/2)*36;
                float cx=Clamp(x+dx,left+w*.5f,right-w*.5f),cy=Clamp(y+dy,top,bottom);
                Rect rect=new Rect(cx-w*.5f-4,cy-17,w+8,34);
                bool clear=true;
                foreach(var other in occupied)if(other.Overlaps(rect)){clear=false;break;}
                if(!clear)continue;
                slot=k;
                return rect;
            }
            slot=0;
            return default;
        }
        void Label(V p,string text,Color c,int w=104,int id=-1)
        {
            foreach(var cam in cams)if(cam.enabled)
            {
                V q=cam.WorldToScreenPoint(p);
                float x=q.x/Screen.width*1280,y=720-q.y/Screen.height*720;
                float left=cam.rect.x*1280+6,right=cam.rect.xMax*1280-6;
                int key=id>=12&&cam==cams[1]?id+12:id;
                if(q.z<0||y<40||y>641||x<left||x>right)
                {
                    if(key>=0&&!measuringLabels)slots[key]=0;
                    continue;
                }
                Rect bounds=PlaceLabel(captions,x,y,w,left,right,hint>0||intro>0?136:86,helpTop,
                    key<0||measuringLabels?0:slots[key],out int slot);
                if(bounds.width==0)continue;
                if(key>=0&&!measuringLabels)slots[key]=slot;
                captions.Add(bounds);
                if(!measuringLabels)
                {
                    float cx=bounds.center.x,cy=bounds.center.y;
                    if(Abs(cx-x)>w*.5f||Abs(cy-y)>16)
                    {
                        var before=GUI.matrix;
                        GUIUtility.RotateAroundPivot(Atan2(cy-y,cx-x)*Rad2Deg,new Vector2(x,y));
                        FacilityConsole.Fill(new Rect(x,y-1,new Vector2(cx-x,cy-y).magnitude,2),c);
                        GUI.matrix=before;
                    }
                    // Paint all panels after the leaders, so later lines cannot cross earlier text.
                    labelPanels.Add((bounds,text,c));
                }
            }
        }
        string Guidance()
        {
            if(Open(8))return s.step[8]==0?"沿南站正上方的直轨走到圆心，找列车两侧的黄盘。":s.step[8]==1?"沿直轨向下，到中环停着的列车旁。":"沿直轨向下，回到南站的列车旁。";
            for(int j=4;j<=7;j++)if(Open(j)&&!Done(j))return new[]{"从左边吊秤坞沿坡往圆心走，去逆流渠。","从右边回邮塔沿坡往圆心走，去编组场。","从上方摆钟房沿坡往圆心走，去悬钟长桥。","回到最下方的南站，找下方两个黄盘。"}[j-4];
            int free=(Done(1)?1:0)+(Done(2)?1:0)+(Done(3)?1:0);
            if(free<2)return !Done(1)?"沿最外圈走到左边的吊秤坞，找红蓝两盘。按住 V 看地图。":"沿最外圈去上方摆钟房或右边回邮塔，再解锁一个环。";
            if(!Done(1)||!Done(2)||!Done(3))
            {
                if(Done(4)||Done(5)||Done(6))return !Done(1)?"回外圈左边的吊秤坞，解锁外环。":!Done(2)?"回外圈上方的摆钟房，解锁中环。":"回外圈右边的回邮塔，解锁内环。";
            }
            return "到任一工坊旁的三盘坡道转环。按 H 查看要压哪两个盘。";
        }
        string MotionText()
        {
            switch(moving)
            {
                case 0:return "闸门正在下降。两边出口打开后，沿外圈向左去吊秤坞。";
                case 1:return new[]{"吊斗已对准上方锁槽。","吊斗已到顶，正在扣紧锁销。","吊斗已回到底座。准备卸载。","吊斗归位，外环解锁。"}[s.step[1]];
                case 2:return s.step[2]==4?"摆锤停下，中环解锁。":"摆锤到了目标位置。地面进度灯将多亮一格。";
                case 3:return s.step[3]==0?"黄筒从左轨飞向右上的弹簧。":"弹簧把黄筒送回右轨，内环解锁。";
                case 4:return s.step[4]==0?"双闸已打开。到水轮两侧压泵。":s.step[4]==1?"水轮已启动。回下方两盘刹车。":"水轮已锁住。水位下降，西桥升起。";
                case 5:return "蓝车到达终点，东桥正在升起。";
                case 6:return s.step[6]==3?"横梁锁定，北桥正在升起。":"看两座支架之间的横梁和地面的进度灯。";
                case 7:return s.step[7]==0?"锁扣向两侧滑开，下一步靠近转轴。":"两球先退到左右外廊，等站台翻到 02 面再回到转轴。";
                case 8:return new[]{"列车正驶向南侧中环。","列车正在进南站。","打孔完成，车门正在打开。","两人正在登车。"}[s.step[8]];
                default:return "看地图上的环名。红球选中的环顺时针转一格，蓝球选中的环逆时针转一格。";
            }
        }
        readonly float[] trackRise=new float[3];
        float wheelAngle;
        readonly float[] cartAt={-1,-1};
        float FinalMotion(int j)=>Done(j)?1:moving==j&&s.step[j]+1==limits[j]?Progress:0;
        string Objective()
        {
            if(workshop>=0)return WorkText();
            if(practice>0&&Done(practice))return names[practice]+" 试玩完成。F6 再玩一次，F2–F4 工坊，F9–F11 桥，Esc 读回正式进度。";
            if(moving>=0)return MotionText();
            if(!Done(0))return EntranceHint();
            if(lane>=0)return TowPrompt();
            if(pick>=0)return Experiment();
            int near=NearbyItem();
            if(near>=0&&zone!=9&&(zone<0||Done(zone)||!Open(zone)||near==0||Dist(pos[0],relic[near])<2.42f||Dist(pos[1],relic[near])<2.42f))return "可选收藏 · "+First(near);
            if(zone==9)
            {
                if(parkedA>=0)return "转动完成。要再转一次，先滚出圆盘再回来。按 H 看下一步。";
                return "选两个已解锁的不同圆盘。红球让环顺时针转一格，蓝球让环逆时针转一格。";
            }
            if(zone<0||Done(zone)||!Open(zone))return Guidance();
            if(zone==8&&s.step[8]==2)return paper<2?"左侧蓝球压送纸盘，还需 "+(2-paper)+" 次。原地跳起再落下可以再压一次。":needle==0?"左球保持蓝色。右球在打孔盘上换成蓝色，把针移到下排。":"左球保持蓝色。右球换红色，打孔开门。";
            Task t=Current(zone);
            return names[zone]+" "+(s.step[zone]+1)+"/"+limits[zone]+"   "+t.clue+(t.beat==0||zone==2?"":Beat(t.beat)?"  【现在】":"  【等候】");
        }
        string Tip()
        {
            if(workshop>=4)return BridgeHelp();
            if(workshop>=0)return workshop==1?"两条灯带分别显示升降和横移。按住各自提示的键，直到两端对准。":workshop==2?"看钟面金色刻度。变蓝时点按一次方向键，错过就松键等下一摆。":"一个人左右移环，另一人上下调节。对准的方向会自动锁住。";
            if(!Done(0))return s.introLock==0?"A 按 D，B 按左方向键。两球贴住后松开方向键，B 按右 Shift。":s.introLock==1?"左球守住左盘。右球变红，向上贴近玻璃柜右端，等蓝方块过来。":"右球回右盘。左球变蓝，向上贴近玻璃柜左端，等红方块过来。";
            if(pick>=0||NearbyItem()==0)return experiment>0&&pick==0?"一人从票上方绕，另一人从下方绕，分别去写着自己字母的盘。":"紫盘是支线收藏。两人都要在盘上，错过按压可以原地跳一次。";
            if(lane>=0)return "按提示的玩家持续按方向，另一人松开方向。保持一红一蓝。";
            if(moving>=0)return "等机关停下，再找亮起的圆盘。";
            if(zone==9||zone<0||Done(zone)||!Open(zone))
            {
                if(hint==2)return "西桥要外环朝西、中环朝东。东桥要中环朝东、内环朝西。北桥要内外环都朝南。";
                if(hint==3)return "三桥修好后让外环朝北，回南站翻面。翻面后让三个环都朝南。";
                return Open(8)?Guidance():Route();
            }
            if(zone==8&&s.step[8]==2)return "左边送纸时用蓝色跳两次，右边保持在盘上，先蓝后红。";
            Task t=Current(zone);
            if(hint==1)return "找「"+t.left+"」和「"+t.right+"」。"+(t.sign==0?"一红一蓝，左右不限。":t.sign==2?"两人都红或都蓝。":t.sign==1?"前者红球，后者蓝球。":"前者蓝球，后者红球。")+"  A 按 Q、B 按右 Shift 换色。";
            if(zone==2&&t.beat!=0)return "先按颜色上盘。松开方向键，金色刻度变蓝时按屏幕下方指定的键。";
            if(t.beat!=0)return "两人先站好。等下方显示「现在」，还在盘上的两球会自动触发。";
            if(zone>=4&&zone<=6)return zone==4?"上盘后看两侧闸板，再按左、右顺序轮流压泵。最后顶灯变蓝时刹车。":zone==5?"看金色停靠灯。扳道人按住方向，驾驶员移动车辆。每停一次，交换职责。":"横梁低的一端太重。配重越靠近中轴，对这一端的影响就越小。";
            if(hint==2)return new[]{"","吊斗在右边。要乘斗，从下方开口滚进去。","对照红蓝盘的位置，别离开已压住的那个盘。","灰白盘暂时不用。第一趟从左轨发射，第二趟从右轨接回。","","","","先踩下方两盘，再沿左右边线向上滚到转轴。","车身两侧各有一个盘。检修轨依次向上、向右、向下。"}[zone];
            return t.clue;
        }
        void Badge(int i)
        {
            Camera cam=cams[1].enabled?cams[i]:cams[0];
            V p=cam.WorldToScreenPoint(ball[i].position);
            float x=1280*p.x/Screen.width,y=720-720*p.y/Screen.height;
            if(map||moving==9)
            {
                var c=pole[i]>0?FacilityConsole.Red:ice;
                var badge=mapBadges[i];
                Panel(badge.x,badge.y,28,28);Text(badge.x,badge.y-2,28,i==0?"A":"B",c,15);return;
            }
            string sign=pole[i]>0?"N":"S";
            Text(x-19,y-14,40,sign,Color.black,17);
            Text(x-20,y-16,40,sign,Color.white,17);
            float shift=lane>=0?(i==lower?46:-46):0;
            bool running=sprint[i]&&!heldByMachine&&drive[i]!=V.zero&&vel[i].sqrMagnitude>17;
            float w=ready[i]>=0||running?78:40,up=lane>=0?0:38;
            Panel(x+shift-w/2,y-up-13,w,26);
            Text(x+shift-w/2,y-up-16,w,(i==0?"A":"B")+(pole[i]>0?" +":" −")+(ready[i]>=0?"  就位":running?"  疾跑":""),pole[i]>0?new Color(1,.58f,.58f):ice,14);
        }
        void Ending()
        {
            if(endTime<3)return;
            float t=Clamp01((endTime-3)/1.2f);Color old=GUI.color;
            GUI.color=new Color(1,1,1,t);
            Panel(314,239,652,242);
            FacilityConsole.Trace(343,240,152,ice);
            Text(314,257,652,"02     /     背面的站台      ·      已抵达",ice,17);
            Text(314,316,652,"我从另一边上车。",white,34);
            Text(314,371,652,s.items==127?"两张单程票，同一班车。    07 / 07":"旧时刻表还留在车站，可以回去找。",gold,16);
            Text(314,426,652,"Enter   继续探索             Esc   返回首页",FacilityConsole.Muted,15);
            GUI.color=old;
        }
        float helpTop=>hint>0||book||!Done(0)?564:608;
        readonly Rect[] mapBadges=new Rect[2];
        static void SeparateBadges(Rect[] badges)
        {
            if(Abs(badges[0].x-badges[1].x)>=32||Abs(badges[0].y-badges[1].y)>=32)return;
            int left=badges[0].x<=badges[1].x?0:1;
            float mid=Clamp((badges[0].center.x+badges[1].center.x)*.5f,36,1244);
            badges[left].x=mid-30;badges[1-left].x=mid+2;
        }
        void ReservePlayers()
        {
            captions.Clear();
            labelPanels.Clear();
            if(map||moving==9)
            {
                for(int i=0;i<2;i++)
                {
                    V p=cams[0].WorldToScreenPoint(ball[i].position);
                    float x=1280*p.x/Screen.width,y=720-720*p.y/Screen.height;
                    mapBadges[i]=new Rect(Clamp(x-14,6,1246),Clamp(y-14,hint>0||intro>0?119:71,helpTop-14),28,28);
                }
                SeparateBadges(mapBadges);
                foreach(var b in mapBadges)captions.Add(new Rect(b.x-3,b.y-3,34,34));
                return;
            }
            if(hint>0&&!book&&!map&&!resetAsk&&practice==0)captions.Add(new Rect(17,137,236,72));
            foreach(var cam in cams)if(cam.enabled)
            for(int i=0;i<2;i++)
            {
                V p=cam.WorldToScreenPoint(ball[i].position);
                float x=1280*p.x/Screen.width,y=720-720*p.y/Screen.height;
                bool owner=!cams[1].enabled||cam==cams[i];
                float dx=lane>=0?(i==lower?46:-46):0;
                Rect box=!owner?new Rect(x-24,y-24,48,48):
                    new Rect(x-44+Min(dx,0),y-56,88+Abs(dx),82);
                box.xMin=Max(box.xMin,cam.rect.xMin*1280);
                box.xMax=Min(box.xMax,cam.rect.xMax*1280);
                if(p.z>0&&box.width>0)captions.Add(box);
            }
        }
        void MapCaptions()
        {
                if(Open(8))Label(Ground(Center(8)),"接车",gold,76,10);
                void Site(int j)=>Label(Ground(site[j]),j==0?(Done(7)?"02 南站":"01 南站"):
                    j==6?"北桥 · 悬钟长桥":names[j],Done(j)?ice:gold,122,j);
                int target=-1;
                for(int j=4;j<=7;j++)if(Open(j)&&!Done(j)){target=j==7?0:j;break;}
                if(target>=0)Site(target);
                if(target!=6)Site(6);
                for(int k=0;k<3;k++)
                {
                    float head=s.ring[k];
                    if(moving==9)for(int i=0;i<2;i++)if(seat[i]==k)head+=Progress*pole[i];
                    string direction="北东南西"[s.ring[k]].ToString();
                    if(moving==9)for(int i=0;i<2;i++)if(seat[i]==k)
                        direction+="→"+"北东南西"[(s.ring[k]+pole[i]+4)%4];
                    Label(Ground(Quaternion.Euler(0,head*90,0)*V.forward*radius[k]),ringName[k]+"环 "+direction,palette[k],moving==9?94:76,7+k);
                }
                for(int j=0;j<6;j++)if(j!=target)Site(j);
                if(ItemOpen(0))Label(Deck(relic[0]),"反印票",purple,84,11);
        }
        void OnGUI()
        {
            if(style==null)style=FacilityConsole.TextStyle(font,16,white,FontStyle.Bold);
            Matrix4x4 before=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new V(Screen.width/1280f,Screen.height/720f,1));
            if(ended&&!resetAsk){Ending();GUI.matrix=before;return;}
            Panel(21,17,232,49);FacilityConsole.Light(38,39,ice);
            Text(57,25,185,practice>0?names[practice]+" · 试玩不存档":"02    背面的站台",white,17,TextAnchor.MiddleLeft);
            bool status=map||zone==9||moving==9||hint>0;
            if(status)Panel(268,17,784,49);
            if(status)
            for(int k=0;k<3;k++)
            {
                string future="";
                for(int i=0;i<2;i++)if(seat[i]==k&&Done(k+1)&&moving<0)future=" → "+"北东南西"[(s.ring[k]+pole[i]+4)%4];
                Text(284+k*140,25,140,ringName[k]+"环  "+(Done(k+1)?"北东南西"[s.ring[k]].ToString()+future:"锁定"),palette[k]);
                Text(728+k*105,25,102,new[]{"西桥","东桥","北桥"}[k]+(Done(k+4)?" 已落":Open(k+4)?" 对齐":" —"),Open(k+4)?gold:white,14);
            }
            Panel(1066,17,193,49);Text(1076,25,175,practice>0?"Esc 返回正式进度":LevelNavigation.Muted?"M 开声   Esc 首页":"M 静音   Esc 首页",white,14);
            ReservePlayers();
            if(map||moving==9)
            {
                MapCaptions();
            }
            else
            {
                int near=NearbyItem();
                ControlLabels();
                if(near>=0&&moving<0&&workshop<0)
                {
                    for(int k=0;k<2;k++)
                    {
                        V point=Spot(near,k*2-1);
                        if(Near(0,point)||Near(1,point))continue;
                        int owner=near==0&&experiment>0?(k==0?1-keeper:keeper):-1;
                        Label(Deck(point)+V.up*1.56f,owner<0?"紫盘 "+(k+1):owner==0?"A 到这里":"B 到这里",purple,88);
                    }
                    if(near==4&&experiment>0)Label(Deck(Gauge)+V.up*1.4f,"白灯",white,60);
                }
                for(int j=1;j<9;j++)if(intro<.75f&&lane<0&&workshop<0&&moving<0&&!Done(j)&&Open(j))
                {
                    if(j==3){Task alt=tasks[3][1-s.step[3]];Label(Ground(site[3]+alt.a)+V.up*1.8f,alt.left,white,76);Label(Ground(site[3]+alt.b)+V.up*1.8f,alt.right,white,76);}
                    Task t=Current(j);
                    string Sign(int n)=>t.sign==2?"同色 ":t.sign==0?"":"红蓝"[t.sign*n>0?0:1]+" ";
                    if(t.sign!=0||!Near(0,Center(j)+t.a)&&!Near(1,Center(j)+t.a))Label(Ground(Center(j)+t.a)+V.up*(1.46f+LiftHeight(Center(j)+t.a)),Sign(1)+t.left,t.sign==1?FacilityConsole.Red:t.sign==-1?ice:gold,104);
                    if(t.sign!=0||!Near(0,Center(j)+t.b)&&!Near(1,Center(j)+t.b))Label(Ground(Center(j)+t.b)+V.up*(1.46f+LiftHeight(Center(j)+t.b)),Sign(-1)+t.right,t.sign==1?ice:t.sign==-1?FacilityConsole.Red:gold,104);
                }
                if(Done(0)&&workshop<0&&lane<0&&moving<0)for(int d=0;d<4;d++)for(int k=0;k<3;k++)Label(Ground(Seat(d,k))+V.up*1.5f,ringName[k]+"环",palette[k],60,12+d*3+k);
            }
            foreach(var label in labelPanels)
            {
                Rect b=label.box;
                Panel(b.x+4,b.y+3,b.width-8,28);
                Text(b.x+4,b.y+1,b.width-8,label.text,label.color,15);
            }
            if(cams[1].enabled)FacilityConsole.Fill(new Rect(638,0,4,720),FacilityConsole.Line);
            if(intro<.75f)for(int i=0;i<2;i++)Badge(i);
            bool help=hint>0||!Done(0)&&lane<0||book;
            float captionY=help?587:637;
            Panel(177,captionY,926,50);
            FacilityConsole.Trace(202,captionY+2,78,ice);
            Text(194,captionY+8,892,retry[0]||retry[1]?"双人回到安全台    /    "+(retry[0]?"等待 P":"等待 R")+" 确认，原键取消":notice>0?message:Objective(),gold,18);
            if(help)
            {
                Panel(21,654,356,45);Panel(391,654,498,45);Panel(903,654,356,45);
                FacilityConsole.Light(35,674,FacilityConsole.Red);FacilityConsole.Light(920,674,ice);
                Text(47,660,320,"A   WASD   左Shift 疾跑   Q 换极   空格 跳",white,15);
                Text(391,660,498,practice>0?"F2–F4 工坊    F9–F11 工程    F6 重玩    Esc 退出试玩":"H 提示   V 地图   Tab 收藏   R + P 重聚   F6 重试   F8 新游戏",ice,14);
                Text(932,660,320,"B   方向键   / 疾跑   右Shift 换极   右Ctrl 跳",white,15);
            }
            else if(!status)
            {
                Panel(451,17,378,49);
                Text(451,25,378,"H  提示与按键      V  地图      Tab  收藏",ice,15);
            }
            if(hint>0||intro>0){Panel(230,76,820,38);Text(230,79,820,intro>0?"「 请到对面站台接车。 」":Tip(),ice);}
            if(hint>0&&!book&&!map&&!resetAsk&&practice==0)
            {
                Panel(17,137,236,72);
                Text(17,171,236,"试玩   F9 西渠   F10 东桥   F11 北桥",white,13);
                Text(17,141,236,"试玩   F2 吊秤   F3 摆钟   F4 回邮",white,13);
            }
            if(book)
            {
                Panel(340,125,600,446);Text(340,146,600,"旧时刻表    /    双人踩住紫色双印",gold,21);
                for(int i=0;i<7;i++)Text(360,203+i*44,560,(i+1)+"    "+((s.items&(1<<i))!=0?items[i]+"    "+lines[i]:new[]{"西南廊","吊秤坞","摆钟房","回邮塔","西渠","东桥","旧站台"}[i]+"    ·    未取得"),white);
                if(s.items==127)Text(340,510,600,"01    →    同一节车厢    ←    02",ice);
            }
            if(resetAsk)
            {
                Panel(270,275,740,180);
                Text(0,311,1280,localReset>=0?"只重试「"+names[localReset]+"」？其他进度保留":"清除第二关进度和七件收藏？",gold,28);
                Text(0,386,1280,"Y 确认    /    Esc 取消",ice,18);
            }
            if(restartFade>0)FacilityConsole.Fill(new Rect(0,0,1280,720),new Color(.02f,.06f,.1f,restartFade));
            GUI.matrix=before;
        }
    }
}
