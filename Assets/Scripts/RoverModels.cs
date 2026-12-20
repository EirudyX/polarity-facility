using System.Collections.Generic;
using System.IO;
using UnityEngine;


namespace PolarityFacility
{
    public sealed partial class DetachPodRun
    {
        private readonly Dictionary<string,Mesh> roverMeshes=new Dictionary<string,Mesh>();
        private readonly Dictionary<(Color,float),Material> finishes=new Dictionary<(Color,float),Material>();
        private Shader assemblyShader;

        private void LoadKit()
        {
            assemblyShader=Resources.Load<Shader>("CollapseKitSurface");
            var data=Resources.Load<TextAsset>("RoverKit");
            if(!assemblyShader || !data)throw new InvalidDataException("Missing RoverKit resources");
            using var read=new BinaryReader(new MemoryStream(data.bytes));
            int count=read.ReadInt32();
            for(int j=0;j<count;j++)
            {
                string key=read.ReadString();
                int length=read.ReadInt32();
                var mesh=Own(new Mesh{name=key});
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
                roverMeshes.Add(key,mesh);
            }
        }

        private Material RoverFinish(Color accent,float gain)
        {
            if(finishes.TryGetValue((accent,gain),out var result))return result;
            result=Own(new Material(assemblyShader));
            result.SetColor("_Accent",accent);
            result.SetFloat("_Gain",gain);
            finishes.Add((accent,gain),result);
            return result;
        }

        private Transform VehiclePart(Transform parent,string key,Vector3 at,Color accent,float gain=1)
        {
            var obj=Child(key,parent);
            obj.localPosition=at;
            obj.gameObject.AddComponent<MeshFilter>().sharedMesh=roverMeshes[key];
            var renderer=obj.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=RoverFinish(accent,gain);
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return obj;
        }

    }
}
