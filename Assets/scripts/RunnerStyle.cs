using UnityEngine;

public class RunnerStyle : MonoBehaviour
{
    TrailRenderer trail;
    Material material;
    int equipped=-1;
    void Start()
    {
        var go=new GameObject("CosmeticTrail");
        go.transform.SetParent(transform,false); go.transform.localPosition=Vector3.up*.13f;
        trail=go.AddComponent<TrailRenderer>();
        material=new Material(Resources.Load<Shader>("Nature/Shaders/Sweat"));
        trail.sharedMaterial=material; trail.time=.55f; trail.minVertexDistance=.08f;
        trail.startWidth=.22f; trail.endWidth=.015f;
        trail.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        Apply();
    }
    public void Apply()
    {
        if(trail==null) return;
        equipped=RunnerProfile.Equipped;
        Color color=RunnerProfile.StyleColors[equipped];
        trail.startColor=new Color(color.r,color.g,color.b,.7f);
        trail.endColor=new Color(color.r,color.g,color.b,0);
        trail.Clear();
    }
    void Update()
    {
        if(trail==null) return;
        if(equipped!=RunnerProfile.Equipped) Apply();
        trail.emitting=GameManager.Instance.IsRunning;
    }
    void OnDestroy() { if(material!=null) Destroy(material); }
}
