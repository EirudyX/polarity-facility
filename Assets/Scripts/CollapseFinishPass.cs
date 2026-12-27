using System.Collections.Generic;
using UnityEngine;
using static PolarityFacility.CollapseCourse;

namespace PolarityFacility
{
    internal sealed partial class CollapseCourse
    {
        // Preserve the original contact phase while giving the actuator real dwell time.
        internal static float Stroke(float time, float phase = 0)
        {
            float raw = .5f + .5f * Mathf.Sin(time * 2.1f + phase);
            const float threshold = (2 - PistonReach - Radius) / 2.22f;
            float d = raw - threshold;
            float t = Mathf.Clamp01(Mathf.Abs(d) / .21f);
            float ease = 1 - (1 - t) * (1 - t);
            return threshold + (d < 0 ? -threshold : 1 - threshold) * ease;
        }

        private void SweepHead(ref Hit best, Vector2 a, Vector2 b, float x, bool upper,
            float phase, int id, float dt)
        {
            if (Mathf.Min(a.x,b.x)>x+Radius+PistonHalfWidth ||
                Mathf.Max(a.x,b.x)<x-Radius-PistonHalfWidth) return;
            float y = upper ? Ceiling-.39f : .39f;
            float enter=0, exit=1, width=Radius+PistonHalfWidth, height=Radius+.39f;
            float z0=Mathf.Lerp(2,-.22f,Stroke(Time-dt,phase));
            float z1=Mathf.Lerp(2,-.22f,Stroke(Time,phase));
            if (!Clip(a.x,b.x-a.x,x-width,x+width,ref enter,ref exit) ||
                !Clip(a.y,b.y-a.y,y-height,y+height,ref enter,ref exit) ||
                !Clip(z0,z1-z0,-PistonReach-Radius,PistonReach+Radius,ref enter,ref exit)) return;
            if (best.Cause==Cause.None || enter<best.Fraction) best=new Hit(Cause.Ram,id,enter);
        }
    }

    public sealed partial class CollapseRun
    {
        private readonly List<(Transform group,float at)> fixtures=new List<(Transform,float)>();
        private readonly Transform[] dust=new Transform[60];
        private readonly Transform[,] gateContacts=new Transform[2,2];
        private readonly float[] gainedAt={-10,-10};
        private readonly int[] deltaScore=new int[2];
        private readonly Dictionary<(Color,int),Material> effects=new Dictionary<(Color,int),Material>();
        private Shader energy;
        private readonly Transform[] trails=new Transform[2], auras=new Transform[2], pulseRings=new Transform[2];
        private readonly Transform[] flash=new Transform[4];
        private readonly Transform[] signVertical=new Transform[2];
        private readonly Transform[] ionRings=new Transform[ParticleCount];

        private Material EnergyTone(Color color,int mode)
        {
            if(effects.TryGetValue((color,mode),out Material result))return result;
            if(!energy)energy=Resources.Load<Shader>("CollapseEnergy");
            if(!energy)return Tone(color,Surface.Glow);
            result=new Material(energy){color=color};
            result.SetFloat("_Kind",mode);
            effects.Add((color,mode),result);
            return result;
        }

        private Transform LightCard(Transform parent,Vector3 position,float width,float height,Color tint,int mode=0)
        {
            var t=Shape(PrimitiveType.Quad,"Energy lens",parent,position,
                new Vector3(width,height,1),tint,Surface.Glow);
            t.GetComponent<Renderer>().sharedMaterial=EnergyTone(tint,mode);
            return t;
        }

        private readonly Transform[,] feedbackBits=new Transform[2,18];
        private readonly float[] feedbackTime={-10,-10};
        private readonly int[] feedbackKind=new int[2];
        private readonly bool[] hadShield=new bool[2];
        private readonly Vector3[] feedbackOrigin=new Vector3[2];
        private readonly Transform[] plumes=new Transform[14];

