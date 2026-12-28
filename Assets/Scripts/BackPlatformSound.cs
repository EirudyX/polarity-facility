using UnityEngine;
using static UnityEngine.Mathf;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        AudioSource room, motor;
        AudioClip ambience, machinery;
        float lastClick;
        // Integer cycle counts keep the machine beds seamless on loop.
        AudioSource Bed(string id,bool drive,out AudioClip clip)
        {
            const int hz=22050;
            var noise=new System.Random(drive?112:250);
            float[] data=new float[hz*6];
            float lp=0;
            for(int i=0;i<data.Length;i++)
            {
                float t=2*PI*i/data.Length;
                float sample=(float)noise.NextDouble()*2-1;
                lp=Lerp(lp,sample,.065f);
                float power=Pow(.5f+.5f*Cos(t*48),10);
                data[i]=drive?
                    (.15f*Sin(t*288)+.12f*Sin(t*576+.4f*Sin(t*6))+.04f*Sin(t*1140)+lp*(.5f+power)+sample*power*.054f):
                    (.12f*Sin(t*327)+.048f*Sin(t*660)+.025f*Sin(t*984)+lp*.45f+sample*.032f)*(.83f+.12f*Sin(t*2));
            }
            clip=AudioClip.Create(id,data.Length,1,hz,false);clip.SetData(data,0);
            var source=gameObject.AddComponent<AudioSource>();source.clip=clip;source.loop=true;source.volume=0;source.Play();
            return source;
        }
        void Soundscape()
        {
            if(proof)return;
            if(!room)
            {
                room=Bed("Air in the shaft",false,out ambience);
                motor=Bed("Brass gear train",true,out machinery);
            }
            bool silent=LevelNavigation.Muted;
            room.volume=silent?0:ended?.045f:.12f;
            speaker.mute=motor.mute=silent;
            float speed=Max(vel[0].magnitude,vel[1].magnitude);
            float target=ended?0:moving>=0?.42f:servo>0?.34f:lane>=0?.21f:Clamp01(speed/10)*.085f;
            motor.volume=MoveTowards(motor.volume,target,Time.deltaTime*1.6f);
            motor.pitch=moving>=0?.65f+.54f*Sin(Progress*PI):.61f+speed*.058f;
            if(ended)return;
            if(zone==2&&!Done(2)&&workshop<0&&Abs(DialSwing)<.085f&&phase>lastClick+.45f)
            {lastClick=phase;Tone(Cos(clockPhase)>0?1174:880,.1f);}
        }
    }
}
