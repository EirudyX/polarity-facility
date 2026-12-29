using UnityEngine;

namespace PolarityFacility
{
    public sealed partial class LastTrain
    {
        [SerializeField] TextMesh[] padText;
        [SerializeField] Transform incline, gondola;
        [SerializeField] Transform[] sacks, deliveredMail, plungers;
        [SerializeField] Renderer[] meter, terminals, drivers;
        [SerializeField] Renderer poleLamp;
        int sent;
        float slide, rate;
        readonly float[] strike={-100,-100};
        public static Vector3 Bowl(float x)=>new(x,.107f*x*x,1.34f);

        void ResetPump()
        {
            sent=0;
            slide=rate=0;
            strike[0]=strike[1]=-100;
        }

        void PumpStep(float dt)
        {
            int left=Here(14),right=Here(15);
            bool active=left>=0 && right>=0 && sent!=3;
            float thrust=active?(north[left]?3.38f:-3.38f)+(north[right]?-.6f:.6f):0;
            // Horizontal coordinate on y = .107 x². Include the metric and curvature
            // terms so coasting converts speed into potential energy on either slope.
            float gradient=.214f*slide;
            float acceleration=(thrust-gradient*(9.81f+.214f*rate*rate))/(1+gradient*gradient);
            float before=rate;
            rate+=(acceleration-rate*(sent==3?2.71f:.18f))*dt;
            slide+=rate*dt;
            if(Mathf.Abs(slide)>=4.55f)
            {
                int end=slide<0?0:1;
                slide=end==0?-4.55f:4.55f;
                rate*=-.8f;
                strike[end]=age;
                if((sent&(1<<end))==0)
                {
                    sent|=1<<end;
                    idleSince=age;
                    Sound(6);
                }
                else Sound(2);
            }
            else if(active && before*rate<0 && Mathf.Abs(slide)>.9f) Sound(8);
            if(!liftStation) ContinueIf(sent==3 && Here(16)>=0 && Here(17)>=0,dt);
        }

        void DrawPump(Vector3 origin=default)
        {
            Frame(new Vector3(0,.49f,.21f),39,-7,5.02f);
            gondola.position=origin+pumpAxis*Bowl(slide);
            gondola.rotation=pumpAxis*Quaternion.Euler(0,0,Mathf.Atan(.214f*slide)*Mathf.Rad2Deg);
            TrackAudio(Mathf.Abs(rate)*.63f);
            poleLamp.sharedMaterial=sent==3?on:red;
            for(int i=0;i<meter.Length;i++)
            {
                float x=(i-10)*.44f;
                meter[i].sharedMaterial=Mathf.Abs(x-slide)<.55f?white:
                    Mathf.Abs(x)<=Mathf.Abs(slide) && x*slide>0?on:off;
            }
            for(int i=0;i<2;i++)
            {
                int who=Here(14+i);
                int s=i*2-1;
                bool done=(sent&(1<<i))!=0;
                switches[16+i].sharedMaterial=Here(16+i)>=0?on:sent==3?white:off;
                drivers[i].sharedMaterial=who<0?off:north[who]?red:blue;
                terminals[i].sharedMaterial=done?on:white;
                sacks[i].gameObject.SetActive(!done);
                deliveredMail[i].gameObject.SetActive(done);
                float u=Ease(0,.48f,age-strike[i]);
                deliveredMail[i].position=origin+pumpAxis*Vector3.Lerp(Bowl(s*4.55f)+Vector3.up*.69f,
                    new Vector3(s*(liftStation?5.84f:5.38f),2.93f,1.34f),u)+Vector3.up*(.43f*Mathf.Sin(u*Mathf.PI));
                plungers[i].position=origin+pumpAxis*Vector3.right*s*.173f*Mathf.Sin(u*Mathf.PI);
                Arc(i==0?field:induction,origin+pumpAxis*Switches[14+i]+Vector3.up*.45f,
                    gondola.position+Vector3.up*.36f,who>=0 && sent!=3?.87f:0,i==0?.115f:.066f);
            }
        }
    }
}