        private void DrawRaceFeedback(int player,bool run,int gain)
        {
            Ball b=course.Balls[player];
            bool broken=run && hadShield[player] && !b.Shield;
            bool created=run && !hadShield[player] && b.Shield;
            hadShield[player]=run && b.Shield;
            if(!run || course.Time<feedbackTime[player])feedbackTime[player]=-10;
            if(run && (broken || created || gain>0)){
                feedbackKind[player]=broken?3:created?2:b.NearPass && gain==80?1:0;
                feedbackTime[player]=course.Time;
                feedbackOrigin[player]=b.Center;
                if(!quiet && broken)mechanismAudio.PlayOneShot(actuatorSound,.44f);
                if(!quiet && created)mechanismAudio.PlayOneShot(receiverSound,.36f);
            }
            int kind=feedbackKind[player];
            float t=(course.Time-feedbackTime[player])/(kind==3?.48f:.34f);
            bool show=run && t>=0 && t<1 && !reducedShake;
            for(int k=0;k<18;k++){
                var piece=feedbackBits[player,k];
                if(!show){if(piece && piece.gameObject.activeSelf)piece.gameObject.SetActive(false);continue;}
                if(!piece){
                    piece=feedbackBits[player,k]=Shape(PrimitiveType.Cube,"Induction sparks",platforms,Vector3.zero,Vector3.one,Mint,Surface.Glow);
                    piece.gameObject.layer=28+player;
                }
                piece.gameObject.SetActive(true);
                float a=k*Mathf.PI/9+(kind==3?-t:t)*1.5f;
                float r=kind==3?.61f+t*(.8f+k%3*.3f):kind==2?.58f+.85f*(1-t):.26f+(1-t)*.85f;
                Vector3 offset=new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r,-.6f);
                if(kind==1)offset=new Vector3(-.4f-(t+k/20f)*1.3f,(k%3-1)*.18f,-.45f);
                if(kind==3)offset.y-=t*t;
                piece.localPosition=(kind==3?feedbackOrigin[player]:b.Center)+offset;
                piece.localRotation=Quaternion.Euler(0,0,kind==1?0:90+a*Mathf.Rad2Deg);
                piece.localScale=new Vector3(kind==1?.45f:kind==3?.21f:.12f,.042f,.035f)*(1-t);
                piece.GetComponent<Renderer>().sharedMaterial=Tone(kind>=2?Mint:kind==1?Ceramic:PoleColor(b.Charge),Surface.Glow);
            }
        }

