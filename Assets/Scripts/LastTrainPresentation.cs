using UnityEngine;

namespace PolarityFacility
{
    public sealed partial class LastTrain
    {
        [SerializeField] Transform nextSheet, car, foot, shuttle, clamp, linkage, gate, step, ticket, spool, stamp, marks, patch;
        [SerializeField] Renderer footRing, linkLamp, contact, impression;
        [SerializeField] Renderer[] lights, rims, cable, guide;
        [SerializeField] Material standby, white, amber, on, off, foil;
        [SerializeField] LineRenderer field, induction;
        float helpUntil = 8, lastKnock;
        Font font;
        GUIStyle label, badge, tiny, title, key;
        AudioSource speaker, wheels;
        AudioClip[] sounds;

        static float Ease(float from, float to, float value) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, value));

        void LateUpdate() => UpdateStation(Time.deltaTime);

        void UpdateStation(float dt)
        {
            if (leg==Leg.Depot) { DrawDepot(dt); return; }
            if (leg!=Leg.Station) { DrawWorkshop(dt); return; }
            TrackAudio(4*Ease(.48f,1.94f,departure)*(1-Ease(2.49f,3.38f,departure)));
            float cycle = Mathf.Repeat(age, 2.48f);
            float knock = !released && !powered && Mathf.Abs(slider)<.01f ?
                Ease(.67f,1,cycle) * (1-Ease(1,1.18f,cycle)) : 0;
            if (lastKnock >= .75f && knock < .75f && cycle < 1.16f && knock > 0)
                Sound(8);
            lastKnock = knock;
            float stress = Mathf.Clamp((RailForce(0)+RailForce(1))*.004f,-.08f,.08f);
            float rattle = !released && (!powered || Docked) ?
                stress * (.84f+.16f*Mathf.Sin(age*42))+.074f*knock : 0;
            shuttle.position = Vector3.right * Mathf.Clamp(slider+rattle,-End,End);
            clamp.position = new Vector3(slider,.375f*jaw,0);
            foot.position = Pad-Vector3.up*(jaw*.076f);
            linkage.position = Vector3.back*(jaw*.23f);
            footRing.sharedMaterial = linkLamp.sharedMaterial = released ? on : amber;
            contact.sharedMaterial = powered ? on : white;
            for (int i=0; i<cable.Length; i++)
                cable[i].sharedMaterial = powered && powerTime>(i+.5f)*.028f ? on : standby;
            for (int i=0; i<guide.Length; i++)
                guide[i].sharedMaterial = powered && (i<8 || departure>.49f+(i-8)*.051f) ? on : off;

            float arrival = Ease(.8f,2.31f,powerTime);
            float opening = Ease(2.24f,2.65f,powerTime) * (1-Ease(.4f,.86f,departure));
            gate.position = Vector3.down*.83f*opening;
            step.position = Vector3.down*.44f*(1-opening);
            car.position = Vector3.forward*(Mathf.Lerp(Waiting,Dock,arrival)+10.5f*Ease(.47f,3.85f,departure));
            for(int s=0;s<2;s++)
            {
                bool seated = seats[s]>=0;
                lights[s].sharedMaterial = seated ? on : knock>.71f ? white : powered ? amber : off;
                rims[s].sharedMaterial = seated ? on : knock>.71f || Docked ? white : amber;
                if (departure>0)
                {
                    var body=balls[seats[s]].transform;
                    body.localPosition=Vector3.Lerp(body.localPosition, new Vector3(s==0?-SeatX:SeatX,.54f,0),dt*11);
                }
            }
            float rewind = Mathf.Clamp01(-slider/End);
            spool.localRotation=Quaternion.Euler(0,-rewind*410-600*Mathf.Min(issueTime,.72f),0);
            float pickAge = pickup>0 ? age-pickup : 99;
            bool restored = collected && pickAge >= .8f;
            impression.sharedMaterial = restored ? foil : off;
            patch.gameObject.SetActive(restored);
            ticket.gameObject.SetActive(!collected || pickAge<.8f);
            Vector3 outlet = new(-2.33f,.48f,.89f-.46f*rewind);
            if (!issued) ticket.position = outlet;
            else
            {
                float t=Ease(0,.72f,issueTime);
                Vector3 floating = Shelf+Vector3.up*(.36f+.062f*Mathf.Sin(age*3.7f));
                ticket.position=Vector3.Lerp(new Vector3(-2.33f,.47f,.43f),floating,t)
                    +Vector3.up*(.53f*Mathf.Sin(t*Mathf.PI));
                if (collected)
                {
                    float p=Ease(0,.8f,pickAge);
                    ticket.position=Vector3.Lerp(floating,Counter+new Vector3(.29f,.14f,-.41f),p)
                        +Vector3.up*(1.43f*Mathf.Sin(p*Mathf.PI));
                }
            }
            ticket.localRotation=Quaternion.Euler(issued?35:0,issued?18*Mathf.Sin(2*age):0,0);
            marks.gameObject.SetActive(false);
            // Advance the unpunched sheet on the first ride. The die only strikes after reunion.
            nextSheet.localPosition=new Vector3(0,.086f,.314f+.246f*(1-Ease(.81f,1.36f,departure)));

            for(int i=0;i<2;i++)
            {
                trails[i].emitting = departure==0 && balls[i].linearVelocity.sqrMagnitude>10;
                trails[i].startColor=north[i]?FacilityConsole.Red:FacilityConsole.Cyan;
                trails[i].endColor=Color.clear;
            }
            Vector3 a=balls[0].transform.position, b=balls[1].transform.position;
            Arc(field,a,b,latched?.97f:.32f,latched? .078f:.028f);
            Vector3 pole=new(shuttle.position.x,.73f,RailZ);
            Vector3 close=(a-pole).sqrMagnitude<(b-pole).sqrMagnitude?a:b;
            Arc(induction,close,pole,Mathf.Clamp01((2.45f-Vector3.Distance(close,pole))*1.8f),.064f);

            float follow=Ease(.1f,2.7f,departure);
            Vector3 target=Vector3.Lerp(new Vector3(0,0,1.58f),new Vector3(0,.4f,9.85f),follow);
            target.x-=1.1f*Mathf.Sin(follow*Mathf.PI);
            Frame(target,41+9*follow,-13f+9*follow,5.43f-2.06f*follow);
        }

        void Frame(Vector3 target,float pitch,float yaw,float size)
        {
            if(liftStation)return;
            Quaternion rot=Quaternion.Euler(pitch,yaw,0);
            view.transform.SetPositionAndRotation(target-rot*Vector3.forward*25,rot);
            view.orthographicSize=size*Mathf.Max(1,1.47f/view.aspect);
        }

        void Arc(LineRenderer line, Vector3 start, Vector3 end, float intensity, float width)
        {
            line.enabled=intensity>.005f && departure<=0;
            if(!line.enabled) return;
            line.positionCount=29;
            line.widthMultiplier=width;
            line.startColor=line.endColor=new Color(.57f,.88f,1,intensity);
            for(int n=0;n<29;n++)
            {
                float t=n/28f;
                float u=Mathf.Sin(t*Mathf.PI);
                float wobble=.022f*Mathf.Sin(n*7.39f+age*17)+.021f*Mathf.Cos(n*2.1f-age*10);
                line.SetPosition(n,Vector3.Lerp(start,end,t)+Vector3.up*u*(.22f+wobble));
            }
        }

        void InitAudio()
        {
            speaker=gameObject.AddComponent<AudioSource>();
            speaker.playOnAwake=false;
            float[] pitches={554,740,138,82,309,988,370,659,110,167};
            sounds=new AudioClip[pitches.Length];
            var rng=new System.Random(39);
            for(int k=0;k<sounds.Length;k++)
            {
                bool strike=k==2||k==3||k==8;
                bool chord=k==6||k==7;
                var wave=new float[chord?48000:16000];
                for(int n=0;n<wave.Length;n++)
                {
                    float t=n/48000f, p=2*Mathf.PI*t*pitches[k];
                    float v=.54f*Mathf.Sin(p*(k==4?1+t*2:1))+.21f*Mathf.Sin(p*2.01f);
                    if(strike) v+=.76f*((float)rng.NextDouble()-.5f)*Mathf.Exp(-t*48);
                    if(chord) v+=.24f*Mathf.Sin(p*1.5f)+.21f*Mathf.Sin(p*2.5f);
                    if(k==9)
                    {
                        float tooth=Mathf.Repeat(t*41,1);
                        v=.38f*((float)rng.NextDouble()-.5f)+.15f*Mathf.Sin(tooth*6.283f);
                        wave[n]=v*Mathf.Sin(t*Mathf.PI*3);
                    }
                    else wave[n]=v*Mathf.Min(1,t*440)*Mathf.Exp(-t*(strike?24:chord?5:17));
                }
                sounds[k]=AudioClip.Create("Station "+k,wave.Length,1,48000,false);
                sounds[k].SetData(wave,0);
            }
            wheels=gameObject.AddComponent<AudioSource>();
            var bed=new float[48000];
            float low=0;
            for(int n=0;n<bed.Length;n++)
            {
                float t=n/48000f;
                low=Mathf.Lerp(low,2*(float)rng.NextDouble()-1,.06f);
                float seam=Mathf.Min(Mathf.Repeat(t,.5f),Mathf.Abs(Mathf.Repeat(t,.5f)-.108f));
                bed[n]=.18f*Mathf.Sin(2*Mathf.PI*(61*t+.08f*Mathf.Sin(12*Mathf.PI*t)))
                    +.091f*Mathf.Sin(2*Mathf.PI*123*t)+low*.39f
                    +(.27f*Mathf.Sin(2*Mathf.PI*233*t)+low*.48f)*Mathf.Exp(-seam*53);
            }
            wheels.clip=AudioClip.Create("Track joints",bed.Length,1,48000,false);
            wheels.clip.SetData(bed,0);
            wheels.volume=0;
            wheels.loop=true;
            wheels.Play();
        }

        void TrackAudio(float speed)
        {
            wheels.pitch=.52f+speed*.32f;
            wheels.volume=Mathf.MoveTowards(wheels.volume,.21f*Mathf.Clamp01(speed),Time.deltaTime*1.6f);
        }

        void Sound(int i) => speaker.PlayOneShot(sounds[i],i==8?.085f:.29f);
        void OnDestroy()
        {
            if(wheels!=null) Destroy(wheels.clip);
            if(font!=null) Destroy(font);
            if(sounds!=null) foreach(var sound in sounds) Destroy(sound);
        }

        string L(string cn,string en) => font!=null?cn:en;
        void OnGUI()
        {
            if(label==null)
            {
                label=FacilityConsole.TextStyle(font,16,FacilityConsole.Text,FontStyle.Bold);
                tiny=FacilityConsole.TextStyle(font,13,FacilityConsole.Muted,FontStyle.Bold);
                title=FacilityConsole.TextStyle(font,28,FacilityConsole.Text,FontStyle.Bold);
                key=FacilityConsole.TextStyle(font,14,FacilityConsole.Cyan,FontStyle.Bold,TextAnchor.MiddleCenter);
                badge=FacilityConsole.TextStyle(font,17,Color.white,FontStyle.Bold,TextAnchor.MiddleCenter);
            }
            if(departure<=0)
            {
                for(int i=0;i<2;i++)
                {
                    Vector3 screen=view.WorldToScreenPoint(balls[i].transform.position);
                    float size=Mathf.Clamp(Screen.height*.029f,14,40);
                    badge.fontSize=Mathf.RoundToInt(size);
                    var r=new Rect(screen.x-size,Screen.height-screen.y-size,size*2,size*2);
                    string pole=north[i]?"N":"S";
                    GUI.color=new Color(0,0,0,.78f);
                    GUI.Label(new Rect(r.x+1,r.y+2,r.width,r.height),pole,badge);
                    GUI.color=Color.white;
                    GUI.Label(r,pole,badge);
                    if(age<helpUntil || Input.GetKey(KeyCode.H))
                    {
                        float width=size*1.15f;
                        var idBox=new Rect(screen.x-width*.5f,r.y-size*1.43f,width,width);
                        FacilityConsole.Panel(idBox,true);
                        key.fontSize=Mathf.RoundToInt(size*.66f);
                        GUI.Label(idBox,i==0?"A":"B",key);
                        key.fontSize=14;
                    }
                }
            }
            Matrix4x4 old=LevelNavigation.BeginScaledGUI();
            if(departure<=0)
            {
                FacilityConsole.Panel(new Rect(21,19,179,49));
                FacilityConsole.Light(37,41,FacilityConsole.Cyan);
                GUI.Label(new Rect(53,20,135,47),leg==Leg.Station?L("01    末班车","01    Last train"):leg==Leg.Depot?DepotName():L("01    横移车间","01    Transfer"),label);
                FacilityConsole.Panel(new Rect(902,19,197,42));
                GUI.Label(new Rect(920,20,175,40),L("R  重试       Esc  选关","R  Retry      Esc  Menu"),tiny);
                if(leg==Leg.Depot) DepotCaption();
                if(Count>0)
                {
                    FacilityConsole.Panel(new Rect(801,68,298,37));
                    FacilityConsole.Light(816,84,FacilityConsole.Amber);
                    GUI.Label(new Rect(832,69,265,35),Inventory(font!=null),tiny);
                }
                if(age<helpUntil || Input.GetKey(KeyCode.H))
                {
                    for(int j=0;j<2;j++)
                    {
                        int i=swapped?1-j:j;
                        int x=j==0?21:739;
                        FacilityConsole.Panel(new Rect(x,563,360,46));
                        FacilityConsole.Light(x+16,583,north[i]?FacilityConsole.Red:FacilityConsole.Cyan);
                        GUI.Label(new Rect(x+32,563,324,46),(i==0?"A    ":"B    ")+(j==0?
                            L("WASD 移动     Q 切极     空格 跳跃","WASD   Q flip   Space jump"):
                            L("方向键 移动    右 Shift 切极    右 Ctrl 跳跃","Arrows    RShift flip    RCtrl jump")),tiny);
                    }
                    FacilityConsole.Panel(new Rect(413,563,294,46));
                    GUI.Label(new Rect(413,563,294,46),L("Tab  交换控制       H  查看键位","Tab   Swap       H   Controls"),key);
                }
            }
            else if(Cleared)
            {
                GUI.matrix *= Matrix4x4.Translate(Vector3.down*346);
                FacilityConsole.Panel(new Rect(37,383,376,209));
                FacilityConsole.Trace(55,385,187,FacilityConsole.Cyan);
                GUI.Label(new Rect(59,399,297,31),L("第一关    /    01 已完成     Esc 返回","01 / 04    COMPLETE    Esc Menu"),tiny);
                GUI.Label(new Rect(57,431,324,54),L("末班车","Last train"),title);
                GUI.Label(new Rect(59,481,320,29),Inventory(font!=null),tiny);
                if(FacilityConsole.Action(new Rect(57,527,182,46),L("断层滑行","Next"),"Enter",label,key,true))
                    LevelNavigation.ContinueFromTrain();
                if(FacilityConsole.Action(new Rect(251,527,141,46),L("重玩","Retry"),"R",label,key,false))
                    Restart();
            }
            GUI.matrix=old;
            float shade=leg==Leg.Station ? Ease(2.77f,3.4f,departure) : 1-Ease(0,.61f,age-entry);
            if(leg==Leg.Reunion) shade=Ease(5.32f,5.97f,departure);
            if(leg==Leg.Depot) shade=Mathf.Max(shade,Ease(.73f,1.21f,change));
            if(shade>0)
            {
                GUI.color=new Color(.021f,.045f,.079f,shade);
                GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
                GUI.color=Color.white;
            }
        }
    }
}
