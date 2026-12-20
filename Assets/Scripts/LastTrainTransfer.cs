using UnityEngine;

namespace PolarityFacility
{
    public sealed partial class LastTrain
    {
        enum Leg { Station, Outbound, NorthDock, Empty, Pickup, Inbound, Reunion, Depot }
        Leg leg;
        [SerializeField] Transform originDeck, workshop, carriageFrame, fixedPole, shoe, pawl, buffer,
            cabinet, token, inlay, releasePedal, feeler, flywheel;
        [SerializeField] Transform[] bridges, fenders, shutters, flux;
        [SerializeField] BoxCollider[] closures;
        [SerializeField] Renderer[] railLamps, dockLamps, exitLamps;
        [SerializeField] Renderer shoeFace, releaseRing;
        [SerializeField] TextMesh shoeLetter;
        float axle, velocity, balance, drawer, tickle, entry, retryTime, tokenTime, strain, emptyLift;
        int pioneer, rider = -1;
        bool ratcheted, unlocked, retryArmed, spring;
        public static readonly Vector3 ReleasePad = new(1.87f,0,-3.92f);
        public static readonly Vector3 CabinetMouth = new(4.64f,.42f,3.64f);
        public static readonly Vector3 Register = new(8.98f,.63f,3.37f);
        static string PlateKey => ProofIndex >= 0 ? "LastTrain.Test.Plate" : "LastTrain.Plate.1";
        static string ClearKey => ProofIndex >= 0 ? "LastTrain.Test.Completed" : "LastTrain.Completed.1";
        public static bool HasPlate => PlayerPrefs.GetInt(PlateKey,0)==1;
        public static bool Completed => PlayerPrefs.GetInt(ClearKey,0)==1;
        public static int Count => (Collected?1:0)+(HasPlate?1:0)+(Stamped?1:0);
        internal static bool startInWorkshop;
        public static string Inventory(bool cn) => (cn?"藏品  ":"Items  ")+Count+" / 3"
            +(Collected?(cn?"    半张车票":"   Ticket"):"")+(HasPlate?(cn?"    旧座牌":"   Badge"):"")+(Stamped?(cn?"    邮戳":"   Seal"):"");

        internal static void ResetCollectibles()
        {
            PlayerPrefs.DeleteKey(TicketKey);
            PlayerPrefs.DeleteKey(PlateKey);
            PlayerPrefs.DeleteKey(SealKey);
            PlayerPrefs.Save();
        }

        static void ClearTestSaves()
        {
            if (ProofIndex < 0) return;
            PlayerPrefs.DeleteKey(TicketKey);
            PlayerPrefs.DeleteKey(PlateKey);
            PlayerPrefs.DeleteKey(ClearKey);
            PlayerPrefs.DeleteKey(DepotKey);
            PlayerPrefs.DeleteKey(SealKey);
        }

        Vector3 Berth(int s) => new(axle,0,s==0?SeatX:-SeatX);
        int South => 1-pioneer;
        bool Home => leg==Leg.Outbound && axle==0;
        bool NorthOpen => leg==Leg.NorthDock || leg==Leg.Reunion;
        bool Vacant => leg==Leg.Empty || leg==Leg.Pickup;
        bool Door(int i) => departure==0 && (i==0 ? Home : i==1 ? leg==Leg.Pickup : NorthOpen);

        void EnterWorkshop()
        {
            car.SetParent(transform,true);
            car.SetPositionAndRotation(Vector3.zero,Quaternion.Euler(0,90,0));
            stamp.parent.SetParent(workshop,true);
            stamp.parent.position=Register;
            originDeck.gameObject.SetActive(false);
            workshop.gameObject.SetActive(true);
            leg=Leg.Outbound;
            if(seats[0]<0) { seats[0]=0; seats[1]=1; }
            ResetTransfer(true);
        }

