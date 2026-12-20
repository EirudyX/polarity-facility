using UnityEngine;
using static PolarityFacility.CollapseCourse;

namespace PolarityFacility
{
    public sealed partial class CollapseRun
    {
        private readonly int[] seenTap = new int[2], seenGuard = new int[2], seenPass = new int[2];
        private readonly float[] guardUntil = new float[2], passUntil = new float[2];
        private readonly Transform[,] fracture = new Transform[2, 24];
        private readonly Transform[,] halos = new Transform[2, 24];

        private void BuildLifeEffects(int player)
        {
            for (int i = 0; i < 24; i++)
            {
                fracture[player, i] = Shape(PrimitiveType.Sphere, "Discharge", platforms,
                    Vector3.zero, Vector3.one, Ice, Surface.Plate);
                halos[player, i] = Shape(PrimitiveType.Cube, "Reform protection segment", bodies[player],
                    Vector3.zero, Vector3.one, Mint, Surface.Glow);
                fracture[player, i].gameObject.SetActive(false);
                halos[player, i].gameObject.SetActive(false);
            }
            for (int i = 0; i <= player; i++)
                Tile("Fixed identity notch", bodies[player], (i - player * .5f) * .14f, -.03f, -.425f,
                    .058f, .19f, Ceramic, .019f, Surface.Plate);
        }

