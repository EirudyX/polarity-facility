using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
public static partial class FluxBuild
{
    static void DecorateCourse()
    {
        Transform roomRoot=Node("08   /   Test hall",V.zero);
        Material satin=Mat("Satin"),luma=Mat("Luma"),wall=Mat("Bulkhead");
        void Wall(V pos,V size,Material mat,float yaw=0){
            Box(roomRoot,pos,size,mat,yaw);
        }
        Wall(new V(3,-14,70),new V(66,1,204),slate);
        for(int s=-1;s<=1;s+=2){
            float x=s<0?-27:34;
            for(int k=0;k<17;k++){
                float z=k*12-24;
                float h=k<=7?7:k<=10?14:k<=13?23:35;
                Wall(new V(x,19,z),new V(.42f,69,11.97f),k%4==1?slate:wall);
                Wall(new V(x-.34f*s,h+5,z),new V(.55f,5,11.91f),metal);
                Wall(new V(x-.39f*s,18,z-5.96f),new V(.92f,68,.41f),metal);
                Wall(new V(x-.9f*s,h-2,z-5.96f),new V(.1f,8,.18f),lamp);
                Wall(new V(x-.6f*s,h+2.31f,z),new V(.37f,.17f,8.82f),luma);
                Wall(new V(x-.88f*s,h+4.88f,z),new V(.42f,4,10.55f),window);
                Wall(new V(x-.46f*s,h-9,z),new V(.9f,2.5f,11.93f),slate);
                Wall(new V(x-.98f*s,h-8.1f,z),new V(.23f,.14f,9.99f),orange);
                Wall(new V(x-.76f*s,h+13.6f,z+2.6f),new V(.37f,11.67f,.61f),lamp);
            }
            for(int i=-2;i<=2;i++){
                float z=s<0?-30:174;
                float h=s<0?3:35;
                Wall(new V(i*12+3,19,z),new V(12.01f,69,.46f),slate);
                Wall(new V(i*12+3,h+4.2f,z-s*.5f),new V(11.8f,4,.88f),window);
                Wall(new V(i*12+3,h-5,z-s*.78f),new V(.47f,13.85f,.41f),lamp);
            }
        }
        for(int n=0;n<17;n++){
            float z=n*12-24;
            Wall(new V(3,53,z),new V(61,1,11.94f),slate);
            Wall(new V(3,52.28f,z),new V(53,.43f,1.12f),lamp);
        }
        foreach(var r in roomRoot.GetComponentsInChildren<MeshRenderer>())
            if(r.bounds.center.y>50 || r.bounds.size.y>40) r.shadowCastingMode=ShadowCastingMode.Off;
        var quad=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        void Sign(int id,V pos,float yaw,float size){
            var m=BuildMaterial("Station "+id,"Flux/Marking","E4F5FA");
            m.SetTexture("_Pattern",Print("Station"+id));m.SetColor("_Back",Hex("141F2C"));m.SetFloat("_Glow",.57f);
            var t=Node("08   /   Sign "+id,pos,scenery);
            Box(t,pos,new V(size+.21f,size+.41f,.16f),metal);
            Box(t,pos-V.up*(size*.5f+.145f),new V(size,.084f,.29f),orange);
            var r=Part(t,"Station "+id,quad,m);
            r.transform.localPosition=V.back*.11f;
            r.transform.localScale=V.one*size;r.shadowCastingMode=ShadowCastingMode.Off;
            t.rotation=Quaternion.Euler(0,yaw,0);
        }
        Sign(1,new V(-6,3.5f,6.4f),0,4.6f);
        Sign(2,new V(16.7f,2.4f,46.79f),0,3.35f);
        Sign(3,new V(3,8,65.8f),0,4);
        Sign(4,new V(20.9f,23.9f,109.7f),-30,5);
        Sign(5,new V(12,40.3f,151.66f),0,5);
        for(int s=-1;s<=1;s+=2){
            DetailBox(new V(12+s*7.14f,2.76f,30),new V(.41f,6.2f,.44f),metal);
            DetailBox(new V(12+s*6.926f,2.76f,30),new V(.044f,5.8f,.13f),lamp);
            DetailBox(new V(12+s*6.96f,-1,30),new V(.28f,1.34f,34),metal);
            for(int j=0;j<9;j++){
                float z=14.9f+j*3.78f;
                DetailBox(new V(12+s*6.952f,-.274f,z),new V(.24f,.15f,2.33f),orange);
            }
            for(int j=0;j<2;j++){
                float z=j==0?66:110;
                float y=j==0?5.8f:20.4f;
                float x=j==0?12+s*1.9f:12+s*7.27f;
                DetailBox(new V(x,y-3.2f,z+6),new V(.36f,6.6f,.53f),metal);
                DetailBox(new V(x-s*.2f,y-3.2f,z+6),new V(.065f,6.33f,.21f),lamp);
            }
            DetailBox(new V(12+.8f*s,5.811f,62.4f),new V(.055f,.016f,6.87f),orange);
            DetailBox(new V(12+2*s,36.013f,138),new V(.08f,.021f,7.81f),orange);
        }
        DetailBox(new V(12,24.45f,73.8f),new V(.135f,.09f,29.96f),lamp);
        DetailBox(new V(12,12.15f,58.83f),new V(.147f,24.55f,.06f),orange);
        DetailBox(new V(12,22.42f,88.68f),new V(.135f,4,.09f),lamp);
        room=roomRoot;
        Combine(roomRoot);
        room=scenery;
        Combine(scenery);
        RenderSettings.fogDensity=.0051f;
    }
}
