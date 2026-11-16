using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Shared, normalized copies of the downloaded meshes. All spawned plants share materials/meshes.
public class NatureLibrary : MonoBehaviour
{
    readonly Dictionary<string,GameObject> templates=new Dictionary<string,GameObject>();
    readonly Dictionary<Material,Material> materials=new Dictionary<Material,Material>();
    Transform storage;
    public void Initialize()
    {
        storage=new GameObject("NatureTemplates").transform;
        storage.SetParent(transform,false);
        storage.gameObject.SetActive(false);
        Build("tree_small_02"); Build("fern_02"); Build("flower_heliophila");
        Build("tree_stump_01"); Build("dead_tree_trunk",-1,true);
        for(int i=0;i<6;i++) Build("rock_moss_set_01",i);
    }
    static Bounds BoundsOf(List<Renderer> renderers)
    {
        var bounds=renderers[0].bounds;
        foreach(var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }
    void Build(string asset,int variant=-1,bool log=false)
    {
        var source=Resources.Load<GameObject>("Nature/Models/"+asset);
        if(source==null) throw new System.InvalidOperationException("Missing nature asset: "+asset);
        string key=asset+(variant<0 ? "" : variant.ToString());
        var root=new GameObject(key);
        root.transform.SetParent(storage,false);
        var geometry=Instantiate(source,root.transform,false);
        var visible=new List<Renderer>();
        var all=geometry.GetComponentsInChildren<Renderer>(true);
        for(int i=0;i<all.Length;i++)
        {
            var renderer=all[i];
            if(variant>=0 && i!=variant%all.Length) { renderer.enabled=false; continue; }
            visible.Add(renderer);
            var shared=renderer.sharedMaterials;
            for(int m=0;m<shared.Length;m++)
            {
                if(!materials.TryGetValue(shared[m],out var copy))
                {
                    copy=new Material(shared[m]) { enableInstancing=true };
                    if(copy.name.Contains("leaves") && copy.HasProperty("baseColorFactor"))
                        copy.SetColor("baseColorFactor",new Color(1.08f,1.35f,.94f,1));
                    materials.Add(shared[m],copy);
                }
                shared[m]=copy;
            }
            renderer.sharedMaterials=shared;
            renderer.shadowCastingMode=asset.Contains("tree") || asset.Contains("rock") ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }
        var bounds=BoundsOf(visible);
        if(log)
        {
            if(bounds.size.y>bounds.size.x && bounds.size.y>bounds.size.z) geometry.transform.localRotation=Quaternion.Euler(0,0,90)*geometry.transform.localRotation;
            else if(bounds.size.z>bounds.size.x) geometry.transform.localRotation=Quaternion.Euler(0,90,0)*geometry.transform.localRotation;
            bounds=BoundsOf(visible);
        }
        float factor=1/Mathf.Max(.01f,log ? bounds.size.x : bounds.size.y);
        Vector3 offset=root.transform.InverseTransformPoint(new Vector3(bounds.center.x,bounds.min.y,bounds.center.z));
        geometry.transform.localScale*=factor;
        geometry.transform.localPosition-=offset*factor;
        var lod=root.AddComponent<LODGroup>();
        if(asset=="tree_small_02")
        {
            var near=Instantiate(Resources.Load<GameObject>("Nature/Models/tree_small_02_near"),root.transform,false);
            near.transform.localScale*=factor;
            near.transform.localPosition-=offset*factor;
            var detailed=near.GetComponentsInChildren<Renderer>();
            foreach(var renderer in detailed)
            {
                var shared=renderer.sharedMaterials;
                for(int m=0;m<shared.Length;m++)
                {
                    if(!materials.TryGetValue(shared[m],out var copy))
                    {
                        copy=new Material(shared[m]) { enableInstancing=true };
                        if(copy.name.Contains("leaves") && copy.HasProperty("baseColorFactor"))
                            copy.SetColor("baseColorFactor",new Color(1.08f,1.35f,.94f,1));
                        materials.Add(shared[m],copy);
                    }
                    shared[m]=copy;
                }
                renderer.sharedMaterials=shared;
            }
            lod.SetLODs(new[]{new LOD(.22f,detailed),new LOD(.018f,visible.ToArray())});
        }
        else lod.SetLODs(new[]{new LOD(.018f,visible.ToArray())});
        lod.RecalculateBounds();
        root.SetActive(false);
        templates[key]=root;
    }
    public GameObject Spawn(string asset,Transform parent,Vector3 localPosition,float size,float yaw=0,int variant=-1)
    {
        string key=asset+(variant<0 ? "" : variant.ToString());
        var instance=Instantiate(templates[key],parent,false);
        instance.transform.localPosition=localPosition;
        instance.transform.localRotation=Quaternion.Euler(0,yaw,0);
        instance.transform.localScale=Vector3.one*size;
        instance.SetActive(true);
        return instance;
    }
    void OnDestroy() { foreach(var material in materials.Values) Destroy(material); }
}