        private Vector3 PlayerFocus(int player)
        {
            Ball ball = course.Balls[player];
            if (ball.InPlay) return ball.Center;
            Vector3 impact = ball.HitPoint;
            Ball partner = course.Balls[1 - player];
            if (!partner.InPlay) return impact;
            float t = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.31f, .65f, ball.DownAge));
            return Vector3.Lerp(impact, partner.Center, t);
        }

        private void ConsumeLifeFeedback()
        {
            for (int i = 0; i < 2; i++)
            {
                Ball ball = course.Balls[i];
                bool died = consumedDeath[i] != ball.DeathSequence;
                bool reformed = consumedReform[i] != ball.ReformSequence;
                if (died || reformed)
                {
                    consumedDeath[i] = ball.DeathSequence;
                    consumedReform[i] = ball.ReformSequence;
                    guide[i] = -1;
                    guideUntil[i] = burst[i] = 0;
                    wasPulsing[i] = flipped[i] = held[i] = reviveArmed[i] = false;
                    holdBlocked[i] = true;
                    reviveQueued[i] = drive[i] = depthDrive[i] = 0;
                    if (ball.DeathSequence != 0 || ball.ReformSequence != 0)
                    {
                        mechanismAudio.PlayOneShot(died ? actuatorSound : receiverSound, died ? .38f : .48f);
                        DuckShaft();
                    }
                }
                if (seenTap[i] != ball.ReviveTaps)
                {
                    seenTap[i] = ball.ReviveTaps;
                    if (ball.ReviveTaps > 0 && !ball.InPlay) mechanismAudio.PlayOneShot(pulseSound, .20f);
                }
                if (seenGuard[i] != ball.GuardSequence)
                {
                    seenGuard[i] = ball.GuardSequence;
                    if (ball.GuardSequence > 0)
                    {
                        guardUntil[i] = Time.unscaledTime + 1.35f;
                        mechanismAudio.PlayOneShot(actuatorSound, .45f);
                    }
                }
                if (seenPass[i] != ball.PassSequence)
                {
                    seenPass[i] = ball.PassSequence;
                    if (ball.PassSequence > 0 && ball.InPlay)
                    {
                        passUntil[i] = Time.unscaledTime + .65f;
                        mechanismAudio.PlayOneShot(landingSound, ball.NearPass ? .48f : .18f);
                    }
                }
            }
        }

        private void ClearLifeFeedback()
        {
            System.Array.Clear(seenTap, 0, seenTap.Length);
            System.Array.Clear(seenGuard, 0, seenGuard.Length);
            System.Array.Clear(seenPass, 0, seenPass.Length);
            System.Array.Clear(guardUntil, 0, guardUntil.Length);
            System.Array.Clear(passUntil, 0, passUntil.Length);
        }

        private void DrawLifeEffects(int player, Ball ball)
        {
            for (int i = 0; i < 24; i++)
            {
                var fragment = fracture[player, i];
                var halo = halos[player, i];
                bool falling=ball.LastCause==Cause.Fall || ball.LastCause==Cause.Ram;
                bool gather=ball.InPlay && ball.ReformDelay>0;
                float t=gather?Mathf.Clamp01(ball.ReformDelay/.32f):
                    Mathf.Clamp01((ball.DownAge-ball.FlightTime)/.45f);
                bool active=gather || (!ball.InPlay && ball.DeathSequence>0 && t<1);
                fragment.gameObject.SetActive(active);
                if(active)
                {
                    Vector3 center=gather?ball.Center:(Vector3)ball.HitPoint;
                    int arc=i%3;
                    float theta=arc*2.094395f+(i/3)*.21f+(arc==1?-1:1)*t*2.7f;
                    if(!gather && falling)
                    {
                        float elapsed=Mathf.Min(ball.DownAge,ball.FlightTime);
                        float u=elapsed/ball.FlightTime;
                        bool ram=ball.LastCause==Cause.Ram;
                        center.x+=elapsed*ball.ExitVelocity.x*(ram?.35f:1);
                        if(ram)center.z-=Mathf.Min(1.95f,elapsed*5);
                        Camera view=views[player];
                        Vector3 at=view.WorldToViewportPoint(platforms.TransformPoint(center));
                        float drop=ram?Mathf.Clamp01((elapsed-.12f)/.40f):u;
                        at.y=ball.UpperExit?Mathf.Lerp(Mathf.Min(.945f,at.y),.965f,drop*drop):
                            Mathf.Lerp(Mathf.Max(.055f,at.y),.035f,drop*drop);
                        at.x=Mathf.Clamp(at.x,.06f,.94f);
                        center=platforms.InverseTransformPoint(view.ViewportToWorldPoint(at));
                        
                    }
                    float radius=(.22f+1.72f*t)*(1-.11f*(i%5));
                    Vector3 offset=new Vector3(Mathf.Cos(theta),Mathf.Sin(theta),Mathf.Sin(i*3.2f)) * radius;
                    fragment.localPosition=i==0?center:center+offset;
                    fragment.localRotation=Quaternion.Euler(0,0,theta*Mathf.Rad2Deg+90);
                    float size=(1-t)*(i%4==0?.14f:.085f);
                    if(i%4!=0)size*=1-Mathf.SmoothStep(0,1,(t-.4f)/.13f);
                    fragment.localScale=i==0?Vector3.one*(.77f*(1-t)*(1-t)):
                        new Vector3(size*(1+t*4),size,size);
                    fragment.GetComponent<Renderer>().sharedMaterial=Tone(i==0?PoleColor(ball.Charge):
                        i%4==0?Ceramic:PoleColor(ball.Charge),i==0?Surface.Core:Surface.Glow);
                }
                bool shield=ball.InPlay && (ball.Protection>0 || ball.Shield);
                halo.gameObject.SetActive(shield);
                if(!shield)continue;
                float a=i*Mathf.PI/12+course.Time*.7f;
                float width=ball.Shield?.61f:Mathf.Lerp(.48f,.67f,ball.Protection)+ball.ReformDelay*3;
                halo.localPosition=new Vector3(Mathf.Cos(a)*width,Mathf.Sin(a)*width,-.18f);
                halo.localRotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg+90);
                halo.localScale=new Vector3(width*.21f,i%6==0?.076f:.032f,.038f);
            }
        }

        private string DescribeCause(Cause reason) => reason switch
        {
            Cause.Beam => Local("激光击中", "Laser strike"),
            Cause.Ram => Local("活塞撞击", "Ram strike"),
            Cause.Discharge => Local("断口放电", "Gap discharge"),
            Cause.ReceiverMiss => Local("错过接收带", "Missed receiver"),
            _ => Local("跌出轨道", "Rail lost")
        };

        private void DrawLifeHud(int index, Ball ball, float left, float half)
        {
            if (!ball.InPlay)
            {
                var box = new Rect(left + 16, Screen.height - 126, half - 32, 100);
                FacilityConsole.Panel(box, true);
                string key = index == 0 ? "E" : "/";
                string watch = index == 0 ? "B" : "A";
                GUI.Label(new Rect(box.x, box.y + 7, box.width, 23), DescribeCause(ball.LastCause) +
                    Local($"  ·  正在观战 {watch}", $"  ·  Watching {watch}"), textStyle);
                GUI.Label(new Rect(box.x, box.y + 34, box.width, 23), ball.LifeState == Life.Ready
                    ? Local("已充满，等待安全轨", "Charged · Waiting for safe track")
                    : Local($"连按 {key} 重组自己的球", $"Tap {key} to rebuild your sphere"), textStyle);
                float width = Mathf.Min(220, box.width - 30), start = box.center.x - width / 2;
                for (int i = 0; i < RequiredTaps; i++)
                    FacilityConsole.Fill(new Rect(start + i * width / RequiredTaps, box.y + 68,
                        width / RequiredTaps - 4, 13), i < ball.ReviveTaps ? Mint : Frame);
                return;
            }
            Ball partner = course.Balls[1 - index];
            string status = !partner.InPlay
                ? Local($"队友重组 {partner.ReviveTaps}/6", $"Partner rebuilding {partner.ReviveTaps}/6")
                : Time.unscaledTime < passUntil[index] && ball.NearPass ? Local("险过", "Close pass") : null;
            if (resetConsent[0] >= Time.unscaledTime || resetConsent[1] >= Time.unscaledTime)
                status = Local("共同重开 · A 按 R，B 按 P", "Restart together · A R / B P");
            if (status != null) GUI.Label(new Rect(left + 23, 80, half - 46, 23), status, controlStyle);
        }
    }
}
