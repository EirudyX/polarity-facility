using System;
using System.Collections;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        // Isolated proof scene. The second ball stays out of magnetic range.
        IEnumerator SurfaceReview(string path)
        {
            PutBody(1,new V(-57,0,-56));
            for(int j=1;j<=3;j++)s.step[j]=limits[j];
            s.items=127;
            Refresh();
            yield return null;
            Physics.SyncTransforms();
            void Walkways(bool raised)
            {
                for(int j=4;j<=6;j++)for(int side=-1;side<=1;side+=2)
                {
                    V p=site[j]+V.Cross(V.up,site[j].normalized)*side*8.75f;
                    // Existing annuli still cross the middle of some side decks.
                    if(j==6)p+=V.forward*4;
                    bool hit=surfaceCollider.Raycast(new Ray(Deck(p)+V.up,V.down),out _,1.3f);
                    Check(hit==raised&&bridges[j-4].gameObject.activeSelf==raised,"side deck "+j+" "+side+" raised="+raised);
                }
            }
            Walkways(false);
            for(int j=4;j<=6;j++)s.step[j]=limits[j];
            Refresh();yield return null;
            Physics.SyncTransforms();Walkways(true);
            Debug.Log("PASS MAP-02 six side decks before and after lock");

            int errors=0;
            var descent=new System.Collections.Generic.List<V>();
            void Roll(string name,V start,V tangent,float length,bool fast,float ring=0)
            {
                PutBody(0,start);sprint[0]=fast;AtRest(12);
                int air=0,longest=0,steps=0;
                float travel=0,worst=0,peak=0;
                V peakAt=start;
                V p=MagnetRules.Planar(bodies[0].position);
                while(travel<length&&steps++<length*(fast?14:28)+60)
                {
                    V dir=ring>0?V.Cross(V.up,p.normalized):tangent;
                    // Pass on the inside of the two solid pier feet at the north bridge.
                    float lane=ring==43&&p.z>0?ring-2*InverseLerp(18,10,Abs(p.x)):ring;
                    V drift=ring>0?p.normalized*(p.magnitude-lane):V.ProjectOnPlane(p-start,dir);
                    V steer=dir-drift*.84f-V.ProjectOnPlane(MagnetRules.Planar(bodies[0].linearVelocity),dir)*.13f;
                    Sim(steer.normalized,V.zero,1);
                    V next=MagnetRules.Planar(bodies[0].position);
                    if(fast&&name=="down"&&next.z< -62&&next.z> -71)
                    {
                        Physics.SphereCast(bodies[0].position+V.up,MagnetRules.Radius,V.down,out var contact,8,1);
                        Debug.Log($"STEP z={next.z:F2} vy={bodies[0].linearVelocity.y:F2} floor={grounded[0]} gap={contact.distance-1:F3} normal={contact.normal.y:F3}");
                    }
                    if(Dist(p,next)>.5f||heldByMachine)break;
                    travel+=V.Dot(next-p,dir);
                    worst=Max(worst,drift.magnitude);
                    air=grounded[0]?0:air+1;longest=Max(longest,air);
                    float clearance=bodies[0].position.y-DeckY(next)-MagnetRules.Radius;
                    if(clearance>peak){peak=clearance;peakAt=next;}
                    if(name=="down"&&fast)descent.Add(bodies[0].position);
                    p=next;
                }
                bool ok=travel>=length&&worst<(ring>0?2.5f:.68f)&&longest<=6&&peak<.45f;
                if(!ok)errors++;
                Debug.Log($"MAP-02 {name} fast={fast} completed={ok} dist={travel:F2} drift={worst:F2} airSteps={longest} clearance={peak:F3} peakAt={peakAt} end={p}");
            }
            foreach(bool fast in new[]{false,true})
            {
                foreach(float r in radius)Roll("ring"+r,new V(.6f,0,.8f)*r,V.zero,2*PI*r,fast,r);
                Roll("up",new V(0,0,-78),V.forward,57,fast);
                Roll("down",new V(0,0,-21),V.back,57,fast);
            }
            for(int j=4;j<=6;j++)for(int side=-1;side<=1;side+=2)
            {
                V along=site[j].normalized;
                V center=site[j]+V.Cross(V.up,along)*side*8.75f;
                for(int sign=-1;sign<=1;sign+=2)
                    Roll("side"+j+"/"+side+"/"+sign,center-along*(sign*5),along*sign,10,false);
            }
            // Approach a structural post, then run beside it with clearance.
            V post=site[6]+new V(5.5f,0,-6);
            PutBody(0,post-V.right*3);sprint[0]=true;Sim(V.right,V.zero,50);
            float gap=post.x-bodies[0].position.x;
            Check(gap>.6f&&gap<1,"north column gap "+gap);
            Roll("beside post",post+V.forward*1.5f-V.right*3,V.right,5,true);
            PutBody(0,V.back*61);AtRest();
            leap[0]=true;AtRest(15);
            Check(bodies[0].position.y-DeckY(pos[0])>1.1f,"MAP-02 deliberate jump");
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-surfaceFilm")>=0)
                yield return SurfaceFilm(path+"surface/",descent);
            Check(errors==0,"MAP-02 incomplete drives "+errors);
            Debug.Log("PASS MAP-02 six laps, four radial runs, twelve side runs and post");
            Application.Quit(0);
        }

        // Visualize the baked collision triangles without adding test geometry to play.
        void SurfaceWire(Camera camera,Texture2D image,RenderTexture target,string file)
        {
            var indices=road.triangles;
            var lines=new int[indices.Length*2];
            for(int i=0;i<indices.Length;i++)
            {
                lines[i*2]=indices[i];
                lines[i*2+1]=indices[i%3==2?i-2:i+1];
            }
            var wire=new Mesh{indexFormat=road.indexFormat,vertices=road.vertices};
            wire.SetIndices(lines,MeshTopology.Lines,0);
            var root=Group("MAP-02 collision overlay",V.up*.025f);
            root.gameObject.AddComponent<MeshFilter>().sharedMesh=wire;
            root.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Mat(ice,true);
            camera.Render();
            RenderTexture.active=target;
            image.ReadPixels(new Rect(0,0,960,540),0,0);
            File.WriteAllBytes(file,image.EncodeToPNG());
            root.gameObject.SetActive(false);Destroy(root.gameObject);Destroy(wire);
        }

        // Four fixed camera paths, followed by the measured sprint descent.
        IEnumerator SurfaceFilm(string path,System.Collections.Generic.List<V> descent)
        {
            Directory.CreateDirectory(path);
            var cam=cams[0];
            var target=RenderTexture.GetTemporary(960,540,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
            var image=new Texture2D(960,540,TextureFormat.RGB24,false);
            try
            {
                for(int i=0;i<360;i++)
                {
                    float t=(i%60)/59f;
                    V point=i<60?V.back*Lerp(76,56,t):
                        i<120?Quaternion.Euler(0,Lerp(20,-20,t),0)*V.forward*43:
                        i<180?V.right*8.75f+V.forward*Lerp(38,48,t):
                        Quaternion.Euler(0,Lerp(15,65,t),0)*V.forward*25;
                    bool replay=i>=240;
                    if(replay)
                    {
                        V sample=descent[RoundToInt((i-240)/119f*(descent.Count-1))];
                        point=MagnetRules.Planar(sample);
                        PutBody(0,point);
                        ball[0].position=sample;bodies[0].position=sample;
                    }
                    else PutBody(0,point);
                    yield return null;
                    if(replay)Check(Dist(ball[0].position,descent[RoundToInt((i-240)/119f*(descent.Count-1))])<.01f,"sprint replay pose");
                    var prev=RenderTexture.active;
                    Rect viewport=cam.rect;
                    try
                    {
                        cam.rect=new Rect(0,0,1,1);
                        cam.targetTexture=target;
                        Frame(cam,Ground(point),replay?10:7.7f,false,1);
                        cam.Render();
                        RenderTexture.active=target;
                        image.ReadPixels(new Rect(0,0,960,540),0,0);
                        File.WriteAllBytes(path+i.ToString("D3")+".jpg",image.EncodeToJPG(95));
                        if(i%60==30&&i<240)SurfaceWire(cam,image,target,path+"wire-"+i+".png");
                    }
                    finally {cam.targetTexture=null;cam.rect=viewport;RenderTexture.active=prev;}
                }
            }
            finally {RenderTexture.ReleaseTemporary(target);Destroy(image);}
        }
    }
}
