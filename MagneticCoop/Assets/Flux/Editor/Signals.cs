using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using System.Collections.Generic;

public static partial class FluxBuild
{
    static Mesh Billboards(string name,int count,bool volume)
    {
        var old=AssetDatabase.LoadAssetAtPath<Mesh>(dir+name+".asset");
        if(old)return old;
        var points=new Vector3[count*4];
        var uv=new Vector2[points.Length];
        var normals=new Vector3[points.Length];
        var colors=new Color[points.Length];
        var faces=new int[6*count];
        var random=new System.Random(172928);
        float Random()=>(float)random.NextDouble();
        for(int i=0;i<count;i++){
            Vector3 center=volume?new Vector3(Random()-.5f,Random()-.5f,Random()-.5f):Vector3.zero;
            var meta=new Color((Random()+i)/count,Random(),Random(),1);
            for(int k=0;k<4;k++){
                int j=i*4+k;
                points[j]=center;
                normals[j]=Vector3.forward;
                uv[j]=new Vector2(k%2,k/2);
                colors[j]=meta;
            }
            int b=i*4;
            faces[6*i]=b;faces[6*i+1]=b+1;faces[6*i+2]=b+2;
            faces[6*i+3]=b+2;faces[6*i+4]=b+1;faces[6*i+5]=b+3;
        }
        var mesh=new Mesh();
        mesh.vertices=points;mesh.normals=normals;mesh.colors=colors;mesh.uv=uv;mesh.triangles=faces;
        mesh.bounds=new Bounds(Vector3.zero,Vector3.one*(volume?1.08f:5f));
        return Save(mesh,name);
    }

    static void AssembleEffects()
    {
        var quad=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        var pulse=BuildSignal("Eddy",2);
        var sparks=BuildSignal("Corona",4);
        var glints=BuildSignal("Drift",3);
        var arc=Mat("Induction");
        arc.renderQueue=3025;
        EditorUtility.SetDirty(arc);
        var cluster=Billboards("Spindrift",325,true);
        var chip=Billboards("Ion",19,false);
        foreach(var ball in Object.FindObjectsByType<FluxBall>()){
            if(!ball.discharge)ball.discharge=Effect(ball.transform,"Pulse",quad,pulse,false);
            if(!ball.sparks)ball.sparks=Effect(ball.transform,"Sparks",chip,sparks,false);
            EditorUtility.SetDirty(ball);
        }
        foreach(var fx in Object.FindObjectsByType<FluxField>()){
            if(!fx.particles)fx.particles=Effect(fx.transform,"Motes",cluster,glints,true);
            var r=fx.GetComponent<Renderer>();
            var zone=fx.zone;
            var mat=BuildSignal(zone.selectiveBrakeAndLift?"Deceleration":zone.name=="磁场1"?"Conveyor":"Membrane",0);
            mat.SetVector("_Scale",fx.transform.lossyScale);
            mat.SetVector("_Axis",zone.northDirection.normalized);
            mat.SetFloat("_Sign",zone.selectiveBrakeAndLift?-1:1);
            mat.SetColor("_Tint",zone.selectiveBrakeAndLift?Hex("FF812BDC"):Hex("26EAC9DC"));
            r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;
            EditorUtility.SetDirty(fx);
        }
        TuneIndicators();
    }

    static void TuneIndicators()
    {
        void LightBar(string name,float gain){
            var m=Mat(name);
            m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;
            m.EnableKeyword("_EMISSION");
            var c=m.GetColor("_BaseColor").linear*gain;
            c.a=1;
            m.SetColor("_EmissionColor",c);
            EditorUtility.SetDirty(m);
        }
        LightBar("Ice",.62f);LightBar("Luma",.94f);LightBar("Running amber",.81f);
        LightBar("Hazard",.39f);
    }

    static Material BuildSignal(string key,int mode)
    {
        var m=Mat(key);
        if(!m)m=Save(new Material(Shader.Find("Flux/Signal")),key);
        m.SetFloat("_Mode",mode);
        m.renderQueue=3000+mode*3;
        EditorUtility.SetDirty(m);
        return m;
    }
    static MeshRenderer Effect(Transform parent,string title,Mesh mesh,Material m,bool enabled){
        var r=Part(parent,title,mesh,m);
        r.shadowCastingMode=ShadowCastingMode.Off;
        r.receiveShadows=false;
        r.enabled=enabled;
        return r;
    }
}
