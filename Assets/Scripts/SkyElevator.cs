using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        sealed partial class Sky
        {
            Transform cab,threshold;
            readonly Transform[] doors=new Transform[2],beacons=new Transform[2];
            float descent,ride,boarding;
            const float Summit=56;
            readonly V[] passenger=new V[2];
            void BuildCab()
            {
                var platform=Disk(C-U(.3f),10,.6f,Metal);
                platform.gameObject.AddComponent<MeshCollider>().sharedMesh=platform.GetComponent<MeshFilter>().sharedMesh;
                Loop(C+U(.04f),9.86f,.095f,Cool);
                for(int i=0;i<32;i++)
                {
                    float a=16+i*328f/32;
                    BeamFence(At(9.86f,a),At(9.86f,a+328f/32),b.fixtures);
                }
                for(int d=-1;d<=1;d+=2)
                {
                    Box(C+X(d*3.46f,0,28),X(.46f,.55f,59),b.navy,null,false,true);
                    Lamp(C+X(d*3.46f,-.32f,28),X(.11f,.075f,58),Warm);
                    for(int n=0;n<13;n++)Box(C+X(d*3.46f,0,4.6f*n),X(.78f,.82f,.5f),b.brass);
                }
                cab=G("Daylight express",C+U(Summit));
                Disk(U(-.28f),3.28f,.56f,b.navy,cab);
                Box(U(-.09f),X(5.68f,5.6f,.2f),b.aged,cab,false,true);
                Loop(U(.046f),1.86f,.086f,Warm,cab);
                for(int i=0;i<2;i++)
                {
                    int d=i*2-1;
                    Box(X(d*2.77f,0,.72f),X(.17f,5.55f,1.56f),Metal,cab,false,true);
                    for(int s=-1;s<=1;s+=2)
                    {
                        Box(X(d*2.72f,s*2.7f,1.87f),X(.24f,.24f,3.76f),b.brass,cab);
                        Lamp(X(d*2.72f,s*2.7f,3.82f),X(.34f,.34f,.21f),Cool,cab);
                    }
                    beacons[i]=Lamp(X(d*1.25f,2.24f,.07f),X(1.84f,.15f,.074f),Warm,cab);
                    doors[i]=Box(X(d*1.38f,2.74f,1.18f),X(2.74f,.15f,2.38f),Metal,cab,false,true);
                    Lamp(X(0,0,.55f),X(.94f,.09f,.15f),Cool,doors[i]);
                }
                Box(X(0,-2.73f,.54f),X(5.53f,.18f,1.14f),Metal,cab,false,true);
                threshold=Box(C+X(0,3.38f,.91f),X(6.8f,.18f,1.9f),b.ochre,null,false,true);
            }
            void ResetCab()
            {
                descent=ride=boarding=0;
                CabVisual(stage>=13?0:Summit,stage>=13?1:0);
                threshold.gameObject.SetActive(stage<13);

            }
            void CabVisual(float h,float aperture)
            {
                cab.position=C+U(h);
                for(int i=0;i<2;i++)doors[i].localPosition=X((i*2-1)*(1.38f+aperture*2.68f),2.74f,1.18f);
            }
            void CabStep(float dt)
            {
                if(descent>0)
                {
                    descent=Max(0,descent-dt);
                    CabVisual(Summit*Ease((descent-.68f)/2.32f),Ease(1-descent/.68f));
                    if(descent==0){threshold.gameObject.SetActive(false);b.Tone(990);}
                    return;
                }
                if(ride<=0)
                {
                    bool both=true;
                    for(int i=0;i<2;i++)
                    {
                        V p=pos[i]-C;
                        bool inside=Abs(p.x)<2.28f&&Abs(p.z)<2.06f&&b.grounded[i];
                        ColorOf(beacons[i],inside?Cool:Warm);
                        both&=inside;
                    }
                    boarding=both?boarding+dt:0;
                    if(boarding<.6f)return;
                    for(int i=0;i<2;i++){passenger[i]=pos[i]-C;Freeze(i);}
                    b.coupled=false;ride=.001f;b.Tone(752);Strike(lockBar);Strike(vent);return;
                }
                ride+=dt;
                float y=Summit*Ease((ride-.92f)/6.02f);
                CabVisual(y,1-Ease(ride/.78f));
                for(int i=0;i<2;i++)rb[i].position=cab.position+passenger[i];
                if(ride>=7.35f){b.Tone(1046);Next();}
            }
        }
    }
}
