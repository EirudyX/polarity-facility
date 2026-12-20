using UnityEngine;

namespace PolarityFacility
{
    public sealed partial class LastTrain
    {
        static string DepotKey=>ProofIndex>=0?"LastTrain.Test.Depot":"LastTrain.Depot.1";
        static string SealKey=>ProofIndex>=0?"LastTrain.Test.Seal":"LastTrain.Seal.1";
        public static int Access=>Completed?Mathf.Clamp(PlayerPrefs.GetInt(DepotKey,1),1,4):0;
        public static bool Stamped=>PlayerPrefs.GetInt(SealKey)==1;
        internal static int startRoom;
        public static readonly int[] Blocks={7,20,10,22,8,16,26};
        public static Vector3 Cell(int c)=>new((c%7-3)*1.51f,0,-.64f+c/7*1.36f);
        public static readonly Vector3[] Switches={
            new(-3.3f,0,-1.85f),new(-3.3f,0,1.85f),new(3.3f,0,-1.85f),new(3.3f,0,1.85f),
            new(-1.83f,0,-3.41f),new(1.83f,0,3.41f),new(4.6f,0,-3.41f),new(4.6f,0,3.41f),
            new(-2.7f,0,-2.42f),new(-.9f,0,-2.42f),new(.9f,0,-2.42f),new(2.7f,0,-2.42f),
            new(-4.7f,0,-2.42f),new(4.7f,0,-2.42f),
            new(-2.98f,0,-2.07f),new(2.98f,0,-2.07f),new(-.91f,0,-3.55f),new(.91f,0,-3.55f)};
        public static float Slot(int i)=>i==0?-1.67f:i==1?-.41f:i==2?.41f:1.67f;
        [SerializeField] Transform[] depots, weights, couriers, fins, envelopes, lanterns;
        [SerializeField] Transform span, mail, seal, piston, homeTrain;
        [SerializeField] Renderer[] switches, boxes, coils, pathLights, windows;
        [SerializeField] BoxCollider spanLock;
        [SerializeField] LineRenderer trace;
        readonly int[] standing={-1,-1}, location={0,6}, prior={0,6};
        readonly int[] keys={-1,-1};
        readonly Vector3[] history=new Vector3[150];
        int room, heavy, mask, hits;
        float change, lift, contactTime, dwell, reload, advance, solved, rejection, idleSince;
        bool flyingMail, aligned;
        Vector2 letter, tangent;
        int Here(int p)=>standing[0]==p?0:standing[1]==p?1:-1;
        int Begin=>room==1?0:room==2?4:room==3?14:8;
        int EndPad=>room==1?4:room==2?8:room==3?18:14;
        bool Delivered=>(mask&9)==9;

        void EnterDepot(int n)
        {
            leg=Leg.Depot;
            room=n;
            ResetPump();
            undo.Clear();
            suggestion=-1;
            if(n>Access) { PlayerPrefs.SetInt(DepotKey,n); PlayerPrefs.Save(); }
            car.SetParent(transform,true);
            car.gameObject.SetActive(false);
            workshop.gameObject.SetActive(false);
            originDeck.gameObject.SetActive(false);
            for(int i=0;i<3;i++) depots[i].gameObject.SetActive(i==2?n==4:i+1==n);
            incline.gameObject.SetActive(n==3);
            departure=change=contactTime=lift=dwell=advance=solved=0;
            entry=idleSince=age;
            helpUntil=age+4;
            heavy=-1;
            hits=mask=0;
            rejection=-10;
            aligned=flyingMail=false;
            reload=.55f;
            spanLock.enabled=true;
            trace.enabled=field.enabled=induction.enabled=false;
            for(int i=0;i<2;i++)
            {
                int sign=i*2-1;
                Vector3 p=n==1?new Vector3(-4.82f,0,sign*.87f):n==2?new Vector3(-4,0,sign*3.41f):n==3?new Vector3(sign*4.67f,0,-3.25f):new Vector3(sign*1.58f,0,-4);
                var b=balls[i];
                b.transform.SetParent(null,true);
                b.isKinematic=false;
                b.mass=1;
                b.interpolation=RigidbodyInterpolation.Interpolate;
                b.linearVelocity=b.angularVelocity=drive[i]=Vector3.zero;
                b.transform.position=p+Vector3.up*.49f;
                b.position=b.transform.position;
                north[i]=i==0;
                cores[i].sharedMaterial=north[i]?red:blue;
                ground[i]=jump[i]=flip[i]=false;
                standing[i]=keys[i]=-1;
                location[i]=prior[i]=i*6;
                trails[i].Clear();
            }
            Physics.SyncTransforms();
            Sound(6);
        }

        void DepotStep(float dt)
        {
            if(change>0)
            {
                change+=dt;
                if(change>1.21f) EnterDepot(room+1);
                return;
            }
            for(int i=0;i<2;i++)
            {
                var b=balls[i];
                Vector3 v=MagnetRules.Planar(b.linearVelocity);
                bool coast=drive[i]==Vector3.zero;
                Vector3 force=drive[i]*(ground[i]?21:5)-v*(!ground[i]?.22f:coast?10:5.1f);
                int pad=-1;
                for(int p=Begin;p<EndPad;p++)
                {
                    Vector3 offset=MagnetRules.Planar(Switches[p]-b.position);
                    if(offset.sqrMagnitude>.74f*.74f) continue;
                    if(coast && ground[i]) force=offset*78-v*16;
                    if(Resting(i,Switches[p],.59f)) pad=p;
                }
                if(heavy==i && !coast) force*=.61f;
                b.AddForce(force,ForceMode.Acceleration);
                if(standing[i]!=pad && pad>=0) Sound(i);
                standing[i]=pad;
            }
            if(room==1) Weigh(dt);
            if(room==2) Sort(dt);
            if(room==3) PumpStep(dt);
            if(room==4) Dispatch(dt);
        }

