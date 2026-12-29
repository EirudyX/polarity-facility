using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using static UnityEngine.Mathf;
public static partial class FluxBuild {
    static Material Mat(string key)=>AssetDatabase.LoadAssetAtPath<Material>(dir+key+".mat");
    static void Detail(){
        room=GameObject.Find("FLUX   /   Chamber 07").transform;
        cube=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        iron=Mat("Titanium");glow=Mat("Ice");amber=Mat("Hazard");white=Mat("Enamel");
        foreach(var r in room.GetComponentsInChildren<Renderer>())
            if(r.bounds.center.y>40) r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        foreach(var r in Object.FindObjectsByType<MeshRenderer>()){
            if(!r.enabled)continue;
            var b=r.bounds;
            if(r.name=="物件_1"||r.name=="物件_4")Deck(r.transform,b);
            if(r.name=="物件_11"||r.name=="物件_17"){
                float sign=r.name=="物件_11"?-1:1;
                var mesh=r.GetComponent<MeshCollider>();
                for(int j=-1;j<=1;j+=2)
                for(int i=0;i<18;i++){
                    Vector3 start=b.center+new Vector3(j*3.56f,6,sign*(i*.65f-5.6f));
                    if(mesh && mesh.Raycast(new Ray(start,Vector3.down),out var hit,14)){
                        var t=Part(null,"Launch rail",cube,i%4==0?glow:amber).transform;
                        t.position=hit.point+Vector3.up*.014f;
                        t.rotation=Quaternion.FromToRotation(Vector3.up,hit.normal);
                        t.localScale=new Vector3(.16f,.024f,.54f);
                        t.SetParent(r.transform,true);
                    }
                }
            }
            if(r.name.Contains("_外观")&&r.GetComponentInParent<MagneticClamp>()){
                for(int i=-1;i<=1;i+=2)
                    Box(r.transform,b.center+new Vector3(.65f*i,b.extents.y+.009f,0),new Vector3(.065f,.014f,1.42f),glow);
                Box(r.transform,b.center+Vector3.up*(b.extents.y+.006f),new Vector3(1.1f,.01f,1.76f),white);
            }
        }
        for(int s=-1;s<=1;s+=2){
            float x=s==1?81.78f:23.59f;
            for(int bay=-1;bay<=1;bay+=2){
                Vector3 p=new Vector3(x,10,bay*30);
                Box(room,p,new Vector3(.08f,12,11),iron);
                void Mark(float u,float y,float w,float h,Material m){
                    Box(room,p+new Vector3(-s*.07f,y,s*u),new Vector3(.05f,h,w),m);
                }
                Mark(-2,3,3.4f,.65f,white);Mark(-2,-3,3.4f,.65f,white);
                Mark(-3.4f,0,.6f,6,white);Mark(-.6f,0,.6f,6,white);
                Mark(2,3,3.4f,.65f,white);Mark(3.4f,0,.6f,6,white);
                Mark(0,-4.45f,7.4f,.18f,amber);
                for(int i=0;i<9;i++) Mark(-3.5f+i*.35f,4.48f,.15f,.44f,glow);
            }
        }
    }
    public static void Review(){
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        if(!GameObject.Find("Launch rail")){ Detail(); EditorSceneManager.SaveScene(scene); }
        var a=GameObject.Find("plyerA");var b=GameObject.Find("plyerB");
        var p=a.transform.position;
        void Invoke(object target,string method)=>target.GetType().GetMethod(method,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(target,null);
        foreach(var ball in Object.FindObjectsByType<FluxBall>())Invoke(ball,"OnEnable");
        foreach(var field in Object.FindObjectsByType<FluxField>()){Invoke(field,"Awake");Invoke(field,"LateUpdate");}
        Capture(p+Vector3.back*3,p,"Warm");
        Capture(p+new Vector3(1.6f,.86f,-1.65f),p,"Ball");
        Capture(p+new Vector3(0,2.5f,7),p+Vector3.up*.5f,"Track");
        Capture(new Vector3(58,19,-17),new Vector3(39,7,17),"Lab");
        Capture(new Vector3(44,12,-43),new Vector3(39,8,16),"Approach");
        Capture(b.transform.position+new Vector3(4,3,-4),b.transform.position,"Clasp");
        Capture(new Vector3(68,11,-34),new Vector3(74,7,-28),"N1");
        p.y=.605f;
        a.transform.position=p;
        b.transform.position=p+Vector3.right*4;
        var fx=a.GetComponent<FluxBall>();
        var testZone=GameObject.Find("磁场2_按钮控制").GetComponent<MagneticFieldZone>();
        var testSkin=testZone.GetComponentInChildren<FluxField>();
        testZone.ForcePaused=true;
        Invoke(testSkin,"LateUpdate");
        Capture(new Vector3(58,19,-17),new Vector3(39,7,17),"Paused");
        testZone.ForcePaused=false;
        testZone.transform.rotation=Quaternion.FromToRotation(testZone.northDirection,Vector3.down)*testZone.transform.rotation;
        testZone.northDirection=Vector3.down;
        Invoke(testSkin,"LateUpdate");
        Capture(new Vector3(58,19,-17),new Vector3(39,7,17),"Lift");
        foreach(var state in new[]{MagneticPoleState.S,MagneticPoleState.N,MagneticPoleState.None}){
            b.GetComponent<MagneticPole>().pole=state;
            foreach(var f in Object.FindObjectsByType<FluxBall>()) Invoke(f,"LateUpdate");
            int n=0;
            foreach(var line in Object.FindObjectsByType<LineRenderer>())if(line.enabled&&line.name.StartsWith("Flux "))n++;
            Debug.Log("TEST "+state+" lines="+n);
            if(n!=(state==MagneticPoleState.None?0:3))throw new System.Exception("Incorrect line count");
            Capture(p+new Vector3(2,1.7f,-4),p+Vector3.right*2,state.ToString());
            if(state==MagneticPoleState.S)Split(p);
        }
        var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        typeof(FluxBall).GetMethod("Flash",flags).Invoke(fx,new object[]{p-Vector3.up*.5f,Vector3.up,.83f,true});
        typeof(FluxBall).GetField("elapsed",flags).SetValue(fx,.144f);
        Invoke(fx,"LateUpdate");
        Capture(p+new Vector3(1.6f,1.35f,-2.5f),p,"Impact");
        b.GetComponent<MagneticPole>().pole=MagneticPoleState.S;
        b.transform.position=GameObject.Find("磁场1").GetComponent<BoxCollider>().bounds.center;
        a.transform.position=b.transform.position+Vector3.right*13;
        foreach(var ball in Object.FindObjectsByType<FluxBall>())Invoke(ball,"LateUpdate");
        foreach(var line in Object.FindObjectsByType<LineRenderer>())if(line.enabled && line.name.StartsWith("Flux ") && (line.transform.parent==b.transform || (line.transform.parent==a.transform && Vector3.Distance(line.GetPosition(32),b.transform.position)<1)))throw new System.Exception("Field suppression");
        Debug.Log("REVIEW COMPLETE");
    }
    static void Split(Vector3 p){
        var rt=RenderTexture.GetTemporary(1600,900,24);
        foreach(var cam in Object.FindObjectsByType<Camera>()){
            if(!cam.GetComponent<ThirdPersonCamera>())continue;
            Vector3 center=p+Vector3.right*(cam.rect.x<.1?0:4);
            Debug.Log("SPLIT "+cam+" "+cam.rect+" "+cam.GetComponent<ThirdPersonCamera>().target);
            cam.transform.position=center+new Vector3(cam.rect.x<.1?-3:3,2.5f,-5);
            cam.transform.LookAt(p+Vector3.right*2+Vector3.up*.28f);
            cam.targetTexture=rt;
            cam.Render();
            cam.targetTexture=null;
        }
        RenderTexture.active=rt;
        var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();
        System.IO.File.WriteAllBytes("ArtReview/Split.png",tex.EncodeToPNG());
        RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);
    }
}