        private void DrawRadiance(bool run)
        {
            for(int i=0;i<2;i++)
            {
                Ball b=course.Balls[i];
                if(!auras[i])
                {
                    auras[i]=LightCard(bodies[i],Vector3.forward*.06f,2.9f,2.9f,Ice);
                    trails[i]=LightCard(bodies[i],Vector3.zero,2,1,Ice,2);
                    pulseRings[i]=LightCard(platforms,Vector3.zero,1,1,Ice,1);
                    var mark=Child("Polarity inlay",bodies[i]);
                    mark.localRotation=Quaternion.Euler(0,0,Tilt);
                    mark.localPosition=new Vector3(0,.06f,-.46f);
                    Tile("Horizontal",mark,0,0,0,.31f,.072f,Color.white,.024f,Surface.Glow);
                    signVertical[i]=Tile("Vertical",mark,0,0,0,.072f,.31f,Color.white,.024f,Surface.Glow);
                }
                signVertical[i].gameObject.SetActive(b.VisibleCharge>0);
                signVertical[i].parent.gameObject.SetActive(run && b.ReformDelay<.09f);
                Color tint=PoleColor(b.VisibleCharge);
                auras[i].GetComponent<Renderer>().sharedMaterial=EnergyTone(tint,0);
                auras[i].localScale=Vector3.one*(2.65f+b.Power*.9f);
                var trail=trails[i];
                trail.gameObject.SetActive(run && b.Velocity.x>2 && b.ReformDelay<=0 && !reducedShake);
                float length=Mathf.Clamp(b.Velocity.magnitude*.32f,1,3.25f);
                trail.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(b.Velocity.y,b.Velocity.x)*Mathf.Rad2Deg);
                trail.localPosition=trail.localRotation*Vector3.left*(length*.5f+.12f)+Vector3.forward*.11f;
                trail.localScale=new Vector3(length,.84f,1);
                trail.GetComponent<Renderer>().sharedMaterial=EnergyTone(tint,2);
                float age=course.Time-gainedAt[i];
                bool forming=b.ReformDelay>0;
                float u=forming?b.ReformDelay/.32f:age/.24f;
                var ring=pulseRings[i];
                ring.gameObject.SetActive(run && b.InPlay && u>=0 && u<1 && !reducedShake);
                ring.localPosition=b.Center-Vector3.forward*.43f;
                ring.localScale=Vector3.one*(1.4f+1.65f*u);
                ring.GetComponent<Renderer>().sharedMaterial=EnergyTone(forming?Mint:tint,1);
            }
            for(int j=0;j<flash.Length;j++)
            {
                if(!flash[j])flash[j]=LightCard(platforms,Vector3.zero,1,1,Amber);
                float x=course.Front+.4f*j;
                bool upper=false, on=false;
                foreach(var rail in Rails)if(rail.Contains(x)){on=true;upper=rail.Normal<0;break;}
                var f=flash[j];
                f.gameObject.SetActive(run && x>0 && x<GapStart-28 && on && !reducedShake);
                f.localPosition=new Vector3(x,(upper?Ceiling+.38f:-.38f),-2.05f);
                f.localScale=Vector3.one*((2.7f+.37f*Mathf.Sin(course.Time*9))*(1-j*.19f));
            }
        }

        private float previousFront=-100, previousClock=-1;

        private Transform Mount(Transform parent,float at)
        {
            Transform group=Child("Breakaway hardware",parent);
            fixtures.Add((group,at));
            return group;
        }

        private void DrawFractureFront(bool run)
        {
            float front=run?course.Front:-100;
            for(int i=fixtures.Count-1;i>=0;i--)
            {
                var (group,x)=fixtures[i];
                if (!group){fixtures.RemoveAt(i);continue;}
                bool keep=x>front;
                if(group.gameObject.activeSelf!=keep)group.gameObject.SetActive(keep);
            }
            if(dust[0]==null)
                for(int i=0;i<dust.Length;i++)
                    dust[i]=Shape(PrimitiveType.Cube,"Sheared metal",platforms,Vector3.zero,
                        Vector3.one,i%5==0?Shell:i%3==0?Ceramic:Amber,i%5==0?Surface.Plate:Surface.Glow);
            bool visible=run && front>0 && front<GapStart-28 && !course.Finished;
            float deck=0, near=100;
            foreach(var rail in Rails)
            {
                float distance=Mathf.Abs(front-Mathf.Clamp(front,rail.Start,rail.End));
                if(distance<near){near=distance;deck=rail.Height;}
            }
            visible &= near<.8f;
            for(int n=0;n<plumes.Length;n++){
                if(!plumes[n])plumes[n]=LightCard(platforms,Vector3.zero,1,1,
                    n%3==0?new Color(.96f,.45f,.13f,.55f):new Color(.49f,.71f,.79f,.38f));
                var puff=plumes[n];
                puff.gameObject.SetActive(visible && !reducedShake);
                float age=Mathf.Repeat(course.Time*.96f+n*.618f,1);
                float sign=deck>1?1:-1;
                puff.localPosition=new Vector3(front-age*(1.7f+n%5*.4f),deck+sign*(.42f+age*(1+n%4*.32f)),-1.65f);
                puff.localScale=new Vector3(2.7f,1.6f,1)*Mathf.Sin(age*Mathf.PI);
                puff.localRotation=Quaternion.Euler(0,0,n*31+age*33);
            }
            for(int i=0;i<dust.Length;i++)
            {
                var part=dust[i];
                if(part.gameObject.activeSelf!=visible)part.gameObject.SetActive(visible);
                if(!visible)continue;
                float t=Mathf.Repeat(course.Time*1.45f+i*.618f,1);
                bool shard=i%5==0;
                float vx=1.4f+Mathf.Sin(i*13)*2.4f;
                float vy=Mathf.Cos(i*11)*3.8f;
                part.localPosition=new Vector3(front-.25f-t*vx,deck+(deck>1?.38f:-.38f)+vy*t-6*t*t,-1.9f+Mathf.Sin(i)*t);
                part.localRotation=Quaternion.Euler(i*7,t*145,i*37+t*(shard?220:60));
                part.localScale=(shard?new Vector3(.29f,.12f,.21f):new Vector3(.035f,.16f,.035f))*(1-t);
            }
            if(visible && !quiet && front>previousFront && front-previousFront<1 &&
                Mathf.FloorToInt(front/4)!=Mathf.FloorToInt(previousFront/4))
                mechanismAudio.PlayOneShot(actuatorSound,.10f);
            previousFront=front;
        }

        private void DrawDeckMotion(bool run)
        {
            float now=course.Time;
            bool reset=!run || now<previousClock;
            previousClock=now;
            for(int i=plates.Count-1;i>=0;i--)
            {
                var plate=plates[i];
                Transform root=plate.root;
                if(!root){plates.RemoveAt(i);continue;}
                float d=run?course.Front-plate.end:-100;
                if(reset || d<0)plate.start=-1;
                if(d>=0 && plate.start<0)plate.start=now-Mathf.Min(2,d/5.2f);
                plates[i]=plate;
                float t=plate.start<0?0:now-plate.start;
                bool visible=t<1.35f;
                if(root.gameObject.activeSelf!=visible)root.gameObject.SetActive(visible);
                if(!visible)continue;
                float strain=Mathf.InverseLerp(-1.7f,0,d);
                if(strain==0 && root.localPosition==Vector3.zero)continue;
                Vector3 pivot=new Vector3(plate.end,plate.y,0);
                float release=Mathf.Max(0,t-.13f);
                float twist=Mathf.Sin(plate.end*8.15f);
                root.localRotation=Quaternion.Euler(release*twist*43,release*(39+twist*21),2*strain+Mathf.Min(162,t*(168+twist*32)));
                root.localPosition=pivot-root.localRotation*pivot+
                    Quaternion.Euler(0,0,Tilt)*new Vector3(-release*.78f,-15*release*release,0);
            }
        }

        private void GateFrame(Transform root,int index,Color tint)
        {
            for(int s=-1;s<=1;s+=2)
            {
                float z=s*1.64f;
                Tile("Ceramic gate shoe",root,0,.14f,z,.86f,.34f,Shell,.46f);
                Tile("Gate upright",root,0,2.12f,z,.26f,4,Structural,.28f);
                for(int k=0;k<6;k++)
                {
                    Tile("Insulator",root,0,.52f+.61f*k,z,.36f,.46f,BluedSteel,.39f);
                    Tile("Electrode",root,0,.52f+.61f*k,z-.21f,.12f,.31f,tint,.05f,Surface.Glow);
                }
                if(index<2)
                    gateContacts[index,(s+1)/2]=Tile("Latch",root,s*.51f,3.87f,-1.85f,.83f,.12f,Gold,.1f,Surface.Glow);
            }
        }

        private void DrawMeter(int index,float left,float half)
        {
            Ball b=course.Balls[index];
            float step=Mathf.Min(10,(half-280)/12);
            if(step<4)return;
            float x=left+half-18-12*step;
            for(int j=0;j<12;j++)
                FacilityConsole.Fill(new Rect(x+j*step,49,step-2,8),b.Shield?Mint:j<b.Cells?Ice:Shell);
            float age=course.Time-gainedAt[index];
            if(age>=0 && age<.82f && deltaScore[index]!=0)
                GUI.Label(new Rect(x-12,76-age*10,120,24),deltaScore[index].ToString("+0;-0"),textStyle);
        }

        private string ArrivalHint(Ball b)
        {
            float x=b.Position.x, speed=Mathf.Max(3,b.Velocity.x);
            for(int j=-1;j<ExtraRams.Length;j++)
            {
                float at=j<0?PistonX:ExtraRams[j].X;
                float dist=at-x;
                if(dist<.3f || dist>Mathf.Min(12,speed*1.8f))continue;
                float arrival=course.Time+dist/speed;
                float phaseOffset=j<0?0:ExtraRams[j].Phase;
                bool risk=false;
                for(int sample=-1;sample<=1;sample++)
                    risk|=PistonIsExtended(Mathf.Lerp(2,-.22f,Stroke(arrival+sample*.84f/speed,phaseOffset)));
                return risk ? (j>=0 && ExtraRams[j].Upper?"推柱将挡路  ·  向下弹开":"推柱将挡路  ·  蓄力越过")
                            : "预计可通行  ·  保持速度";
            }
            foreach(var beam in ExtraBeams)
            {
                if(beam.X<x || beam.X-x>10 || beam.Height==1.07f || beam.Height==1.13f ||
                    (beam.X==BypassBeam && course.BypassOpen)) continue;
                return beam.Upper?"上轨危险  ·  蓄力向下弹开":"低束  ·  蓄力越过";
            }
            return null;
        }
    }
}
