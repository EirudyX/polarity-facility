using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.IO;
using static UnityEngine.Mathf;

public static partial class FluxBuild
{
    const string dir="Assets/Flux/";
    static Material white,iron,glow,amber,pink,panel,basalt,signal,field;
    static Mesh cube;
    static Transform room;
    static T Save<T>(T asset,string name) where T: Object{
        asset.name=name;
        string path=dir+name+(asset is Material?".mat":".asset");
        T old=AssetDatabase.LoadAssetAtPath<T>(path);
        if(!old){AssetDatabase.CreateAsset(asset,path);return asset;}
        if(asset is Mesh from && old is Mesh to){
            to.Clear();to.vertices=from.vertices;to.triangles=from.triangles;
            to.normals=from.normals; to.tangents=from.tangents; to.colors=from.colors;to.uv=from.uv;
            to.bounds=from.bounds;
        }else EditorUtility.CopySerialized(asset,old);
        EditorUtility.SetDirty(old);return old;
    }
    static Material Finish(string name,string hex,float metal=0,float emission=0,string shader="Universal Render Pipeline/Lit"){
        var m=new Material(Shader.Find(shader));
        ColorUtility.TryParseHtmlString("#"+hex,out var c);
        if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",c);
        if(m.HasProperty("_Tint"))m.SetColor("_Tint",c);
        if(m.HasProperty("_Metallic")){
            m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",.58f);
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",c.linear*emission);
        }
        return Save(m,name);
    }
    static Mesh Shell(string name,params float[] strips){
        var vs=new List<Vector3>();var ns=new List<Vector3>();var ix=new List<int>();
        for(int j=0;j<strips.Length;j+=4){
            int count=(int)strips[j+3];
            for(int s=0;s<count;s++){
                int start=vs.Count;
                int w=96/count;
                for(int y=0;y<=10;y++)for(int x=0;x<=w;x++){
                    float t=Deg2Rad*Lerp(strips[j],strips[j+1],y/10f);
                    float a=2*PI*(s+Lerp(count>1?.017f:0,count>1?.983f:1,x/(float)w))/count;
                    var n=new Vector3(Cos(t),Sin(t)*Cos(a),Sin(t)*Sin(a));
                    float bevel=(x==0||x==w)&&count>1||y==0||y==10?.005f:0;
                    vs.Add(n*(strips[j+2]-bevel));ns.Add(n);
                    if(x==w||y==10)continue;
                    int k=start+y*(w+1)+x;
                    ix.AddRange(new[]{k,k+w+1,k+1,k+1,k+w+1,k+w+2});
                }
            }
        }
        var mesh=new Mesh();mesh.SetVertices(vs);mesh.SetNormals(ns);mesh.SetTriangles(ix,0);
        return Save(mesh,name);
    }
    static MeshRenderer Part(Transform root,string name,Mesh mesh,Material mat){
        var go=new GameObject(name); go.transform.SetParent(root,false);
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=mat;return r;
    }
    static void Box(Transform parent,Vector3 p,Vector3 size,Material m,float yaw=0){
        var t=Part(null,m.name,cube,m).transform;t.position=p;t.localScale=size;
        t.rotation=Quaternion.Euler(0,yaw,0);t.SetParent(parent,true);
    }
    static void Deck(Transform root,Bounds b){
        var c=b.center;var s=b.size;
        for(int i=-1;i<=1;i+=2){
            for(int j=0;j<2;j++){
                float length=j==0?s.x:s.z;
                var along=j==0?Vector3.right:Vector3.forward;
                var outDir=i*(j==0?Vector3.forward:Vector3.right);
                var p=c+Vector3.up*(s.y*.5f-.19f)+outDir*((j==0?s.z:s.x)*.5f);
                Box(root,p,new Vector3(length,.36f,.09f),iron,j*90);
                Box(root,p+outDir*.052f,new Vector3(length*.74f,.042f,.025f),glow,j*90);
                for(int k=-1;k<=1;k+=2){
                    Box(root,p+along*k*(length*.5f-1)-outDir*.24f+Vector3.up*.194f,new Vector3(1.65f,.009f,.09f),amber,j*90);
                    Box(root,p+along*k*(length*.5f-1)-Vector3.up*(s.y*.5f),new Vector3(.34f,s.y*.91f,.16f),iron,j*90);
                }
            }
        }
    }
    static void Lab(){
        room=new GameObject("FLUX   /   Chamber 07").transform;
        for(int side=-1;side<=1;side+=2){
            for(int j=0;j<2;j++){
                var center=new Vector3(54,10,-4)+(j==0?Vector3.forward*68:Vector3.right*48)*side;
                int cells=j==0?8:11;
                for(int n=0;n<cells;n++){
                    var p=center+(j==0?Vector3.right:Vector3.forward)*((n-(cells-1)*.5f)*12);
                    var inward=side*(j==0?Vector3.back:Vector3.left);
                    Box(room,p,new Vector3(11.94f,72,1),n%4==1?panel:basalt,j*90);
                    Box(room,p+inward*.7f,new Vector3(11.94f,4,.6f),iron,j*90);
                    Box(room,p+inward*1.03f+Vector3.up*1.8f,new Vector3(10.9f,.09f,.06f),glow,j*90);
                    Box(room,p+inward*.75f+Vector3.up*16,new Vector3(.45f,18,.6f),glow,j*90);
                }
            }
        }
        Box(room,new Vector3(54,-25,-4),new Vector3(98,1,138),basalt);
        Box(room,new Vector3(54,46,-4),new Vector3(98,1,138),basalt);
        for(int i=-5;i<=5;i++)
            Box(room,new Vector3(54,45,-4+i*12),new Vector3(85,.4f,1.5f),glow);
    }
    public static void Run(){
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        if(GameObject.Find("FLUX   /   Chamber 07"))throw new System.Exception("Already installed");
        cube=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        white=Finish("Enamel","E6E8DE",.17f);iron=Finish("Titanium","29333E",.64f);
        glow=Finish("Ice","B3F8FF",0,2);amber=Finish("Hazard","FF8819",.16f,.35f);
        pink=Finish("Latch","FF427F",.18f,.6f);
        panel=Finish("Ceramic","CCD2D2",0,0,"Flux/Porcelain");
        basalt=Finish("Carbon","394450",0,0,"Flux/Porcelain");
        signal=Finish("Induction","FFFFFF",0,0,"Flux/Signal");signal.SetFloat("_Mode",1);
        field=Finish("Membrane","21FFC6CB",0,0,"Flux/Signal");
        var shell=Shell("Petals",27,77,.5f,6,103,153,.5f,6);
        var rim=Shell("Rotor",12,19,.493f,1,81,99,.498f,24,161,168,.493f,1);
        var ring=Shell("Conductor",0,10,.498f,1,20,24,.5f,1,77.6f,80,.498f,1,100,102.4f,.498f,1,156,160,.5f,1,170,180,.498f,1);
        foreach(var r in Object.FindObjectsByType<MeshRenderer>()){
            if(!r.enabled||r.GetComponent<MagneticPole>()||r.GetComponentInParent<MagneticFieldZone>()) continue;
            string n=r.name;var b=r.bounds;
            Debug.Log("SURFACE "+n+" "+b);
            if(n=="物件_3"||n=="物件_5"||n=="物件_13"||n=="物件_18")continue;
            bool pad=r.GetComponentInParent<MagneticFieldButton>()||n=="物件_7"||n=="物件_22"||n.Contains("粉色");
            var mat=pad?pink:r.GetComponentInParent<MagneticClamp>()?iron:n=="物件_24"?basalt:panel;
            var mats=r.sharedMaterials;for(int i=0;i<mats.Length;i++)mats[i]=mat;r.sharedMaterials=mats;
            PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            if(n=="物件_14"||n=="物件_15")Deck(r.transform,b);
        }
        foreach(var p in Object.FindObjectsByType<MagneticPole>()){
            var t=p.transform;
            var core=p.GetComponent<MeshRenderer>();
            core.enabled=false;
            var inner=Part(t,"Core",p.GetComponent<MeshFilter>().sharedMesh,iron);
            inner.transform.localScale=Vector3.one*.969f;
            Part(t,"Shield",shell,p.fixedNorthPole?amber:white);
            Part(t,"Rotor",rim,iron);
            var lights=Part(t,"Polarity",ring,p.Pole==MagneticPoleState.N?amber:glow);
            var fx=p.gameObject.AddComponent<FluxBall>();fx.bands=lights;fx.signal=signal;
        }
        foreach(var zone in Object.FindObjectsByType<MagneticFieldZone>()){
            foreach(var r in zone.GetComponentsInChildren<MeshRenderer>())r.enabled=false;
            var c=zone.GetComponent<BoxCollider>();
            var skin=Part(zone.transform,"Flux volume",cube,field);
            skin.transform.localPosition=c.center;skin.transform.localScale=c.size;
            skin.gameObject.AddComponent<FluxField>().zone=zone;
        }
        foreach(var button in Object.FindObjectsByType<MagneticFieldButton>()){
            var b=button.buttonCollider.bounds;
            for(int j=0;j<32;j++){
                float angle=j*11.25f;
                Box(button.transform,b.center+Vector3.up*(b.extents.y+.008f)+Quaternion.Euler(0,angle,0)*Vector3.forward*Min(b.extents.x,b.extents.z)*.78f,new Vector3(.28f,.012f,.1f),glow,angle);
            }
        }
        Lab();
        AssetDatabase.SaveAssets();
        Capture(new Vector3(45,3,-27),new Vector3(41,1,-22),"Ball");
        Capture(new Vector3(87,26,-22),new Vector3(42,6,11),"Lab");
        foreach(var sh in new[]{panel.shader,field.shader})foreach(var msg in ShaderUtil.GetShaderMessages(sh))
            if(msg.severity.ToString()=="Error")throw new System.Exception(msg.message);
        if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Save failed");
        Debug.Log("FLUX SAVED");
    }
    static void Capture(Vector3 eye,Vector3 target,string name){
        var cam=new GameObject("Review").AddComponent<Camera>();
        Optics(cam);
        cam.transform.position=eye;cam.transform.LookAt(target);cam.fieldOfView=48;
        var rt=RenderTexture.GetTemporary(1280,720,24);
        var savedTarget=RenderTexture.active;
        cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
        var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();
        File.WriteAllBytes("ArtReview/"+name+".png",tex.EncodeToPNG());
        RenderTexture.active=savedTarget;cam.targetTexture=null;
        RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);Object.DestroyImmediate(cam.gameObject);
    }
}
