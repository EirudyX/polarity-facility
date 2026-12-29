using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using System.Linq;
using static UnityEngine.Mathf;

public static partial class FluxBuild
{
    static Material vent,finger,window;
    static void Fabricate()
    {
        vent=BuildMaterial("Louvre","Flux/Hardware","424E58");
        finger=BuildMaterial("Cuff","Flux/Hardware","CDD4CF");
        window=BuildMaterial("Sky light","Flux/Hardware","495664");
        finger.SetFloat("_Part",1);window.SetFloat("_Part",2);
        foreach(var r in Object.FindObjectsByType<MeshRenderer>()){
            if(!r.enabled)continue;
            if(r.name=="Enamel" && r.GetComponentInParent<MagneticClamp>()) r.sharedMaterial=finger;
            if(r.name=="Titanium"&&r.transform.IsChildOf(room)&&r.bounds.center.y>13&&r.bounds.center.y<14.6f&&Abs(r.bounds.size.z-1.875f)<.02f)
                r.sharedMaterial=window;
            if((r.name=="物件_14"||r.name=="物件_15")&&!r.transform.Find("Foundation"))
                Foundation(r.transform,r.bounds);
        }
    }
    static void Foundation(Transform root,Bounds b){
        var t=new GameObject("Foundation").transform;
        t.position=b.center;t.SetParent(root,true);
        var steel=Mat("Expansion");
        var strip=Mat("Ice");
        var satin=Mat("Satin");
        for(int j=0;j<=1;j++) for(int s=-1;s<=1;s+=2){
            float length=j==0?b.size.x:b.size.z;
            Vector3 normal=s*(j==0?Vector3.forward:Vector3.right);
            Vector3 center=b.center+normal*(j==0?b.extents.z:b.extents.x);
            Vector3 dir=j==0?Vector3.right:Vector3.forward;
            void Piece(float h,float u,float depth,float width,float height,float thickness,Material mat){
                Box(t,center+Vector3.up*h+dir*u+normal*depth,new Vector3(width,height,thickness),mat,j*90);
            }
            float low=-b.extents.y;
            float high=b.extents.y;
            Piece(low+.93f,0,.04f,length+.04f,1.86f,.15f,steel);
            Piece(low+1.85f,0,.16f,length+.24f,.155f,.32f,satin);
            Piece(high-.65f,0,.063f,length,.19f,.135f,steel);
            Piece(high-.657f,0,.136f,.47f*length,.061f,.038f,strip);
            int modules=Max(2,RoundToInt(length/4));
            for(int k=0;k<modules;k++){
                float w=length/modules;
                float u=(k+.5f)*w-length*.5f;
                Piece(low+1.16f,u,.179f,w*.89f,.87f,.149f,vent);
                Piece(low+.55f,u,.132f,w*.5f,.06f,.09f,strip);
            }
        }
        Combine(t);
    }
    // Keep only static decoration in these batches. Use separate groups by wall to allow frustum culling.
    static void Combine(Transform scope){
        var sources=scope.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled && r.sharedMaterials.Length==1 &&
            r.GetComponent<MeshFilter>() && r.GetComponent<MeshFilter>().sharedMesh && r.GetComponent<MeshFilter>().sharedMesh.isReadable)
            .ToList();
        var groups=sources.GroupBy(r=>{
            Vector3 p=r.bounds.center;
            int bay=scope==room?(p.x<32?0:p.x>73?1:p.z<0?2:3):0;
            return (r.sharedMaterial,r.shadowCastingMode,bay);
        });
        int count=0;
        string folder=dir+"Batches";
        if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets/Flux","Batches");
        foreach(var g in groups){
            if(g.Count()<2)continue;
            var mesh=new Mesh();
            var parts=g.Select(r=>new CombineInstance{
                mesh=r.GetComponent<MeshFilter>().sharedMesh,transform=scope.worldToLocalMatrix*r.transform.localToWorldMatrix
            }).ToArray();
            mesh.CombineMeshes(parts,true,true);
            var label=scope==room?(scope.name.StartsWith("FLUX")?"Chamber":scope.name.StartsWith("08")?"08Hall":"08Trim"):scope.parent.name+"-"+scope.name;
            var name=label+" "+g.Key.sharedMaterial.name+" "+g.Key.bay+" "+g.Key.shadowCastingMode;
            var output=Save(mesh,"Batches/"+name);
            var combined=Part(scope,name,output,g.Key.sharedMaterial);
            combined.shadowCastingMode=g.Key.shadowCastingMode;
            foreach(var r in g)r.enabled=false;
            count+=g.Count()-1;
        }
        Debug.Log("BATCH "+scope.name+" removed "+count+" drawables");
    }
    static void BatchRoom(){
        if(room.Find("Batched"))return;
        Combine(room);
        new GameObject("Batched").transform.SetParent(room,false);
    }
    public static void RefreshChamber(){
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        room=GameObject.Find("FLUX   /   Chamber 07").transform;
        foreach(var r in room.GetComponentsInChildren<MeshRenderer>()){
            var pos=r.bounds.center;
            r.enabled=!r.name.StartsWith("Chamber ") &&
                !((Abs(pos.x-23.59f)<.14f || Abs(pos.x-81.78f)<.14f)&&Abs(Abs(pos.z)-30)<5.8f);
        }
        Combine(room);
        AssetDatabase.SaveAssets();
        Review();
        BuildCourse();
    }
}
