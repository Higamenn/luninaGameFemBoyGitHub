using UnityEngine;
using System.Collections.Generic;

// Preserve the GLB coordinate-system correction before animating its skeleton.
public class RunnerVisual : MonoBehaviour
{
    public Transform Head { get; private set; }
    public Transform Pelvis { get; private set; }
    public Transform VisualRoot { get; private set; }
    public float UprightDot => Head == null ? 0 : Vector3.Dot((Head.position-Pelvis.position).normalized, Vector3.up);
    PlayerController player;
    readonly Dictionary<Transform, Quaternion> rest = new Dictionary<Transform, Quaternion>();
    readonly Dictionary<Transform, Vector3> rightAxis = new Dictionary<Transform, Vector3>();
    Transform thighL, thighR, shinL, shinR, armL, armR, foreL, foreR, handL, handR, tail;
    float phase, lean;
    void Start()
    {
        player=GetComponent<PlayerController>();
        bool temmie=RunnerProfile.Hero==1;
        var model=Resources.Load<GameObject>(temmie ? "Heroes/Temmie" : "Boykisser/source/ImageToStl_com_be510c0ad7de4e80b1effdeddaea3709");
        if(model==null) { Debug.LogError("Selected hero GLB not imported."); return; }
        VisualRoot=new GameObject("CharacterVisual").transform;
        VisualRoot.SetParent(transform,false);
        var mesh=Instantiate(model,VisualRoot,false);
        // Do not replace the imported root rotation: it contains the glTF axis conversion.
        if(temmie) AlignTemmie(mesh.transform);
        else mesh.transform.localRotation=Quaternion.Euler(0,180,0)*mesh.transform.localRotation;
        foreach(var animator in mesh.GetComponentsInChildren<Animator>()) animator.enabled=false;
        foreach(var collider in mesh.GetComponentsInChildren<Collider>()) Destroy(collider);
        Bounds bounds=SkinnedBounds(mesh);
        float scale=1.9f/Mathf.Max(.01f,bounds.size.y);
        Vector3 offset=new Vector3(bounds.center.x-transform.position.x,bounds.min.y-transform.position.y,bounds.center.z-transform.position.z);
        mesh.transform.localScale*=scale;
        mesh.transform.localPosition=(mesh.transform.localPosition-offset)*scale;
        foreach(var bone in mesh.GetComponentsInChildren<Transform>())
        {
            rest[bone]=bone.localRotation;
            rightAxis[bone]=bone.InverseTransformDirection(transform.right);
            if(bone.name.StartsWith(temmie ? "bip_head_" : "Head_")) Head=bone;
            if(bone.name.StartsWith(temmie ? "bip_pelvis_" : "Pelvis_")) Pelvis=bone;
            if(bone.name.StartsWith(temmie ? "bip_hip_L_" : "ThighL_")) thighL=bone;
            if(bone.name.StartsWith(temmie ? "bip_hip_R_" : "ThighR_")) thighR=bone;
            if(bone.name.StartsWith(temmie ? "bip_knee_L_" : "ShinL_")) shinL=bone;
            if(bone.name.StartsWith(temmie ? "bip_knee_R_" : "ShinR_")) shinR=bone;
            if(bone.name.StartsWith(temmie ? "bip_upperArm_L_" : "UpperArmL_")) armL=bone;
            if(bone.name.StartsWith(temmie ? "bip_upperArm_R_" : "UpperArmR_")) armR=bone;
            if(bone.name.StartsWith(temmie ? "bip_lowerArm_L_" : "ForeArmL_")) foreL=bone;
            if(bone.name.StartsWith(temmie ? "bip_lowerArm_R_" : "ForeArmR_")) foreR=bone;
            if(bone.name.StartsWith(temmie ? "bip_hand_L_" : "HandL_")) handL=bone;
            if(bone.name.StartsWith(temmie ? "bip_hand_R_" : "HandR_")) handR=bone;
            if(bone.name.StartsWith(temmie ? "bip_tail_0_" : "Tail_")) tail=bone;
        }
    }
    static Bounds SkinnedBounds(GameObject model)
    {
        bool first=true; Bounds bounds=new Bounds();
        foreach(var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var baked=new Mesh(); renderer.BakeMesh(baked);
            foreach(var vertex in baked.vertices)
            {
                Vector3 world=renderer.transform.TransformPoint(vertex);
                if(first) { bounds=new Bounds(world,Vector3.zero); first=false; }
                else bounds.Encapsulate(world);
            }
            Destroy(baked);
        }
        return bounds;
    }
    void Bend(Transform bone,float degrees)
    {
        if(bone!=null) bone.localRotation=rest[bone]*Quaternion.AngleAxis(degrees,rightAxis[bone]);
    }
    static void Point(Transform bone,Transform child,Vector3 direction)
    {
        if(bone!=null && child!=null) bone.rotation=Quaternion.FromToRotation(child.position-bone.position,direction)*bone.rotation;
    }
    static void AlignTemmie(Transform model)
    {
        var bones=model.GetComponentsInChildren<Transform>();
        Transform Find(string prefix)=>System.Array.Find(bones,bone=>bone.name.StartsWith(prefix));
        var head=Find("bip_head_");
        var pelvis=Find("bip_pelvis_");
        if(head!=null && pelvis!=null)
        {
            var up=head.position-pelvis.position;
            if(Vector3.Dot(up.normalized,Vector3.up)<.7f)
                model.rotation=Quaternion.FromToRotation(up,Vector3.up)*model.rotation;
        }
        foreach(string side in new[]{"L_","R_"})
        {
            var hip=Find("bip_hip_"+side);
            var knee=Find("bip_knee_"+side);
            var foot=Find("bip_foot_"+side);
            var toe=Find("bip_toe_"+side);
            // The source pose has one lifted foot. Set a stable neutral stance before storing animation rotations.
            Point(hip,knee,Vector3.down+Vector3.forward*.04f);
            Point(knee,foot,Vector3.down-Vector3.forward*.04f);
            Point(foot,toe,Vector3.forward-Vector3.up*.28f);
        }
    }
    void LateUpdate()
    {
        if(VisualRoot==null) return;
        bool moving=player.Alive && GameManager.Instance.IsRunning;
        bool sliding=player.IsSliding();
        bool airborne=moving && !player.Grounded;
        if(moving) phase+=Time.deltaTime*player.Speed*.95f;
        float stride=moving && !airborne && !sliding ? Mathf.Sin(phase) : 0;
        VisualRoot.localRotation=Quaternion.identity;
        foreach(var pair in rest) pair.Key.localRotation=pair.Value;
        Bend(thighL,airborne ? -24 : -stride*30);
        Bend(thighR,airborne ? -15 : stride*30);
        Bend(shinL,airborne ? 55 : Mathf.Max(0,-stride)*58);
        Bend(shinR,airborne ? 40 : Mathf.Max(0,stride)*58);
        Point(armL,foreL,-transform.up+transform.forward*(stride*.7f+.12f));
        Point(armR,foreR,-transform.up+transform.forward*(-stride*.7f+.12f));
        Point(foreL,handL,-transform.up*.45f+transform.forward*(.7f+stride*.25f));
        Point(foreR,handR,-transform.up*.45f+transform.forward*(.7f-stride*.25f));
        if(tail!=null) tail.localRotation=rest[tail]*Quaternion.Euler(0,Mathf.Sin(phase*.6f)*13,Mathf.Sin(phase*.3f)*5);
        float target=sliding ? 72 : !player.Alive ? 24 : moving ? 7 : 0;
        lean=Mathf.Lerp(lean,target,1-Mathf.Exp(-18*Time.deltaTime));
        VisualRoot.localRotation=Quaternion.Euler(lean,0,moving ? -stride*1.8f : 0);
        VisualRoot.localPosition=Vector3.up*(sliding ? .06f : moving && !airborne ? Mathf.Abs(stride)*.055f : 0);
    }
}
