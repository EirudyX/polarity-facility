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
            const float BayX=9.3f,BayZ=9.25f;
            static readonly int[][] locations={new[]{1},new[]{4,5},new[]{8,9,10}};
            // Local X follows the tangent, Z follows the radius. Face the approach lane.
            static float Heading(int h)
            {
                if(Array.IndexOf(practiceIds,h)<0)return 0;
                float a=V.SignedAngle(V.forward,P[h]-C,V.up);
                return h<=5?DeltaAngle(180,a):a;
            }
            static Quaternion Basis(int h)=>Quaternion.Euler(0,Heading(h),0);
            static V Site(int h,V offset)=>P[h]+Basis(h)*offset;
            static V Offset(int h,V p)=>Quaternion.Inverse(Basis(h))*(p-P[h]);
            static bool OnBay(V p)
            {
                foreach(int id in practiceIds)
                {
                    var local=Offset(id,p);
                    if(Abs(local.x)<BayX+.15f&&Abs(local.z)<BayZ+.15f)return true;
                }
                return false;
            }
            static List<V> Clip(List<V> polygon,V normal,float edge)
            {
                var result=new List<V>();
                if(polygon.Count==0)return result;
                V last=polygon[polygon.Count-1];
                float previous=V.Dot(last,normal)-edge;
                foreach(V point in polygon)
                {
                    float value=V.Dot(point,normal)-edge;
                    if((previous<0)!=(value<0))result.Add(V.Lerp(last,point,previous/(previous-value)));
                    if(value>=0)result.Add(point);
                    last=point;previous=value;
                }
                return result;
            }
            void Terrace(int level,Color trim)
            {
                float r=radii[level];
                // Insert the four exact corner directions to keep the rail flush with
                // the tile edge even where it transitions back to a circular arc.
                var angles=new List<float>();
                for(int degree=0;degree<360;degree++)angles.Add(degree);
                foreach(int h in locations[level])
                    foreach(int side in new[]{-1,1})
                        foreach(int end in new[]{-1,1})
                            angles.Add(Repeat(V.SignedAngle(V.forward,P[h]-C,V.up)
                                +end*Atan2(BayX,r+side*BayZ)*Rad2Deg,360));
                angles.Sort();
                int n=angles.Count;
                var inside=new V[n];var outside=new V[n];
                var full=new List<V>();var faces=new List<int>();
                var verts=new List<V>();var triangles=new List<int>[]{new(),new(),new()};
                void Fill(List<V> poly,int material)
                {
                    if(poly.Count<3)return;
                    int start=verts.Count;verts.AddRange(poly);
                    for(int j=2;j<poly.Count;j++)triangles[material].AddRange(new[]{start,start+j-1,start+j});
                }
                // Clip only the visual surface. One continuous manifold supports both the
                // original enamel and the approach, without a seam under a rolling sphere.
                void Top(List<V> poly,int mat,int room)
                {
                    if(poly.Count<3)return;
                    if(room==locations[level].Length){Fill(poly,mat);return;}
                    int id=locations[level][room];V p=P[id];
                    if(D(p,poly[0])>32){Top(poly,mat,room+1);return;}
                    foreach(V axis in new[]{V.right,V.left,V.forward,V.back})
                    {
                        V normal=Basis(id)*axis;
                        float edge=V.Dot(normal,p)+(axis.x==0?BayZ:BayX);
                        Top(Clip(poly,normal,edge),mat,room+1);
                        poly=Clip(poly,-normal,-edge);
                    }
                }
                for(int i=0;i<n;i++)
                {
                    V dir=Quaternion.Euler(0,angles[i],0)*V.forward;
                    for(int side=-1;side<=1;side+=2)
                    {
                        float radius=r+side*8,nearest=float.PositiveInfinity;
                        foreach(int h in locations[level])
                        {
                            V p=P[h];
                            float angle=Abs(V.SignedAngle(dir,p-C,V.up))*Deg2Rad;
                            float edge=r+side*BayZ;
                            float delta=angle-Atan2(BayX,edge);
                            if(delta>=nearest||delta*edge>2.2f)continue;
                            nearest=delta;
                            radius=Lerp(edge/Cos(angle),r+side*8,Ease(delta*edge/2.2f));
                        }
                        (side<0?inside:outside)[i]=C+dir*radius;
                    }
                    full.Add(inside[i]);full.Add(outside[i]);
                }
                for(int i=0;i<n;i++)
                {
                    int j=(i+1)%n;
                    faces.AddRange(new[]{2*i,2*i+1,2*j,2*j,2*i+1,2*j+1});
                    Top(new List<V>{inside[i],outside[i],outside[j],inside[j]},i%6==0?1:0,0);
                    for(int side=-1;side<=1;side+=2)
                    {
                        V a=side<0?inside[i]:outside[j],z=side<0?inside[j]:outside[i];
                        Fill(new List<V>{a,z,z-U(1),a-U(1)},2);
                        int gate=side<0?directions[level]:level==0?2:directions[level-1];
                        float distance=Abs(DeltaAngle(LerpAngle(angles[i],angles[j],.5f),gate*90))*Deg2Rad*(r+8*side);
                        if(distance<2.55f||(a-z).sqrMagnitude<.00001f)continue;
                        BeamFence(a,z,b.fixtures);
                        Line(a-U(.27f),z-U(.27f),.076f,trim,b.fixtures,true);
                        if(angles[i]%8==0)
                        {
                            Box(a-U(3),new V(.48f,5.96f,.48f),Metal,b.fixtures);
                            Lamp(a+U(.94f),X(.22f,.22f,.14f),trim,b.fixtures);
                        }
                    }
                }
                var t=G("Continuous terrace "+level,V.zero);
                var mesh=new Mesh{name="Recessed workshop openings",subMeshCount=3};
                mesh.SetVertices(verts);
                for(int m=0;m<3;m++)mesh.SetTriangles(triangles[m],m);
                mesh.RecalculateNormals();b.trackMeshes.Add(mesh);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                t.gameObject.AddComponent<MeshRenderer>().sharedMaterials=new[]{b.Mat(b.deck),b.Mat(Metal),b.Mat(Dark)};
                var surface=new Mesh{name="Continuous floor"};
                surface.SetVertices(full);surface.SetTriangles(faces,0);surface.RecalculateNormals();
                t.gameObject.AddComponent<MeshCollider>().sharedMesh=surface;b.trackMeshes.Add(surface);
                foreach(int h in locations[level])Bay(h,trim);
            }
            void Bay(int h,Color trim)
            {
                Transform g=G(titles[h]+"  /  service landing",P[h],b.fixtures);
                g.rotation=Basis(h);
                Box(U(h==8?-4.8f:-.66f),X(2*BayX,2*BayZ,.98f),Dark,g);
                void Tiles(float x0,float x1,float z0,float z1)
                {
                    int nx=Max(1,RoundToInt((x1-x0)/1.16f)),nz=Max(1,RoundToInt((z1-z0)/1.06f));
                    float w=(x1-x0)/nx,d=(z1-z0)/nz;
                    Box(X((x0+x1)*.5f,(z0+z1)*.5f,-.126f),X(x1-x0,z1-z0,.144f),b.navy,g);
                    for(int i=0;i<nx;i++)for(int j=0;j<nz;j++)
                    {
                        var p=X(x0+(i+.5f)*w,z0+(j+.5f)*d,-.026f);
                        Box(p,X(w-.014f,d-.014f,.052f),(i+5*j)%7==0?b.aged:b.tile,g);
                    }
                }
                if(h==1||h==8)
                {
                    float side=h==1?5.9f:6;
                    for(int i=-1;i<=1;i+=2)
                    {
                        Tiles(i<0?-BayX:side,i<0?-side:BayX,-BayZ,BayZ);
                        // Tall pipe banks are outside the entry lanes, with matching stops.
                        Box(X(i*8.02f,7.65f,1.01f),X(2.14f,1.63f,2.05f),b.navy,g,false,true);
                        Lamp(X(i*8.02f,6.8f,1.86f),X(1.86f,.08f,.086f),Cool,g);
                    }
                    Tiles(-side,side,-BayZ,h==1?-4.625f:-4.58f);
                    Tiles(-side,side,h==1?4.625f:3.25f,BayZ);
                    if(h==8)
                    {
                        // The U rail runs over an open pit. Ground behind the threshold
                        // cannot be reached from either end or by jumping over a stop.
                        for(int d=-1;d<=1;d+=2)
                        {
                            Box(X(6.04f*d,1.28f,.29f),X(.14f,3.98f,.62f),Metal,g);
                            Lamp(X(6.04f*d,1.28f,.64f),X(.08f,3.86f,.052f),Warm,g);
                        }

                        var guard=g.gameObject.AddComponent<BoxCollider>();
                        guard.center=X(0,1.28f,1.41f);guard.size=X(12.22f,4.05f,3.1f);
                        for(int d=-1;d<=1;d+=2)
                        {
                            float z=d<0?-.68f:3.25f;
                            Line(X(-6,z,.2f),X(6,z,.2f),.13f,b.brass,g);
                            Line(X(-6,z,.37f),X(6,z,.37f),.06f,Metal,g);
                        }
                    }
                }
                else Tiles(-BayX,BayX,-BayZ,BayZ);
                for(int d=-1;d<=1;d+=2)
                {
                    Box(X(0,d*(BayZ-.2f),.013f),X(18.6f,.4f,.025f),Dark,g);
                    Lamp(X(0,d*(BayZ-.2f),.033f),X(15.2f,.062f,.018f),trim,g);
                    Box(X(9.11f*d,0,.011f),X(.36f,2*BayZ-.72f,.02f),Metal,g);
                    for(int i=-19;i<=19;i++)
                        Box(X(d*9.11f,i*.436f,.03f),X(.32f,.17f,.023f),b.ochre,g).localRotation=Quaternion.Euler(0,27*d,0);
                    for(int j=-1;j<=1;j+=2)
                    {
                        var p=X(8.85f*d,j*(BayZ-.31f));
                        Box(p-U(2.3f),X(.62f,.62f,4.58f),Metal,g);
                        Disk(p+U(.03f),.26f,.06f,b.brass,g);
                        Disk(p+U(.078f),.135f,.057f,Chalk,g,true);
                    }
                }
            }
            // Batch the stationary metalwork after construction. Colliders remain independent.

            void Batch(Transform root)
            {
                var batches=new Dictionary<Material,List<CombineInstance>>();
                foreach(var f in root.GetComponentsInChildren<MeshFilter>())
                {
                    var renderer=f.GetComponent<MeshRenderer>();
                    if(!renderer||renderer.sharedMaterials.Length!=1)continue;
                    Material m=renderer.sharedMaterial;
                    if(!batches.TryGetValue(m,out var parts))batches[m]=parts=new List<CombineInstance>();
                    parts.Add(new CombineInstance{mesh=f.sharedMesh,transform=root.worldToLocalMatrix*f.transform.localToWorldMatrix});
                    renderer.enabled=false;
                }
                foreach(var pair in batches)
                {
                    var geo=new Mesh{name="Fabricated panels",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
                    geo.CombineMeshes(pair.Value.ToArray(),true,true);
                    b.trackMeshes.Add(geo);
                    var t=G("Batch "+pair.Key.name,V.zero,root);
                    t.gameObject.AddComponent<MeshFilter>().sharedMesh=geo;
                    t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;
                }
            }
        }
    }
}