        void ResetTransfer(bool entering=false)
        {
            leg=leg switch
            {
                Leg.NorthDock or Leg.Outbound => Leg.Outbound,
                Leg.Reunion => Leg.Reunion,
                _ => Leg.Empty
            };
            axle=leg==Leg.Outbound?0:6;
            ratcheted=leg!=Leg.Outbound;
            spring=retryArmed=false;
            latched=false;
            rider=-1;
            velocity=boarding=balance=departure=tickle=strain=emptyLift=0;
            drawer=unlocked?1:0;
            entry=age;
            helpUntil=age+5;
            int first=entering?seats[0]:0;
            for(int i=0;i<2;i++)
            {
                Rigidbody b=balls[i];
                b.transform.SetParent(null,true);
                b.isKinematic=false;
                b.interpolation=RigidbodyInterpolation.Interpolate;
                b.linearVelocity=b.angularVelocity=drive[i]=Vector3.zero;
                jump[i]=flip[i]=ground[i]=false;
                if(!entering) north[i]=leg==Leg.Outbound?i==0:i==pioneer;
                cores[i].sharedMaterial=north[i]?red:blue;
                Vector3 start=leg==Leg.Outbound ? Berth(i==first?0:1) :
                    i==pioneer ? new Vector3(6,0,3.14f) :
                    leg==Leg.Empty ? new Vector3(2.1f,0,-2.65f) : Berth(1);
                b.transform.position=start+Vector3.up*.5f;
                b.position=b.transform.position;
                trails[i].emitting=false;
                trails[i].Clear();
                seats[i]=-1;
            }
            SyncStops();
            Physics.SyncTransforms();
            Sound(6);
        }

        void SyncStops()
        {
            carriageFrame.position=Vector3.right*axle;
            for(int i=0;i<3;i++) closures[i].enabled=!Door(i);
            closures[3].enabled=!Door(0) && !Door(1);
            closures[4].enabled=!Door(2);
        }

        // Measure to the near pole face. The two coils on an empty car share one fixed N winding.
        float Coil(int i,bool empty)
        {
            Vector3 p=balls[i].position;
            float dx=p.x-axle, gap=Mathf.Max(1.8f,Mathf.Abs(p.z)-SeatX);
            float r=Mathf.Sqrt(dx*dx+gap*gap+Mathf.Pow(p.y-.48f,2));
            float strength=empty ? 16*Mathf.Max(0,1-r/3.4f) : 54/(r*r+.55f);
            return (north[i]==(empty || north[rider])?-1:1)*strength*dx/r;
        }

        void SteerTransfer(int i)
        {
            Rigidbody body=balls[i];
            Vector3 p=body.position, planar=MagnetRules.Planar(body.linearVelocity);
            Vector3 pair=MagnetRules.Planar(balls[1-i].position-p);
            bool coast=drive[i]==Vector3.zero;
            Vector3 input=MagnetRules.LimitOutwardDrive(drive[i],pair.normalized,pair.magnitude);
            Vector3 force=input*(ground[i]?21:5)-planar*(!ground[i]?.22f:coast?10:5.1f);
            if(Mathf.Abs(p.z)>2.4f)
                force+=pair.normalized*MagnetRules.TetherForce(pair.magnitude,Vector3.Dot(balls[1-i].linearVelocity-body.linearVelocity,pair.normalized));
            if(coast && ground[i])
            {
                Vector3 target=Mathf.Abs(p.z)<1.63f ? Berth(p.z>=0?0:1)
                    : p.z>0 ? new Vector3(6.9f,0,2.65f)
                    : p.z < -3.27f ? ReleasePad
                    : new Vector3(p.x>3.42f?3.8f:2.1f,0,-2.65f);
                Vector3 offset=MagnetRules.Planar(target-p);
                if(offset.magnitude<(Mathf.Abs(p.z)<1.63f?.84f:.52f))
                    force=70*offset-15*planar;
                else if(planar.sqrMagnitude<.035f && force.sqrMagnitude<1) force=-24*planar;
            }
            body.AddForce(force,ForceMode.Acceleration);
            if(planar.magnitude>MagnetRules.SpeedLimit)
                body.linearVelocity=planar.normalized*MagnetRules.SpeedLimit+Vector3.up*body.linearVelocity.y;
        }

