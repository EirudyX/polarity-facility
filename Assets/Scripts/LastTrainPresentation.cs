using UnityEngine;
using static PolarityFacility.TransitInk;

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
        TransitInk overlay;
        int leftBall;
        readonly Vector2[] screenBall=new Vector2[2];
        void Telemetry()
        {
            // Convert screen points into the same letterboxed space as the reticle.
            float scale=Mathf.Min(Screen.width/1120f,Screen.height/630f);
            for(int i=0;i<2;i++)
            {
                Vector3 p=view.WorldToScreenPoint(balls[i].transform.position);
                screenBall[i]=new Vector2(560+(p.x-Screen.width*.5f)/scale,315-(p.y-Screen.height*.5f)/scale);
            }
            if(screenBall[leftBall].x>screenBall[1-leftBall].x+18)leftBall=1-leftBall;
            for(int i=0;i<2;i++)
            {
                var p=screenBall[i];
                int d=leftBall==i?-1:1;
                bool edge=p.x+d*174<12 || p.x+d*174>1108;
                if(edge)d=-d;
                int dy=p.y<175 || (edge && p.y<450)?1:-1;
                float x=p.x+17*d,y=p.y+12*dy;
                float u=x+36*d,v=y+36*dy;
                float w=u+109*d;
                Color hue=north[i]?new Color32(255,101,88,255):Ice;
                var under=new Color32(2,10,19,224);
                float l=d<0?w:u;
                Disc(x,y,5,under);Ring(x,y,6,Snow);Disc(x,y,2,hue);
                Line(x+3*d,y+3*dy,u,v,under,2.6f);
                Line(x+3*d,y+3*dy,u,v,Snow,.94f);
                Line(u,v,w,v,under,2.4f);
                Line(u,v,w,v,Snow,1.1f);
                Box(l,v-22,109,21,under);
                Box(l,v-22,24,21,hue);
                overlay.Type(i==0?"A":"B",l,v-22,24,21,15,Night,1);
                overlay.Type(north[i]?"N   北 极":"S   南 极",l+25,v-22,84,21,13,Snow,1);
                Hatches(d<0?l:l+84,v+3,5,hue,5,5);
                // This graduated readout follows speed, rather than simulating a health bar.
                int speed=Mathf.Clamp(Mathf.RoundToInt(balls[i].linearVelocity.magnitude*2),0,12);
                for(int k=0;k<12;k++)
                    Box(d<0?l+98-6*k:l+8+6*k,v+3,4,4,k<speed?hue:new Color(0,0,0,.49f));
            }
        }

        void DrawFlightNotes()
        {
            bool help=age<helpUntil || Input.GetKey(KeyCode.H);
            var fog=new Color32(2,12,25,242);
            string section=leg==Leg.Station?"末班车":leg==Leg.Depot?DepotName():"横移车间";
            string task=leg==Leg.Depot?Caption():leg==Leg.Station?
                (Docked?"两球分别停到车厢的两个圆环内":powered?"电源接通，等待列车靠站":released?"保持压盘，让同伴把滑块送往右侧":"一球踩住踏板，另一球靠近滑块"):
                leg==Leg.Reunion?"两球在北侧会合":Vacant?"接回另一颗球":"配合横移车，把两球送到北侧";
            Shade(new Rect(0,-33,420,145),fog);
            overlay.Type("01",27,12,84,59,44,Snow,0,true,true);
            overlay.Type("L A S T   T R A I N",92,19,190,16,10,Ice,0,true,true);
            overlay.Type(section,91,33,195,31,21,Snow,0,true,true);
            Line(29,68,208,68,Snow);Line(208,68,224,84,Snow);
            Ring(226,86,5,Snow);Disc(226,86,2,Ice);
            Hatches(29,72,9,Ice,5,6);
            // Keeping the instruction separate leaves the upper track visible.
            float tw=Mathf.Clamp(task.Length*16+40,244,682);
            float start=560-tw*.5f;
            Box(start,23,tw,32,fog);
            Hatches(start-8,23,3,Ice,4,11);
            Line(start,57,start+tw-22,57,Snow);
            Line(start+tw-22,57,start+tw,35,Snow);
            overlay.Type(task,start+6,23,tw-12,32,14,Snow,1);
            if(leg==Leg.Depot && room==4 && !aligned)
                overlay.Type("退格  撤一步     F  提示一步",327,62,466,29,14,Snow,1,true,true);
            Shade(new Rect(848,-29,272,140),fog,true);
            Dial(1054,51,43,Snow,age*5);
            Disc(1054,51,23,fog);
            overlay.Type(Count+"/3",1029,31,50,40,15,Snow,1);
            overlay.Type("藏 品",919,19,88,24,14,Snow,2,true,true);
            for(int n=0;n<3;n++)Hatches(946+n*22,49,4,n<Count?Paper:new Color32(100,122,143,255),4,9);
            if(Input.GetKey(KeyCode.H))overlay.Type(Inventory(font!=null),780,92,310,23,13,Snow,2,true,true);
            if(help)
            {
                for(int j=0;j<2;j++)
                {
                    int i=swapped?1-j:j;
                    Color hue=north[i]?Fire:Ice;
                    float x=j==0?36:756;
                    Shade(new Rect(j==0?0:638,515,482,151),fog,j==1);
                    Dial(x+29,574,36,hue,age*12);
                    Disc(x+29,574,20,fog);
                    overlay.Type(i==0?"A":"B",x+8,554,42,40,21,Snow,1);
                    overlay.Type(j==0?"W A S D    移动":"方向键    移动",x+74,539,258,35,17,Snow,0,true,true);
                    Line(x+63,575,x+274,575,Snow);Line(x+274,575,x+287,562,Snow);
                    Disc(x+288,561,3,hue);
                    overlay.Type(j==0?"Q   切极       空格   跳跃":"右 Shift   切极       右 Ctrl   跳跃",x+74,578,264,25,14,Snow,0,true,true);
                }
            }
            overlay.Type("H   键位      Tab   交换      R   重试      Esc   选关",335,580,450,32,13,Snow,1,true,true);
        }

        void OnGUI()
        {
            overlay??=new TransitInk(font);
            Matrix4x4 old=LevelNavigation.BeginScaledGUI();
            if(departure<=0)
            {
                DrawFlightNotes();
                Telemetry();
            }
            else if(Cleared)
            {
                Shade(new Rect(0,0,600,630),new Color(0,.02f,.06f,.98f));
                overlay.Type("01    /    A R R I V A L",55,157,348,36,16,Ice);
                overlay.Type("末班车到站",52,202,480,78,44,Snow);
                overlay.Type(Inventory(font!=null),55,298,458,29,16,Snow);
                Line(55,353,377,353,Ice);Hatches(56,358,8,Ice);
                overlay.Type("Enter   进入断层滑行",55,393,390,51,24,Paper);
                overlay.Type("R   重玩",55,460,141,42,16,Snow);
                overlay.Type("Esc   选关",200,460,160,42,16,Snow);
                if(GUI.Button(new Rect(55,393,390,51),GUIContent.none,GUIStyle.none))LevelNavigation.ContinueFromTrain();
                if(GUI.Button(new Rect(55,460,141,42),GUIContent.none,GUIStyle.none))Restart();
                if(GUI.Button(new Rect(200,460,160,42),GUIContent.none,GUIStyle.none))LevelNavigation.ReturnToLevels();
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
