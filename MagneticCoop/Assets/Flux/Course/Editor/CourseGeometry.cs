using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public static partial class FluxBuild
{
    const string courseFolder="Assets/Flux/Course/";
    const string coursePath="Assets/Scenes/ReverseCharge.unity";
    static ReverseCourse course;
    static Transform stage,scenery;
    static Material china,metal,lamp,rose,lavender,clear,bridge,split,orange,slate,green;
    static PhysicsMaterial ice;
    static int ground;

    static Transform Node(string title,V at,Transform parent=null)
    {
        var t=new GameObject(title).transform;
        t.SetParent(parent?parent:stage,false);
        t.position=at;
        return t;
    }
    static Transform Block(string name,V p,V size,Material mat,bool solid=true,Transform root=null){
        var r=Part(root?root:stage,name,cube,mat);
        var t=r.transform;
        var container=t.parent;
        t.SetParent(null,false);
        t.localScale=size;t.position=p;t.SetParent(container,true);
        if(solid){
            t.gameObject.layer=ground;
            t.gameObject.AddComponent<BoxCollider>();
        }
        return t;
    }
    static Transform Guard(string name,V p,V size,Material mat=null){
        var t=Block(name,p,size,mat?mat:clear);
        t.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        t.GetComponent<Collider>().sharedMaterial=ice;
        t.gameObject.AddComponent<ClearGuard>();
        return t;
    }
    static void DetailBox(V p,V size,Material mat,Transform parent=null){
        Box(parent?parent:scenery,p,size,mat);
    }
    static Transform Slab(string title,float x0,float x1,float z0,float z1,float surfaceY,float h,Material mat){
        var size=new V(x1-x0,h,z1-z0);
        var c=new V((x1+x0)*.5f,surfaceY-h*.5f,(z1+z0)*.5f);
        var t=Block(title,c,size,mat);
        if(h>.7f){
            var parts=Node(title+"  /  trim",c,scenery);
            for(int s=-1;s<=1;s+=2){
                var x=c.x+s*(size.x*.5f+.012f);
                var z=c.z+s*(size.z*.5f+.012f);
                DetailBox(new V(x,surfaceY-.24f,c.z),new V(.07f,.46f,size.z),metal,parts);
                DetailBox(new V(c.x,surfaceY-.24f,z),new V(size.x,.46f,.07f),metal,parts);
                DetailBox(new V(x+s*.041f,surfaceY-.2f,c.z),new V(.04f,.054f,size.z*.83f),lamp,parts);
                DetailBox(new V(c.x,surfaceY-.2f,z+s*.041f),new V(size.x*.84f,.054f,.04f),lamp,parts);
                if(h>3){
                    for(int i=0;i<3;i++)
                        DetailBox(new V(c.x+size.x*.31f*(i-1),surfaceY-2.27f,z),new V(size.x*.24f,.78f,.14f),vent,parts);
                }
            }
        }
        return t;
    }
    static Mesh MeshAsset(string name,List<V> points,List<int> triangles,bool twoSided=false){
        // Keep a separate vertex stream for each winding. Sharing vertices cancels the normals.
        if(twoSided)DuplicateBack(points,triangles);
        var m=new Mesh();
        m.SetVertices(points);m.SetTriangles(triangles,0);m.RecalculateNormals();
        m.RecalculateBounds();
        return Save(m,"Course/"+name);
    }
    static void DuplicateBack(List<V> points,List<int> triangles){
        int n=points.Count;
        points.AddRange(points.ToArray());
        for(int i=triangles.Count-1;i>=0;i--)triangles.Add(triangles[i]+n);
    }
    static Transform Shape(string label,Mesh mesh,V p,Material mat,bool collide,Transform parent=null){
        var t=Part(parent?parent:stage,label,mesh,mat).transform;
        t.position=p;
        if(collide){
            t.gameObject.layer=ground;
            var mc=t.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh=mesh;mc.sharedMaterial=ice;
        }
        return t;
    }
    // Strip winding follows the inward normal all the way round the curve.
    static void Rail(string label,List<V> path,V across,float width,Material mat){
        V pivot=path[0];
        Mesh Strip(string title,float offset,float halfWidth,float drop){
            var vs=new List<V>();var ix=new List<int>();
            for(int j=0;j<path.Count;j++){
                V dir=(path[Min(j+1,path.Count-1)]-path[Max(0,j-1)]).normalized;
                V n=V.Cross(dir,across).normalized;
                V p=path[j]-pivot+across*offset+n*drop;
                int i=vs.Count;
                vs.Add(p-across*halfWidth);
                vs.Add(p+across*halfWidth);
                if(j>0)ix.AddRange(new[]{i-2,i,i-1,i-1,i,i+1});
            }
            return MeshAsset(title,vs,ix);
        }
        Shape(label,Strip(label,0,width/2,0),pivot,mat,true);
        for(int s=-1;s<=1;s+=2){
            Shape(label+" EX "+s,Strip(label+" Edge "+s,s*(width*.5f-.19f),.184f,.009f),pivot,metal,false,scenery);
            Shape(label+" LED "+s,Strip(label+" LED "+s,s*(width*.5f-.23f),.036f,.021f),pivot,lamp,false,scenery);
        }
        // Fascia follows the underside of the glass-sided track, separate from the collision strip.
        var shell=new List<V>();var inds=new List<int>();
        for(int j=0;j<path.Count;j++){
            V d=(path[Min(j+1,path.Count-1)]-path[Max(0,j-1)]).normalized;
            V down=-V.Cross(d,across).normalized*.46f;
            var p=path[j]-pivot;
            int k=shell.Count;
            shell.Add(p-across*width*.5f);
            shell.Add(p-across*width*.5f+down);
            shell.Add(p+across*width*.5f+down);
            shell.Add(p+across*width*.5f);
            if(j>0)for(int a=k;a<k+3;a++)
                inds.AddRange(new[]{a-4,a-3,a,a,a-3,a+1});
        }
        Shape(label+" housing",MeshAsset(label+" Housing",shell,inds,true),pivot,metal,false,scenery);
    }
    static void Bowl(string name,float start,float startHeight,float endHeight,float width,float x=12){
        const float rad=6;
        var path=new List<V>();
        float centre=start+rad;
        path.Add(new V(x,startHeight+.02f,start));
        for(int j=0;j<=124;j++){
            float theta=Lerp(-90,65,j/124f)*Deg2Rad;
            path.Add(new V(x,startHeight-rad*Cos(theta),centre+rad*Sin(theta)));
        }
        V last=path[path.Count-1];
        path.Add(new V(x,endHeight,last.z+(endHeight-last.y)/Tan(65*Deg2Rad)));
        Rail(name,path,V.right,width,china);
    }
    static float BowlEnd(float start,float baseY,float endY)=>start+6+6*Sin(65*Deg2Rad)+(endY-baseY+6*Cos(65*Deg2Rad))/Tan(65*Deg2Rad);

    static void Aperture(string title,V p,float half,float radius,Material mat){
        var vs=new List<V>();var ids=new List<int>();
        for(int j=0;j<=96;j++){
            float angle=j*2*PI/96;
            V dir=new V(Cos(angle),0,Sin(angle));
            V outer=dir*(half/Max(Abs(dir.x),Abs(dir.z)));
            V inner=radius*dir;
            int k=vs.Count;
            vs.Add(inner);vs.Add(outer);vs.Add(outer-V.up*.24f);vs.Add(inner-V.up*.24f);
            if(j==0)continue;
            for(int u=0;u<4;u++){
                int a=k+u,b=k+(u+1)%4;
                ids.AddRange(new[]{a-4,a,b-4,b-4,a,b});
            }
        }
        Shape(title,MeshAsset(title,vs,ids),p,mat,true);
        var trim=new List<V>();var indices=new List<int>();
        for(int j=0;j<=96;j++){
            float a=j*2*PI/96;
            V dir=new V(Cos(a),0,Sin(a));
            int k=trim.Count;
            trim.Add(dir*(radius+.04f));trim.Add(dir*(radius+.13f));
            if(j>0)indices.AddRange(new[]{k-2,k,k-1,k-1,k,k+1});
        }
        Shape(title+" trim",MeshAsset(title+" Light",trim,indices),p+V.up*.011f,lamp,false);
    }
    static void Hatch(V pos){
        const float radius=1.56f;
        course.iris=Node("01   /   粉色单通孔",pos);
        Aperture("01 Hatch",pos,3.26f,radius,rose);
        var plug=Node("孔盖碰撞",pos-V.up*.12f,course.iris);
        plug.gameObject.layer=ground;
        var col=plug.gameObject.AddComponent<BoxCollider>();col.size=new V(3.12f,.2f,3.12f);
        col.enabled=false;course.shutter=col;
        course.leaves=new Transform[2];
        for(int k=0;k<2;k++){
            var vs=new List<V>{V.down*.035f};var ix=new List<int>();
            for(int j=0;j<=48;j++){
                float a=PI*(.5f+k+j/48f);
                vs.Add(new V((radius+.026f)*Cos(a),-.035f,(radius+.026f)*Sin(a)));
                if(j>0)ix.AddRange(new[]{0,j+1,j});
            }
            course.leaves[k]=Shape("Leaf "+k,MeshAsset("Leaf "+k,vs,ix,true),pos+V.right*(k==0?-1.65f:1.65f),rose,false,course.iris);
        }
    }
    static MagneticFieldZone Zone(string name,V center,V size,V axis,float strength,float rise,float riseLimit){
        var t=Node(name,center);
        var box=t.gameObject.AddComponent<BoxCollider>();box.isTrigger=true;box.size=size;
        var field=t.gameObject.AddComponent<MagneticFieldZone>();
        field.northDirection=axis;field.acceleration=strength;field.maxRiseSpeed=riseLimit;field.riseAcceleration=rise;
        var m=BuildSignal("Course "+name,0);
        m.SetVector("_Scale",size);m.SetVector("_Axis",axis);m.SetFloat("_Sign",1);m.SetColor("_Tint",Hex("2CE8A5B8"));
        var skin=Effect(t,"Flow",cube,m,true);
        skin.transform.localScale=size;
        var fx=skin.gameObject.AddComponent<FluxField>();fx.zone=field;
        fx.particles=Effect(skin.transform,"Motes",Billboards("Spindrift",325,true),Mat("Drift"),true);
        return field;
    }
    static void VectorMark(V p,V axis,float length){
        var marker=Node("Field axis   /   N",p,scenery);
        DetailBox(p,new V(.19f,.14f,length),orange,marker);
        DetailBox(p+V.up*.079f,new V(.055f,.02f,length*.84f),lamp,marker);
        for(int s=-1;s<=1;s+=2)Box(marker,p+new V(s*.121f,0,length*.5f-.071f),new V(.08f,.15f,.41f),orange,-s*43);
        marker.rotation=Quaternion.FromToRotation(V.forward,axis);
    }
}
