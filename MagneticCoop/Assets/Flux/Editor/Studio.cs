using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;

public static partial class FluxBuild
{
    static Texture2D grain;
    static Color Hex(string s){ColorUtility.TryParseHtmlString("#"+s,out var c);return c;}
    static Texture2D GrainMap(){
        var old=AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"Tooling.asset");
        if(old)return old;
        const int w=1024;
        var tex=new Texture2D(w,w,TextureFormat.RGBA32,true,true){anisoLevel=4,wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear};
        var pixels=new Color32[w*w];
        var random=new System.Random(8122);
        float Next()=>(float)random.NextDouble();
        float Seamless(float u,float v,int f){
            float x=u*f+36,y=v*f+73;
            return Lerp(Lerp(PerlinNoise(x,y),PerlinNoise(x-f,y),u),Lerp(PerlinNoise(x,y-f),PerlinNoise(x-f,y-f),u),v);
        }
        for(int y=0;y<w;y++)for(int x=0;x<w;x++){
            float u=x/(float)w,v=y/(float)w;
            float baseCoat=.58f*Seamless(u,v,5)+.29f*Seamless(u,v,17)+.13f*Seamless(u,v,58);
            byte brush=(byte)(Next()*255);
            pixels[y*w+x]=new Color32((byte)(255*Clamp01(1.7f*baseCoat-.35f)),brush,0,255);
        }
        for(int s=0;s<5400;s++){
            float x=Next()*w,y=Next()*w,dir=Next()*PI;
            int length=(int)(2+Pow(Next(),4)*59);
            float gain=Next()*.73f;
            for(int k=0;k<length;k++){
                int index=(((int)x+w)%w)+w*(((int)y+w)%w);
                pixels[index].b=(byte)(255*gain*Sin(k*PI/length)*(.42f+.58f*Next()));
                x+=Cos(dir);y+=Sin(dir);
            }
        }
        tex.SetPixels32(pixels);tex.Apply(true,true);return Save(tex,"Tooling");
    }
    static Material BuildMaterial(string title,string shader,string color){
        Material mat=Mat(title);
        if(!mat)mat=Save(new Material(Shader.Find(shader)),title);
        mat.shader=Shader.Find(shader);mat.SetColor("_BaseColor",Hex(color));
        if(mat.HasProperty("_Grain"))mat.SetTexture("_Grain",grain);
        EditorUtility.SetDirty(mat);return mat;
    }
    static Texture2D Print(string name){
        string path=dir+name+".png";
        var imp=AssetImporter.GetAtPath(path) as TextureImporter;
        if(imp.sRGBTexture||imp.wrapMode!=TextureWrapMode.Clamp){
            imp.sRGBTexture=false;imp.wrapMode=TextureWrapMode.Clamp;imp.anisoLevel=8;imp.textureCompression=TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static Material Porcelain(string title,string color,float pitch,int type){
        var m=BuildMaterial(title,"Flux/Porcelain",color);
        m.SetFloat("_Size",pitch);m.SetFloat("_Type",type);return m;
    }
    static Material Orb(string title,string color,int layer,int id){
        var m=BuildMaterial(title,"Flux/Orbital",color);
        m.SetTexture("_ID",Print("ID"));m.SetFloat("_Layer",layer);m.SetFloat("_Serial",id);
        m.SetColor("_EmissionColor",new Color(2.6f,.24f,.018f));
        return m;
    }
    static void Lighting(){
        var sun=GameObject.Find("Directional Light").GetComponent<Light>();
        Debug.Log("STUDIO "+GraphicsSettings.currentRenderPipeline+" baked="+LightmapSettings.lightmaps.Length+" "+sun.lightmapBakeType);
        Debug.Log("Volumes "+VolumeManager.instance.globalDefaultProfile+" / "+VolumeManager.instance.qualityDefaultProfile);
        sun.transform.rotation=Quaternion.Euler(67,-22,0);
        sun.useColorTemperature=true;sun.colorTemperature=5850;sun.intensity=1.16f;
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=Hex("9CB5CC");
        RenderSettings.ambientEquatorColor=Hex("64798D");
        RenderSettings.ambientGroundColor=Hex("3B424C");
        sun.shadows=LightShadows.Soft;sun.shadowStrength=.84f;
        sun.GetUniversalAdditionalLightData().softShadowQuality=SoftShadowQuality.High;
        var volume=GameObject.Find("Global Volume").GetComponent<Volume>();
        const string path=dir+"Optics.asset";
        var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if(!profile){
            AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(volume.sharedProfile),path);
            profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        }
        volume.sharedProfile=profile;
        T Get<T>() where T:VolumeComponent{
            if(!profile.TryGet(out T effect)){
                effect=profile.Add<T>();
                AssetDatabase.AddObjectToAsset(effect,profile);
            }
            effect.active=true; EditorUtility.SetDirty(effect);return effect;
        }
        Get<Tonemapping>().mode.Override(TonemappingMode.ACES);
        var grade=Get<ColorAdjustments>();
        grade.postExposure.Override(.025f);
        grade.contrast.Override(4);
        grade.saturation.Override(-4);
        RenderSettings.fog=true;RenderSettings.fogColor=Hex("6E8CA4");
        RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.0068f;
        var bloom=Get<Bloom>();
        TuneBloom(bloom);
        bloom.highQualityFiltering.Override(true);
        Get<Vignette>().intensity.Override(.16f);
        EditorUtility.SetDirty(volume);EditorUtility.SetDirty(profile);
        foreach(var cam in Object.FindObjectsByType<Camera>()) Optics(cam);
        Debug.Log($"KEY {sun.transform.eulerAngles} {sun.intensity} {sun.shadowStrength} {sun.colorTemperature} {RenderSettings.ambientMode} {RenderSettings.fogDensity} {Get<Tonemapping>().mode.value} {bloom.intensity.value}");
    }
    static void TuneBloom(Bloom bloom){
        // Override explicitly, since disabling this volume restores URP's default bloom.
        bloom.active=true;
        bloom.intensity.Override(.035f);
        bloom.threshold.Override(1.23f);
        bloom.scatter.Override(.32f);
        bloom.clamp.Override(1.9f);
        EditorUtility.SetDirty(bloom);
    }
    static void Optics(Camera cam){
        var data=cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing=true;
        data.stopNaN=true;
        data.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        data.antialiasingQuality=AntialiasingQuality.High;
        data.dithering=true;
        EditorUtility.SetDirty(data);
    }
    static void Dressing(){
        var trim=Mat("Titanium"); var ice=Mat("Ice"); var hazard=Mat("Hazard");
        var sign=BuildMaterial("Identification","Flux/Marking","EEF7FA");
        sign.SetTexture("_Pattern",Print("Bay"));sign.SetColor("_Back",Hex("17212B"));sign.SetFloat("_Glow",.46f);
        var stamp=BuildMaterial("Launch print","Flux/Marking","D8E2DEB8");
        stamp.SetTexture("_Pattern",Print("Runway"));stamp.SetColor("_Back",Color.clear);
        var strip=Finish("Luma","B5ECFF",.08f,.94f);
        var belt=Finish("Expansion","182534",.52f);
        var cornice=Finish("Satin","657485",.52f);
        var marker=Finish("Running amber","FF8D32",.08f,.81f);
        if(GameObject.Find("07   /   Infrastructure"))return;
        var structure=new GameObject("07   /   Infrastructure").transform;
        structure.SetParent(room,false);
        var quad=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        void Label(Material m,Vector3 p,Vector3 scale,Quaternion rot){
            var r=Part(structure,m.name,quad,m);
            r.shadowCastingMode=ShadowCastingMode.Off;
            r.transform.position=p;r.transform.rotation=rot;r.transform.localScale=scale;
        }
        // Replace the early simple seven segment placards with printed signs.
        foreach(var r in room.GetComponentsInChildren<MeshRenderer>()){
            var pos=r.bounds.center;
            if((Abs(pos.x-23.59f)<.14f || Abs(pos.x-81.78f)<.14f)&&Abs(Abs(pos.z)-30)<5.8f)
                r.enabled=false;
        }
        for(int s=-1;s<=1;s+=2){
            float x=s>0?81.80f:23.56f;
            void Wall(float depth,float y,float z,float thick,float height,float length,Material m){
                Box(structure,new Vector3(x-depth*s,y,z),new Vector3(thick,height,length),m);
            }
            Wall(.12f,1,-4,.38f,1.95f,105,belt);
            Wall(.31f,1.98f,-4,.19f,.13f,105,cornice);
            Wall(.325f,.33f,-4,.04f,.044f,105,ice);
            Wall(.12f,17.3f,-4,.42f,1.65f,105,belt);
            for(int j=-4;j<=4;j++){
                float z=j*12-4;
                Wall(.25f,10,z+5.94f,.55f,20,.37f,trim);
                Wall(.47f,7,z+5.94f,.21f,10,.19f,cornice);
                Wall(.62f,2.8f,z+5.94f,.17f,1.6f,.25f,marker);
                Wall(.18f,14.1f,z,.42f,3.67f,10.9f,belt);
                Wall(.4f,12.23f,z,.63f,.18f,11.1f,trim);
                for(int k=-2;k<=2;k++){
                    Wall(.411f,14.1f,z+k*2,.1f,2.93f,1.875f,trim);
                    Wall(.478f,15.41f,z+k*2,.06f,.14f,1.65f,strip);
                    Wall(.48f,12.78f,z+k*2,.09f,.055f,1.76f,cornice);
                    Wall(.319f,1.3f,z+k*2,.076f,.25f,1.93f,trim);
                }
                Wall(.45f,11.95f,z,.39f,.225f,6.97f,strip);
                if(j%2==0)Wall(.17f,2.35f,z,.22f,.2f,6,hazard);
            }
            foreach(int bay in new[]{-1,1}){
                float z=bay*30;
                Wall(.68f,7.25f,z,.49f,8.82f,8.82f,trim);
                Label(sign,new Vector3(x-s*.939f,7.25f,z),Vector3.one*8.51f,Quaternion.Euler(0,s*90,0));
                Wall(.93f,2.94f,z,.15f,.133f,8.6f,marker);
            }
            var labelPos=s==1?new Vector3(71.24f,.118f,25.4f):new Vector3(41.52f,.118f,-38.4f);
            Label(stamp,labelPos,new Vector3(4.65f,2.325f,1),Quaternion.Euler(90,s==1?180:0,0));
        }
        for(int s=-1;s<=1;s+=2){
            var p=new Vector3(53,11,s*62-4);
            Box(structure,p,new Vector3(59,8,.8f),belt);
            for(int k=-4;k<=4;k++){
                var q=p+Vector3.right*k*6;
                Box(structure,q-Vector3.forward*s*.7f,new Vector3(5.42f,6,.64f),trim);
                Box(structure,q-Vector3.forward*s*1.1f+Vector3.up*2.5f,new Vector3(4.32f,.19f,.12f),strip);
                Box(structure,q-Vector3.forward*s*1.1f+Vector3.up*.05f,new Vector3(.1f,5,.12f),cornice);
                Box(structure,q-Vector3.forward*s*1.1f-Vector3.up*2.8f,new Vector3(5.31f,.14f,.12f),cornice);
                Box(structure,q-Vector3.up*7,new Vector3(.44f,6.2f,.62f),trim);
            }
        }
        // Do not let non-physical ceiling trims eclipse the key.
        foreach(var r in structure.GetComponentsInChildren<MeshRenderer>())
            if(r.bounds.center.y>12)r.shadowCastingMode=ShadowCastingMode.Off;
    }
    static void Substrates(){
        grain=GrainMap();
        var floors=Porcelain("Carbon","414E5B",2.6f,1);
        var surface=Porcelain("Ceramic","BDC6C7",2.4f,0);
        var walls=Porcelain("Bulkhead","A0B0B8",3,2);
        var ramp=Porcelain("Slipway","AAB6BC",2.03f,3);
        var dark=Porcelain("Anthracite","304050",3,2);
        var shieldA=Orb("A - Zircon","CFD4CF",0,0);
        var shieldB=Orb("B - Zircon","B5CCDB",0,1);
        var key=Orb("N1 - Saffron","F29627",0,2);
        var rotor=Orb("Tread","283645",1,0);
        var inner=Orb("Bearing","14202B",2,0);
        var conduct=Orb("Emitter","FF8620",3,0);
        var iris=BuildMaterial("Switch","Flux/Socket","F14989");
        var lockPad=BuildMaterial("Lock","Flux/Socket","FF4B86");lockPad.SetFloat("_Clamp",1);
        foreach(var r in Object.FindObjectsByType<MeshRenderer>()){
            if(!r.enabled)continue;
            Material mat=null;
            if(r.name=="物件_24")mat=floors;
            if(r.name=="台1 (4)"||r.name=="台1 (5)")mat=walls;
            if(r.name=="物件_17"||r.name=="物件_11")mat=ramp;
            if(r.transform.parent==room && r.sharedMaterial==floors)mat=dark;
            if(r.transform.parent==room && r.sharedMaterial==surface)mat=walls;
            if(mat){
                var materials=r.sharedMaterials;
                for(int k=0;k<materials.Length;k++)materials[k]=mat;
                r.sharedMaterials=materials;
                if(PrefabUtility.IsPartOfPrefabInstance(r))PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
        }
        foreach(var fx in Object.FindObjectsByType<FluxBall>()){
            var p=fx.GetComponent<MagneticPole>();
            fx.slot=p.fixedNorthPole?2:p.name=="plyerA"?0:1;
            void Coat(string name,Material m)=>fx.transform.Find(name).GetComponent<Renderer>().sharedMaterial=m;
            Coat("Shield",fx.slot==0?shieldA:fx.slot==1?shieldB:key);
            Coat("Core",inner);Coat("Rotor",rotor);Coat("Polarity",conduct);
            EditorUtility.SetDirty(fx);
        }
        foreach(var button in Object.FindObjectsByType<MagneticFieldButton>()){
            if(button.name=="button1") continue;
            foreach(var r in button.GetComponentsInChildren<Renderer>())if(r.name=="Ice")r.enabled=false;
            Face(button.buttonCollider,iris,button,null);
        }
        foreach(var latch in Object.FindObjectsByType<MagneticClamp>()) Face(latch.contactPlate,lockPad,null,latch);
    }
    static void Face(BoxCollider c,Material m, MagneticFieldButton button, MagneticClamp latch){
        if(c==null || c.GetComponentInChildren<FluxSocket>())return;
        Vector3 s=c.bounds.size;
        var t=Part(null,"Telemetry",cube,m).transform;
        t.position=c.bounds.center+Vector3.up*(s.y*.5f+.005f);
        t.localScale=new Vector3(s.x*.985f,.009f,s.z*.985f);
        t.SetParent(c.transform,true);
        var socket=t.gameObject.AddComponent<FluxSocket>();socket.button=button;socket.latch=latch;
    }
    public static void Studio(){
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        room=GameObject.Find("FLUX   /   Chamber 07").transform;
        cube=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        Lighting();Substrates();Dressing();AssembleEffects();Fabricate();BatchRoom();
        foreach(var shader in new[]{"Flux/Porcelain","Flux/Socket","Flux/Orbital","Flux/Signal","Flux/Marking"})
            foreach(var msg in ShaderUtil.GetShaderMessages(Shader.Find(shader)))
                if(msg.severity.ToString()=="Error")throw new System.Exception(shader+" "+msg.message);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Save failed");
        Review();
    }
}
