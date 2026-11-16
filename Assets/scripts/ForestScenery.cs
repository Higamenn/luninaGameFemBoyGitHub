using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class ForestScenery : MonoBehaviour
{
    NatureLibrary library;
    Material ground, grass, rays;
    public void Initialize(NatureLibrary assets)
    {
        library=assets;
        ground=Surface("forest_ground_04",new Color(.56f,1.12f,.48f),.3f);
        grass=new Material(Resources.Load<Shader>("Nature/Shaders/Grass"));
        rays=new Material(Resources.Load<Shader>("Nature/Shaders/SunShaft"));
        rays.SetColor("_BaseColor",new Color(1.4f,1.13f,.61f,.09f));
    }
    public static Material Surface(string texture,Color color,float tiling)
    {
        var material=new Material(Resources.Load<Shader>("Nature/Shaders/Meadow"));
        material.SetTexture("_BaseMap",Resources.Load<Texture2D>("Nature/Textures/"+texture+"_Diffuse"));
        material.SetTexture("_BumpMap",Resources.Load<Texture2D>("Nature/Textures/"+texture+"_nor_gl"));
        material.SetColor("_BaseColor",color); material.SetFloat("_Tiling",tiling);
        return material;
    }
    public static float Height(float x,float z)
    {
        float edge=Mathf.SmoothStep(0,1,Mathf.Clamp01((Mathf.Abs(x)-5)/15));
        return -.07f+edge*(.6f+Mathf.PerlinNoise(x*.035f,z*.032f)*4);
    }
    public void Populate(Transform root,float length)
    {
        var rng=new System.Random(713+(int)root.position.z*59);
        float R(float a,float b)=>(float)(a+rng.NextDouble()*(b-a));
        for(int side=-1;side<=1;side+=2)
        {
            Terrain(root,side,length);
            for(int i=0;i<8;i++)
            {
                float x=side*(i<4 ? R(5.9f,11) : R(13,32));
                float z=R(.5f,length-.5f);
                var tree=library.Spawn("tree_small_02",root,new Vector3(x,Height(x,root.position.z+z),z),R(8.5f,14.5f),R(0,360));
                tree.transform.localRotation=Quaternion.Euler(0,R(0,360),side*R(0,8));
            }
            for(int i=0;i<16;i++)
            {
                float x=side*R(4.85f,14),z=R(0,length);
                library.Spawn("fern_02",root,new Vector3(x,Height(x,root.position.z+z),z),R(.45f,1.1f),R(0,360));
            }
            for(int i=0;i<10;i++)
            {
                float x=side*R(4.6f,9),z=R(0,length);
                library.Spawn("flower_heliophila",root,new Vector3(x,Height(x,root.position.z+z),z),R(.32f,.75f),R(0,360));
            }
            for(int i=0;i<7;i++)
            {
                float x=side*R(5.2f,17),z=R(0,length);
                library.Spawn("rock_moss_set_01",root,new Vector3(x,Height(x,root.position.z+z)-.05f,z),R(.35f,1.9f),R(0,360),rng.Next(6));
            }
            for(int i=0;i<3;i++)
            {
                float x=side*R(17,34),z=R(0,length);
                library.Spawn("rock_moss_set_01",root,new Vector3(x,Height(x,root.position.z+z)-1,z),R(3.5f,8),R(0,360),rng.Next(6));
            }
            float sx=side*R(5.5f,9),sz=R(2,length-2);
            library.Spawn("tree_stump_01",root,new Vector3(sx,Height(sx,root.position.z+sz),sz),R(.65f,1.2f),R(0,360));
            if(rng.NextDouble()<.65)
                library.Spawn("dead_tree_trunk",root,new Vector3(side*R(7,12),.1f,R(3,length-3)),R(3,5),R(-40,40));
        }
        Grass(root,length,rng);
        for(int i=0;i<3;i++)
        {
            float z=R(0,length);
            Vector3 top=new Vector3(R(7,12),R(11,16),z-4);
            Vector3 end=top+new Vector3(-.55f,-1,.5f)*top.y;
            Beam(root,top,end,R(.3f,.65f),R(1.4f,2.6f));
        }
    }
    void Terrain(Transform root,int side,float length)
    {
        const int width=12,depth=8;
        var vertices=new Vector3[(width+1)*(depth+1)];
        var triangles=new List<int>();
        for(int z=0;z<=depth;z++)
            for(int x=0;x<=width;x++)
            {
                float px=side*Mathf.Lerp(4.5f,45,x/(float)width),pz=length*z/depth;
                vertices[z*(width+1)+x]=new Vector3(px,Height(px,pz+root.position.z),pz);
                if(x<width && z<depth)
                {
                    int a=z*(width+1)+x,b=a+1,c=a+width+1,d=c+1;
                    if(side>0) triangles.AddRange(new[]{a,c,b,b,c,d});
                    else triangles.AddRange(new[]{a,b,c,b,d,c});
                }
            }
        var mesh=new Mesh { name="GeneratedForestTerrain" };
        mesh.vertices=vertices; mesh.SetTriangles(triangles,0); mesh.RecalculateNormals();
        MeshObject(root,mesh,ground);
    }
    void Grass(Transform root,float length,System.Random rng)
    {
        var vertices=new List<Vector3>(); var colors=new List<Color>(); var uv=new List<Vector2>(); var triangles=new List<int>();
        float R(float a,float b)=>(float)(a+rng.NextDouble()*(b-a));
        for(int i=0;i<1100;i++)
        {
            int side=i%2==0 ? -1 : 1;
            float x=side*R(4.55f,i%4==0 ? 22 : 11),z=R(0,length),h=R(.18f,.68f),w=R(.025f,.07f);
            float y=Height(x,z+root.position.z);
            var p=new Vector3(x,y,z);
            Vector3 right=new Vector3(Mathf.Cos(i*2.39f),0,Mathf.Sin(i*2.39f))*w;
            Vector3 bend=new Vector3(R(-.15f,.15f),0,R(-.15f,.15f));
            int n=vertices.Count;
            vertices.AddRange(new[]{p-right,p+right,p+Vector3.up*h*.55f+ bend*.3f-right*.6f,p+Vector3.up*h*.55f+bend*.3f+right*.6f,p+Vector3.up*h+bend});
            uv.AddRange(new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(0,.55f),new Vector2(1,.55f),new Vector2(.5f,1)});
            Color tint=Color.Lerp(new Color(.66f,.8f,.48f),new Color(1.16f,1.08f,.65f),R(0,1));
            for(int v=0;v<5;v++) colors.Add(tint);
            triangles.AddRange(new[]{n,n+2,n+1,n+1,n+2,n+3,n+2,n+4,n+3});
        }
        var mesh=new Mesh { name="GeneratedWindGrass" };
        mesh.SetVertices(vertices); mesh.SetTriangles(triangles,0); mesh.SetColors(colors); mesh.SetUVs(0,uv); mesh.RecalculateNormals();
        var go=MeshObject(root,mesh,grass);
        go.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
    }
    void Beam(Transform root,Vector3 top,Vector3 end,float topWidth,float width)
    {
        var direction=(end-top).normalized;
        var right=Vector3.Cross(direction,Vector3.forward).normalized;
        var vertices=new List<Vector3>(); var uv=new List<Vector2>(); var triangles=new List<int>();
        for(int plane=0;plane<2;plane++)
        {
            var across=Quaternion.AngleAxis(plane*90,direction)*right;
            int n=vertices.Count;
            vertices.AddRange(new[]{top-across*topWidth,top+across*topWidth,end-across*width,end+across*width});
            uv.AddRange(new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(0,1),new Vector2(1,1)});
            triangles.AddRange(new[]{n,n+1,n+2,n+1,n+3,n+2});
        }
        var mesh=new Mesh { name="GeneratedSunShaft" };
        mesh.SetVertices(vertices); mesh.SetTriangles(triangles,0); mesh.SetUVs(0,uv); mesh.RecalculateBounds();
        var go=MeshObject(root,mesh,rays);
        go.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
    }
    static GameObject MeshObject(Transform parent,Mesh mesh,Material material)
    {
        var go=new GameObject(mesh.name);
        go.transform.SetParent(parent,false);
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial=material;
        go.AddComponent<GeneratedMeshOwner>().mesh=mesh;
        return go;
    }
    void OnDestroy() { if(ground!=null) Destroy(ground); if(grass!=null) Destroy(grass); if(rays!=null) Destroy(rays); }
}