        void ContinueIf(bool active,float dt)
        {
            dwell=active?dwell+dt:0;
            if(dwell<.62f) return;
            Sound(7);
            if(room<4) change=dt;
            else
            {
                departure=dt;
                PlayerPrefs.SetInt(DepotKey,5);
                PlayerPrefs.Save();
                for(int i=0;i<2;i++) balls[i].isKinematic=true;
            }
        }

        void Weigh(float dt)
        {
            bool pair=standing[0]>=0 && standing[1]>=0 && standing[0]!=standing[1];
            contactTime=pair && north[0]!=north[1]?contactTime+dt:0;
            int next=north[0]?0:1;
            if(contactTime>.4f && heavy!=next)
            {
                heavy=next;
                balls[heavy].mass=5.4f;
                balls[1-heavy].mass=1;
                idleSince=age;
                Sound(2);
            }
            bool supported=heavy>=0 && standing[heavy]>=0;
            bool occupied=!spanLock.enabled && (Mathf.Abs(balls[0].position.x)<2.16f || Mathf.Abs(balls[1].position.x)<2.16f);
            lift=Mathf.MoveTowards(lift,supported||occupied?1:0,dt*1.47f);
            if(spanLock.enabled && lift>=.99f) Sound(6);
            spanLock.enabled=lift<.99f;
            ContinueIf(pair && standing[0]>=2 && standing[1]>=2,dt);
        }

        // A preloaded return spring ejects the next letter. Each field rotates its velocity,
        // preserving speed. Only the actual height at the sorting comb determines the slot.
        void Sort(float dt)
        {
            int left=Here(4),right=Here(5);
            if(!flyingMail)
            {
                if(left>=0 && right>=0)
                {
                    reload-=dt;
                    if(reload<=0)
                    {
                        letter=new Vector2(-3.8f,0);
                        tangent=Vector2.right;
                        flyingMail=true;
                        hits=0;
                        Sound(3);
                    }
                }
                else reload=.58f;
            }
            if(flyingMail)
            {
                float ds=dt*4.8f;
                int controller=letter.x<0?left:right;
                float angle=controller<0?0:(north[controller]?1:-1)*(letter.x<0?.046f:.09f)*ds;
                float c=Mathf.Cos(angle),s=Mathf.Sin(angle);
                tangent=new Vector2(c*tangent.x-s*tangent.y,s*tangent.x+c*tangent.y);
                letter+=tangent*ds;
                if(hits<history.Length) history[hits++]=Point(letter);
                if(letter.x>=3.8f)
                {
                    flyingMail=false;
                    reload=.85f;
                    int before=mask;
                    for(int i=0;i<4;i++)
                        if(Mathf.Abs(letter.y-Slot(i))<.32f) mask|=1<<i;
                    if(mask!=before) idleSince=age;
                    Sound(mask==before?8:6);
                    if(mask==15 && !Stamped)
                    {
                        PlayerPrefs.SetInt(SealKey,1);
                        PlayerPrefs.Save();
                        Sound(7);
                    }
                }
            }
            ContinueIf(Delivered && Here(6)>=0 && Here(7)>=0,dt);
        }

        static Vector3 Point(Vector2 p)=>new(p.x,.43f,p.y);
        static int Move(int pos,int delta)
        {
            int to=pos+delta;
            return to<0 || to>=28 || Mathf.Abs(to%7-pos%7)>1 || System.Array.IndexOf(Blocks,to)>=0?pos:to;
        }

        void Dispatch(float dt)
        {
            advance=Mathf.Max(0,advance-dt);
            if(!aligned)
            {
                for(int i=0;i<2;i++)
                {
                    int k=standing[i];
                    if(k<8 || k>11)
                    {
                        // A bump can break the rest test for a frame. Only a real departure re-arms a button.
                        if(keys[i]>=0 && (balls[i].position.y>.65f ||
                            MagnetRules.Distance(balls[i].position,Switches[keys[i]>=18?keys[i]-10:keys[i]])>.81f))
                            keys[i]=-1;
                        continue;
                    }
                    int key=k+(north[i]?0:10);
                    if(keys[i]==key || advance>0) continue;
                    keys[i]=key;
                    int direction=north[i]?k-8:11-k;
                    int brake=Here(12)>=0?1:Here(13)>=0?2:0;
                    int next=Shunt(Board,direction+brake*4);
                    if(next==Board) { rejection=age; Sound(8); continue; }
                    undo.Push(Board);
                    SetBoard(next);
                }
            }
            if(aligned) solved+=dt;
            ContinueIf(solved>.8f && Here(12)>=0 && Here(13)>=0,dt);
        }

        void Epilogue(float before)
        {
            if(before<1.4f && departure>=1.4f) Sound(9);
            if(before<3.4f && departure>=3.4f) Sound(6);
            if(before<5.1f && departure>=5.1f) Sound(7);
        }
    }
}
