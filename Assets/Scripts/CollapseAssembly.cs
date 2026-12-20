using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static PolarityFacility.CollapseCourse;

namespace PolarityFacility
{
    public sealed partial class CollapseRun
    {
        private readonly Dictionary<string,Mesh> parts=new Dictionary<string,Mesh>();
        private readonly Dictionary<(Color,float),Material> finishes=new Dictionary<(Color,float),Material>();
        private readonly List<(Transform head,Transform[] stages)> cylinders=new List<(Transform,Transform[])>();
        private readonly Transform[] releasePulse=new Transform[2];
        private readonly Transform[] curtains=new Transform[2], locks=new Transform[2];
        private readonly Transform[,] jaws=new Transform[2,2];
        private readonly float[] unlockAt={-1,-1};
        private Shader assemblyShader;

        private void LoadKit()
        {
            assemblyShader=Resources.Load<Shader>("CollapseKitSurface");
            var data=Resources.Load<TextAsset>("CollapseKit");
            if(!assemblyShader || !data)throw new InvalidDataException("Missing CollapseKit resources");
            using var read=new BinaryReader(new MemoryStream(data.bytes));
            int count=read.ReadInt32();
            for(int j=0;j<count;j++)
            {
                string key=read.ReadString();
                int length=read.ReadInt32();
                var mesh=new Mesh{name=key};
                var v=new Vector3[length];
                var normals=new Vector3[length];
                var colors=new Color32[length];
                var indices=new int[length];
                for(int i=0;i<length;i++)
                {
                    v[i]=new Vector3(read.ReadSingle(),read.ReadSingle(),read.ReadSingle());
                    normals[i]=new Vector3(read.ReadSingle(),read.ReadSingle(),read.ReadSingle());
                    colors[i]=new Color32(read.ReadByte(),read.ReadByte(),read.ReadByte(),read.ReadByte());
                    indices[i]=i-i%3+2-i%3;
                }
                mesh.vertices=v;
                mesh.normals=normals;
                mesh.colors32=colors;
                mesh.triangles=indices;
                mesh.UploadMeshData(true);
                parts.Add(key,mesh);
            }
        }

        private Material Finish(Color accent,float gain)
        {
            if(finishes.TryGetValue((accent,gain),out var result))return result;
            result=new Material(assemblyShader);
            result.SetColor("_Accent",accent);
            result.SetFloat("_Gain",gain);
            finishes.Add((accent,gain),result);
            return result;
        }

        private Transform Part(Transform parent,string key,Vector3 at,Color accent,float gain=1)
        {
            var obj=Child(key,parent);
            obj.localPosition=at;
            obj.gameObject.AddComponent<MeshFilter>().sharedMesh=parts[key];
            var renderer=obj.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=Finish(accent,gain);
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return obj;
        }

        private Transform CylinderKit(Transform root,float x,float y)
        {
            Part(root,"ram",new Vector3(x,y,2),Amber);
            var stages=new Transform[4];
            for(int i=0;i<4;i++)stages[i]=Part(root,"ram.Sleeve"+i,new Vector3(x,y,2),Amber);
            var head=Child("Push axis",root);
            head.localPosition=new Vector3(x,y,2);
            // Model nose z=-1.063, physics plane z=-0.60.
            Part(head,"ram.Head",new Vector3(0,0,.463f),Positive);
            cylinders.Add((head,stages));
            return head;
        }

        private void BuildStation(int i,Transform gate)
        {
            curtains[i]=Child("Retracting phase field",gate);
            var mount=Child("Mechanical interlock",gate);
            mount.localPosition=new Vector3(0,3.05f,-1.95f);
            mount.localScale=Vector3.one*.57f;
            releasePulse[i]=LightCard(mount,new Vector3(0,0,-.65f),1,1,Mint,1);
            locks[i]=Part(mount,"lock",Vector3.zero,Gold);
            Part(mount,"lock.Timer",Vector3.zero,Gold);
            for(int k=0;k<2;k++)
                jaws[i,k]=Part(mount,k==0?"lock.Jaw-1":"lock.Jaw1",Vector3.zero,Gold);
        }

        private void AnimateAssemblies()
        {
            for(int i=cylinders.Count-1;i>=0;i--)
            {
                var (head,stages)=cylinders[i];
                if(!head){cylinders.RemoveAt(i);continue;}
                if(!head.gameObject.activeInHierarchy)continue;
                float extension=2-head.localPosition.z;
                for(int k=0;k<4;k++)
                {
                    var p=stages[k].localPosition;
                    p.z=2-extension*(k+1)*.20f;
                    stages[k].localPosition=p;
                }
                bool blocked=PistonIsExtended(head.localPosition.z);
                head.GetChild(0).GetComponent<MeshRenderer>().sharedMaterial=Finish(blocked?Positive:Mint,1);
            }
            for(int j=0;j<2;j++)
            {
                bool open=(course.Locks&(1<<j))!=0;
                if(!open)unlockAt[j]=-1;
                else if(unlockAt[j]<0 || course.Time<unlockAt[j])unlockAt[j]=course.Time;
                float u=open?Mathf.SmoothStep(0,1,(course.Time-unlockAt[j])/.23f):0;
                releasePulse[j].gameObject.SetActive(open && u<1 && !reducedShake);
                releasePulse[j].localScale=Vector3.one*(2+u*4);
                curtains[j].gameObject.SetActive(u<1);
                curtains[j].localScale=new Vector3(1,1-u,1);
                curtains[j].localPosition=Vector3.up*(4.2f*u);
                for(int k=0;k<2;k++)jaws[j,k].localPosition=Vector3.right*((k==0?-1:1)*u*.65f);
                locks[j].GetComponent<MeshRenderer>().sharedMaterial=Finish(open?Mint:Gold,1);
            }
        }
    }
}

