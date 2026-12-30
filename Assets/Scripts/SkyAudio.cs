using UnityEngine;
using static UnityEngine.Mathf;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        sealed partial class Sky
        {
            AudioSource score,draught,impact,finale;
            bool ascentCue;
            float dissolve;
            AudioClip latch,lockBar,vent;
            void InitMix()
            {
                if(proof&&!Flag("-liftPlates"))return;
                AudioSource LoopBed(string key)
                {
                    var voice=b.gameObject.AddComponent<AudioSource>();
                    voice.loop=true;
                    voice.clip=Resources.Load<AudioClip>(key);
                    voice.volume=0;
                    voice.Play();
                    return voice;
                }
                score=LoopBed("SkyRelay");draught=LoopBed("SkyAir");
                finale=b.gameObject.AddComponent<AudioSource>();
                finale.clip=score.clip;finale.volume=0;
                impact=b.gameObject.AddComponent<AudioSource>();
                latch=Resources.Load<AudioClip>("SkyLatch");
                lockBar=Resources.Load<AudioClip>("SkyLock");
                vent=Resources.Load<AudioClip>("SkyVent");
                b.motor=b.Bed("Lift capstan",true,out b.machinery);
                b.speaker.volume=.52f;
            }
            void Strike(AudioClip clip,float volume=1)
            {
                if(!proof&&!LevelNavigation.Muted&&clip)impact.PlayOneShot(clip,volume);
            }
            void Mix(float dt)
            {
                if(!score)return;
                bool quiet=proof||LevelNavigation.Muted;
                b.speaker.mute=impact.mute=score.mute=finale.mute=b.motor.mute=draught.mute=quiet;
                bool machinery=Gate>=0||ride>0||descent>0||station&&station.Travel>0;
                float drive=station?0:Clamp01(Max(b.vel[0].magnitude,b.vel[1].magnitude)*.098f);
                float fade=diagram||ask!=0?.38f:1;
                float mood=won?.11f:opening>0?.36f:ride>0?.38f:Gate>=0?.30f:.19f+.053f*Clamp01(stage/11f);
                // Cue the last chord at the daylight cut, independent of the time spent solving.
                if(ride>0&&!ascentCue)
                {
                    ascentCue=true;
                    finale.time=72.85f;
                    finale.Play();
                }
                if(ride<=0)ascentCue=false;
                bool closing=ascentCue&&finale.isPlaying;
                dissolve=MoveTowards(dissolve,closing?1:0,dt*(closing?.87f:.42f));
                score.volume=MoveTowards(score.volume,mood*fade*(1-dissolve),dt*.46f);
                finale.volume=.36f*fade*dissolve;
                draught.volume=MoveTowards(draught.volume,ride>5.2f?.09f:.53f,dt*.46f);
                float power=machinery?.25f:shot==3||stage==10&&waterValue>0?.13f:drive*.067f;
                b.motor.volume=MoveTowards(b.motor.volume,won?0:power*fade,dt*.84f);
                float speed=Gate>=0?.59f+.53f*Sin(PI*TravelFraction):ride>0?.54f+.69f*Sin(PI*Clamp01(ride/7.3f)):.54f+.51f*drive;
                b.motor.pitch=MoveTowards(b.motor.pitch,speed,dt*2.2f);
            }
        }
    }
}