        void TransferStep(float dt)
        {
            rider=-1;
            for(int s=0;s<2;s++)
            {
                SteerTransfer(s);
                int who=Resting(0,Berth(s),.65f)?0:Resting(1,Berth(s),.65f)?1:-1;
                if(who>=0 && seats[s]!=who) Sound(s);
                seats[s]=who;
                if(who>=0) rider=who;
            }
            bool both=seats[0]>=0 && seats[1]>=0 && seats[0]!=seats[1];
            if(both) rider=-1;
            if(unlocked && !HasPlate && drawer>.76f)
                for(int i=0;i<2;i++)
                    if(Vector3.Distance(balls[i].position,CabinetMouth)<.79f)
                    {
                        PlayerPrefs.SetInt(PlateKey,1);
                        PlayerPrefs.Save();
                        tokenTime=age;
                        Sound(7);
                        break;
                    }

            if(leg==Leg.Reunion)
            {
                boarding=both?boarding+dt:0;
                if(boarding>=.35f)
                {
                    PlayerPrefs.SetInt(ClearKey,1);
                    PlayerPrefs.Save();
                    LeaveDock(dt);
                }
                return;
            }
            if(leg==Leg.NorthDock)
            {
                if(balls[pioneer].position.z<2.55f) return;
                leg=Leg.Empty;
                retryTime=age;
                Sound(2);
            }
            if(leg==Leg.Pickup)
            {
                bool down=Resting(South,ReleasePad,.57f);
                if(!down) retryArmed=true;
                if(retryArmed && down)
                {
                    leg=Leg.Empty;
                    spring=true;
                    velocity=1.95f;
                    Sound(3);
                }
                else if(rider==South)
                {
                    leg=Leg.Inbound;
                    Sound(6);
                }
                else return;
            }
            bool empty=leg==Leg.Empty;
            if(!empty && (rider<0 || (Home && balls[1-rider].position.z> -2.55f)))
            {
                velocity=0;
                SyncStops();
                if(Home && both && age-entry>1.5f && age-strain>3.6f) { strain=age; Sound(8); }
                return;
            }
            float force=empty ? Coil(0,true)+Coil(1,true) : Coil(1-rider,false);
            if(Home && Mathf.Abs(balls[1-rider].position.x)<.22f) force=0;
            float previous=axle;
            velocity=Mathf.Clamp(velocity+(force-3*velocity)*dt,-2,2);
            float lower=ratcheted?3:0;
            axle=Mathf.Clamp(axle+velocity*dt,lower,6);
            if(axle==lower || axle==6) velocity=0;
            if(axle>=3 && !ratcheted) { ratcheted=true; Sound(2); }
            if(axle>3.24f) spring=false;

            if((previous-4.5f)*(axle-4.5f)<=0 && previous!=axle && age-tickle>.7f)
            {
                tickle=age;
                Sound(8);
            }
            if(empty)
            {
                balance=Mathf.Abs(axle-4.5f)<.35f && Mathf.Abs(velocity)<.3f ? balance+dt:0;
                if(!unlocked && balance>=.6f) { unlocked=true; Sound(7); }
                if(axle<=3.2f && (!spring || velocity<=0))
                {
                    velocity=Mathf.MoveTowards(velocity,0,10*dt);
                    if(Mathf.Abs(velocity)<.5f)
                    {
                        axle=3;
                        velocity=0;
                        leg=Leg.Pickup;
                        retryArmed=false;
                        Sound(6);
                    }
                }
            }
            else
            {
                if(axle>=5.8f)
                {
                    velocity=Mathf.MoveTowards(velocity,0,10*dt);
                    if(Mathf.Abs(velocity)<.5f)
                    {
                        axle=6;
                        velocity=0;
                        if(leg==Leg.Outbound) { pioneer=rider; leg=Leg.NorthDock; }
                        else leg=Leg.Reunion;
                        Sound(6);
                    }
                }
                if(previous!=axle) balls[rider].position+=Vector3.right*(axle-previous);
            }
            SyncStops();
        }
    }
}
